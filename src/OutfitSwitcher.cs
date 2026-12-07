using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using ValheimVRM.Sync;

namespace ValheimVRM
{
    public sealed partial class OutfitSwitcher : MonoBehaviour
    {
        public static OutfitSwitcher Instance { get; private set; }
        public bool IsBusy { get; private set; }
        public bool MenuOpen { get; private set; }
        public string LastError { get; private set; } = "";
        public AvatarCatalog Catalog { get; private set; }
        public AvatarHeightOptions Heights { get; private set; }

        Rect window;
        Vector2 scroll;
        Font font;
        GUIStyle windowStyle;
        Texture2D windowBackground;
        ConfigEntry<KeyboardShortcut> menuShortcut;
        int escapeCloseFrame = -1;
        string loadingName;
        bool physicsDirty;
        bool brightnessDirty;
        float? pendingModelHeight;
        Player pendingHeightPlayer;
        readonly HashSet<string> heightDirty = new HashSet<string>();
        sealed class RemoteAvatarUnavailableException : Exception
        {
            public RemoteAvatarUnavailableException(string message) : base(message) { }
        }
        bool Chinese => Localization.instance != null && Localization.instance.GetSelectedLanguage() == "Chinese";
        string Text(string english, string chinese) => Chinese ? chinese : english;

        internal bool BlocksGameInput => MenuOpen || escapeCloseFrame == Time.frameCount;
        internal string MenuTitle => Text("VRM avatars", "VRM 人物外观");

        internal void Initialize(ConfigEntry<KeyboardShortcut> shortcut) => menuShortcut = shortcut;

        void Awake()
        {
            Instance = this;
            Catalog = new AvatarCatalog(Settings.ValheimVRMDir, Settings.ConfigDir);
            RefreshModels();
            try { Catalog.LoadSelections(); }
            catch (Exception ex) { ReportError("Cannot read avatar selections", ex); }
            Heights = new AvatarHeightOptions(Settings.ConfigDir);
            try { Heights.Load(); }
            catch (Exception ex) { ReportError("Cannot read avatar heights", ex); }
        }

        public void RefreshModels()
        {
            try
            {
                Catalog.Refresh();
                LastError = "";
                AvatarSyncClient.Instance?.RetryMissing();
            }
            catch (Exception ex) { ReportError("Cannot scan the VRM folder", ex); }
        }

        public static string ResolveModelName(string characterName)
        {
            return Instance != null ? Instance.Catalog.Resolve(characterName) : characterName;
        }

        public static string ResolveModelPath(string name)
        {
            if (Instance != null && Instance.Catalog.TryGetPath(name, out var path)) return path;
            return Path.Combine(Settings.ValheimVRMDir, name + ".vrm");
        }

        public bool RequestSwitch(string name)
        {
            var player = Player.m_localPlayer;
            if (IsBusy || player == null || player.IsDead() || player.InIntro()) return false;
            if (name != AvatarCatalog.OriginalModel && !Catalog.TryGetPath(name, out _)) return false;
            if (VrmManager.LoadingPlayers.Contains(player))
            {
                LastError = Text("Please wait for the current avatar to load.", "请等待当前模型载入完成。");
                return false;
            }
            IsBusy = true;
            LastError = "";
            loadingName = name == AvatarCatalog.OriginalModel ? Text("Original character", "原始角色模型") : name;
            StartCoroutine(RunSwitch(Switch(player, name)));
            return true;
        }

        // Unity runs nested enumerators separately. Drive them here so an import
        // exception clears the busy state and is shown in the same menu.
        internal void RequestRemoteSwitch(Player player, string name, string hash, Func<bool> stillCurrent, Action<bool> completed, float height = AvatarScale.DefaultHeight, string calibration = null)
        {
            if (IsBusy || player == null || player == Player.m_localPlayer) { completed(false); return; }
            IsBusy = true; LastError = ""; loadingName = name;
            StartCoroutine(RunSwitch(Switch(player, name, false, hash, stillCurrent, height, calibration), completed));
        }

