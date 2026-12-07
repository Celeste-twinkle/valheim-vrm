# ValheimVRM — Celeste-twinkle fork

**2.0.6 adds synchronized avatar brightness calibration in F8.** The 10–200% slider previews live and saves on release; 100% preserves the existing 0.45/0.2025 MToon import calibration. Brightness belongs to each rendered player, follows expression colors, and preserves alpha and shared materials. Client and server packages are both 2.0.6; 2.0.5 clients and the preceding 2.0.2 server remain compatible. Viewers need 2.0.6 to display the new brightness control.

**2.0.5 fixes mounted players appearing at the creature's feet to observers.** It synchronizes saddle-joint changes even when the mount is unchanged, and updated observers can recover a missing joint from older riders. Existing configurations and the 2.0.2 server addon remain compatible; the 2.0.4 configuration-save fix is retained.

**2.0.4 fixes configuration updates failing after a successful avatar switch.** Saves now use unique temporary files, backed replacement, bounded retries and a Windows fallback. Logs identify the failed stage and successful save method. Existing configuration files and the 2.0.2 server addon remain compatible.

**2.0.3 keeps imported avatar templates resident while their players remain online**, so returning to the visible area reuses the template without another full import.

**2.0.2 makes model-folder scanning explicit and bounded.** The top-level `ValheimVRM` directory is scanned once when the plugin starts and only when the player presses **Refresh list** in F8. Opening or drawing the menu performs no filesystem access, directory polling or per-frame `File.Exists` checks.

**2.0.1 fixes native trinkets leaking through VRM replacements and stale model-picker entries.** Valheim's current trinket slot, including the reported `命运之鳍` amulet, now hides with the native body and clothing while held and back equipment remain visible. The F8 picker follows top-level `.vrm` additions and deletions while it is open; removed files disappear without reopening the panel.

**2.0.0 adds per-model part visibility controls and optional per-player sharing.** F8 lists every renderable part in the selected VRM with search, individual switches, show all, model defaults and hide all. Separate switches decide whether to share your choices and whether to apply choices received from other players. Parts remain isolated by player through model changes, height changes, death and respawn. The wire format stays compatible with older servers and clients.

**1.8.20 fixes calibration restoration after death and respawn.** Local avatars load after character identity/profile restoration; remote avatars rebind complete per-player controls to the new character ID. Model choice, height, standing/sitting offsets, every animation/clip XYZ, left/right/two-handed/back equipment scales and XYZ, and physics weight are retained. Existing preferences need no readjustment. Update both the owner and observers to 1.8.20; the server wire format is unchanged, and updating the matching server package is recommended.

**1.8.19 expands every offset slider to −100 to +100 cm per axis**, with 1 cm steps and default zero. This covers standing/sitting height, animation state/clip XYZ, and left/right/two-handed/back equipment XYZ. Existing saved values are retained. To synchronize offsets beyond ±50 cm, update sender, observers and server addon to 1.8.19 or newer; older versions may reject or clamp extended calibration. Model-height and item-scale ranges are unchanged.

**English** | [简体中文](README.zh-CN.md)

Replace Valheim characters with your own humanoid VRM avatars and switch them with **F8**. Use it locally or install the separate server addon so players can see one another's selected avatars.

**Current client/server release: 2.0.8** · Gameplay baseline tested with Valheim **1.0.20 / 1.0.12**, Windows x64, Unity 6000.0.75f1, BepInEx **5.4.23.5 / 5.4.23.3**, D3D11.

