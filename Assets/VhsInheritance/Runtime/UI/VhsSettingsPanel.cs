using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VhsInheritance
{
    public sealed class VhsSettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider music, sounds;
        [SerializeField] private TMP_Text musicValue, soundsValue;

        public void Configure(Slider musicSlider, Slider soundsSlider, TMP_Text musicLabel, TMP_Text soundsLabel)
        {
            music = musicSlider; sounds = soundsSlider; musicValue = musicLabel; soundsValue = soundsLabel;
        }
        private void OnEnable()
        {
            Refresh();
            music.onValueChanged.AddListener(ChangeMusic);
            sounds.onValueChanged.AddListener(ChangeSounds);
            VhsAudioSettings.Changed += Refresh;
        }
        private void OnDisable()
        {
            music.onValueChanged.RemoveListener(ChangeMusic);
            sounds.onValueChanged.RemoveListener(ChangeSounds);
            VhsAudioSettings.Changed -= Refresh;
        }
        private void ChangeMusic(float value) { VhsAudioSettings.SetMusic(value); Refresh(); }
        private void ChangeSounds(float value) { VhsAudioSettings.SetSounds(value); Refresh(); }
        private void Refresh()
        {
            music.SetValueWithoutNotify(VhsAudioSettings.MusicVolume);
            sounds.SetValueWithoutNotify(VhsAudioSettings.SoundsVolume);
            musicValue.text = VhsAudioSettings.MusicVolume.ToString();
            soundsValue.text = VhsAudioSettings.SoundsVolume.ToString();
        }
    }
}
