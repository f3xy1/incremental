using System;
using UnityEngine;

namespace VhsInheritance
{
    public static class VhsAudioSettings
    {
        public const string MusicKey = "VHS.Settings.MusicVolume";
        public const string SoundsKey = "VHS.Settings.SoundsVolume";
        public static int MusicVolume => PlayerPrefs.GetInt(MusicKey, 100);
        public static int SoundsVolume => PlayerPrefs.GetInt(SoundsKey, 100);
        public static event Action Changed;

        public static void SetMusic(float value) => Save(MusicKey, value);
        public static void SetSounds(float value) => Save(SoundsKey, value);

        private static void Save(string key, float value)
        {
            int volume = Mathf.Clamp(Mathf.RoundToInt(value), 0, 100);
            if (PlayerPrefs.GetInt(key, 100) == volume) return;
            PlayerPrefs.SetInt(key, volume);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
