using System.Collections.Generic;
using UnityEngine;

namespace VhsInheritance
{
    public sealed partial class VhsGameController
    {
        private const float AssistantRetryDelay = 1f;
        private const float AssistantReadOrderDelay = 0.25f;

        private enum AssistantState
        {
            Idle,
            ToVisitor,
            ToOrderShelf,
            ToDeliver,
            ToLooseTape,
            ToSortShelf
        }

        private AssistantState assistantState;
        private float assistantCooldown;
        private float assistantDeliveryCooldown;
        private SpriteRenderer assistantHandCassetteRenderer;
        private VisitorData assistantKnownOrder;
        private VisitorData assistantOrder;
        private List<Vector2> assistantPath = new List<Vector2>();
        private int assistantPathIndex;
        private ShelfRuntime assistantShelf;
        private int assistantSlotIndex;
        private CassetteData assistantLooseTape;
        private FloorCassetteData assistantFloorTarget;

        private CassetteData AssistantHeldTape => save.assistantHeldFloorCassette?.cassette ?? save.assistantHeldCassette;

        private void InitializeAssistantHand()
        {
            assistantHandCassetteRenderer = Instantiate(handCassetteRenderer, assistantObject.transform, false);
            assistantHandCassetteRenderer.name = handCassetteRenderer.name;
            assistantHandCassetteRenderer.sortingOrder = assistantRenderer.sortingOrder + 2;
            SetHeldCassetteVisual(assistantHandCassetteRenderer, null);
        }

        private void UpdateAssistant(float deltaTime)
        {
            int level = UpgradeLevel(UpgradeType.CounterAssistant);
            if (level == 0 || phase != GamePhase.DayPlay) return;

            VisitorData visitor = save.visitors.Count > 0 ? save.visitors[0] : null;
            if (assistantOrder != null && assistantOrder != visitor)
            {
                ReturnAssistantCassettes();
                ResetAssistantTrip();
            }

            assistantDeliveryCooldown = Mathf.Max(0f, assistantDeliveryCooldown - deltaTime);
            if (assistantState == AssistantState.Idle)
            {
                assistantCooldown -= deltaTime;
                if (assistantCooldown > 0f) return;

                bool started = visitor != null ? TryStartAssistantOrder(visitor) : TryStartAssistantLooseTrip();
                if (!started)
                {
                    assistantCooldown = assistantDeliveryCooldown > 0f
                        ? Mathf.Min(AssistantRetryDelay, assistantDeliveryCooldown)
                        : AssistantRetryDelay;
                }
                return;
            }

            AssistantStats stats = config.GetAssistantStats(level);
            if (!MoveAssistantAlongPath(deltaTime, stats.moveSpeed)) return;

            switch (assistantState)
            {
                case AssistantState.ToVisitor:
                    assistantKnownOrder = visitor;
                    if (!visitor.hasReadOrder)
                    {
                        visitor.hasReadOrder = true;
                        UpdateVisitorVisuals();
                    }
                    ResetAssistantTrip(AssistantReadOrderDelay);
                    break;
                case AssistantState.ToOrderShelf:
                    CollectAssistantOrderTape();
                    break;
                case AssistantState.ToDeliver:
                    if (VisitorNeedsTape(visitor, AssistantHeldTape))
                    {
                        DeliverCassette(AssistantHeldTape, visitor.id, true);
                        ClearAssistantHands();
                        assistantDeliveryCooldown = stats.deliveryCooldown;
                    }
                    else ReturnAssistantCassettes();
                    ResetAssistantTrip();
                    break;
                case AssistantState.ToLooseTape:
                    CollectAssistantLooseTape();
                    break;
                case AssistantState.ToSortShelf:
                    ShelveAssistantSortTape();
                    break;
            }
        }