        IEnumerator RunSwitch(IEnumerator routine, Action<bool> onCompleted = null)
        {
            bool completed = false;
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            try
            {
                while (stack.Count > 0)
                {
                    object next = null;
                    bool more = false;
                    Exception failure = null;
                    try
                    {
                        more = stack.Peek().MoveNext();
                        if (more) next = stack.Peek().Current;
                    }
                    catch (Exception ex) { failure = ex; }
                    if (failure != null)
                    {
                        if (failure is RemoteAvatarUnavailableException)
                        {
                            LastError = failure.Message;
                            Debug.Log("[ValheimVRM Sync] " + LastError);
                        }
                        else ReportError("Avatar switch failed", failure);
                        yield break;
                    }
                    if (!more) (stack.Pop() as IDisposable)?.Dispose();
                    else if (next is IEnumerator nested) stack.Push(nested);
                    else yield return next;
                }
                completed = true;
            }
            finally
            {
                while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
                IsBusy = false;
                onCompleted?.Invoke(completed);
            }
        }

        IEnumerator Switch(Player player, string name, bool localSelection = true, string expectedHash = null, Func<bool> stillCurrent = null, float? height = null, string calibration = null)
        {
            Func<bool> valid = () => player != null && !player.IsDead() &&
                (localSelection ? player == Player.m_localPlayer : player != Player.m_localPlayer && stillCurrent != null && stillCurrent());
            if (!valid()) yield break;
            if (localSelection && name == AvatarCatalog.OriginalModel)
            {
                pendingModelHeight = null; pendingHeightPlayer = null;
                AvatarResidency.SetLocalSelection(null);
                RemoteAvatarBaseline.Restore(player);
                SaveLocalSelection(player, AvatarCatalog.OriginalModel);
                yield break;
            }
            if (!Catalog.TryGetPath(name, out var path))
            {
                if (!localSelection) throw new RemoteAvatarUnavailableException("Missing local VRM: " + name + ". Existing appearance retained.");
                throw new FileNotFoundException("The VRM file was removed.");
            }
            bool cached = VrmManager.VrmDic.TryGetValue(name, out var candidate) && candidate != null && candidate.VisualModel != null;
            byte[] source = null, hash = null;
            if (cached)
            {
                if (expectedHash != null && (!VrmManager.VrmHashes.TryGetValue(name, out var existingHash) ||
                    BitConverter.ToString(existingHash).Replace("-", "").ToLowerInvariant() != expectedHash))
                    throw new RemoteAvatarUnavailableException("Cached VRM differs from the sender: " + name + ". Existing appearance retained; install matching files and restart.");
            }
            else
            {
                // Verify the exact bytes to be imported before touching settings,
                // Unity objects or shared caches. A different/corrupt local file
                // is a normal synchronization miss, not an importer failure.
                var read = Task.Run(() =>
                {
                    var data = File.ReadAllBytes(path);
                    using (var sha = SHA256.Create()) return new KeyValuePair<byte[], byte[]>(data, sha.ComputeHash(data));
                });
                while (!read.IsCompleted) yield return null;
                if (read.IsFaulted)
                {
                    var error = read.Exception.GetBaseException();
                    if (!localSelection && (error is IOException || error is UnauthorizedAccessException))
                        throw new RemoteAvatarUnavailableException("Cannot read local VRM: " + name + ". Existing appearance retained; check the file and refresh the list.");
                    throw error;
                }
                source = read.Result.Key; hash = read.Result.Value;
                if (expectedHash != null && BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant() != expectedHash)
                    throw new RemoteAvatarUnavailableException("VRM file differs from the sender: " + name + ". Existing appearance retained; install matching files and refresh the list.");
            }
            if (!valid()) yield break;
            if (!Settings.ContainsSettings(name)) Settings.AddSettingsFromFile(name, false);
            var settings = Settings.GetSettings(name);
            if (!cached)
            {
                GameObject loaded = null;
                yield return VRM.ImportVisualAsync(source, path, settings.ModelScale, root => loaded = root);
                if (loaded == null) throw new InvalidOperationException("Could not import the VRM. See BepInEx/LogOutput.log.");
                var animator = loaded.GetComponent<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                {
                    Destroy(loaded);
                    throw new InvalidOperationException("This VRM does not have a valid humanoid avatar.");
                }
                if (!valid())
                {
                    Destroy(loaded);
                    yield break;
                }
                candidate = VrmManager.RegisterVrm(new VRM(loaded, name), player.GetComponentInChildren<LODGroup>(true), player, hash);
                if (candidate == null) throw new InvalidOperationException("Could not register the VRM.");
                candidate.Src = source;
                candidate.RecalculateSrcBytesHash();
                candidate.RecalculateSettingsHash();
            }
            if (!valid()) yield break;
            if (expectedHash != null && (!VrmManager.VrmHashes.TryGetValue(name, out var cachedHash) ||
                BitConverter.ToString(cachedHash).Replace("-", "").ToLowerInvariant() != expectedHash))
                throw new RemoteAvatarUnavailableException("Cached VRM differs from the sender: " + name + ". Existing appearance retained; install matching files and restart.");
            if (!localSelection)
                (player.GetComponent<RemoteAvatarBaseline>() ?? player.gameObject.AddComponent<RemoteAvatarBaseline>()).Capture();

            VrmManager.PlayerToName.TryGetValue(player, out var priorName);
            bool hadAvatar = VrmManager.PlayerToVrmInstance.TryGetValue(player, out var priorVisual) && priorVisual != null;
            float priorScale = hadAvatar && priorName != null ? Settings.GetSettings(priorName).InteractionDistanceScale : 1f;
            float priorDistance = player.m_maxInteractDistance;
            VrmManager.PlayerToName[player] = name;
            yield return candidate.SetToPlayer(player, height, calibration);
            if (player == null || player.IsDead()) yield break;
            var visual = player.GetComponent<VrmController>()?.visual;
            if (visual == null || visual == priorVisual) throw new InvalidOperationException("Could not attach the selected avatar.");

            // SetToPlayer applies a multiplier; repeated selections must not compound it.
            if (localSelection)
            {
                player.m_maxInteractDistance = priorDistance * settings.InteractionDistanceScale / Mathf.Max(.001f, priorScale);
                SaveLocalSelection(player, name);
            }
            Debug.Log("[ValheimVRM] " + (localSelection ? "Local" : "Remote") + " avatar selected for player instance " + player.GetInstanceID() + ": " + name);
        }

