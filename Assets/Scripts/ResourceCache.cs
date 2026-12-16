using System.Collections.Generic;
using UnityEngine;

namespace GrindAndGlory
{
    /// <summary>
    /// Bộ nạp và lưu đệm (Cache) tài nguyên Sprite, chuỗi Frame hoạt ảnh Smooth HD và AudioClip từ thư mục Resources.
    /// </summary>
    public static class ResourceCache
    {
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, List<Sprite>> _animCache = new Dictionary<string, List<Sprite>>();
        private static readonly Dictionary<string, AudioClip> _audioCache = new Dictionary<string, AudioClip>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearRuntimeCaches()
        {
            _spriteCache.Clear();
            _animCache.Clear();
            _audioCache.Clear();
        }

        public static Sprite GetSprite(string resourcePath, float pixelsPerUnit = 64f, Vector2? customPivot = null)
        {
            if (string.IsNullOrEmpty(resourcePath)) return GetWhiteSprite();

            if (!Application.isPlaying && !customPivot.HasValue)
            {
                Sprite assetSprite = Resources.Load<Sprite>(resourcePath);
                if (assetSprite != null) return assetSprite;
            }

            string cacheKey = $"{resourcePath}_{pixelsPerUnit}_{(customPivot.HasValue ? customPivot.Value.ToString() : "center")}";
            if (_spriteCache.TryGetValue(cacheKey, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Trilinear;
                tex.anisoLevel = 4;
                tex.wrapMode = TextureWrapMode.Clamp;
                Vector2 pivot = customPivot ?? new Vector2(0.5f, 0.5f);
                Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                sp.name = resourcePath;
                _spriteCache[cacheKey] = sp;
                return sp;
            }

            Sprite direct = Resources.Load<Sprite>(resourcePath);
            if (direct != null)
            {
                _spriteCache[cacheKey] = direct;
                return direct;
            }

            return GetWhiteSprite();
        }

        public static Sprite GetWhiteSprite()
        {
            const string key = "__white_pixel__";
            if (_spriteCache.TryGetValue(key, out Sprite s) && s != null) return s;

            Sprite whiteSprite = Resources.Load<Sprite>("Sprites/ui_white");
            if (whiteSprite != null)
            {
                _spriteCache[key] = whiteSprite;
                return whiteSprite;
            }
            return null;
        }

        public static List<Sprite> GetAnimationFrames(string entityFolder, string stateName, float pixelsPerUnit = 64f, bool centerPivot = false)
        {
            if (string.IsNullOrEmpty(entityFolder)) return new List<Sprite>();
            string key = $"{entityFolder}/{stateName}_{pixelsPerUnit}_{(centerPivot ? "c" : "b")}";
            if (_animCache.TryGetValue(key, out List<Sprite> list) && list != null && list.Count > 0 && list[0] != null)
            {
                return list;
            }

            Vector2 pivot = centerPivot ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0.18f);
            list = LoadStateFramesInternal(entityFolder, stateName, pixelsPerUnit, pivot);

            // Chuỗi dự phòng trạng thái: state yêu cầu -> idle -> attack -> run
            if (list.Count == 0 && stateName != "idle")
                list = LoadStateFramesInternal(entityFolder, "idle", pixelsPerUnit, pivot);
            if (list.Count == 0 && stateName != "attack")
                list = LoadStateFramesInternal(entityFolder, "attack", pixelsPerUnit, pivot);
            if (list.Count == 0 && stateName != "run")
                list = LoadStateFramesInternal(entityFolder, "run", pixelsPerUnit, pivot);

            _animCache[key] = list;
            return list;
        }

        private static List<Sprite> LoadStateFramesInternal(string entityFolder, string stateName, float pixelsPerUnit, Vector2 pivot)
        {
            List<Sprite> list = new List<Sprite>();
            // Các frame hoạt ảnh đã nâng cấp độ phân giải 2x Smooth HD (2W x 2H) nên nhân đôi PPU để giữ nguyên kích thước vật lý
            float hdPixelsPerUnit = pixelsPerUnit * 2.0f;
            for (int i = 0; i < 20; i++)
            {
                string path = $"Animations/{entityFolder}/{stateName}_{i:D2}";
                Texture2D tex = Resources.Load<Texture2D>(path);
                if (tex != null && tex.width > 4 && tex.height > 4)
                {
                    tex.filterMode = FilterMode.Trilinear;
                    tex.anisoLevel = 4;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, hdPixelsPerUnit, 0, SpriteMeshType.FullRect);
                    sp.name = $"{entityFolder}_{stateName}_{i:D2}";
                    list.Add(sp);
                    continue;
                }

                Sprite loadedSprite = Resources.Load<Sprite>(path);
                if (loadedSprite != null && loadedSprite.texture != null && loadedSprite.texture.width > 4)
                {
                    loadedSprite.texture.filterMode = FilterMode.Trilinear;
                    list.Add(loadedSprite);
                    continue;
                }
                break;
            }
            return list;
        }

        public static AudioClip GetAudio(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (_audioCache.TryGetValue(resourcePath, out AudioClip clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>(resourcePath);
            if (clip != null) _audioCache[resourcePath] = clip;
            return clip;
        }
    }
}
