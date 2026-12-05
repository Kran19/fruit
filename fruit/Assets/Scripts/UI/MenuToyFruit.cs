using FruitSlash.Audio;
using FruitSlash.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Decorative menu fruit that floats and spins, and slices into two halves with a juice
    /// splash when tapped, then pops back. Makes the menu itself a toy.
    /// </summary>
    public class MenuToyFruit : MonoBehaviour, IPointerDownHandler
    {
        private Image _image;
        private RectTransform _rt;
        private FruitDefinitionSO _fruit;
        private Vector2 _basePos;
        private float _phase;
        private float _spin;
        private float _respawnAt = -1f;

        public static MenuToyFruit Create(Transform parent, string fruitId, Vector2 pos, float size, float spin)
        {
            var img = UIStyleHelper.MakeImage(parent, "Toy_" + fruitId, UIStyleHelper.Fruit(fruitId), Color.white, true, false, true);
            var rt = img.rectTransform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var toy = img.gameObject.AddComponent<MenuToyFruit>();
            toy._image = img;
            toy._rt = rt;
            toy._basePos = pos;
            toy._fruit = GameDatabase.Instance.GetFruitById(fruitId);
            toy._phase = Random.Range(0f, 6.28f);
            toy._spin = spin;
            return toy;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_image.enabled) return;
            Slice(eventData.position);
        }

        private void Slice(Vector2 screenPos)
        {
            _image.enabled = false;
            _respawnAt = Time.unscaledTime + 2.2f;
            Color juice = _fruit != null ? _fruit.JuiceColor : UITheme.WatermelonRed;
            AudioManager.Instance?.PlayFruitSlice(_fruit);

            var fx = UIJuiceFX.Instance;
            if (fx == null) return;
            Vector2 local = fx.ToLocal(_rt);
            float size = _rt.rect.width * _rt.lossyScale.x / Mathf.Max(0.0001f, fx.transform.lossyScale.x);
            string id = _fruit != null ? _fruit.Id : "watermelon";
            fx.Tumble(UIStyleHelper.Fruit(id, "left"), local, size, new Vector2(-380f, 650f), 260f);
            fx.Tumble(UIStyleHelper.Fruit(id, "right"), local, size, new Vector2(380f, 650f), -260f);
            fx.Burst(local, juice, 16, 1000f);
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (_respawnAt > 0f && t >= _respawnAt)
            {
                _respawnAt = -1f;
                _image.enabled = true;
                UIAnim.PopIn(_rt, 0.45f);
            }

            if (UIAnim.ReducedMotion) return;
            _rt.anchoredPosition = _basePos + new Vector2(0f, Mathf.Sin(t * 1.6f + _phase) * 16f);
            _rt.Rotate(0f, 0f, _spin * Time.unscaledDeltaTime);
        }
    }
}