        void SaveLocalSelection(Player player, string name)
        {
            try { Catalog.SelectForSession(player.GetPlayerName(), name); }
            catch (AvatarConfigSaveException ex)
            {
                ReportError(Text("Avatar switched, but selection could not be saved. Kept for this session only",
                    "模型已切换，但选择记录保存失败；本次游戏内仍保留此选择"), ex);
            }
        }

        void ReportError(string context, Exception ex)
        {
            LastError = context + ": " + ex.Message;
            Debug.LogWarning("[ValheimVRM] " + context + ": " + ex);
        }

        public void SetMenuOpen(bool value)
        {
            MenuOpen = value && CanUseMenu();
            if (!MenuOpen) { SaveBrightnessOptions(); SavePhysicsOptions(); SaveHeightOptions(); SaveCalibrationOptions(); ApplyPendingModelHeight(); }
            if (!MenuOpen) return;
            float width = Mathf.Min(500, Screen.width - 20);
            float height = Mathf.Min(640, Screen.height - 20);
            window = new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height);
        }

        static bool CanUseMenu()
        {
            var player = Player.m_localPlayer;
            return Settings.globalSettings.EnableAvatarPicker && player != null && !player.IsDead() &&
                !player.InIntro() && !player.InCutscene() && !player.IsTeleporting();
        }

        static bool IsOtherInputActive()
        {
            return Menu.IsVisible() || global::Console.IsVisible() || TextInput.IsVisible() || Minimap.IsOpen() ||
                (Chat.instance != null && Chat.instance.HasFocus());
        }

