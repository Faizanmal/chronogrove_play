using Chronogrove.Presentation;
using UnityEngine;

namespace Chronogrove.Application
{
    /// <summary>
    /// Lightweight audio controller using the 10 original Chronogrove WAV clips.
    /// Respects browser WebAudio autoplay restrictions (unlocks on first user interaction) and mute/volume settings.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioFeedbackController : MonoBehaviour
    {
        public ChronogroveAssetCatalog catalog;
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float sfxVolume = 0.90f;
        public bool isMuted;

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;
        private bool _browserUnlocked;

        private void Awake()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false;
            _ambientSource.loop = true;
        }

        public void NotifyUserInteraction()
        {
            if (_browserUnlocked) return;
            _browserUnlocked = true;
            StartAmbientIfReady();
        }

        public void SetMuted(bool muted)
        {
            isMuted = muted;
            ApplyVolumes();
        }

        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            ApplyVolumes();
        }

        public void SetSfxVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            ApplyVolumes();
        }

        public void PlayClip(string clipId)
        {
            if (isMuted || catalog == null || _sfxSource == null) return;
            AudioClip clip = FindClip(clipId);
            if (clip != null)
            {
                _sfxSource.PlayOneShot(clip, masterVolume * sfxVolume);
            }
        }

        private void StartAmbientIfReady()
        {
            if (isMuted || catalog == null || _ambientSource == null || _ambientSource.isPlaying) return;
            AudioClip amb = FindClip("AMB_IslandWind");
            if (amb != null)
            {
                _ambientSource.clip = amb;
                _ambientSource.volume = masterVolume * 0.25f;
                _ambientSource.Play();
            }
        }

        private void ApplyVolumes()
        {
            if (_ambientSource != null)
            {
                _ambientSource.mute = isMuted;
                _ambientSource.volume = masterVolume * 0.25f;
            }
            if (_sfxSource != null)
            {
                _sfxSource.mute = isMuted;
            }
        }

        private AudioClip FindClip(string clipId)
        {
            if (catalog == null) return null;
            for (int i = 0; i < catalog.audioClips.Count; i++)
            {
                if (catalog.audioClips[i].id == clipId) return catalog.audioClips[i].clip;
            }
            return null;
        }
    }
}
