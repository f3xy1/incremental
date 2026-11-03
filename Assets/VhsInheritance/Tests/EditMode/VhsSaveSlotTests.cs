#if UNITY_EDITOR
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace VhsInheritance.Tests
{
    public sealed class VhsSaveSlotTests
    {
        private string previousRoot;
        private string testRoot;

        [SetUp]
        public void SetUp()
        {
            previousRoot = VhsSaveSystem.EditorSaveDirectory;
            testRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/slot-tests/", Guid.NewGuid().ToString("N")));
            VhsSaveSystem.EditorSaveDirectory = testRoot;
            Directory.CreateDirectory(testRoot);
        }

        [TearDown]
        public void TearDown()
        {
            VhsSaveSystem.EditorSaveDirectory = previousRoot;
            string expectedRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/slot-tests/")) + Path.DirectorySeparatorChar;
            if (testRoot.StartsWith(expectedRoot, StringComparison.OrdinalIgnoreCase)) Directory.Delete(testRoot, true);
        }

        [Test]
        public void SlotsKeepSeparateProgressAndPersistSelection()
        {
            var first = new VhsSaveData { currentDayIndex = 2, totalMoney = 80, machineOverflow = 13 };
            first.pile.Add(new CassetteData { id = "first-tape", genre = CassetteGenre.Action });
            string a = VhsSaveSystem.CreateSlot("Первый", first);
            string b = VhsSaveSystem.CreateSlot("Второй", new VhsSaveData { currentDayIndex = 4, totalMoney = 200 });
            VhsSaveSystem.SelectSlot(a);
            var loaded = VhsSaveSystem.Load();
            loaded.totalMoney = 95;
            VhsSaveSystem.Save(loaded);
            Assert.That(VhsSaveSystem.ListSlots().Count, Is.EqualTo(2));
            Assert.That(VhsSaveSystem.LoadSlot(b).totalMoney, Is.EqualTo(200));
            Assert.That(VhsSaveSystem.LoadSlot(a).pile[0].id, Is.EqualTo("first-tape"));
            Assert.That(File.ReadAllText(Path.Combine(VhsSaveSystem.SlotsDirectory, "selected-slot.txt")), Is.EqualTo(a));
            Assert.That(VhsSaveSystem.ActiveSlotId, Is.EqualTo(a));
            Assert.That(VhsSaveSystem.Load().machineOverflow, Is.EqualTo(13));
        }

        [Test]
        public void SaveAsRenameAndDeleteAffectOnlySelectedSlot()
        {
            var data = new VhsSaveData { currentDayIndex = 3, totalMoney = 123 };
            string original = VhsSaveSystem.CreateSlot("Оригинал", data);
            string copy = VhsSaveSystem.CreateSlot("Копия", data);
            data.totalMoney = 456;
            VhsSaveSystem.Save(data);
            VhsSaveSystem.RenameSlot(copy, "Архив");
            Assert.That(VhsSaveSystem.LoadSlot(copy).saveDisplayName, Is.EqualTo("Архив"));
            Assert.That(VhsSaveSystem.LoadSlot(original).totalMoney, Is.EqualTo(123));
            VhsSaveSystem.DeleteSlot(copy);
            Assert.That(VhsSaveSystem.LoadSlot(copy), Is.Null);
            Assert.That(VhsSaveSystem.ActiveSlotId, Is.EqualTo(original));
            Assert.That(VhsSaveSystem.ListSlots().Count, Is.EqualTo(1));
        }

        [Test]
        public void CorruptPrimaryUsesItsOwnBackupAndDoesNotDestroyRecoveryOnSave()
        {
            var data = new VhsSaveData { totalMoney = 10 };
            string id = VhsSaveSystem.CreateSlot("Резерв", data);
            data.totalMoney = 20;
            VhsSaveSystem.Save(data);
            File.WriteAllText(VhsSaveSystem.SavePath, "broken json");
            Assert.That(VhsSaveSystem.Load().totalMoney, Is.EqualTo(10));
            var recovered = VhsSaveSystem.Load();
            recovered.totalMoney = 30;
            VhsSaveSystem.Save(recovered);
            File.WriteAllText(VhsSaveSystem.SavePath, "broken again");
            Assert.That(VhsSaveSystem.LoadSlot(id).totalMoney, Is.EqualTo(10));
        }

        [Test]
        public void LegacyBackupMigratesOnceAndOriginalIsRetained()
        {
            string legacy = Path.Combine(testRoot, "vhs_inheritance_save.json");
            File.WriteAllText(legacy, "corrupted");
            File.WriteAllText(legacy + ".bak", JsonUtility.ToJson(new VhsSaveData { currentDayIndex = 4, totalMoney = 210 }));
            Assert.That(VhsSaveSystem.ListSlots().Count, Is.EqualTo(1));
            Assert.That(VhsSaveSystem.Load().totalMoney, Is.EqualTo(210));
            Assert.That(File.Exists(legacy), Is.True);
            VhsSaveSystem.DeleteSlot("legacy");
            Assert.That(VhsSaveSystem.ListSlots(), Is.Empty);
            Assert.That(File.Exists(legacy + ".bak"), Is.True);
        }

        [Test]
        public void BadSlotIdentifiersCannotEscapeStorageDirectory()
        {
            Assert.Throws<ArgumentException>(() => VhsSaveSystem.LoadSlot("../outside"));
            Assert.Throws<ArgumentException>(() => VhsSaveSystem.DeleteSlot("C:/outside"));
            Assert.Throws<ArgumentException>(() => VhsSaveSystem.RenameSlot("../outside", "x"));
        }

        [Test]
        public void BrokenSlotsRemainVisibleAndDeletable()
        {
            string id = VhsSaveSystem.CreateSlot("Сломанный", new VhsSaveData());
            File.WriteAllText(VhsSaveSystem.SavePath, "{}");
            Assert.That(VhsSaveSystem.ListSlots()[0].isCorrupt, Is.True);
            Assert.That(VhsSaveSystem.HasSave(), Is.False);
            Assert.Throws<InvalidDataException>(() => VhsSaveSystem.SelectSlot(id));
            VhsSaveSystem.DeleteSlot(id);
            Assert.That(VhsSaveSystem.ListSlots(), Is.Empty);
        }
    }
}
#endif
