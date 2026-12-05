using System;
using FruitSlash.Data;
using FruitSlash.Input;
using UnityEngine;

namespace FruitSlash.Gameplay
{
    /// <summary>
    /// Pooled launchable fruit with ballistic trajectory physics, spin, glow accent for special fruits,
    /// duplicate-slice protection, and off-screen miss reporting.
    /// </summary>
    public class FruitEntity : MonoBehaviour, ISliceableTarget
    {
        private static int _nextTargetId = 1;

        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _auraRenderer;
        private FruitDefinitionSO _definition;
        private Vector2 _velocity;
        private float _angularVelocity;
        private float _gravity;
        private float _despawnY = -7.5f;
        private float _despawnHalfX = 6.5f;
        private bool _isSliced;
        private bool _hasEnteredScreen;
        private bool _ignoreMissPenalty;
        private float _spawnAge;

        public int TargetId { get; private set; }
        public FruitDefinitionSO Definition => _definition;
        public Vector2 Velocity => _velocity;
        public Vector2 WorldPosition => new Vector2(transform.position.x, transform.position.y);
        public float CollisionRadius => _definition != null ? _definition.CollisionRadius : 0.6f;
        public bool CanBeSliced => !_isSliced && gameObject.activeSelf;
        public bool IsSliced => _isSliced;

        private Action<FruitEntity, bool> _onDespawn; // entity, wasMissed

        private void Awake()
        {
            _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            _spriteRenderer.sortingOrder = 10;

            var auraGo = new GameObject("SpecialAura");
            auraGo.transform.SetParent(transform, false);
            _auraRenderer = auraGo.AddComponent<SpriteRenderer>();
            _auraRenderer.sprite = Resources.Load<Sprite>("FruitSlash/Art/VFX/vfx_glow");
            _auraRenderer.sortingOrder = 9;
            _auraRenderer.enabled = false;
        }

        public void Spawn(
            FruitDefinitionSO definition,
            Vector2 startPos,
            Vector2 initialVelocity,
            float angularVelocity,
            float gravity,
            float despawnY,
            Action<FruitEntity, bool> onDespawn,
            bool ignoreMissPenalty = false,
            float despawnHalfX = 6.5f)
        {
            TargetId = _nextTargetId++;
            _definition = definition;
            _velocity = initialVelocity;
            _angularVelocity = angularVelocity;
            _gravity = gravity * (definition != null ? definition.GravityScale : 1f);
            _despawnY = despawnY;
            _despawnHalfX = Mathf.Max(4.0f, despawnHalfX);
            _onDespawn = onDespawn;
            _isSliced = false;
            _hasEnteredScreen = false;
            _ignoreMissPenalty = ignoreMissPenalty;
            _spawnAge = 0f;

            transform.position = new Vector3(startPos.x, startPos.y, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

            float scale = definition != null ? definition.VisualScale : 0.85f;
            transform.localScale = Vector3.one * scale;

            if (_spriteRenderer != null && definition != null)
            {
                _spriteRenderer.sprite = definition.GetWholeSprite();
                _spriteRenderer.color = Color.white;
            }

            bool isSpecial = definition != null && (definition.IsBonusFruit || definition.PowerUp != Core.PowerUpType.None);
            if (_auraRenderer != null)
            {
                _auraRenderer.enabled = isSpecial;
                if (isSpecial)
                {
                    _auraRenderer.color = new Color(definition.JuiceColor.r, definition.JuiceColor.g, definition.JuiceColor.b, 0.55f);
                    _auraRenderer.transform.localScale = Vector3.one * 2.8f;
                }
            }
        }

        public bool MarkSliced()
        {
            if (_isSliced) return false;
            _isSliced = true;
            return true;
        }

        public void TickPhysics(float dt)
        {
            if (_isSliced) return;

            _spawnAge += dt;
            _velocity.y -= _gravity * dt;

            Vector3 pos = transform.position;
            pos.x += _velocity.x * dt;
            pos.y += _velocity.y * dt;
            transform.position = pos;

            transform.Rotate(0f, 0f, _angularVelocity * dt);

            // Must visibly enter inside both vertical AND horizontal play area before counting as missed
            if (pos.y > _despawnY + 1.5f && Mathf.Abs(pos.x) < _despawnHalfX - 1.5f)
            {
                _hasEnteredScreen = true;
            }

            if (_auraRenderer != null && _auraRenderer.enabled)
            {
                float pulse = 2.6f + Mathf.Sin(_spawnAge * 9f) * 0.35f;
                _auraRenderer.transform.localScale = Vector3.one * pulse;
            }

            // Falling off bottom or exiting cleanly past opposite side after peaking
            bool outBottom = _velocity.y < 0f && pos.y < _despawnY;
            bool outSide = _hasEnteredScreen && Mathf.Abs(pos.x) > _despawnHalfX && _spawnAge > 0.6f;
            if (outBottom || outSide || _spawnAge > 7.5f)
            {
                bool isSpecial = _definition != null && (_definition.IsBonusFruit || _definition.PowerUp != Core.PowerUpType.None);
                bool missed = _hasEnteredScreen && !_isSliced && !_ignoreMissPenalty && !isSpecial;
                _onDespawn?.Invoke(this, missed);
            }
        }
    }
}
