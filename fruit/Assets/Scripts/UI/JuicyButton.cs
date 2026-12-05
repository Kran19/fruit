using System;
using FruitSlash.Audio;
using FruitSlash.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Three-layer cartoon button: ink outline, darker lip (offset below), gradient face with
    /// gloss highlight and a periodic sparkle glint. Pressing pushes the face down into the lip,
    /// with a 0.91 -> 1.08 -> 1.0 squash bounce, its own sound, and an optional juice burst.
    /// </summary>
    public class JuicyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Button Button;
        public RectTransform Face;
        public UIGradient FaceGradient;
        public Image LipImage;
        public Image OutlineImage;
        public TextMeshProUGUI Label;
        public TextMeshProUGUI SubLabel;
        public Image IconImage;
        public RectTransform Glint;

        public UiSound Sound = UiSound.Click;
        public bool Breathing;
        public bool BurstOnPress;
        public bool SpinIcon;
        public float PressDepth = 7f;

        private ButtonStyle _style;
        private CanvasGroup _group;
        private bool _pressed;
        private float _bounce;
        private float _nextGlintTime;
        private float _glintT = -1f;
        private float _breathPhase;

        public ButtonStyle Style => _style;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            _nextGlintTime = Time.unscaledTime + UnityEngine.Random.Range(1.2f, 4.5f);
            _breathPhase = UnityEngine.Random.Range(0f, 6f);
        }

        private void OnEnable()
        {
            _pressed = false;
            _bounce = 0f;
            transform.localScale = Vector3.one;
            if (Face != null) Face.anchoredPosition = Vector2.zero;
        }

        public void ApplyStyle(ButtonStyle style)
        {
            _style = style;
            if (FaceGradient != null) FaceGradient.SetColors(style.Top, style.Bottom);
            if (LipImage != null) LipImage.color = style.Lip;
            // Dark labels (cream/disabled buttons) read best without the ink sticker outline.
            bool darkText = style.Text.grayscale < 0.6f;
            var mat = UIFonts.MaterialFor(darkText ? TextStyle.Display : TextStyle.Sticker);
            if (Label != null)
            {
                Label.color = style.Text;
                if (mat != null) Label.fontSharedMaterial = mat;
            }
            if (SubLabel != null) SubLabel.color = style.Text;
        }

        public void SetLabel(string text)
        {
            if (Label != null) Label.text = text;
        }

        public void SetIcon(Sprite sprite)
        {
            if (IconImage == null) return;
            IconImage.sprite = sprite;
            IconImage.enabled = sprite != null;
        }

        public void SetInteractable(bool interactable)
        {
            if (Button != null) Button.interactable = interactable;
            if (_group == null) _group = GetComponent<CanvasGroup>();
            if (_group != null) _group.alpha = interactable ? 1f : 0.6f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Button != null && !Button.interactable) return;
            _pressed = true;
            AudioManager.Instance?.PlayUi(Sound);
            if (BurstOnPress && UIJuiceFX.Instance != null)
            {
                UIJuiceFX.Instance.BurstAtScreen(eventData.position, _style.Bottom, 12);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            _bounce = 1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _pressed = false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool reduced = UIAnim.ReducedMotion;

            // Face pushes down into the lip while pressed.
            if (Face != null)
            {
                float targetY = _pressed ? -PressDepth : 0f;
                Vector2 p = Face.anchoredPosition;
                p.y = Mathf.Lerp(p.y, targetY, Mathf.Clamp01(dt * 30f));
                Face.anchoredPosition = p;
            }

            // Squash bounce: 0.91 while held, overshoot 1.08 on release, settle at 1.0.
            float sx, sy;
            if (_pressed)
            {
                sx = 0.93f; sy = 0.89f;
            }
            else if (_bounce > 0.001f && !reduced)
            {
                float k = Mathf.Sin((1f - _bounce) * Mathf.PI * 2.2f) * 0.08f * _bounce;
                sx = 1f + k; sy = 1f - k * 0.6f;
                _bounce = Mathf.Max(0f, _bounce - dt * 2.6f);
            }
            else
            {
                float b = Breathing && !reduced ? Mathf.Sin(Time.unscaledTime * 3f + _breathPhase) * 0.035f : 0f;
                sx = 1f + b; sy = 1f + b;
            }

            Vector3 target = new Vector3(sx, sy, 1f);
            transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(dt * 22f));

            if (SpinIcon && IconImage != null && !reduced)
            {
                IconImage.rectTransform.Rotate(0f, 0f, -90f * dt);
            }

            UpdateGlint(reduced);
        }

        private void UpdateGlint(bool reduced)
        {
            if (Glint == null) return;
            if (reduced)
            {
                Glint.gameObject.SetActive(false);
                return;
            }

            float now = Time.unscaledTime;
            if (_glintT < 0f && now >= _nextGlintTime)
            {
                _glintT = 0f;
                Glint.gameObject.SetActive(true);
            }

            if (_glintT >= 0f)
            {
                _glintT += Time.unscaledDeltaTime / 0.55f;
                var parent = (RectTransform)Glint.parent;
                float w = parent.rect.width;
                Glint.anchoredPosition = new Vector2(Mathf.Lerp(-w * 0.7f, w * 0.7f, UIAnim.InOutSine(Mathf.Clamp01(_glintT))), 0f);
                if (_glintT >= 1f)
                {
                    _glintT = -1f;
                    Glint.gameObject.SetActive(false);
                    _nextGlintTime = now + UnityEngine.Random.Range(3.4f, 4.8f);
                }
            }
        }
    }
}
