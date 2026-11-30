using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace GrindAndGlory
{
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

        public static Sprite GetEditorPersistentSprite(string resourcePath)
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(resourcePath))
            {
                string pngAssetPath = $"Assets/Resources/{resourcePath}.png";
                Sprite sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(pngAssetPath);
                if (sp != null) return sp;
                string jpgAssetPath = $"Assets/Resources/{resourcePath}.jpg";
                sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(jpgAssetPath);
                if (sp != null) return sp;
            }
            Sprite whiteAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/ui_white.png");
            if (whiteAsset != null) return whiteAsset;
            Sprite builtinBg = UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            if (builtinBg != null) return builtinBg;
#endif
            return GetSprite(resourcePath, 64f);
        }

        public static Sprite GetSprite(string resourcePath, float pixelsPerUnit = 64f, Vector2? customPivot = null)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying && !customPivot.HasValue)
            {
                Sprite edSp = GetEditorPersistentSprite(resourcePath);
                if (edSp != null) return edSp;
            }
#endif
            if (string.IsNullOrEmpty(resourcePath)) return GetWhiteSprite();

            string cacheKey = $"{resourcePath}_{pixelsPerUnit}_{(customPivot.HasValue ? customPivot.Value.ToString() : "center")}";
            if (_spriteCache.TryGetValue(cacheKey, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Texture2D tex = TryLoadTextureFromDisk(resourcePath);
            if (tex == null)
            {
                tex = Resources.Load<Texture2D>(resourcePath);
            }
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
                if (direct.texture != null) direct.texture.filterMode = FilterMode.Point;
                _spriteCache[cacheKey] = direct;
                return direct;
            }

            return GetWhiteSprite();
        }

        public static Sprite GetWhiteSprite()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Sprite whiteAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Sprites/ui_white.png");
                if (whiteAsset != null) return whiteAsset;
                Sprite builtin = UnityEditor.AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                if (builtin != null) return builtin;
            }
#endif
            const string key = "__white_pixel__";
            if (_spriteCache.TryGetValue(key, out Sprite s) && s != null) return s;

            Texture2D tex = Resources.Load<Texture2D>("Sprites/ui_white");
            if (tex == null)
            {
                tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color[] cols = new Color[16];
                for (int i = 0; i < 16; i++) cols[i] = Color.white;
                tex.SetPixels(cols);
                tex.Apply();
            }
            tex.filterMode = FilterMode.Point;
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 8f);
            _spriteCache[key] = sp;
            return sp;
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

            // Fallback chain: requested state -> idle -> attack -> run
            if (list.Count == 0 && stateName != "idle")
            {
                list = LoadStateFramesInternal(entityFolder, "idle", pixelsPerUnit, pivot);
            }
            if (list.Count == 0 && stateName != "attack")
            {
                list = LoadStateFramesInternal(entityFolder, "attack", pixelsPerUnit, pivot);
            }
            if (list.Count == 0 && stateName != "run")
            {
                list = LoadStateFramesInternal(entityFolder, "run", pixelsPerUnit, pivot);
            }
            if (list.Count == 0)
            {
                list.Add(CreateProceduralEntityFallbackSprite(entityFolder, pixelsPerUnit, pivot));
            }

            _animCache[key] = list;
            return list;
        }

        private static Sprite CreateProceduralEntityFallbackSprite(string entityFolder, float pixelsPerUnit, Vector2 pivot)
        {
            const int w = 64;
            const int h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] cols = new Color[w * h];
            bool isHero = entityFolder.StartsWith("normal_") || entityFolder.Contains("nuri") || entityFolder.Contains("laurent") || entityFolder.Contains("eni");
            Color bodyCol = isHero ? new Color(0.25f, 0.78f, 1.0f, 1f) : new Color(0.95f, 0.32f, 0.28f, 1f);
            Color headCol = isHero ? new Color(1.0f, 0.88f, 0.68f, 1f) : new Color(1.0f, 0.55f, 0.25f, 1f);
            Color outline = new Color(0.08f, 0.08f, 0.12f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - 32f) / 16f;
                    float nyBody = (y - 24f) / 16f;
                    float nyHead = (y - 44f) / 11f;
                    float dBody = nx * nx + nyBody * nyBody;
                    float dHead = nx * nx + nyHead * nyHead;

                    Color c = Color.clear;
                    if (dHead <= 1.0f)
                    {
                        c = dHead > 0.75f ? outline : headCol;
                    }
                    else if (dBody <= 1.0f)
                    {
                        c = dBody > 0.78f ? outline : bodyCol;
                    }
                    cols[y * w + x] = c;
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            tex.filterMode = FilterMode.Trilinear;
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sp.name = $"{entityFolder}_fallback";
            return sp;
        }

        private static List<Sprite> LoadStateFramesInternal(string entityFolder, string stateName, float pixelsPerUnit, Vector2 pivot)
        {
            List<Sprite> list = new List<Sprite>();
            // Các frame hoạt ảnh đã được nâng cấp độ phân giải 2x Smooth HD (2W x 2H) nên nhân đôi PPU để giữ nguyên kích thước vật lý mà nét gấp 4 lần
            float hdPixelsPerUnit = pixelsPerUnit * 2.0f;
            for (int i = 0; i < 20; i++)
            {
                string path = $"Animations/{entityFolder}/{stateName}_{i:D2}";
                Texture2D tex = TryLoadTextureFromDisk(path);
                if (tex == null)
                {
                    tex = Resources.Load<Texture2D>(path);
                }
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

        private static bool HasValidImageSignature(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 64) return false;
            // PNG signature: 89 50 4E 47
            bool isPng = bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
            // JPEG signature: FF D8 FF
            bool isJpg = bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            return isPng || isJpg;
        }

        private static Texture2D TryLoadTextureFromDisk(string resourcePath)
        {
            string baseRes = Path.Combine(Application.dataPath, "Resources");
            string pngPath = Path.Combine(baseRes, resourcePath + ".png");
            string filePath = File.Exists(pngPath) ? pngPath : Path.Combine(baseRes, resourcePath + ".jpg");
            if (!File.Exists(filePath)) return null;

            byte[] bytes = File.ReadAllBytes(filePath);
            if (!HasValidImageSignature(bytes)) return null;

            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (ImageConversion.LoadImage(tex, bytes) && tex.width > 2 && tex.height > 2)
            {
                tex.filterMode = FilterMode.Trilinear;
                tex.anisoLevel = 4;
                tex.wrapMode = TextureWrapMode.Clamp;
                return tex;
            }
            return null;
        }
    }
}