using System;
using UnityEngine;

namespace FruitSlash.Gameplay
{
    /// <summary>
    /// Pooled physical fruit half spawned along the exact swipe cut angle,
    /// separating with realistic impulse, opposing angular spin, gravity, and clean pooling.
    /// </summary>
    public class SlicedFruitHalf : MonoBehaviour
    {
        private SpriteRenderer _spriteRenderer;
        private Vector2 _velocity;
        private float _angularVelocity;
        private float _gravity;
        private float _despawnY = -8f;
        private float _age;
        private Action<SlicedFruitHalf> _onDespawn;

        private void Awake()
        {
            _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            _spriteRenderer.sortingOrder = 11;
        }

        public void Spawn(
            Sprite halfSprite,
            Vector2 worldPos,
            float cutAngleDegrees,
            float visualScale,
            Vector2 initialVelocity,
            float angularVelocity,
            float gravity,
            float despawnY,
            Action<SlicedFruitHalf> onDespawn)
        {
            _velocity = initialVelocity;
            _angularVelocity = angularVelocity;
            _gravity = gravity;
            _despawnY = despawnY;
            _age = 0f;
            _onDespawn = onDespawn;

            transform.position = new Vector3(worldPos.x, worldPos.y, -0.05f);
            transform.rotation = Quaternion.Euler(0f, 0f, cutAngleDegrees);
            transform.localScale = Vector3.one * visualScale;

            if (_spriteRenderer != null)
            {
                _spriteRenderer.sprite = halfSprite;
                _spriteRenderer.color = Color.white;
            }
        }

        public void TickPhysics(float dt)
        {
            _age += dt;
            _velocity.y -= _gravity * dt;

            Vector3 pos = transform.position;
            pos.x += _velocity.x * dt;
            pos.y += _velocity.y * dt;
            transform.position = pos;

            transform.Rotate(0f, 0f, _angularVelocity * dt);

            if (pos.y < _despawnY || _age > 4.5f)
            {
                _onDespawn?.Invoke(this);
            }
        }
    }
}
