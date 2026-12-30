using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NuclearOption.MissionEditorScripts.Buttons;
using NuclearOption.Networking;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace JP.MercatorVtol
{
    // Each row opens its own native aircraft definition.
    public sealed class MercatorFamilyMenu : MonoBehaviour
    {
        // A late definition can miss the native Initialize snapshot. Refresh only updates
        // existing buttons. Recover this family's missing entries without re-initializing
        // the inventory (which also subscribes to reserve notifications).
        private sealed class LateRoster : MonoBehaviour
        {
            private static readonly string[] Keys = MercatorStock.Keys;
            private const string Donor = "CargoJet1";
            private AircraftInventoryMenu owner;
            private Player pilot;
            private HoverText hover;
            private List<AircraftSelectionButton> buttons;
            private List<AircraftDefinition> snapshot;
            private GameObject prefab;
            private float next;
            private readonly List<string> missing = new List<string>();
            internal static void Bind(AircraftInventoryMenu menu, Player local, HoverText tip,
                List<AircraftSelectionButton> current)
            {
                var pending = menu.GetComponent<LateRoster>();
                if (pending) pending.enabled = false;
                if (!local || current == null || !current.Exists(b => b && b.definition?.jsonKey == Donor)) return;
                var original = (List<AircraftDefinition>)AccessTools.Field(typeof(AircraftInventoryMenu),"sortedAircraftList").GetValue(menu);
                foreach (string key in Keys)
                {
                    if (key == Donor || original.Exists(d => d && d.jsonKey == key) ||
                        current.Exists(b => b && b.definition?.jsonKey == key)) continue;
                    if (!pending) pending = menu.gameObject.AddComponent<LateRoster>();
                    if (!pending.enabled || !pending.owner)
                    {
                        pending.owner = menu;
                        pending.pilot = local;
                        pending.hover = tip;
                        pending.snapshot = original;
                        pending.buttons = current;
                        pending.prefab = (GameObject)AccessTools.Field(typeof(AircraftInventoryMenu),"buttonPrefab").GetValue(menu);
                        pending.missing.Clear();
                        pending.enabled = true;
                        pending.next = 0;
                    }
                    pending.missing.Add(key);
                }
            }

            private void LateUpdate()
            {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + .45f;
                if (!owner || !pilot || !prefab || !owner.buttonsContainer || !owner.isActiveAndEnabled ||
                    !owner.buttonsContainer.gameObject.activeInHierarchy || Encyclopedia.i == null ||
                    Encyclopedia.i.aircraft == null || Encyclopedia.Lookup == null || !Mercator.LocalSession) return;
                bool changed = false;
                for (int i = missing.Count - 1; i >= 0; i--)
                {
                    string key = missing[i];
                    if (!Encyclopedia.Lookup.TryGetValue(key, out var asset) ||
                        !(asset is AircraftDefinition def) || !def || !def.unitPrefab ||
                        !Encyclopedia.i.aircraft.Contains(def) || def.NotAllowed(MissionManager.AllowEventContent)) continue;
                    if (!buttons.Exists(b => b && b.definition?.jsonKey == key))
                    {
                        var tile = Instantiate(prefab, owner.buttonsContainer);
                        try
                        {
                            var button = tile.GetComponent<AircraftSelectionButton>();
                            button.definition = def;
                            button.Initialize(owner,pilot,hover);
                            buttons.Add(button);
                        }
                        catch
                        {
                            Destroy(tile);
                            enabled = false;
                            throw;
                        }
                    }
                    if (!snapshot.Contains(def)) snapshot.Add(def);
                    missing.RemoveAt(i);
                    changed = true;
                }
                if (missing.Count == 0) enabled = false;
                if (!changed) return;
                var selected = (AircraftDefinition)AccessTools.Field(typeof(AircraftInventoryMenu),"selectedType").GetValue(owner);
                var group = owner.GetComponent<MercatorFamilyMenu>() ?? owner.gameObject.AddComponent<MercatorFamilyMenu>();
                group.Rebuild(owner,buttons,pilot,hover);
                owner.Refresh();
                Debug.Log("[MercatorFamilyMenu] Recovered late hangar entries. Pending: " + missing.Count);
            }
        }


        // Keep native ownership and availability specific to each definition.
        private AircraftSelectionButton family;
        private Player player;
        private readonly List<AircraftSelectionButton> models = new List<AircraftSelectionButton>();
        private readonly List<Row> rows = new List<Row>();
        private AircraftInventoryMenu inventory;
        private AircraftSelectionMenu selection;
        private RectTransform popup, panel, canvasRect;
        private GameObject backend, previousFocus;
        private AircraftDefinition selected;
        private bool expanded;
        private GameObject nativeTooltip;
        private Canvas tooltipCanvas;
        private bool createdTooltipCanvas, tooltipRaised, oldOverride;
        private int oldOrder, oldLayer;
        private float refreshAt;
        private static readonly System.Reflection.FieldInfo Label = AccessTools.Field(typeof(AircraftSelectionButton), "label");
        private static readonly System.Reflection.FieldInfo Selection = AccessTools.Field(typeof(AircraftInventoryMenu), "selectionMenu");
        private static readonly System.Reflection.FieldInfo OwnedValue = AccessTools.Field(typeof(AircraftSelectionButton), "ownedValue");
        private static readonly System.Reflection.FieldInfo SupplyValue = AccessTools.Field(typeof(AircraftSelectionButton), "supplyValue");
        private sealed class Row
        {
            internal AircraftSelectionButton Model;
            internal Button Button;
            internal AircraftSelectionButton View;
        }

        private static BepInEx.Configuration.ConfigEntry<bool> tankerOnly;
        internal static void Install(Harmony harmony,BepInEx.Configuration.ConfigFile config)
        {
            tankerOnly=config.Bind("Inventory","Tanker only",false,
                "Show only C-75 and both KC-75 models in your variant picker after restart. All variants remain registered for missions and multiplayer.");
            harmony.CreateClassProcessor(typeof(InitializePatch)).Patch();
            harmony.CreateClassProcessor(typeof(RefreshPatch)).Patch();
        }

        internal void Rebuild(AircraftInventoryMenu menu, List<AircraftSelectionButton> buttons, Player localPlayer, HoverText hover)
        {
            Close();
            models.Clear();
            rows.Clear();
            var nextTooltip = hover == null ? null : (GameObject)AccessTools.Field(typeof(HoverText), "hover").GetValue(hover);
            if (nextTooltip != nativeTooltip)
            {
                ReleaseTooltip();
                nativeTooltip = nextTooltip;
            }

            foreach (string key in MercatorStock.Keys)
            {
                var model = buttons.FirstOrDefault(b => b.definition?.jsonKey == key);
                if (model != null)
                    models.Add(model);
            }

            family = models.FirstOrDefault(b => b.definition.jsonKey == "CargoJet1");
            if (family == null || models.Count < 2)
                return;
            var canvas = menu.GetComponentInParent<Canvas>(true);
            if (canvas == null)
                return;
            canvas = canvas.rootCanvas;
            canvasRect = (RectTransform)canvas.transform;
            inventory = menu;
            player = localPlayer;
            selection = (AircraftSelectionMenu)Selection.GetValue(menu);
            // Detach reused buttons before deferred destruction of their old container.
            foreach (var model in models)
                if ((backend != null && model.transform.IsChildOf(backend.transform)) || (popup != null && model.transform.IsChildOf(popup)))
                    model.transform.SetParent(menu.buttonsContainer, false);
            if (backend != null)
                Destroy(backend);
            if (popup != null)
                Destroy(popup.gameObject);
            backend = new GameObject("Mercator native selection backends");
            backend.transform.SetParent(menu.transform, false);
            backend.SetActive(false);
            foreach (var model in models)
                if (model != family)
                    model.transform.SetParent(backend.transform, false);
            // Filter local tiles and totals together. Keep every native button
            // alive in the backend so mission, inventory and network IDs agree.
            if (tankerOnly.Value && models.Any(m => KC75.IsTanker(m.definition)))
                models.RemoveAll(m => m != family && !KC75.IsTanker(m.definition));
            ((Text)Label.GetValue(family)).text = "C-75";
            var toggle = family.GetComponent<Button>();
            toggle.onClick = new Button.ButtonClickedEvent();
            toggle.onClick.AddListener(Toggle);
            // The native per-model Update would replace the family total with
            // C-75's count. Keep the Button active and own this badge here.
            family.enabled = false;
            popup = Rect("Mercator variant overlay", canvas.transform);
            popup.pivot = canvasRect.pivot;
            Stretch(popup);
            // Root-canvas portal, outside grid layouts and clipping masks.
            var layer = popup.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingLayerID = canvas.sortingLayerID;
            layer.sortingOrder = canvas.sortingOrder + 50;
            layer.worldCamera = canvas.worldCamera;
            popup.gameObject.AddComponent<GraphicRaycaster>();
            var shade = popup.gameObject.AddComponent<Image>();
            shade.color = Color.clear;
            var outside = popup.gameObject.AddComponent<Button>();
            outside.targetGraphic = shade;
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(Close);
            outside.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };
            panel = Rect("Mercator native variant tiles", popup);
            panel.anchorMin = panel.anchorMax = canvasRect.pivot;
            panel.pivot = new Vector2(0, 1);
            var background = panel.gameObject.AddComponent<Image>();
            // Native tile sprites remain translucent at alpha=1; use an opaque quad.
            background.sprite = null;
            background.type = Image.Type.Simple;
            background.material = null;
            background.color = Color.black;
            var blocker = panel.gameObject.AddComponent<Button>();
            blocker.targetGraphic = background;
            blocker.transition = Selectable.Transition.None;
            blocker.navigation = new Navigation
            {
                mode = Navigation.Mode.None
            };
            foreach (var model in models)
            {
                // Keep C-75 as the launcher and reuse the other native buttons.
                var view = model == family ? Instantiate(model, panel, false) : model;
                view.transform.SetParent(panel, false);
                view.Initialize(menu, player, hover);
                view.enabled = true;
                ((Text)Label.GetValue(view)).text = model.definition.code;
                var button = view.GetComponent<Button>();
                button.onClick = new Button.ButtonClickedEvent();
                var captured = model;
                button.onClick.AddListener(() => Choose(captured));
                AddCancel(view.gameObject);
                rows.Add(new Row { Model = model, View = view, Button = button });
            }

            for (int i = 0; i < rows.Count; i++)
                rows[i].Button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = rows[(i + rows.Count - 1) % rows.Count].Button,
                    selectOnRight = rows[(i + 1) % rows.Count].Button,
                    selectOnUp = rows[(i + rows.Count - 1) % rows.Count].Button,
                    selectOnDown = rows[(i + 1) % rows.Count].Button
                };
            popup.gameObject.SetActive(false);
            expanded = false;
        }

        private bool Available(AircraftSelectionButton model) => selection != null && selection.CanFlyAircraft(model.definition);
        private void Choose(AircraftSelectionButton model)
        {
            inventory.OnAircraftButtonClick(model);
            Close();
        }

        private void Toggle()
        {
            if (expanded)
                Close();
            else
                Open();
        }

        private void Open()
        {
            if (popup == null || family == null || canvasRect == null)
                return;
            previousFocus = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
            var corners = new Vector3[4];
            ((RectTransform)family.transform).GetWorldCorners(corners);
            var local = corners.Select(p => canvasRect.InverseTransformPoint(p)).ToArray();
            var b = canvasRect.rect;
            float left=local.Min(p=>p.x), right=local.Max(p=>p.x), top=local.Max(p=>p.y);
            float width=Mathf.Min(rows.Count*(right-left+6)+6,b.width-32);
            float height=Mathf.Min(top-local.Min(p=>p.y)+12,b.height-32);
            float x=right+12+width<=b.xMax-16 ? right+12 : left-12-width;
            panel.anchoredPosition = new Vector2(Mathf.Clamp(x,b.xMin+16,b.xMax-16-width), Mathf.Clamp(top,b.yMin+height+16,b.yMax-16));
            panel.sizeDelta = new Vector2(width,height);
            float tile = (width - 12 - 6 * (rows.Count - 1)) / rows.Count;
            for (int i = 0; i < rows.Count; i++)
                TopLeft((RectTransform)rows[i].View.transform, 6 + i * (tile + 6), 6, tile, height - 12);
            expanded = true;
            popup.gameObject.SetActive(true);
            RefreshRows();
            RaiseTooltip();
            if (rows.Count > 0)
                rows[0].Button.Select();
        }

        internal void Close()
        {
            RestoreTooltip();
            expanded = false;
            if (popup != null)
                popup.gameObject.SetActive(false);
            if (previousFocus != null && previousFocus.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousFocus);
            previousFocus = null;
        }

        internal void Refresh(AircraftDefinition selectionType)
        {
            bool changed = selected != selectionType;
            selected = selectionType;
            if (family == null || player == null || models.Count < 2)
                return;
            bool selectedFamily = models.Any(m => selected == m.definition);
            family.Setup(models.Any(m => player.OwnsAirframe(m.definition, true)), models.Any(Available));
            family.SetActive(selectedFamily);
            int owned = models.Sum(m => player.OwnedAirframeTypeCount(m.definition, true));
            // Setup refreshes badges and hover with stock-only values.
            int supply = MercatorStock.Enabled ? player.HQ.GetUnitSupply(family.definition)
                : (int)System.Math.Min(int.MaxValue, models.Sum(m => (long)player.HQ.GetUnitSupply(m.definition)));
            Badge((Text)OwnedValue.GetValue(family), owned);
            Badge((Text)SupplyValue.GetValue(family), supply);
            family.GetComponent<ShowHoverText>().SetText($"C-75 Mercator\nSelect variant\nOwned: {owned}\nFaction: {supply}");
            if (changed && !selectedFamily && expanded)
                Close();
            if (expanded)
                RefreshRows();
        }

        static void Badge(Text label, int count)
        {
            label.enabled = count > 0;
            label.text = count.ToString();
        }

        private void RefreshRows()
        {
            if (player == null)
                return;
            foreach (var row in rows)
            {
                row.View.Setup(player.OwnsAirframe(row.Model.definition, true), Available(row.Model));
                row.View.SetActive(selected == row.Model.definition);
            }
        }

        private void Update()
        {
            if (inventory == null || family == null || !family.gameObject.activeInHierarchy)
            {
                Close();
                return;
            }

            if (Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + .25f;
                Refresh(selected);
            }
        }

        private void OnDisable()
        {
            Close();
        }

        private void RaiseTooltip()
        {
            if (nativeTooltip == null || popup == null)
                return;
            tooltipCanvas = nativeTooltip.GetComponent<Canvas>();
            if (tooltipCanvas == null)
            {
                tooltipCanvas = nativeTooltip.AddComponent<Canvas>();
                createdTooltipCanvas = true;
            }

            oldOverride = tooltipCanvas.overrideSorting;
            oldOrder = tooltipCanvas.sortingOrder;
            oldLayer = tooltipCanvas.sortingLayerID;
            var overlay = popup.GetComponent<Canvas>();
            tooltipCanvas.overrideSorting = true;
            tooltipCanvas.sortingLayerID = overlay.sortingLayerID;
            tooltipCanvas.sortingOrder = overlay.sortingOrder + 1;
            tooltipRaised = true;
        }

        private void RestoreTooltip()
        {
            if (!tooltipRaised || tooltipCanvas == null)
                return;
            tooltipCanvas.overrideSorting = oldOverride;
            tooltipCanvas.sortingOrder = oldOrder;
            tooltipCanvas.sortingLayerID = oldLayer;
            tooltipRaised = false;
        }

        private void ReleaseTooltip()
        {
            RestoreTooltip();
            if (createdTooltipCanvas && tooltipCanvas != null)
                Destroy(tooltipCanvas);
            tooltipCanvas = null;
            createdTooltipCanvas = false;
            nativeTooltip = null;
        }

        private void OnDestroy()
        {
            ReleaseTooltip();
            if (popup != null)
                Destroy(popup.gameObject);
            if (backend != null)
                Destroy(backend);
        }

        private void AddCancel(GameObject target)
        {
            (target.GetComponent<MercatorOverlayCancel>() ?? target.AddComponent<MercatorOverlayCancel>()).Owner = this;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.gameObject.layer = parent.gameObject.layer;
            return r;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static void TopLeft(RectTransform r, float x, float y, float width, float height)
        {
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(width, height);
        }

        [HarmonyPatch(typeof(AircraftInventoryMenu), "Initialize")]
        internal static class InitializePatch
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(AircraftInventoryMenu __instance, List<AircraftSelectionButton> ___listAircraftButtons, Player ___localPlayer, HoverText ___hoverText, AircraftDefinition ___selectedType)
            {
                if (!Mercator.LocalSession) return;
                LateRoster.Bind(__instance,___localPlayer,___hoverText,___listAircraftButtons);
                var group = __instance.GetComponent<MercatorFamilyMenu>() ?? __instance.gameObject.AddComponent<MercatorFamilyMenu>();
                group.Rebuild(__instance, ___listAircraftButtons, ___localPlayer, ___hoverText);
                group.Refresh(___selectedType);
            }
        }

        [HarmonyPatch(typeof(AircraftInventoryMenu), "Refresh")]
        internal static class RefreshPatch
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(AircraftInventoryMenu __instance, AircraftDefinition ___selectedType)
            {
                __instance.GetComponent<MercatorFamilyMenu>()?.Refresh(___selectedType);
            }
        }
    }

    public sealed class MercatorOverlayCancel : MonoBehaviour, ICancelHandler
    {
        internal MercatorFamilyMenu Owner;
        public void OnCancel(BaseEventData eventData)
        {
            if (Owner != null)
                Owner.Close();
            eventData.Use();
        }
    }
}
