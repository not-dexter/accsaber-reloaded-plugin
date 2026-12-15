using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using AccSaber.API;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Components;
using HMUI;
using UnityEngine;
using UnityEngine.UI;

namespace AccsaberLeaderboard.UI.Components
{
    public class CustomBackground : MonoBehaviour
    {
        private static readonly Dictionary<string, Sprite> cachedSprites = [];
        private static ImageView? _roundImage;
        private GameObject? _borderTemplate;

        private static ImageView RoundImage
        {
            get
            {
                if (_roundImage is not null)
                    return _roundImage;

#if NEW_VERSION
                const string fieldName = "BackgroundCache";
#else
                const string fieldName = "_backgroundCache";
#endif

                Dictionary<string, ImageView> cache = (Dictionary<string, ImageView>)typeof(Backgroundable).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

                if (!cache.TryGetValue("panel-top", out ImageView imageView))
                    imageView = (ImageView)typeof(Backgroundable).GetMethod("FindTemplate", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, ["panel-top", "RoundRect10"]);

                _roundImage = imageView;
                return _roundImage;
            }
        }

        private readonly object applyLock = new();
        public ImageView? Background = null;
        public ImageView? Border = null;
        public ImageView? Underline = null;
        public bool Rounded = false;

        public void Apply(string src, Color tint = default) =>
            ApplyInternal(GetSprite(src), tint);

        internal async System.Threading.Tasks.Task ApplyUrl(string url, APIHandler api, Color tint = default)
        {
            Sprite? s = await AccSaber.Utils.MiscUtils.GetImage(url, api);

            if (s is not null)
                ApplyInternal(s, tint);
        }

        private void ApplyInternal(Sprite sprite, Color tint)
        {
            if (tint == default)
                tint = Color.white;

            if (Background is not null)
            {
                DestroyImmediate(Background);
                Background = null;
            }

            ImageView img = Rounded ? gameObject.AddComponent(RoundImage) : gameObject.AddComponent<ImageView>();
            img.material = Utilities.ImageResources.NoGlowMat;
            img.rectTransform.SetParent(transform, false);
            img.sprite = sprite;
            img.color = tint;

            if (!Rounded)
                img.type = Image.Type.Simple;

            Background = img;

            lock (applyLock)
                Monitor.PulseAll(applyLock);
        }

        public void ApplyBorder(string? src = null, Color tint = default)
        {
            AccSaber.Utils.Safety.MainThreadDispatcher.AssertOnMainThread();

            if (tint == default)
                tint = Color.white;

            if (Background is null)
                lock (applyLock)
                    Monitor.Wait(applyLock);

            if (Border is not null)
                Destroy(Border);

            if (_borderTemplate is null)
            {
                Button button = Resources.FindObjectsOfTypeAll<Button>().FirstOrDefault(x => x.name.Equals("ActionButton"));
                Transform? borderTransform = button?.transform.Find("Border");
                if (borderTransform is null)
                {
                    return;
                }

                _borderTemplate = borderTransform.gameObject;
            }

            if (Instantiate(_borderTemplate, Background!.transform).transform is not RectTransform rt)
            {
                AccSaber.Plugin.Log.Info("Border transform is null");
                return;
            }

            rt.transform.SetParent(Background!.transform, false);

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            ImageView img = rt.GetComponent<ImageView>();
            img.material = Utilities.ImageResources.NoGlowMat;

            if (src is not null)
                img.sprite = GetSprite(src);

            img.color = tint;

            Border = img;
        }

        public void ApplyUnderline(float size, string? src = null, Color tint = default)
        {
            if (tint == default)
                tint = Color.white;

            if (Background is null)
                lock (applyLock)
                    Monitor.Wait(applyLock);

            if (Underline is not null)
                Destroy(Underline);

            GameObject go = new("CustomBackgroundUnderline");
            ImageView img = go.AddComponent<ImageView>();

            if (img.transform is not RectTransform rt)
            {
                AccSaber.Plugin.Log.Error("CustomBackgroundUnderline transform is null");
                return;
            }

            rt.transform.SetParent(Background!.transform, false);

            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new(1f, size / Background!.rectTransform.rect.height);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            img.material = Utilities.ImageResources.NoGlowMat;
            img.sprite = src is null ? Utilities.ImageResources.WhitePixel : GetSprite(src);
            img.color = tint;

            Underline = img;
        }

        private Sprite GetSprite(string src)
        {
            if (cachedSprites.TryGetValue(src, out Sprite? outp))
                return outp;
#if V41
            byte[] file = Utilities.GetResourceAsync(Assembly.GetExecutingAssembly(), src).GetAwaiter().GetResult();
#else
            byte[] file = Utilities.GetResource(Assembly.GetExecutingAssembly(), src);
#endif
            if (file.Length != 0)
            {
                Texture2D texture2D = new(1, 1, TextureFormat.RGBA32, false, false);
                if (texture2D.LoadImage(file))
                    outp = Utilities.LoadSpriteFromTexture(texture2D);
            }

            cachedSprites.Add(src, outp);
            return outp;
        }
    }
}
