using FruitSlash.Persistence;
using UnityEngine;

namespace FruitSlash.Gameplay
{
    /// <summary>
    /// Controlled trauma-damped camera shake respecting Reduced Motion accessibility settings.
    /// </summary>
    public class CameraShakeController : MonoBehaviour
    {
        private Vector3 _basePosition;
        private float _trauma;
        private float _maxOffset = 0.34f;
        private float _decayPerSecond = 2.6f;

        private void Awake()
        {
            _basePosition = transform.localPosition;
        }

        public void AddShake(float amount)
        {
            bool reduced = SaveManager.Instance.Data.Settings.ReducedMotion;
            float scale = reduced ? 0.18f : 1.0f;
            _trauma = Mathf.Clamp01(_trauma + amount * scale);
        }

        public void ResetImmediate()
        {
            _trauma = 0f;
            transform.localPosition = _basePosition;
        }

        private void LateUpdate()
        {
            if (_trauma <= 0.001f)
            {
                if (transform.localPosition != _basePosition)
                    transform.localPosition = _basePosition;
                return;
            }

            float shake = _trauma * _trauma;
            float ox = (Mathf.PerlinNoise(Time.unscaledTime * 42f, 1.3f) * 2f - 1f) * _maxOffset * shake;
            float oy = (Mathf.PerlinNoise(2.7f, Time.unscaledTime * 42f) * 2f - 1f) * _maxOffset * shake;
            transform.localPosition = _basePosition + new Vector3(ox, oy, 0f);

            _trauma = Mathf.Max(0f, _trauma - _decayPerSecond * Time.unscaledDeltaTime);
        }
    }
}