        private bool TryStartAssistantOrder(VisitorData visitor)
        {
            if (assistantKnownOrder != visitor)
            {
                if (!TryPlanAssistantTrip(counterPoint.position, AssistantState.ToVisitor)) return false;
                assistantOrder = visitor;
                return true;
            }
            foreach (var shelf in shelves)
            {
                if (!shelf.root.activeInHierarchy) continue;
                var slots = GetShelfData(shelf.genre).slots;
                int index = slots.FindIndex(slot => slot.occupied && VisitorNeedsTape(visitor, slot.cassette));
                if (index < 0) continue;
                if (assistantDeliveryCooldown > 0f) return false;
                if (!TryPlanAssistantShelfTrip(shelf, AssistantState.ToOrderShelf)) continue;

                assistantOrder = visitor;
                assistantShelf = shelf;
                assistantSlotIndex = index;
                return true;
            }
            if (assistantDeliveryCooldown > 0f)
            {
                if (save.floorCassettes.Exists(floor => VisitorNeedsTape(visitor, floor.cassette)) ||
                    save.pile.Exists(cassette => VisitorNeedsTape(visitor, cassette))) return false;
            }
            else if (TryStartAssistantLooseTrip(visitor)) return true;

            return TryStartAssistantLooseTrip();
        }

        private static bool VisitorNeedsTape(VisitorData visitor, CassetteData cassette)
        {
            if (visitor == null || cassette == null || cassette.isForeign) return false;
            int genre = (int)cassette.genre;
            return genre >= 0 && genre < visitor.remainingByGenre.Length && visitor.remainingByGenre[genre] > 0;
        }

        private void CollectAssistantOrderTape()
        {
            var slot = GetShelfData(assistantShelf.genre).slots[assistantSlotIndex];
            if (!slot.occupied || !VisitorNeedsTape(assistantOrder, slot.cassette) ||
                !TryPlanAssistantTrip(counterPoint.position, AssistantState.ToDeliver))
            {
                ResetAssistantTrip(AssistantRetryDelay);
                return;
            }

            save.assistantHeldCassette = slot.cassette;
            SetHeldCassetteVisual(assistantHandCassetteRenderer, AssistantHeldTape);
            slot.occupied = false;
            slot.cassette = null;
            RefreshShelfVisual(assistantShelf);
        }

        private bool TryStartAssistantLooseTrip(VisitorData visitor = null)
        {
            foreach (var floor in save.floorCassettes)
            {
                if (TryPlanAssistantLooseTrip(floor.cassette, floor, visitor)) return true;
            }
            foreach (var cassette in save.pile)
            {
                if (TryPlanAssistantLooseTrip(cassette, null, visitor)) return true;
            }
            return false;
        }

        private bool TryPlanAssistantLooseTrip(CassetteData cassette, FloorCassetteData floor, VisitorData visitor)
        {
            if (cassette == null || cassette.isForeign || (visitor != null && !VisitorNeedsTape(visitor, cassette))) return false;
            ShelfRuntime shelf = null;
            if (visitor == null)
            {
                shelf = shelves.Find(candidate => candidate.genre == cassette.genre);
                if (shelf == null || FindAssistantSortingSlot(shelf) < 0) return false;
            }

            Vector2 pickup = floor != null ? new Vector2(floor.x, floor.y) : (Vector2)pilePoint.position;
            float reach = floor != null ? config.interactionRadius : 0f;
            if (!TryPlanAssistantTrip(pickup, AssistantState.ToLooseTape, reach)) return false;

            assistantLooseTape = cassette;
            assistantFloorTarget = floor;
            assistantShelf = shelf;
            assistantOrder = visitor;
            return true;
        }

        private int FindAssistantSortingSlot(ShelfRuntime shelf)
        {
            return shelf.root.activeInHierarchy ? FirstEmptySlot(GetShelfData(shelf.genre)) : -1;
        }

        private void CollectAssistantLooseTape()
        {
            bool fromFloor = assistantFloorTarget != null;
            bool available = fromFloor ? save.floorCassettes.Contains(assistantFloorTarget) : save.pile.Contains(assistantLooseTape);
            if (!available || !TryPlanAssistantLooseDestination())
            {
                ResetAssistantTrip(AssistantRetryDelay);
                return;
            }

            if (hoveredCassette != null && hoveredCassette.CassetteId == assistantLooseTape.id)
                SetHoveredCassette(null);
            if (fromFloor)
            {
                save.floorCassettes.Remove(assistantFloorTarget);
                save.assistantHeldFloorCassette = assistantFloorTarget;
                RefreshFloorVisual();
            }
            else
            {
                save.pile.Remove(assistantLooseTape);
                save.assistantHeldCassette = assistantLooseTape;
                RefreshPileVisual();
            }
            SetHeldCassetteVisual(assistantHandCassetteRenderer, AssistantHeldTape);
        }

