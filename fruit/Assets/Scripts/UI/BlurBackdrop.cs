using System;
using System.Collections;
using FruitSlash.Core;
using FruitSlash.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Soft blurred snapshot of the current screen behind modals (Pause, Settings).
    /// Captures the frame, downsamples through a chain of render textures for a cheap blur,
    /// then shows the modal. Low graphics quality falls back to a warm flat scrim.
    /// </summary>
    public class BlurBackdrop : MonoBehaviour
    {
        private RawImage _raw;
        private Image _tint;
        private RenderTexture _blurred;
        private bool _visible;
        private Coroutine _capture;

        public bool IsVisible => _visible;

        public void Build(RectTransform layer)
        {
            _raw = new GameObject("Blur", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            _raw.transform.SetParent(layer, false);
            UIStyleHelper.Fill(_raw.rectTransform);
            _raw.raycastTarget = true;
            _raw.color = new Color(1f, 0.95f, 0.92f, 1f);

            _tint = UIStyleHelper.MakeImage(layer, "Tint", null, UITheme.Scrim, true);
            UIStyleHelper.Fill(_tint.rectTransform);
            Hide();
        }

        public void Show(Action onReady)
        {
            if (_visible)
            {
                onReady?.Invoke();
                return;
            }

            _visible = true;
            bool lowQuality = SaveManager.Instance.Data.Settings.GraphicsQuality == (int)GraphicsQualityLevel.Low;
            if (lowQuality)
            {
                ShowScrimOnly();
                onReady?.Invoke();
                return;
            }

            if (_capture != null) StopCoroutine(_capture);
            _capture = StartCoroutine(CaptureRoutine(onReady));
        }

        private void ShowScrimOnly()
        {
            _raw.gameObject.SetActive(false);
            _tint.gameObject.SetActive(true);
            _tint.color = new Color(UITheme.InkBrown.r, UITheme.InkBrown.g, UITheme.InkBrown.b, 0.6f);
        }

        private IEnumerator CaptureRoutine(Action onReady)
        {
            yield return new WaitForEndOfFrame();

            Texture2D shot = null;
            try
            {
                shot = ScreenCapture.CaptureScreenshotAsTexture();
            }
            catch (Exception)
            {
                shot = null;
            }

            if (shot == null)
            {
                ShowScrimOnly();
                _capture = null;
                onReady?.Invoke();
                yield break;
            }

            // Crisp frosted glass: 2 clean bilinear downsample passes (1/4 res) instead of 1/16 smear
            int w = Mathf.Max(64, shot.width / 2);
            int h = Mathf.Max(64, shot.height / 2);
            RenderTexture src = RenderTexture.GetTemporary(w, h, 0);
            src.filterMode = FilterMode.Bilinear;
            Graphics.Blit(shot, src);

            w = Mathf.Max(48, w / 2);
            h = Mathf.Max(48, h / 2);
            RenderTexture dst = RenderTexture.GetTemporary(w, h, 0);
            dst.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, dst);
            RenderTexture.ReleaseTemporary(src);

            ReleaseBlurred();
            _blurred = new RenderTexture(dst.width, dst.height, 0) { filterMode = FilterMode.Bilinear };
            Graphics.Blit(dst, _blurred);
            RenderTexture.ReleaseTemporary(dst);
            Destroy(shot);

            _raw.texture = _blurred;
            _raw.gameObject.SetActive(true);
            _tint.gameObject.SetActive(true);
            _tint.color = UITheme.Scrim;
            _capture = null;
            onReady?.Invoke();
        }

        public void Hide()
        {
            _visible = false;
            if (_capture != null)
            {
                StopCoroutine(_capture);
                _capture = null;
            }
            if (_raw != null)
            {
                _raw.texture = null;
                _raw.gameObject.SetActive(false);
            }
            if (_tint != null) _tint.gameObject.SetActive(false);
            ReleaseBlurred();
        }

        private void ReleaseBlurred()
        {
            if (_blurred == null) return;
            _blurred.Release();
            Destroy(_blurred);
            _blurred = null;
        }

        private void OnDestroy()
        {
            ReleaseBlurred();
        }
    }
}