[Download Release](https://github.com/Celeste-twinkle/valheim-vrm/releases/latest) · [Release source](https://github.com/Celeste-twinkle/valheim-vrm/tree/codex/public-release) · [Changelog](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/release-notes.md)

[Installation](#installation-and-upgrades) · [Models and settings](#models-and-configuration) · [F8 menu](#f8-avatar-menu) · [Height](#adjustable-model-height) · [Brightness](#model-brightness-reference) · [Server sync](#server-synchronization) · [Troubleshooting](#troubleshooting)

## Features

- Import humanoid VRM 0.x and VRM 1.0 models. The scrolling picker supports spaces and Chinese filenames.
- Save selections per game character, preserve equipped items and stats, and adapt item mounts to each avatar's hand bones.
- Adjust physics sway weight, scene lighting, received shadows and avatar bloom.
- Set model height from **1.4 to 2.2 m**, default **2 m**, and synchronize it independently per player. Apply VRM 0.x/1.0 MToon brightness limits at import.
- Calibrate animation postures once and adjust state/clip XYZ offsets and left/right/two-handed/back equipment size/position in F8.
- Show, hide or restore every renderer in the selected model, including exporter-inactive accessories, and optionally synchronize those choices independently per player.
- Optionally synchronize models, heights, all calibration sliders and physics weights independently per player; increasing request sequences handle out-of-order messages.
- Release unused avatar resources. **1.8.7 fixes the GPU memory leak from duplicate patches when returning to the main menu, and cancels avatar attachment safely during scene unload.**

The public release includes **no avatars**. Unity packages, FBX files and VRChat projects must first be exported to VRM. Exported bones, materials and spring settings determine which effects can be reproduced.

Avatar authors can add optional GPU fur using the [fur extension integration specification](docs/FUR-EXTENSION.md) (Chinese). It documents VRM 0.x/1.0 extras, fields, embedded masks, the authoring tool, compile-time keywords, resource lifetime and standard-material fallback. A supporting client is required; ordinary VRM readers display the base fabric.

## Installation and upgrades

**Windows 10/11 x64** · Use the [portable manager](docs/MANAGER.md) to detect your game, install either mod and manage VRM models. The EXE includes BepInEx 5 for offline setup.

### Choose a package

| Use case | Install |
| --- | --- |
| Player client: single-player, local appearance or synchronized appearance | BepInEx 5 + `ValheimVRM-2.0.8.zip` + your own `.vrm` files. |
| Dedicated server that synchronizes avatars | BepInEx 5 + `ValheimVRM-Server-2.0.8.zip`; no avatars or client dependencies needed. |
| Player hosting through **Start server**, with avatar synchronization | Both client and server packages on the host; other players use the client package. |
| Source development | `ValheimVRM-2.0.8-source.zip` contains source, not an installable plugin. |

Neither public runtime ZIP includes BepInEx. See the [installation guide](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/INSTALL.md) for the loader and dependency provenance.

### Prerequisite downloads

| Dependency | Download | Installation notes |
| --- | --- | --- |
| **BepInExPack Valheim (recommended)** | [Valheim-specific package](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/) | Preconfigured for Valheim. The tested package is **5.4.2333**, with BepInEx core **5.4.23.3**. |
| BepInEx upstream | [5.4.23.3 Release](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.3) · [All releases](https://github.com/BepInEx/BepInEx/releases) | Upstream downloads and version history. For Windows, use BepInEx **5 / x64 / Mono**; the Valheim pack above supplies the game-specific configuration. |

Install the loader once per game/server directory. The complete client ZIP already provides the matching UniVRM runtime libraries and shaders; the server addon does not need those client dependencies.

The separately shared **local Windows x64 bundles** `09_ValheimVRM_2.0.2_完整插件.zip` and `10_ValheimVRM_Server_2.0.2.zip` both include BepInEx **5.4.23.3**, so a fresh installation needs no separate loader download. Stop the game/server before installing. On a server that already has compatible BepInEx, copy only `BepInEx/plugins/ValheimVRM.Server` from the local server ZIP and preserve the existing loader and configuration.

### Player setup

1. Exit Valheim. If necessary, install BepInEx 5, launch the game once, then exit.
2. Extract the **complete client ZIP** beside `valheim.exe`, merging `BepInEx` and `valheim_Data`. Copying only `ValheimVRM.dll` is insufficient.
3. Create `ValheimVRM` in the game root and add `.vrm` files directly inside. One model is enough.
4. Start the game and enter a world. Press **F8** (the default) or open the **Tab** inventory and click **VRM** in the upper-right button row. Then select a model.
5. Confirm **ValheimVRM 2.0.8** loads in `BepInEx/LogOutput.log`.

```text
Valheim/
  valheim.exe
  BepInEx/
    plugins/ValheimVRM/
      ValheimVRM.dll
      UniVRM.shaders
      README.md, configuration examples, licenses, ...
    config/ValheimVRM/          (created when saving personal options)
  valheim_Data/Managed/         (matching dependencies from the full ZIP)
  ValheimVRM/
    My Avatar.vrm
    Another Avatar.vrm
```

With a complete 2.0.3, 2.0.4 or 2.0.5 installation, `ValheimVRM-2.0.6-update.zip` can replace only the plugin DLL; exit the game first. For other installations use the complete client ZIP. Existing 2.0.2 servers need no update.

To upgrade, exit the game, back up wanted files and keep only one `ValheimVRM.dll` under `BepInEx/plugins`. Store backup DLLs outside that scanned directory. Extract the full new package while preserving avatars and `BepInEx/config`. Do not mix old UniVRM dependencies or overwrite the game's `Unity.Burst` / `Unity.Mathematics` with older copies.

When upgrading from 1.8.5 or earlier, manually move wanted model/global TXT settings and the three JSON files below to `BepInEx/config/ValheimVRM`. **Since 1.8.6, old model-folder settings and `selected_models.json` are neither read nor automatically migrated.** Without migration, defaults apply.

With a separate r2modman profile, install plugins into the active profile; configuration follows that BepInEx profile. Models are read from `ValheimVRM` under the game process's working directory, normally the game root. Set custom launch scripts' working directory to the game root. To uninstall, exit and remove this plugin's directory, keeping your avatars, settings and shared dependencies required by other mods.

## Models and configuration

**Only `.vrm` files are needed in `ValheimVRM`.** No TXT, JSON, manifest, fixed model set, `___Default.vrm` or initialization script is required. Subfolders, including the old `Shared` cache, are not scanned.

Paths below are relative to the game root. Missing optional files or an absent configuration directory use built-in defaults.

| File / directory | Purpose | Created by |
| --- | --- | --- |
| `ValheimVRM/*.vrm` | Avatars; provide at least one to select. | The user. |
| `BepInEx/config/com.yoship1639.plugins.valheimvrm.cfg` | `AvatarPickerHotkey` under `[UI]` sets the picker shortcut. | BepInEx when the plugin loads. |
| `BepInEx/config/ValheimVRM/avatar_selections.json` | Model choices per game character. | The mod when saving a selection. |
| `BepInEx/config/ValheimVRM/avatar_heights.json` | Visual height per local game character (default 2 m). | The mod when applying the height slider. |
| `BepInEx/config/ValheimVRM/avatar_calibration.json` | Per-avatar animation XYZ and held/back equipment scale/position adjustments. | Generated when F8 calibration sliders are saved. |
| `BepInEx/config/ValheimVRM/avatar_parts.json` | Explicitly shown/hidden renderable parts per avatar model. | Generated when a Model parts switch changes. |
| `BepInEx/config/ValheimVRM/physics_options.json` | Your avatar's physics sway weight; shared with participating viewers. | The mod when saving a slider change. |
| `BepInEx/config/ValheimVRM/rendering_options.json` | Local rendering controls. | The mod when changing an option. |
| `BepInEx/config/ValheimVRM/settings_ModelName.txt` | Optional model scale, offsets and equipment settings. | Created when F8 height offsets are saved; other settings may be added manually. |
| `BepInEx/config/ValheimVRM/global_settings.txt` | Optional global settings, including the avatar picker switch. | The user; not auto-generated. |
| `BepInEx/plugins/ValheimVRM/` | Plugin, shaders, docs, examples and licenses. | Extracting the plugin package. |

For `MyAvatar.vrm`, copy `settings_Example.txt.example` from the plugin directory, rename it to `settings_MyAvatar.txt` and place it in the configuration directory above. Alternatively, create a plain text file containing only the settings you need:

```ini
ModelScale=1.0
ModelOffsetY=0
```

Omitted settings use defaults. Show file extensions in Explorer to avoid `.txt.txt` or a leftover `.example` suffix. Restart after editing: F8 **Refresh list** does not reload cached models or model settings. See the [configuration example](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/settings_Example.txt.example) for available parameters.

Optional automatic matching still supports `CharacterName.vrm` and `___Default.vrm` (three underscores); the latter uses `settings____Default.txt` (four underscores). The F8 workflow needs no default avatar.

## F8 avatar menu

While alive in a world, press **F8** (the default) or click **VRM** in the upper-right button row of the **Tab** inventory. Close with the shortcut, **Esc** or **Close**. The panel uses Chinese for a Chinese game language, and English otherwise.

To change the shortcut, exit the game, edit the BepInEx configuration file listed above, then restart the game. For a key combination, enter the main key first, such as `F9 + LeftShift`. Set the value to `None` to use the inventory button only. `EnableAvatarPicker=false` disables both entry points.

```ini
[UI]
AvatarPickerHotkey = F8
```

- Click a model to switch. Choices persist per character across restarts and respawns. Import failure displays an error and retains the last usable appearance.
- The game scans the model directory once at startup and does not scan it automatically afterward. Use **Refresh list** after adding/removing files. Restart after replacing a same-name file or editing model TXT settings.
- There is no fixed list-size limit and browsing does not preload the library. Large models still require sufficient RAM and VRAM.
- **Server avatar sync (when available)** controls publishing your choice and receiving other players' avatars, as described below.

The first F8 list entry is always **Original character model**, available even with no VRM files. It restores the native body, current gear, item mounts, collider and camera baseline. The choice is saved per game character and suppresses character-name/default VRM fallback after respawn or restart. Server sync stays enabled: other viewers see the native character, and selecting a VRM publishes it again.

### Standing and sitting height offsets

With both sliders at **0 cm**, 1.8.12 calibrates standing height once from each avatar's humanoid reference skeleton and sole geometry. It reads rest-pose hip/foot positions, skin bind matrices and footwear thickness, including the current scale. Calibration is independent of whether the player is standing, moving or seated when loading the model.

Standing, walking and running use a fixed vertical offset. The original animation's hip motion is retained; animated foot minima no longer raise/lower the entire avatar. The native skeleton remains read-only. Ground/chair sitting and transitions use their own cached reference contacts. A fixed reference prioritizes stable animation and can leave small foot intersections or gaps in some poses; it is not per-foot IK. There are no model-name-specific height constants.

F8 provides **Standing height offset** and **Sitting height offset**, independently adjustable from **−100 to +100 cm** in 1 cm steps. Positive values raise the avatar; negative values lower it. Changes apply live and save when dragging ends; **Reset both to 0** restores automatic placement. Standing covers ordinary movement; sitting covers ground/chair/ship sitting and getting into/out of ground sitting. Sleeping uses a separate reclining reference; ragdolls retain their existing placement.

These optional adjustments are saved per model in `BepInEx/config/ValheimVRM/settings_ModelName.txt` as `StandingHeightOffset` and `SittingHeightOffset` (meters). Saving creates the file when needed and preserves other parameters/comments. With server, sender and viewer on 1.8.15+, these values are synchronized for the owning player. Existing `ModelOffsetY` still adds a global offset. Use the sliders for unusual footwear or authored shapes; they do not replace automatic grounding or add leg IK to fit every chair.

### Animation and held-item calibration

F8 → **Animation position calibration** validates the character's animation states against the running controller. Valheim 1.0.12 has **172 states and 434 distinct clip names**, including swimming, ground/chair/throne/ship/divan sitting, mast/bow gripping, riding, reclining, kneeling, climbing, combat and emotes. Search by the game's animation names or show active states only. Expand a name for **X/Y/Z offsets**, each **−100 to +100 cm** in 1 cm steps (character axes: right/up/forward). Blend states also expose individual clip foldouts, whose extra offsets follow the game's blend weights.

Loading or changing height measures fixed reference poses on an isolated native skeleton using the VRM's own skeleton/contact geometry. Every temporary target transform is restored afterward. Locomotion shares the stable standing reference; seats, ground support, hand grips, swimming head level and reclining have separate references. Upper-body layers retain the underlying full-body reference. Playback only reads cached measurements and blends transitions: **no per-frame sole measurement, accumulated corrections or native-bone writes**. Unknown added states can be discovered on entry and use a stable fallback.

**Back equipment (optional adjustment)** is collapsed by default under **Held item calibration**. It adds an independent **25–200% uniform scale** and **−100 to +100 cm X/Y/Z offsets**, default 100%/0. Normal drawing/sheathing needs no manual adjustment; these controls accommodate different back proportions or thick clothing. Sheathed items retain the game's original attachment transforms and item offsets, scale with height, and apply absolute values without repeated rotation. Back controls share the owning player's sequenced calibration; sender and viewer need 1.8.15+, while a 1.8.14 server can relay values within its old ±50 cm limits.

F8 → **Held item calibration** has separate **left hand, right hand and two-handed (including bows)** foldouts. Palm bones determine the initial grip. Authored item size is multiplied by **avatar height / 2 m**, then by the selected group's **25–200% uniform scale**. Each group also has **−100 to +100 cm XYZ offsets** in character axes: **+X right, +Y up, +Z forward**, matching animation-position controls. Held and back item offsets turn with the character, independently of wrist, weapon and socket rotations. Each update starts from the retained original transform; offsets never accumulate. Native item types select the two-handed group exclusively; left/right multipliers are not applied again. Authored item transforms are retained and restored on detach.

Since **1.8.18**, the F8 menu uses an opaque dark background. Existing nonzero item offsets now use the character coordinate frame and may need readjustment; the slider's reset button restores zero. Values still synchronize per player. Participating viewers need **1.8.18+** to interpret their axes identically; the server relay protocol is unchanged.

Defaults are zero translation and 100% scale. Changes preview immediately, save on release/menu close and have reset buttons. Preferences are stored per avatar in `BepInEx/config/ValheimVRM/avatar_calibration.json`, alongside the existing standing/sitting adjustments. Server, sender and viewer on 1.8.15+ synchronize these controls, standing/sitting offsets and physics weight together with model and height. Changes are shared after dragging ends; unchanged values are not resent. Remote settings belong only to that player's instance, even when several players use the same model. They never overwrite the viewer's saved preferences. Manual changes update the existing instance; changing model/height reruns initial calibration from the original reference without accumulating corrections. Both VRM generations share the same implementation. Fixed calibration can leave small intersections/gaps for different body proportions; it does not implement continuous hand/foot IK.

### Model part visibility

F8 → **Model parts** lists every authored renderer in the selected VRM, including parts that were inactive when exported. Search by name or hierarchy, switch entries independently, or use **Show all / Model defaults / Hide all**. A combined mesh is one entry because VRM does not preserve separate GameObject switches inside a merged renderer. Optional GPU fur follows its source mesh and is not shown as a duplicate part.

Choices are saved per model in `BepInEx/config/ValheimVRM/avatar_parts.json`. Stable hierarchy/component IDs are used only for the matching VRM file; after replacing a model, entries that no longer exist are ignored. Missing parts never hide another part and do not stop model loading. **Show** can activate a part that was inactive in the exported hierarchy; **Model defaults** removes all overrides and restores the authored active/enabled state. Reapplying a choice always starts from that authored state, so switches do not accumulate across refreshes or respawns.

The synchronization panel provides two independent switches:

- **Share my avatar part settings** includes your explicit shown/hidden overrides in the existing per-player calibration message. Turning it off keeps your local choices but sends the model's authored default visibility to viewers.
- **Apply other players' part settings** controls received choices. Turning it off immediately restores remote avatars to authored visibility; turning it back on reapplies each sender's retained state. It never changes your local files.

Part state follows the same authenticated player identity and increasing request sequence as height/calibration. It survives cached or cold loading, height/model reattachment, late join, death ragdolls and respawn without accumulating or crossing same-model players. Both switches default to enabled and persist in `BepInEx/config/com.yoship1639.plugins.valheimvrm.cfg`.

### Physics weight

The slider ranges from **0% to 100%**, default **50%**. Zero shows no spring rotation; 100% retains the exported motion. Changes apply immediately, save when dragging ends, and persist across switches and restarts. With calibration sync active, viewers use the owning player's weight for that avatar; spring simulation still runs locally.

This controls exported hair, clothing and body spring motion in VRM 0.x and VRM 1.0 while preserving authored stiffness, gravity, damping and collisions. It cannot create missing physics or directly run VRChat PhysBone components. Clothing/body clipping also depends on skinning, blend shapes and collider setup; lowering weight does not repair the source asset.

### Rendering controls

Lighting/shadow controls apply to **VRM 0.x and VRM 1.0 MToon materials**; bloom exclusion also covers the common surfaces below, including avatars and death ragdolls rendered on this client:

| Control | Default | Effect |
| --- | --- | --- |
| Scene lighting | On | Respond to sunlight/local lights; off displays base color and emission. |
| Receive shadows | On | Sample shadow maps; off retains light direction, point-light attenuation and shadow casting onto the scene. |
| Avatar bloom | Off | Allow the avatar surface to contribute to bloom; disabling this preserves scene, fire and weapon bloom. |

Disabling scene lighting temporarily disables the shadow control while remembering its state. Restoring them restores the original shader and imported brightness baseline. Controls do not rewrite VRMs or change global graphics settings.

Since 1.8.13, legacy MToon uses the same controls and no longer multiplies material colors by global sun/ambient light a second time. Standard, non-MToon and third-party shaders retain their native lighting; shared post-processing support is described below. Bloom from other objects may still spread near avatars, and semitransparent clothing still depends on native transparency sorting.

**1.8.18 extends the shared post-processing fixes beyond MToon.** `UniGLTF/UniUnlit`, Standard/PBR and ordinary Unlit avatar materials exposing `_MainTex` or `_BaseMap` also participate in surface depth, transparent queue correction and antialiasing/bloom coverage. Missing surface depth can let background cloud/water depth effects cover a solid avatar. The bridge follows the actual Opaque, Cutout or Blend mode, includes enabled UniUnlit vertex alpha, and ignores stored alpha in Opaque mode. Existing PBR deferred lighting buffers are preserved. Original shaders and lighting remain intact; scene-lighting/shadow toggles and MToon brightness limits remain MToon-specific, while bloom exclusion covers these common surfaces. Arbitrary custom displacement, nonstandard opacity calculations and other rendering pipelines need dedicated adapters. Genuine partial transparency still composes with the background in the game's native order; this cannot hide clouds or water that should remain visible through it.

**1.8.16 fixes SSAO depth and composition for transparent materials.** Some exported blended materials use an opaque render queue, causing background AO to darken the body or transparent clothing. The mod repairs such invalid queues so background SSAO finishes before transparent composition. Valid queues, alpha, textures, blending, original depth-write settings and model files are preserved. Surface depth/normals also follow the mode: Opaque ignores alpha, Cutout uses its cutoff, and Blend writes solid surface data only where final sampled alpha is nearly one. Genuine partial transparency and holes still reveal the normally AO-shaded background. Both VRM generations share this handling. The observing player must update the complete client package; a server-only update cannot fix their rendering. Intersecting multilayer transparent meshes still depend on the game's native sorting; this does not implement order-independent transparency.

**1.8.8 fixes jagged gaps in close-fitting transparent clothing/stockings with game antialiasing enabled.** TAA uses matching projection jitter for opaque depth, transparent clothing and bloom coverage when an avatar is visible; the camera state is restored afterward. The viewing client needs the update. Materials, opacity and game antialiasing preferences are preserved.

The same release fixes alternating bloom-mask dropouts when **F8 avatar bloom is off and game antialiasing is on**, verified with consecutive HDR frames. Scene lighting can still make the model bright; this option excludes bloom rather than reducing its lit color.

## Adjustable model height

VRM 0.x and VRM 1.0 share the same height range/default, skeleton/sole calibration,
sitting offsets, equipment alignment and per-player height synchronization. These
use each avatar’s humanoid skeleton and geometry, without model-name or exporter-specific exceptions.

F8 → **Model height** sets an absolute visual height from **1.4 to 2.2 m**, in 1 cm steps, default **2 m**. Release the slider to apply; **Reset height to 2 m** restores the default. The setting follows the local game character across model changes and restarts, stored in `BepInEx/config/ValheimVRM/avatar_heights.json`.

Standing visible mesh dimensions are measured once during import, before animation, including hair, ears and headwear. The character's clone uses `scale = selected height / original mesh height`. Measurable models both grow and shrink to the selected target; `ModelScale` no longer overrides it. Unmeasurable geometry retains a safe scale fallback.

Changing height reattaches a fresh clone of the cached model. The same initialization recalibrates humanoid hip/sole clearance, seated contact geometry, camera height, equipment and spring references at the new scale. It does not reload model bytes or resize the shared import or other players. Standing/walking/running retain a constant calibrated lift and the native hip animation; no accumulated or foot-driven gait correction is added. Ground/chair and other postures also calibrate at loading; playback does not recompute contact heights. Small pose-dependent sole gaps/intersections can remain; this is not per-foot terrain IK.

**Height synchronization requires server and viewing/sending clients 1.8.12 or newer.** A = 1.4 m and B = 2 m appear at those respective heights, even with the same VRM file. Height travels with the model choice under the authenticated player/character identity and the same increasing request sequence. Late packets cannot undo newer height choices. Respawns, late joins and model changes retain the sender's height.

Without the server addon, or with synchronization disabled, height works locally. Older server/client versions retain model synchronization but cannot display custom remote heights; old senders default to 2 m on updated viewers. F8 reports whether height synchronization is available. Standing/sitting adjustments are saved per model and are included in the complete per-player calibration state with 1.8.15+.

## Model brightness reference

F8 → **Avatar brightness calibration** adjusts recognized color properties in the owning avatar's materials from **10% to 200%**, in 1% steps. **100%** retains the import baseline below; the reset button restores it. The setting applies across your avatar choices and is saved in `BepInEx/config/ValheimVRM/rendering_options.json` after dragging. Base/shade colors, emission, rim, matcap and outline color factors are adjusted when exposed by the shader; arbitrary custom shader outputs and texture-only effects are not a final-pixel exposure control.

Brightness is synchronized independently per player with the existing calibration format. New clients can share it through the previous 2.0.2 server. Previous 2.0.5 clients can use the new 2.0.6 server and ignore the new control safely; an old sender defaults to 100% on updated viewers. Both sender and viewer need 2.0.6 to see brightness adjustments. Remote settings do not overwrite the viewer's preferences or another player using the same model.

The calibrated Shinano variants and KUMALY 2 use the following **exported
VRM 1.0 / MToon material values** as their brightness reference. These privately
supplied models are not included in the public plugin release.

| Material parameter | Calibrated reference |
| --- | --- |
| Base color (`pbrMetallicRoughness.baseColorFactor`, RGB) | **0.45 per channel** for a neutral white tint; colored tints may use lower channel values. Preserve the original alpha. |
| Shade color (`VRMC_materials_mtoon.shadeColorFactor`, RGB) | **0.2025 per channel** for a neutral tint; colored shade values may be lower. |

At import, if the largest linear RGB channel exceeds its reference, the plugin
scales that entire RGB color down proportionally. Base color is limited to
**0.45** and shade color to **0.2025**, independently. For example, base RGB
`(1, 0.5, 0.2)` becomes `(0.45, 0.225, 0.09)`. Alpha is unchanged, and values
at or below the reference are preserved exactly. Already calibrated models do
not get darker on another import, model switch or rendering-option toggle.
The limit is applied before UniVRM captures the default expression colors.

Higher base-color values can cause washed-out skin, hair or clothing in older
clients. The new import limit reduces that risk. Emission, matcap/rim effects,
lights, animated color overrides and game post-processing still affect the final
image; this does not clamp final pixel brightness. The limiter applies to
**VRM 0.x and VRM 1.0 MToon** materials, including remote avatars loaded from matching local
files; Standard and non-MToon shaders retain their own behavior.

The reference is in linear space. VRM 1.0 stores linear factors, whereas VRM 0.x
MToon stores sRGB color vectors. The importer applies the same linear limits after
accounting for that difference; 0.45/0.2025 are not equivalent raw sRGB values. Original `.vrm` files,
textures and synchronization hashes are unchanged. This is separate from the
legacy `ModelBrightness` setting in `settings_ModelName.txt`, which is not applied
to either MToon generation; existing model settings can keep `ModelBrightness=1`.

## Server synchronization

### Server setup

Install BepInEx 5 on the dedicated server, stop it, extract the complete `ValheimVRM-Server-2.0.8.zip` into its root and start it normally:

```text
Dedicated server/
  valheim_server.exe
  BepInEx/plugins/ValheimVRM.Server/ValheimVRM.Server.dll
  ValheimVRM.Server/              (server documentation and license)
```

**Neither `ValheimVRM.Server` directory needs client avatar files.** The server does not import models and needs no client UniVRM DLLs or shaders. Its own `ValheimVRM` folder can be absent.

Participating players install the complete client and the matching `.vrm` files they want to display. Join a world, enable sync in F8 and confirm **Server sync connected**. Use client **2.0.5** with the existing **2.0.2** server addon; the protocol is unchanged. Part visibility requires 2.0.0 or newer on the sender and observer. It uses reserved entries in the unchanged calibration format: calibration-capable 1.8.14–1.8.20 servers relay it, while older clients ignore those entries and continue showing authored visibility. The 2.0.2 server accepts older, newer and unmodded clients under the existing optional-sync rules.

### Installation combinations

| Server | Player client / models | Result |
| --- | --- | --- |
| No server addon | Client addon installed | Automatic local mode; changes local visuals without sending avatar-selection requests. |
| Server addon installed | No client addon | Normal admission, vanilla visuals, no avatar synchronization. |
| Server addon installed | Client addon installed, sync enabled | Synchronize each player's selection independently. |
| Server addon installed | Missing files, different folders or different same-name contents | Admission is unaffected. Skip that unavailable update and retain the player's last usable appearance, or vanilla on first load. |
| Server addon installed | Client opts out | Keep the client's own avatar locally, withdraw its public selection and restore remote players to vanilla on that client. |

Whole folders need not match. Each model being displayed needs the **same case-sensitive filename and SHA-256 content hash**. The server relays names/hashes, heights and calibration values, never VRM bytes. Add missing unimported files and refresh to retry; restart after replacing a cached model. Calibration controls and physics weight are synchronized per player with 1.8.15+; the receiving client keeps its own saved preferences. Rendering switches remain viewing preferences.

### Player isolation and request ordering

If A selects model 1 and B selects model 2, participating viewers see A = model 1 and B = model 2. Models, heights, all calibration sliders and physics weights are bound to authenticated connections and character network IDs, not nicknames. Full calibration sync including back equipment requires server 1.8.14+ and sender/viewer 1.8.15+; F8 reports whether it is active. Older peers retain their supported model/height behavior, without the new calibration controls. Identical nicknames/model choices, respawns, reconnects and late joins retain their own associations.

With **1.8.3 or newer on both sender and server**, F8 shows **Request order protection active**. Each actual request carries an increasing sequence: if request 2 arrives before request 1, late request 1 and duplicate request 2 cannot overwrite the final choice. Opt-out is ordered too; downstream snapshots compare server revisions. This uses connection-scoped counters, not computer clocks or game frames.

Protocol compatibility with 1.8.0–1.8.2 remains, but older peers lack the newer upstream ordering protection; new clients show a compatibility notice. Normal game-version, password and identity checks remain in force. VRM never requires players to install its client addon.

| Configuration file under `BepInEx/config` | Default |
| --- | --- |
| `com.celestetwinkle.valheimvrm.server.cfg` | `[Sync] Enabled = true` |
| `com.yoship1639.plugins.valheimvrm.cfg` | `[AvatarSync] Enabled = true`, also controlled by F8. |

Keep the old whole-file sharing option `EnableLegacyVrmSharing=false` in `global_settings.txt`. The protocol tracks at most 128 active synchronized players. See the [server sync guide](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/SERVER-SYNC.md) for further boundaries.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| Avatar picker will not open | Enter a world, stay alive, and check `AvatarPickerHotkey` or try the VRM button in the Tab inventory. Check `EnableAvatarPicker` and the plugin loading log. |
| Empty list / new model missing | Put `.vrm` files directly in the model directory; Unity packages cannot load directly. Refresh, check custom launch scripts' working directory, and inspect scan errors in the log. |
| Missing `settings_*.txt` or JSON | Loading still works. TXT is optional; saving F8 height offsets creates the current model TXT. JSON is generated when its corresponding choice is saved. |
| Friends cannot see my switch | Check the server addon, both clients' F8 sync status and the receiver's matching model name/content. The server does not download models to players. |
| Version-incompatible login dialog | Compare client/server game versions and inspect both connection logs. VRM does not reject clients missing its addon. |
| Excessive motion / clothes clip through the body | Reduce physics weight, then inspect exported skinning, blend shapes and colliders if necessary. |
| Leaf-like dark patches remain after disabling shadows | Shadow maps and screen-space post-processing differ. This build supplies missing depth/normals for MToon, UniUnlit and other supported surfaces. Check complete dependencies and include material types/rendering options in reports. |
| Increasing lag or GPU allocation failures after leaving a world | Install complete **2.0.5**, remove duplicate plugin copies and restart. This version includes the duplicate-patch leak fix for menu reentry. |
| Memory does not drop when an avatar leaves the camera view | Off-camera active players still need their assets. Eviction begins after the last instance is destroyed; see below. |

For reports, include game/mod versions, reproduction steps and relevant log excerpts:

- `<game directory>/BepInEx/LogOutput.log`.
- Windows: `%USERPROFILE%/AppData/LocalLow/IronGate/Valheim/Player.log`, plus `Player-prev.log` from before restarting if present.
- For networking, include the server addon version and corresponding connection logs. Remove passwords and access tokens.

## Memory use and validation

Imported templates and their meshes, textures, materials and rig resources are released about **15 seconds** after the last avatar instance is destroyed. Shared models stay loaded until their final user leaves; off-camera players still in the scene and pending attachments retain their assets. Selecting an evicted model imports it again. Normal local/server-sync mode does not retain source-file byte arrays permanently.

Unity and graphics drivers can retain memory pools, so Task Manager need not drop immediately after resource release. 1.8.7 passed sustained 4K bloom allocation/release, three actual menu reloads, attachment cancellation, minimum sizing, sitting, grips, physics weight and resource-lifetime probes.

See the [2.0.5 mounted-player compatibility validation](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/release-2.0.5-validation.md). See the [2.0.4 configuration-save validation](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/release-2.0.4-validation.md) and [incident retrospective](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/CONFIG-SAVE-POSTMORTEM.zh-CN.md). Networking probes cover real ZRpc serialization, production server handlers and independent binding to two player fixtures. A public-network Steam/PlayFab dedicated-server session has not been verified. Linux, macOS, Vulkan and all other mod combinations have not been comprehensively tested. See the [2.0.2 manual refresh validation](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/release-2.0.2-validation.md), [2.0.1 native equipment and picker validation](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/release-2.0.1-validation.md), [2.0.0 part visibility and compatibility validation](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/release-2.0.0-validation.md), [1.8.16 transparent SSAO validation](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/release-1.8.16-validation.md), [1.8.15 native character/back equipment validation](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/release-1.8.15-validation.md), [1.8.12 height/sync validation](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/release-1.8.12-validation.md) and the earlier [1.8.7 validation record](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/docs/release-1.8.7-validation.md).

## Development and provenance

The [Windows manager project](manager/README.md) contains the desktop application and the local build and packaging commands.

**Release implementation lives on `codex/public-release`.** The default `main` README describes the current Release; it does not mean `main` contains that implementation. Switch to the release branch before building. `codex/valheim-1.0-compatibility` remains the source branch for the upstream compatibility PR.

Use the .NET 7 SDK, an installed game and BepInEx. The plugin targets .NET Framework 4.7.1:

```powershell
git switch codex/public-release
$env:VALHEIM_INSTALL_PATH = 'C:\Games\Valheim'
powershell -NoProfile -File tools/Test-RuntimeDependencies.ps1 -ValheimPath $env:VALHEIM_INSTALL_PATH
dotnet build ValheimVRM.csproj -c Release
dotnet run --project tests/AvatarCatalogTests
dotnet run --project tests/AvatarSyncTests -c Release
powershell -NoProfile -File tools/Build-ServerPackage.ps1 -ValheimPath $env:VALHEIM_INSTALL_PATH
```

Outputs are `release/ValheimVRM-2.0.8.zip` and `release/ValheimVRM-Server-2.0.8.zip`. The client build cleans the release directory, so build it before packaging the server. Builds install into the game only with explicit `-p:InstallToGame=true`. Use a full build to embed rendering resources; `-t:Compile` alone is not a distributable build.

[Shader rebuilding](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/shaders/README.md) · [Dependency sources/licenses](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/Libs/README.md) · [Project license](https://github.com/Celeste-twinkle/valheim-vrm/blob/codex/public-release/LICENSE) · [Issues](https://github.com/Celeste-twinkle/valheim-vrm/issues)

Fork history: [yoship1639](https://github.com/yoship1639/ValheimVRM) → [aMidnightNova](https://github.com/aMidnightNova/ValheimVRM) → [nyaarium](https://github.com/nyaarium/valheim-vrm) → **Celeste-twinkle**. Thanks to the original author and maintainers. This fork includes the compatibility changes in [upstream PR #53](https://github.com/nyaarium/valheim-vrm/pull/53) and subsequent independent features.
