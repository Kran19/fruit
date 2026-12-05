using FruitSlash.Audio;
using FruitSlash.Persistence;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FruitSlash.UI
{
    /// <summary>
    /// Tactile mobile arcade button animation: press compression, elastic release bounce,
    /// optional hero breathing idle pulse, and crisp UI click SFX.
    /// </summary>
    public class ButtonJuiceAnimator : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool EnableBreathing;
        public bool IsBackButton;
        public float BreathAmplitude = 0.045f;
        public float BreathSpeed = 3.2f;

        private Vector3 _baseScale = Vector3.one;
        private Vector3 _targetScale = Vector3.one;
        private bool _isPressed;
        private float _bounceBoost;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _targetScale = _baseScale;
        }

        private void OnEnable()
        {
            _isPressed = false;
            _bounceBoost = 0f;
            transform.localScale = _baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            _targetScale = _baseScale * 0.91f;
            if (AudioManager.Instance != null)
            {
                if (IsBackButton) AudioManager.Instance.PlayButtonBack();
                else AudioManager.Instance.PlayButtonClick();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isPressed)
            {
                _isPressed = false;
                _bounceBoost = 0.08f;
                _targetScale = _baseScale;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_isPressed)
            {
                _isPressed = false;
                _targetScale = _baseScale;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool reducedMotion = SaveManager.Instance.Data.Settings.ReducedMotion;

            Vector3 desired = _targetScale;
            if (!_isPressed && EnableBreathing && !reducedMotion)
            {
                float wave = 1f + Mathf.Sin(Time.unscaledTime * BreathSpeed) * BreathAmplitude;
                desired = _baseScale * wave;
            }

            if (_bounceBoost > 0.001f)
            {
                desired += _baseScale * _bounceBoost;
                _bounceBoost = Mathf.Lerp(_bounceBoost, 0f, dt * 14f);
            }

            transform.localScale = Vector3.Lerp(transform.localScale, desired, Mathf.Clamp01(dt * 18f));
        }
    }
}
