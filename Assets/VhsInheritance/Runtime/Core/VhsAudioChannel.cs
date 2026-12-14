using UnityEngine;

namespace VhsInheritance
{
    // Add to an AudioSource to route its authored volume through the saved settings.
    [RequireComponent(typeof(AudioSource))]
    public sealed class VhsAudioChannel : MonoBehaviour
    {
        [SerializeField] private bool music;
        private AudioSource source;
        private float baseVolume;
        private void Awake() { source = GetComponent<AudioSource>(); baseVolume = source.volume; }
        private void OnEnable() { VhsAudioSettings.Changed += Apply; Apply(); }
        private void OnDisable() => VhsAudioSettings.Changed -= Apply;
        private void Apply() => source.volume = baseVolume * (music ? VhsAudioSettings.MusicVolume : VhsAudioSettings.SoundsVolume) / 100f;
    }
}