        internal void OpenFromInventory(InventoryGui inventory)
        {
            if (MenuOpen || IsOtherInputActive()) return;
            SetMenuOpen(true);
            if (MenuOpen) inventory.Hide();
        }

        bool ShortcutPressed()
        {
            var shortcut = menuShortcut?.Value ?? KeyboardShortcut.Empty;
            if (shortcut.MainKey == KeyCode.None || !ZInput.GetKeyDown(shortcut.MainKey, false)) return false;
            foreach (var modifier in shortcut.Modifiers)
                if (!ZInput.GetKey(modifier, false)) return false;
            return true;
        }

        void Update()
        {
            if (pendingModelHeight.HasValue && GUIUtility.hotControl == 0) ApplyPendingModelHeight();
            if (brightnessDirty && GUIUtility.hotControl == 0) SaveBrightnessOptions();
            if (physicsDirty && GUIUtility.hotControl == 0) SavePhysicsOptions();
            if (heightDirty.Count > 0 && GUIUtility.hotControl == 0) SaveHeightOptions();
            if (AvatarCalibrationOptions.Current.Dirty && GUIUtility.hotControl == 0) SaveCalibrationOptions();
            if (!CanUseMenu())
            {
                if (MenuOpen) SetMenuOpen(false);
                return;
            }
            if (MenuOpen && ZInput.GetKeyDown(KeyCode.Escape, false))
            {
                // Valheim's pause menu can read the same Escape press later this frame.
                escapeCloseFrame = Time.frameCount;
                SetMenuOpen(false);
            }
            else if (ShortcutPressed() && !IsOtherInputActive())
            {
                if (MenuOpen) SetMenuOpen(false);
                else if (!InventoryGui.IsVisible()) SetMenuOpen(true);
            }
        }

