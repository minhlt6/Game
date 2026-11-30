using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GrindAndGlory
{
    public class SpriteAnimator : MonoBehaviour
    {
        public string EntityFolder = "normal_nuri";
        public float PixelsPerUnit = 64f;
        public float FramesPerSecond = 10f;
        public bool UseUnscaledTime = false;
        public bool CenterPivot = false;
        public bool DestroyOnComplete = false;

        private SpriteRenderer _spriteRenderer;
        private Image _uiImage;
        private string _currentState = "idle";
        private bool _loop = true;
        private List<Sprite> _frames = new List<Sprite>();
        private int _frameIndex;
        private float _timer;
        private string _fallbackState = "idle";

        private void Start()
        {
            if (Application.isPlaying && (_frames == null || _frames.Count == 0 || _frames[0] == null))
            {
                Play(_currentState, _loop, true);
            }
        }

        public void Initialize(string entityFolder, float ppu = 64f, float fps = 10f, bool unscaled = false, bool centerPivot = false, string initialState = "idle")
        {
            EntityFolder = entityFolder;
            PixelsPerUnit = ppu;
            FramesPerSecond = fps;
            UseUnscaledTime = unscaled;
            CenterPivot = centerPivot;
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _uiImage = GetComponent<Image>();
            Play(initialState, true, true);
        }

        public void Play(string stateName, bool loop = true, bool forceRestart = false)
        {
            if (!forceRestart && _currentState == stateName && _frames.Count > 0) return;

            _currentState = stateName;
            _loop = loop;
            _frames = ResourceCache.GetAnimationFrames(EntityFolder, stateName, PixelsPerUnit, CenterPivot);
            _frameIndex = 0;
            _timer = 0f;
            ApplyCurrentFrame();
        }

        public void PlayOneShot(string stateName, string returnState = "idle")
        {
            _fallbackState = returnState;
            Play(stateName, false, true);
        }

        private void Update()
        {
            if (_frames == null || _frames.Count == 0) return;

            float dt = UseUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            _timer += dt * FramesPerSecond;
            if (_timer >= 1f)
            {
                int step = Mathf.FloorToInt(_timer);
                _timer -= step;
                _frameIndex += step;
                if (_frameIndex >= _frames.Count)
                {
                    if (_loop)
                    {
                        _frameIndex %= _frames.Count;
                    }
                    else
                    {
                        if (DestroyOnComplete)
                        {
                            Destroy(gameObject);
                            return;
                        }
                        _frameIndex = _frames.Count - 1;
                        if (!string.IsNullOrEmpty(_fallbackState) && _currentState != _fallbackState)
                        {
                            Play(_fallbackState, true, true);
                            return;
                        }
                    }
                }
                ApplyCurrentFrame();
            }
        }

        private void ApplyCurrentFrame()
        {
            if (_frames == null || _frames.Count == 0) return;
            Sprite sp = _frames[Mathf.Clamp(_frameIndex, 0, _frames.Count - 1)];
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_uiImage == null) _uiImage = GetComponent<Image>();

            if (_spriteRenderer != null) _spriteRenderer.sprite = sp;
            if (_uiImage != null) _uiImage.sprite = sp;
        }
    }
}
