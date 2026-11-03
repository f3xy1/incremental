using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace VhsInheritance
{
    public sealed class VhsSaveSlot
    {
        public string id, name, savedUtc;
        public int day, money;
        public GamePhase phase;
        public bool isCorrupt;
    }

    public static class VhsSaveSystem
    {
        private const string LegacyName = "vhs_inheritance_save.json";
        private static string RootDirectory
        {
            get
            {
#if UNITY_EDITOR || VHS_PLAYER_SMOKE
                if (!string.IsNullOrEmpty(EditorSaveDirectory)) return EditorSaveDirectory;
#endif
                return Application.persistentDataPath;
            }
        }
#if UNITY_EDITOR || VHS_PLAYER_SMOKE
        // Overrides selection and migration too, for isolated acceptance runs.
        public static string EditorSaveDirectory { get; set; } = Environment.GetEnvironmentVariable("VHS_TEST_SAVE_ROOT");
#endif
        public static string SlotsDirectory => Path.Combine(RootDirectory, "Saves");
        private static string SelectionPath => Path.Combine(SlotsDirectory, "selected-slot.txt");
        public static string ActiveSlotId
        {
            get
            {
                MigrateLegacy();
                string id = File.Exists(SelectionPath) ? File.ReadAllText(SelectionPath).Trim() : null;
                if (ValidId(id) && (File.Exists(SlotPath(id)) || File.Exists(SlotPath(id) + ".bak"))) return id;
                return ListSlots().FirstOrDefault(x => !x.isCorrupt)?.id;
            }
        }
        public static string SavePath => SlotPath(ActiveSlotId ?? "default");
        private static bool ValidId(string id) => !string.IsNullOrEmpty(id) && id.Length <= 64 &&
            id.All(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-');
        private static string SlotPath(string id)
        {
            if (!ValidId(id)) throw new ArgumentException("Invalid save slot id.", nameof(id));
            return Path.Combine(SlotsDirectory, id + ".json");
        }
        public static List<VhsSaveSlot> ListSlots()
        {
            MigrateLegacy();
            if (!Directory.Exists(SlotsDirectory)) return new List<VhsSaveSlot>();
            var ids = Directory.GetFiles(SlotsDirectory, "*.json")
                .Concat(Directory.GetFiles(SlotsDirectory, "*.json.bak"))
                .Select(x => Path.GetFileName(x).Replace(".json.bak", "").Replace(".json", ""))
                .Where(ValidId).Distinct();
            var slots = new List<VhsSaveSlot>();
            foreach (string id in ids)
            {
                var data = ReadSlot(id);
                slots.Add(new VhsSaveSlot { id = id, name = data?.saveDisplayName ?? "Повреждённый слот",
                    savedUtc = data?.savedUtc ?? "", day = data?.currentDayIndex ?? 0,
                    money = data?.totalMoney ?? 0, phase = data?.phase ?? GamePhase.MorningPrep,
                    isCorrupt = data == null });
            }
            return slots.OrderByDescending(x => x.savedUtc, StringComparer.Ordinal).ThenBy(x => x.id).ToList();
        }
        public static bool HasSave() => ListSlots().Any(x => !x.isCorrupt);
        public static void SelectSlot(string id)
        {
            if (ReadSlot(id) == null) throw new InvalidDataException("Сохранение недоступно или повреждено.");
            Directory.CreateDirectory(SlotsDirectory);
            File.WriteAllText(SelectionPath, id);
        }
        public static string CreateSlot(string name, VhsSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            MigrateLegacy();
            string id = Guid.NewGuid().ToString("N");
            data.saveSlotId = id;
            data.saveDisplayName = CleanName(name);
            data.createdUtc = DateTime.UtcNow.ToString("O");
            data.savedUtc = data.createdUtc;
            WriteAtomic(SlotPath(id), data);
            File.WriteAllText(SelectionPath, id);
            return id;
        }
        public static void Save(VhsSaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            string id = ActiveSlotId;
            if (id == null) { CreateSlot("Мой салон", data); return; }
            var previous = ReadSlot(id);
            data.saveSlotId = id;
            data.saveDisplayName = previous?.saveDisplayName ?? CleanName(data.saveDisplayName);
            data.createdUtc = previous?.createdUtc ?? DateTime.UtcNow.ToString("O");
            data.savedUtc = DateTime.UtcNow.ToString("O");
            WriteAtomic(SlotPath(id), data);
        }
        public static VhsSaveData Load() => ActiveSlotId is string id ? LoadSlot(id) : null;
        public static VhsSaveData LoadSlot(string id) { MigrateLegacy(); return ReadSlot(id); }
        public static void RenameSlot(string id, string name)
        {
            var data = LoadSlot(id) ?? throw new InvalidDataException("Сохранение повреждено.");
            data.saveDisplayName = CleanName(name);
            WriteAtomic(SlotPath(id), data);
        }
        public static void Delete() { if (ActiveSlotId is string id) DeleteSlot(id); }
        public static void DeleteSlot(string id)
        {
            MigrateLegacy();
            string path = SlotPath(id);
            foreach (string suffix in new[] { "", ".tmp", ".bak" })
                if (File.Exists(path + suffix)) File.Delete(path + suffix);
            if (File.Exists(SelectionPath) && File.ReadAllText(SelectionPath).Trim() == id) File.Delete(SelectionPath);
        }
        private static string CleanName(string name)
        {
            string clean = new string((name ?? "").Where(c => !char.IsControl(c) && c != '<' && c != '>').ToArray()).Trim();
            return string.IsNullOrEmpty(clean) ? "Мой салон" : clean.Substring(0, Math.Min(clean.Length, 40));
        }
        private static VhsSaveData ReadSlot(string id)
        {
            string path = SlotPath(id);
            return TryLoad(path) ?? TryLoad(path + ".bak");
        }
        private static VhsSaveData TryLoad(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (!json.Contains("\"currentDayIndex\"") || !json.Contains("\"saveVersion\"")) return null;
                var data = JsonUtility.FromJson<VhsSaveData>(json);
                return data != null && data.currentDayIndex > 0 && data.saveVersion == 1 ? data : null;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException) { return null; }
        }
        private static void WriteAtomic(string path, VhsSaveData data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp", backup = path + ".bak";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (!File.Exists(path)) { File.Move(temp, path); return; }
            // Never replace a good recovery copy with a corrupt primary.
            if (TryLoad(path) == null) { File.Copy(temp, path, true); File.Delete(temp); return; }
            try { File.Replace(temp, path, backup, true); }
            catch (Exception e) when (e is PlatformNotSupportedException || e is IOException)
            { File.Copy(path, backup, true); File.Copy(temp, path, true); File.Delete(temp); }
        }
        private static void MigrateLegacy()
        {
            string marker = Path.Combine(SlotsDirectory, "legacy-imported.txt");
            if (File.Exists(marker)) return;
            string legacy = Path.Combine(RootDirectory, LegacyName);
            var data = TryLoad(legacy) ?? TryLoad(legacy + ".bak");
            if (data == null) return;
            const string id = "legacy";
            if (!File.Exists(SlotPath(id)))
            {
                data.saveSlotId = id;
                data.saveDisplayName = "Салон · прежнее сохранение";
                data.createdUtc = data.savedUtc = File.GetLastWriteTimeUtc(File.Exists(legacy) ? legacy : legacy + ".bak").ToString("O");
                WriteAtomic(SlotPath(id), data);
            }
            Directory.CreateDirectory(SlotsDirectory);
            if (!File.Exists(SelectionPath)) File.WriteAllText(SelectionPath, id);
            File.WriteAllText(marker, "Imported. Original JSON retained.");
        }
    }
}
