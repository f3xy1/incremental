#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace VhsInheritance.Tests
{
    public sealed class VhsPrototypeTests
    {
        [Test]
        public void DefaultConfigContainsTenUpgradeTracks()
        {
            VhsGameConfig gameConfig = ScriptableObject.CreateInstance<VhsGameConfig>();
            gameConfig.ResetToPrototypeDefaults();

            Assert.That(gameConfig.upgrades, Has.Count.EqualTo(10));
            Assert.That(gameConfig.dayDurationSeconds, Is.EqualTo(480f));
            Assert.That(gameConfig.GetTrack(UpgradeType.CarryCapacity).values, Is.EquivalentTo(new[] { 1f, 2f, 4f }));
            Assert.That(gameConfig.orderMaximumByDay, Is.EqualTo(new[] { 3, 5, 7, 10 }));
        }

        [Test]
        public void AssistantStartsWeakAndImprovesThroughFourStages()
        {
            VhsGameConfig gameConfig = Resources.Load<VhsGameConfig>("VhsGameConfig");
            UpgradeTrack track = gameConfig.GetTrack(UpgradeType.CounterAssistant);
            Assert.That(track.nextLevelCosts, Is.EqualTo(new[] { 180, 85, 120, 170 }));
            Assert.That(track.values.Count, Is.EqualTo(gameConfig.assistantTiers.Length + 1));

            var starter = gameConfig.GetAssistantStats(1);
            var faster = gameConfig.GetAssistantStats(2);
            var rested = gameConfig.GetAssistantStats(3);
            var veteran = gameConfig.GetAssistantStats(4);
            Assert.That(starter.moveSpeed, Is.EqualTo(1.2f));
            Assert.That(starter.deliveryCooldown, Is.EqualTo(8f));
            Assert.That(faster.moveSpeed, Is.GreaterThan(starter.moveSpeed));
            Assert.That(faster.deliveryCooldown, Is.EqualTo(starter.deliveryCooldown));
            Assert.That(rested.moveSpeed, Is.EqualTo(faster.moveSpeed));
            Assert.That(rested.deliveryCooldown, Is.EqualTo(3f));
            Assert.That(veteran.moveSpeed, Is.EqualTo(2.4f));
            Assert.That(veteran.deliveryCooldown, Is.EqualTo(1f));

            var save = new VhsSaveData();
            save.upgradeLevels[(int)UpgradeType.CounterAssistant] = 1;
            var restored = JsonUtility.FromJson<VhsSaveData>(JsonUtility.ToJson(save));
            Assert.That(gameConfig.UpgradeLevel(restored.upgradeLevels, UpgradeType.CounterAssistant), Is.EqualTo(1));
        }

        [Test]
        public void SaveDataRoundTripsThroughJson()
        {
            VhsSaveData source = new VhsSaveData
            {
                totalMoney = 123,
                currentDayIndex = 4,
                machineOverflow = 17,
                foreignCassetteReceivedToday = true
            };
            source.tutorialFlagsShown.Add("day_wasd");
            source.pile.Add(new CassetteData { id = "cassette", genre = CassetteGenre.Comedy });
            source.floorCassettes.Add(new FloorCassetteData { x = -2.25f, y = 1.5f,
                cassette = new CassetteData { id = "dropped", genre = CassetteGenre.Action, placementRewardClaimed = true } });

            string json = JsonUtility.ToJson(source);
            VhsSaveData restored = JsonUtility.FromJson<VhsSaveData>(json);

            Assert.That(restored.totalMoney, Is.EqualTo(123));
            Assert.That(restored.currentDayIndex, Is.EqualTo(4));
            Assert.That(restored.machineOverflow, Is.EqualTo(17));
            Assert.That(restored.pile[0].genre, Is.EqualTo(CassetteGenre.Comedy));
            Assert.That(restored.tutorialFlagsShown, Does.Contain("day_wasd"));
            Assert.That(restored.floorCassettes[0].cassette.id, Is.EqualTo("dropped"));
            Assert.That(restored.floorCassettes[0].cassette.placementRewardClaimed, Is.True);
            Assert.That(restored.floorCassettes[0].x, Is.EqualTo(-2.25f));
            Assert.That(restored.floorCassettes[0].y, Is.EqualTo(1.5f));
        }

        [Test]
        public void AssistantTakesTheStraightLineWhenItIsClear()
        {
            Rect bounds = new Rect(-4f, -3f, 8f, 6f);
            Vector2 start = new Vector2(-3.15f, -1.4f);
            Vector2 goal = new Vector2(2.7f, 0.8f);
            var path = VhsGridPathfinder.FindPath(start, goal, bounds, 0.5f, new[] { new Rect(-1f, 1f, 2f, 1f) });

            Assert.That(path, Is.EqualTo(new[] { start, goal }));
        }

        [Test]
        public void AssistantPathfinderRoutesAroundObstacle()
        {
            Rect bounds = new Rect(-4f, -3f, 8f, 6f);
            Rect obstacle = new Rect(-0.75f, -2f, 1.5f, 4f);
            List<Vector2> path = VhsGridPathfinder.FindPath(new Vector2(-3f, 0f), new Vector2(3f, 0f), bounds, 0.5f, new[] { obstacle });

            Assert.That(path.Count, Is.InRange(3, 5));
            for (int index = 1; index < path.Count; index++)
            {
                int samples = Mathf.CeilToInt(Vector2.Distance(path[index - 1], path[index]) / 0.02f);
                for (int sample = 0; sample <= samples; sample++)
                    Assert.That(obstacle.Contains(Vector2.Lerp(path[index - 1], path[index], (float)sample / samples)), Is.False);
            }
        }

        [Test]
        public void AssistantCanApproachPickupInsideNavigationPadding()
        {
            Rect bounds = new Rect(-4f, -3f, 8f, 6f);
            Rect obstacle = new Rect(-0.5f, -0.5f, 1f, 1f);
            Vector2 start = new Vector2(-3f, 0f);
            Vector2 tape = new Vector2(0.4f, 0f);
            Assert.That(VhsGridPathfinder.FindPath(start, tape, bounds, 0.5f, new[] { obstacle }), Is.Empty);

            const float reach = 0.75f;
            var path = VhsGridPathfinder.FindPath(start, tape, bounds, 0.5f, new[] { obstacle }, reach);
            Assert.That(path.Count, Is.GreaterThan(1));
            Assert.That(path.Exists(obstacle.Contains), Is.False);
            Assert.That(Vector2.Distance(path[path.Count - 1], tape), Is.LessThanOrEqualTo(reach));
        }

        [Test]
        public void AssistantDoesNotWalkThroughASealedWall()
        {
            Rect bounds = new Rect(-4f, -3f, 8f, 6f);
            var wall = new Rect(-0.1f, -3f, 0.2f, 6f);
            var path = VhsGridPathfinder.FindPath(new Vector2(-3, 0), new Vector2(3, 0), bounds, 0.5f, new[] { wall });
            Assert.That(path, Is.Empty);
        }

        [Test]
        public void SaveKeepsReturnedCassetteIdentityAndAssistantInventory()
        {
            var data = new VhsSaveData();
            data.machineStoredCassettes.Add(new CassetteData { id = "paid-cassette", genre = CassetteGenre.Drama, placementRewardClaimed = true });
            data.assistantHeldCassette = new CassetteData { id = "assistant-cassette", genre = CassetteGenre.Audio };
            data.assistantHeldFloorCassette = new FloorCassetteData
            {
                cassette = new CassetteData { id = "assistant-floor-tape", genre = CassetteGenre.Comedy }, x = 7.1f, y = -4.9f
            };
            var restored = JsonUtility.FromJson<VhsSaveData>(JsonUtility.ToJson(data));
            Assert.That(restored.machineStoredCassettes[0].id, Is.EqualTo("paid-cassette"));
            Assert.That(restored.machineStoredCassettes[0].placementRewardClaimed, Is.True);
            Assert.That(restored.assistantHeldCassette.genre, Is.EqualTo(CassetteGenre.Audio));
            Assert.That(restored.assistantHeldFloorCassette.cassette.id, Is.EqualTo("assistant-floor-tape"));
            Assert.That(restored.assistantHeldFloorCassette.x, Is.EqualTo(7.1f));
            Assert.That(restored.assistantHeldFloorCassette.y, Is.EqualTo(-4.9f));
        }
    }
}
#endif
