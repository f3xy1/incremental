using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace VhsInheritance
{
    public sealed partial class VhsGameController
    {
        private readonly Dictionary<string, VhsPileCassette> floorObjects = new Dictionary<string, VhsPileCassette>();
        private readonly List<RaycastResult> pointerUiHits = new List<RaycastResult>();
        private VhsPileCassette hoveredCassette;

        private void SetHoveredCassette(VhsPileCassette cassette)
        {
            if (hoveredCassette == cassette) return;
            if (hoveredCassette != null) hoveredCassette.SetHighlighted(false);
            hoveredCassette = cassette;
            if (hoveredCassette != null) hoveredCassette.SetHighlighted(true);
        }

        private void UpdateHoveredCassette()
        {
            VhsPileCassette selected = null;
            if (phase == GamePhase.DayPlay && Mouse.current != null)
            {
                Vector2 screenPoint = Mouse.current.position.ReadValue();
                if (gameCamera.pixelRect.Contains(screenPoint) && !PointerOverUi(screenPoint))
                {
                    Vector2 worldPoint = gameCamera.ScreenToWorldPoint(screenPoint);
                    int bestGroupOrder = int.MinValue;
                    int bestCoverOrder = int.MinValue;
                    foreach (var view in pileObjects.Values)
                        Consider(view, worldPoint, ref selected, ref bestGroupOrder, ref bestCoverOrder);
                    foreach (var view in floorObjects.Values)
                        Consider(view, worldPoint, ref selected, ref bestGroupOrder, ref bestCoverOrder);
                    // The visible cover wins before reach is checked. A distant cover must
                    // never make E silently select a hidden cassette underneath it.
                    if (selected != null && Vector2.Distance(player.position, selected.transform.position) > config.interactionRadius)
                        selected = null;
                }
            }
            SetHoveredCassette(selected);
        }

        private static void Consider(VhsPileCassette view, Vector2 point, ref VhsPileCassette selected,
            ref int bestGroupOrder, ref int bestCoverOrder)
        {
            if (view == null || !view.ContainsPoint(point)) return;
            var group = view.GetComponentInParent<SortingGroup>();
            int groupOrder = group != null ? group.sortingOrder : 0;
            if (groupOrder < bestGroupOrder || (groupOrder == bestGroupOrder && view.StackIndex <= bestCoverOrder)) return;
            selected = view;
            bestGroupOrder = groupOrder;
            bestCoverOrder = view.StackIndex;
        }

        private bool PointerOverUi(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            pointerUiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, pointerUiHits);
            return pointerUiHits.Count > 0;
        }

        private void TakeHoveredCassette()
        {
            if (phase != GamePhase.DayPlay || paused || IsBlockingPanelOpen() || inspectPanel.activeSelf) return;
            UpdateHoveredCassette();
            if (hoveredCassette == null)
            {
                promptText.text = "Наведите курсор на кассету рядом.";
                return;
            }
            if (save.hands.Count >= CarryCapacity())
            {
                Notify("Руки заняты. Q — положить кассету на пол.", false);
                return;
            }
            string id = hoveredCassette.CassetteId;
            CassetteData cassette = save.pile.Find(tape => tape.id == id);
            if (cassette != null) save.pile.Remove(cassette);
            else
            {
                var floor = save.floorCassettes.Find(tape => tape.cassette.id == id);
                if (floor == null) return;
                cassette = floor.cassette;
                save.floorCassettes.Remove(floor);
            }
            SetHoveredCassette(null);
            save.hands.Add(cassette);
            RefreshPileVisual();
            RefreshFloorVisual();
            RefreshHandsVisual();
            ShowTutorialOnce("day_inspect", "[ПКМ] — рассмотреть кассету вблизи. Q — положить её на пол.");
        }

        private void DropHeldCassette()
        {
            if (phase != GamePhase.DayPlay || save == null || save.hands.Count == 0 || paused ||
                IsBlockingPanelOpen() || inspectPanel.activeSelf || save.hands[0].isForeign) return;
            // Find a nearby free patch so the tape cannot end up inside a fixture.
            Vector2 destination = player.position;
            foreach (Vector2 offset in new[] { Vector2.down, Vector2.right, Vector2.left, Vector2.up })
            {
                Vector2 candidate = (Vector2)player.position + offset * 0.55f;
                if (!CanPlayerStand(candidate)) continue;
                destination = candidate;
                break;
            }
            CassetteData cassette = save.hands[0];
            save.hands.RemoveAt(0);
            cassette.isMisplaced = false;
            save.floorCassettes.Add(new FloorCassetteData { cassette = cassette, x = destination.x, y = destination.y });
            SetHoveredCassette(null);
            RefreshFloorVisual(cassette.id);
            RefreshHandsVisual();
            Notify("Кассета на полу. Наведите курсор и нажмите E, чтобы забрать.");
        }

        private void RefreshFloorVisual(string droppedId = null)
        {
            var ids = new HashSet<string>();
            foreach (var floor in save.floorCassettes) ids.Add(floor.cassette.id);
            var removed = new List<string>();
            foreach (var pair in floorObjects)
            {
                if (ids.Contains(pair.Key)) continue;
                pair.Value.gameObject.SetActive(false);
                Destroy(pair.Value.gameObject);
                removed.Add(pair.Key);
            }
            foreach (string id in removed) floorObjects.Remove(id);
            for (int i = 0; i < save.floorCassettes.Count; i++)
            {
                var floor = save.floorCassettes[i];
                Vector3 position = worldRoot.InverseTransformPoint(new Vector3(floor.x, floor.y, 0));
                if (!floorObjects.TryGetValue(floor.cassette.id, out var view))
                {
                    view = new GameObject("Floor Cassette").AddComponent<VhsPileCassette>();
                    view.transform.SetParent(worldRoot, false);
                    view.gameObject.AddComponent<SortingGroup>();
                    view.Initialize(floor.cassette, worldRoot.InverseTransformPoint(handCassetteRenderer.transform.position),
                        position, i, floor.cassette.id == droppedId);
                    floorObjects.Add(floor.cassette.id, view);
                }
                else view.SetTarget(position, i);
                view.transform.localScale = Vector3.one * 0.32f;
                view.GetComponent<SortingGroup>().sortingOrder = 100 - Mathf.RoundToInt(floor.y * 10f);
            }
        }
    }
}
