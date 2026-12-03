using UnityEngine;

namespace GrindAndGlory
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource _bgmSource;
        private AudioSource _sfxSource;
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

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.loop = true;
            _bgmSource.playOnAwake = false;
            _bgmSource.volume = BgmVolume;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = SfxVolume;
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

        public void PlayBgm(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return;
            if (_currentBgmPath == resourcePath && _bgmSource != null && _bgmSource.isPlaying) return;

            AudioClip clip = ResourceCache.GetAudio(resourcePath);
            if (clip != null && _bgmSource != null)
            {
                _currentBgmPath = resourcePath;
                _bgmSource.clip = clip;
                _bgmSource.volume = BgmVolume;
                _bgmSource.Play();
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
