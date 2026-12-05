using System;
using FruitSlash.Input;
using UnityEngine;

namespace FruitSlash.Gameplay
{
    /// <summary>
    /// Pooled Bomb hazard with dedicated fair collider, pulsing crimson danger aura,
    /// sizzling fuse spark visual, and clean off-screen recycling.
    /// </summary>
    public class BombEntity : MonoBehaviour, ISliceableTarget
    {
        private static int _nextBombId = 100000;

        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _dangerGlowRenderer;
        private Vector2 _velocity;
        private float _angularVelocity;
        private float _gravity;
        private float _despawnY = -7.5f;
        private float _despawnHalfX = 6.5f;
        private float _age;
        private bool _isDetonated;
        private Action<BombEntity> _onDespawn;

        public int TargetId { get; private set; }
        public Vector2 WorldPosition => new Vector2(transform.position.x, transform.position.y);
        // Slightly forgiving hitbox radius compared to visual sprite for fair mobile slicing
        public float CollisionRadius => 0.44f;
        public bool CanBeSliced => !_isDetonated && gameObject.activeSelf;

        private void Awake()
        {
            _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            _spriteRenderer.sprite = Resources.Load<Sprite>("FruitSlash/Art/Bombs/bomb_whole");
            _spriteRenderer.sortingOrder = 12;

            var glowGo = new GameObject("DangerGlow");
            glowGo.transform.SetParent(transform, false);
            _dangerGlowRenderer = glowGo.AddComponent<SpriteRenderer>();
            _dangerGlowRenderer.sprite = Resources.Load<Sprite>("FruitSlash/Art/Bombs/bomb_glow");
            _dangerGlowRenderer.sortingOrder = 11;
            _dangerGlowRenderer.color = new Color(1f, 0.22f, 0.30f, 0.7f);
        }

        public void Spawn(
            Vector2 startPos,
            Vector2 initialVelocity,
            float angularVelocity,
            float gravity,
            float despawnY,
            Action<BombEntity> onDespawn,
            float despawnHalfX = 6.5f)
        {
            TargetId = _nextBombId++;
            _velocity = initialVelocity;
            _angularVelocity = angularVelocity;
            _gravity = gravity;
            _despawnY = despawnY;
            _despawnHalfX = Mathf.Max(4.0f, despawnHalfX);
            _age = 0f;
            _isDetonated = false;
            _onDespawn = onDespawn;

            transform.position = new Vector3(startPos.x, startPos.y, -0.02f);
            transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-25f, 25f));
            transform.localScale = Vector3.one * 0.62f;
        }

        public bool MarkDetonated()
        {
            if (_isDetonated) return false;
            _isDetonated = true;
            return true;
        }

        public void TickPhysics(float dt)
        {
            if (_isDetonated) return;

            _age += dt;
            _velocity.y -= _gravity * dt;

            Vector3 pos = transform.position;
            pos.x += _velocity.x * dt;
            pos.y += _velocity.y * dt;
            transform.position = pos;

            transform.Rotate(0f, 0f, _angularVelocity * dt);

            if (_dangerGlowRenderer != null)
            {
                float pulse = 1.9f + Mathf.Sin(_age * 14f) * 0.35f;
                _dangerGlowRenderer.transform.localScale = Vector3.one * pulse;
            }

            if ((_velocity.y < 0f && pos.y < _despawnY) || (Mathf.Abs(pos.x) > _despawnHalfX && _age > 0.6f) || _age > 7.5f)
            {
                _onDespawn?.Invoke(this);
            }
        }
    }
}
