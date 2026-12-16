using UnityEngine;

namespace GrindAndGlory
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Nguồn Âm thanh Kéo thả trên Scene (BGM & SFX AudioSources)")]
        [SerializeField] private AudioSource _bgmSource;
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioClip _defaultBgmClip;

        private string _currentBgmPath = "";

        public float BgmVolume { get; private set; } = 0.55f;
        public float SfxVolume { get; private set; } = 0.75f;

        public static void ClearInstanceForSceneChange()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BgmVolume = SaveSystem.Data.BgmVolume;
            SfxVolume = SaveSystem.Data.SfxVolume;

            if (_bgmSource == null || _sfxSource == null)
            {
                AudioSource[] existing = GetComponents<AudioSource>();
                if (_bgmSource == null && existing.Length > 0) _bgmSource = existing[0];
                if (_sfxSource == null && existing.Length > 1) _sfxSource = existing[1];
            }

            if (_bgmSource != null)
            {
                _bgmSource.loop = true;
                _bgmSource.playOnAwake = false;
                _bgmSource.volume = BgmVolume;
            }
            if (_sfxSource != null)
            {
                _sfxSource.loop = false;
                _sfxSource.playOnAwake = false;
                _sfxSource.volume = SfxVolume;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetBgmVolume(float vol)
        {
            BgmVolume = Mathf.Clamp01(vol);
            if (_bgmSource != null) _bgmSource.volume = BgmVolume;
            SaveSystem.Data.BgmVolume = BgmVolume;
            SaveSystem.Save();
        }

        public void SetSfxVolume(float vol)
        {
            SfxVolume = Mathf.Clamp01(vol);
            if (_sfxSource != null) _sfxSource.volume = SfxVolume;
            SaveSystem.Data.SfxVolume = SfxVolume;
            SaveSystem.Save();
        }

        public void PlayBgmClip(AudioClip clip, string trackKey = "")
        {
            if (clip == null || _bgmSource == null) return;
            string resolvedKey = string.IsNullOrEmpty(trackKey) ? clip.name : trackKey;
            if (_currentBgmPath == resolvedKey && _bgmSource.isPlaying) return;

            _currentBgmPath = resolvedKey;
            _bgmSource.clip = clip;
            _bgmSource.volume = BgmVolume;
            _bgmSource.Play();
        }

        public void PlayBgm(string resourcePath)
        {
            if (_bgmSource == null) return;
            if (!string.IsNullOrEmpty(resourcePath) && _currentBgmPath == resourcePath && _bgmSource.isPlaying) return;

            AudioClip clip = !string.IsNullOrEmpty(resourcePath) ? ResourceCache.GetAudio(resourcePath) : _defaultBgmClip;
            if (clip != null)
            {
                PlayBgmClip(clip, resourcePath);
            }
        }

        public void PlaySfx(string sfxName, float volumeScale = 1.0f)
        {
            if (_sfxSource == null || SfxVolume <= 0.01f) return;
            string path = sfxName.StartsWith("Audio/") ? sfxName : $"Audio/{sfxName}";
            AudioClip clip = ResourceCache.GetAudio(path);
            if (clip != null)
            {
                _sfxSource.PlayOneShot(clip, Mathf.Clamp01(SfxVolume * volumeScale));
            }
        }
    }
}
