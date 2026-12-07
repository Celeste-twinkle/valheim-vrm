using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimVRM
{
    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
    static class InventoryAvatarPicker
    {
        const string ButtonName = "ValheimVRM_AvatarPicker";

        [HarmonyPriority(Priority.Last)]
        static void Postfix(InventoryGui __instance)
        {
            var picker = OutfitSwitcher.Instance;
            var row = __instance.m_info;
            if (picker == null || row == null) return;

            bool enabled = Settings.globalSettings.EnableAvatarPicker;
            var existing = row.Find(ButtonName);
            if (existing == null && !enabled) return;

            var button = existing != null ? existing.GetComponent<Button>() : AddButton(__instance, picker);
            if (button == null) return;
            button.gameObject.SetActive(enabled);
            if (enabled) button.GetComponent<UITooltip>().Set(picker.MenuTitle, "");
        }

        static Button AddButton(InventoryGui inventory, OutfitSwitcher picker)
        {
            var row = inventory.m_info;
            var templateRect = row.Find("Skills") as RectTransform;
            var template = templateRect != null ? templateRect.GetComponent<Button>() : null;
            var templateIcon = templateRect != null ? templateRect.Find("Icon")?.GetComponent<Image>() : null;
            if (template == null || templateIcon == null || template.GetComponent<UITooltip>() == null ||
                inventory.m_playerName == null) return null;

            // The stock info panel uses positioned siblings, including the PvP toggle.
            var controls = row.OfType<RectTransform>()
                .Where(child => child.gameObject.activeSelf && child.GetComponent<Selectable>() != null &&
                    child.anchorMin == templateRect.anchorMin && child.anchorMax == templateRect.anchorMax &&
                    Mathf.Approximately(child.anchoredPosition.y, templateRect.anchoredPosition.y))
                .OrderBy(child => child.anchoredPosition.x)
                .ToArray();
            if (controls.Length < 2) return null;

            var button = Object.Instantiate(template, row);
            button.name = ButtonName;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => picker.OpenFromInventory(inventory));
            var templateTitle = inventory.m_playerName;
            var icon = button.transform.Find("Icon").GetComponent<Image>();
            var labelObject = new GameObject("Label", typeof(RectTransform));
            var labelRect = (RectTransform)labelObject.transform;
            labelRect.SetParent(icon.rectTransform, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.font = templateTitle.font;
            label.fontSharedMaterial = templateTitle.fontSharedMaterial;
            label.color = templateTitle.color;
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 24f;
            label.text = "VRM";
            if (button.targetGraphic == icon) button.targetGraphic = label;
            icon.enabled = false;

            float first = controls[0].anchoredPosition.x;
            float last = controls[controls.Length - 1].anchoredPosition.x;
            float spacing = (last - first + templateRect.rect.width * .5f) / controls.Length;
            float start = (first + last - spacing * controls.Length) * .5f;
            for (int i = 0; i < controls.Length; i++)
                controls[i].anchoredPosition = new Vector2(start + i * spacing, controls[i].anchoredPosition.y);
            ((RectTransform)button.transform).anchoredPosition =
                new Vector2(start + controls.Length * spacing, templateRect.anchoredPosition.y);
            return button;
        }
    }
}