        private bool TryPlanAssistantLooseDestination()
        {
            if (assistantOrder != null)
            {
                return VisitorNeedsTape(assistantOrder, assistantLooseTape) &&
                    TryPlanAssistantTrip(counterPoint.position, AssistantState.ToDeliver);
            }
            return FindAssistantSortingSlot(assistantShelf) >= 0 &&
                TryPlanAssistantShelfTrip(assistantShelf, AssistantState.ToSortShelf);
        }

        private void ShelveAssistantSortTape()
        {
            int index = FindAssistantSortingSlot(assistantShelf);
            if (index >= 0)
            {
                var shelf = GetShelfData(assistantShelf.genre);
                PlaceCassetteOnShelf(shelf.slots[index], AssistantHeldTape, shelf.genre);
                ClearAssistantHands();
                RefreshShelfVisual(assistantShelf);
                ResetAssistantTrip();
            }
            else
            {
                ReturnAssistantCassettes();
                ResetAssistantTrip(AssistantRetryDelay);
            }
        }

        private bool TryPlanAssistantShelfTrip(ShelfRuntime shelf, AssistantState nextState)
        {
            return TryPlanAssistantTrip(shelf.interactionPoint.position, nextState) ||
                TryPlanAssistantTrip(ClosestShelfPoint(shelf, assistantObject.transform.position), nextState, config.interactionRadius);
        }

        private bool TryPlanAssistantTrip(Vector2 goal, AssistantState nextState, float reach = 0f)
        {
            Vector2 start = assistantObject.transform.position;
            Rect bounds = walkableBounds;
            const float edgePadding = 0.01f;
            bounds.xMin = Mathf.Min(bounds.xMin, Mathf.Min(start.x, goal.x) - edgePadding);
            bounds.xMax = Mathf.Max(bounds.xMax, Mathf.Max(start.x, goal.x) + edgePadding);
            bounds.yMin = Mathf.Min(bounds.yMin, Mathf.Min(start.y, goal.y) - edgePadding);
            bounds.yMax = Mathf.Max(bounds.yMax, Mathf.Max(start.y, goal.y) + edgePadding);
            var path = VhsGridPathfinder.FindPath(start, goal, bounds, config.pathGridCellSize, navigationObstacles, reach);
            if (path.Count == 0) return false;

            assistantPath = path;
            assistantPathIndex = path.Count > 1 ? 1 : 0;
            assistantState = nextState;
            return true;
        }

        private bool MoveAssistantAlongPath(float deltaTime, float moveSpeed)
        {
            Vector2 target = assistantPath[assistantPathIndex];
            Transform assistant = assistantObject.transform;
            Vector2 previous = assistant.position;
            Vector2 position = Vector2.MoveTowards(previous, target, moveSpeed * deltaTime);
            assistant.position = position;
            if (!Mathf.Approximately(previous.x, position.x))
            {
                Vector3 scale = assistant.localScale;
                scale.x = Mathf.Abs(scale.x) * (position.x < previous.x ? -1f : 1f);
                assistant.localScale = scale;
            }
            if (position == target) assistantPathIndex++;
            return assistantPathIndex >= assistantPath.Count;
        }

        private void ResetAssistantShift()
        {
            ReturnAssistantCassettes();
            ResetAssistantTrip();
            assistantKnownOrder = null;
            assistantDeliveryCooldown = 0f;
        }

        private void ResetAssistantTrip(float delay = 0f)
        {
            assistantState = AssistantState.Idle;
            assistantCooldown = delay;
            assistantOrder = null;
            assistantShelf = null;
            assistantLooseTape = null;
            assistantFloorTarget = null;
        }

        private void ClearAssistantHands()
        {
            save.assistantHeldFloorCassette = null;
            save.assistantHeldCassette = null;
            SetHeldCassetteVisual(assistantHandCassetteRenderer, null);
        }

        private void ReturnAssistantCassettes()
        {
            if (save.assistantHeldCassette != null)
            {
                ReturnCassetteToPile(save.assistantHeldCassette);
                RefreshPileVisual();
            }
            if (save.assistantHeldFloorCassette != null)
            {
                save.floorCassettes.Add(save.assistantHeldFloorCassette);
                RefreshFloorVisual();
            }
            ClearAssistantHands();
        }
    }
}