        void OnGUI()
        {
            if (!MenuOpen) return;
            if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Arial", "DejaVu Sans" }, 18);
            var previousFont = GUI.skin.font;
            var previousColor = GUI.color;
            var previousBackground = GUI.backgroundColor;
            try
            {
                GUI.skin.font = font;
                GUI.color = Color.white;
                GUI.backgroundColor = Color.white;
                if (windowStyle == null)
                {
                    windowBackground = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "ValheimVRM opaque menu", hideFlags = HideFlags.HideAndDontSave };
                    windowBackground.SetPixel(0, 0, new Color(.07f, .08f, .10f, 1));
                    windowBackground.Apply(false, true);
                    windowStyle = new GUIStyle(GUI.skin.window) { border = new RectOffset(), font = font };
                    foreach (var state in new[] { windowStyle.normal, windowStyle.hover, windowStyle.active, windowStyle.focused,
                        windowStyle.onNormal, windowStyle.onHover, windowStyle.onActive, windowStyle.onFocused })
                    {
                        state.background = windowBackground;
                        state.textColor = Color.white;
                    }
                }
                var shortcut = menuShortcut?.Value ?? KeyboardShortcut.Empty;
                string title = shortcut.MainKey == KeyCode.None ? MenuTitle : MenuTitle + " · " + shortcut;
                window = GUI.Window(0x56524d38, window, DrawWindow, title, windowStyle);
            }
            finally { GUI.skin.font = previousFont; GUI.color = previousColor; GUI.backgroundColor = previousBackground; }
        }

        void DrawWindow(int id)
        {
            var label = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            var button = new GUIStyle(GUI.skin.button) { fontSize = 18, alignment = TextAnchor.MiddleLeft, richText = false };
            GUILayout.Space(8);
            GUILayout.Label(Text("Choose a local avatar. Your equipped items remain equipped.", "切换本机显示的模型，保留当前穿戴的装备。"), label);
            string current = "";
            if (Player.m_localPlayer != null) VrmManager.PlayerToName.TryGetValue(Player.m_localPlayer, out current);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
            GUI.enabled = !IsBusy;
            bool original = Player.m_localPlayer != null &&
                (!VrmManager.PlayerToVrmInstance.TryGetValue(Player.m_localPlayer, out var currentVisual) || currentVisual == null);
            if (GUILayout.Button((original ? "✓  " : "    ") + Text("Original character model", "原始角色模型"), button, GUILayout.Height(36)))
                RequestSwitch(AvatarCatalog.OriginalModel);
            foreach (var name in Catalog.Names)
            {
                var display = name == "___Default" ? Text("Default avatar", "默认模型") : name;
                if (GUILayout.Button((name == current ? "✓  " : "    ") + display, button, GUILayout.Height(36))) RequestSwitch(name);
            }
            GUI.enabled = true;
            if (Catalog.Names.Length == 0)
                GUILayout.Label(Text("Add .vrm files to the ValheimVRM folder beside valheim.exe, then refresh.", "将 .vrm 放入 valheim.exe 旁的 ValheimVRM 文件夹，然后刷新列表。"), label);
            GUILayout.Label(IsBusy ? Text("Loading: ", "正在载入：") + loadingName : LastError, label);
            DrawRenderingOptions();
            DrawPhysicsOptions();
            DrawHeightOptions(current);
            DrawCalibrationOptions(current);
            DrawPartOptions(current);
            DrawSyncOptions();
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            GUI.enabled = !IsBusy;
            if (GUILayout.Button(Text("Refresh list", "刷新列表"), GUILayout.Height(30))) RefreshModels();
            GUI.enabled = true;
            if (GUILayout.Button(Text("Close · Esc", "关闭 · Esc"), GUILayout.Height(30))) SetMenuOpen(false);
            GUILayout.EndHorizontal();
            GUI.DragWindow(new Rect(0, 0, window.width, 25));
        }

        void DrawRenderingOptions()
        {
            var current = AvatarRendering.Current;
            GUILayout.Label(Text("Rendering · VRM 0.x / 1.0 MToon", "渲染设置 · VRM 0.x / 1.0 MToon"));
            GUI.enabled = AvatarRendering.OptionsShader != null;
            bool lighting = GUILayout.Toggle(current.SceneLighting, Text("Scene lighting", "场景光照"));
            GUI.enabled = lighting && AvatarRendering.OptionsShader != null;
            bool shadows = GUILayout.Toggle(current.ReceiveShadows, Text("Receive shadows", "接收阴影"));
            GUI.enabled = true;
            bool bloom = GUILayout.Toggle(current.Bloom, Text("Avatar bloom", "模型泛光"));
            if (lighting != current.SceneLighting || shadows != current.ReceiveShadows || bloom != current.Bloom)
            {
                try { AvatarRendering.Set(lighting, shadows, bloom); }
                catch (Exception ex) { ReportError("Cannot save rendering options", ex); }
            }
            GUILayout.Space(6);
            float value = AvatarRendering.Current.Brightness;
            GUILayout.Label(Text("Avatar brightness calibration", "模型亮度校准") + "  " + Mathf.RoundToInt(value * 100) + "%");
            float brightness = Mathf.Round(GUILayout.HorizontalSlider(value,
                AvatarCalibrationData.MinimumBrightness, AvatarCalibrationData.MaximumBrightness) * 100) / 100;
            if (GUILayout.Button(Text("Reset brightness to 100%", "亮度恢复为 100%"))) brightness = AvatarCalibrationData.DefaultBrightness;
            if (brightness != value)
            {
                AvatarRendering.PreviewBrightness(brightness);
                brightnessDirty = true;
            }
            GUILayout.Label(Text("10–200% · Default 100% keeps the existing calibration · Shared per player",
                "10%～200%；默认 100% 保留原有亮度校准；随玩家同步"), new GUIStyle(GUI.skin.label) { wordWrap = true });
        }

        void DrawPhysicsOptions()
        {
            GUILayout.Label(Text("Physics sway weight", "物理摆动权重") + "  " + Mathf.RoundToInt(AvatarPhysics.Weight * 100) + "%");
            float weight = Mathf.Round(GUILayout.HorizontalSlider(AvatarPhysics.Weight, 0, 1) * 100) / 100;
            if (!Mathf.Approximately(weight, AvatarPhysics.Weight))
            {
                AvatarPhysics.Preview(weight);
                physicsDirty = true;
            }
            GUILayout.Label(Text("0%: no sway · 100%: original physics · Default: 50%", "0%：不摆动 · 100%：原始物理 · 默认：50%"));
        }

        void DrawSyncOptions()
        {
            var sync = AvatarSyncClient.Instance;
            if (sync == null) return;
            bool value = GUILayout.Toggle(sync.SyncEnabled, Text("Server avatar sync (when available)", "服务器外观同步（服务器支持时）"));
            if (value != sync.SyncEnabled) sync.SetEnabled(value);
            bool shareParts = GUILayout.Toggle(sync.SharePartSettings,
                Text("Share my avatar part settings", "同步我的模型配件设置"));
            if (shareParts != sync.SharePartSettings) sync.SetSharePartSettings(shareParts);
            bool receiveParts = GUILayout.Toggle(sync.ApplyRemotePartSettings,
                Text("Apply other players' part settings", "同步其他玩家的配件设置"));
            if (receiveParts != sync.ApplyRemotePartSettings) sync.SetApplyRemotePartSettings(receiveParts);
            GUILayout.Label(sync.Connected && sync.SyncEnabled
                ? Text("Server sync connected · Each player's choice is independent", "服务器同步已连接 · 每位玩家独立选择")
                : Text("Local mode · Your choice stays on this computer", "本地模式 · 切换仅在本机生效"));
            if (sync.Connected && sync.SyncEnabled)
                GUILayout.Label(sync.HeightSync
                    ? Text("Player height synchronization active", "玩家身高同步已启用")
                    : Text("Height is local only · Update the server to sync height", "身高仅本机生效 · 更新服务端可同步身高"));
            if (sync.Connected && sync.SyncEnabled)
                GUILayout.Label(sync.CalibrationSync
                    ? Text("Pose, item, physics and brightness settings synchronized per player", "姿态、道具、物理与亮度设置已按玩家同步")
                    : Text("Calibration stays local · Update the server and viewers to 1.8.14+", "校准仅本机生效；服务端与观察方需更新至 1.8.14 或更新版本"));
            if (sync.Connected && sync.SyncEnabled)
                GUILayout.Label(sync.SequencedRequests
                    ? Text("Request order protection active", "请求顺序保护已启用")
                    : Text("Legacy server compatibility · Update the server for request order protection", "旧版服务器兼容模式 · 更新服务端可启用请求顺序保护"));
            if (!string.IsNullOrEmpty(sync.LastError)) GUILayout.Label(sync.LastError, new GUIStyle(GUI.skin.label) { wordWrap = true });
        }

        void DrawHeightOptions(string modelName)
        {
            if (string.IsNullOrEmpty(modelName)) return;
            var settings = Settings.GetSettings(modelName);
            if (settings == null || settings.Name != modelName) return;
            GUILayout.Space(6);
            GUILayout.Label(Text("Height adjustment · current avatar", "高度微调 · 当前模型"));
            GUI.enabled = !IsBusy;
            DrawModelHeight();
            float standing = HeightSlider(Text("Standing height offset", "站姿高度偏移"), settings.StandingHeightOffset);
            float sitting = HeightSlider(Text("Sitting height offset", "坐姿高度偏移"), settings.SittingHeightOffset);
            if (GUILayout.Button(Text("Reset both to 0", "两项恢复为 0"))) standing = sitting = 0;
            GUI.enabled = true;
            if (standing != settings.StandingHeightOffset || sitting != settings.SittingHeightOffset)
            {
                settings.StandingHeightOffset = standing; settings.SittingHeightOffset = sitting;
                heightDirty.Add(modelName);
            }
            GUILayout.Label(Text("+ raises · − lowers · saved locally and shared when calibration sync is available", "正值抬高，负值降低；本机保存，支持校准同步时随玩家分享"));
        }

        float HeightSlider(string label, float value)
        {
            value = AvatarHeightOffsets.Clamp(value);
            GUILayout.Label(label + "  " + (value * 100).ToString("+0;-0;0") + " cm");
            return Mathf.Round(GUILayout.HorizontalSlider(value, -AvatarHeightOffsets.Maximum, AvatarHeightOffsets.Maximum) * 100) / 100;
        }

        void DrawModelHeight()
        {
            var player = Player.m_localPlayer;
            if (player == null) return;
            float saved = Heights.Get(player.GetPlayerName());
            float value = pendingHeightPlayer == player && pendingModelHeight.HasValue ? pendingModelHeight.Value : saved;
            GUILayout.Label(Text("Model height", "模型身高") + "  " + value.ToString("F2") + " m");
            float next = Mathf.Round(GUILayout.HorizontalSlider(value, AvatarScale.MinimumHeight, AvatarScale.MaximumHeight) * 100) / 100;
            if (GUILayout.Button(Text("Reset height to 2 m", "身高恢复为 2 米"))) next = AvatarScale.DefaultHeight;
            if (next != value) { pendingModelHeight = next; pendingHeightPlayer = player; }
            GUILayout.Label(Text("1.4–2.2 m · Release to apply and recalibrate · Saved per character", "1.4–2.2 米；松开后应用并重新标定贴地位置；按游戏角色保存"));
        }

        // Reattach a fresh clone of the cached import, using the same rest-pose
        // calibration as initial loading. Never measure an already animated pose.
        public bool RequestHeight(float height)
        {
            var player = Player.m_localPlayer;
            if (IsBusy || player == null || player.IsDead() || player.InIntro() || VrmManager.LoadingPlayers.Contains(player) ||
                !VrmManager.PlayerToName.TryGetValue(player, out var name) || !Catalog.TryGetPath(name, out _)) return false;
            Heights.Set(player.GetPlayerName(), height);
            return RequestSwitch(name);
        }

        void ApplyPendingModelHeight()
        {
            if (!pendingModelHeight.HasValue) return;
            if (pendingHeightPlayer == null || pendingHeightPlayer != Player.m_localPlayer)
            { pendingModelHeight = null; pendingHeightPlayer = null; return; }
            if (IsBusy || VrmManager.LoadingPlayers.Contains(pendingHeightPlayer)) return;
            float height = pendingModelHeight.Value;
            pendingModelHeight = null; pendingHeightPlayer = null;
            try { RequestHeight(height); }
            catch (Exception ex) { ReportError("Cannot save avatar height", ex); }
        }

        void SaveHeightOptions()
        {
            foreach (var modelName in heightDirty)
            {
                try { AvatarHeightOffsets.Save(modelName); }
                catch (Exception ex) { ReportError("Cannot save avatar height offsets", ex); }
            }
            heightDirty.Clear();
        }

        void SavePhysicsOptions()
        {
            if (!physicsDirty) return;
            physicsDirty = false;
            try { AvatarPhysics.Save(); }
            catch (Exception ex) { ReportError("Cannot save physics options", ex); }
        }

        void OnDestroy()
        {
            SaveBrightnessOptions();
            SavePhysicsOptions();
            SaveHeightOptions();
            SaveCalibrationOptions();
            if (font != null) Destroy(font);
            if (windowBackground != null) Destroy(windowBackground);
            if (Instance == this) Instance = null;
        }

        void SaveBrightnessOptions()
        {
            if (!brightnessDirty) return;
            brightnessDirty = false;
            try { AvatarRendering.SaveBrightness(); }
            catch (Exception ex) { ReportError("Cannot save avatar brightness", ex); }
        }
    }

    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.IsVisible))]
    static class OutfitMenuInputBlock
    {
        static void Postfix(ref bool __result)
        {
            if (OutfitSwitcher.Instance != null && OutfitSwitcher.Instance.BlocksGameInput) __result = true;
        }
    }
}
