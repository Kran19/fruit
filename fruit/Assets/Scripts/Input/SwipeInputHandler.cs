using System;
using System.Collections.Generic;
using FruitSlash.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using TouchPhaseNew = UnityEngine.InputSystem.TouchPhase;
#endif

namespace FruitSlash.Input
{
    /// <summary>
    /// Responsive touch & mouse swipe controller supporting both Unity 6 Input System and Legacy Input,
    /// with UI touch exclusion, fast-swipe sub-sampling, stroke ID tracking, and focus/pause cleanup.
    /// </summary>
    public class SwipeInputHandler : MonoBehaviour
    {
        public event Action<Vector2, Vector2, int> OnSwipeSegment;

        [SerializeField] private float _minSwipeDistanceWorld = 0.025f;
        [SerializeField] private float _whooshSpeedThreshold = 13f;

        private Camera _camera;
        private SlashEffectController _slashEffect;
        private bool _inputEnabled;
        private bool _isSwiping;
        private int _activeFingerId = -1;
        private int _currentStrokeId;
        private Vector2 _lastWorldPos;

        private readonly List<RaycastResult> _uiRaycastResults = new List<RaycastResult>(8);

        public bool IsSwiping => _isSwiping;

        public void Initialize(Camera cam, SlashEffectController slashEffect)
        {
            _camera = cam;
            _slashEffect = slashEffect;
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
            {
                CancelActiveSwipe();
            }
        }

        public void CancelActiveSwipe()
        {
            _isSwiping = false;
            _activeFingerId = -1;
            if (_slashEffect != null)
            {
                _slashEffect.ClearImmediate();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) CancelActiveSwipe();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) CancelActiveSwipe();
        }

        private void Update()
        {
            if (!_inputEnabled || _camera == null) return;

#if ENABLE_INPUT_SYSTEM
            ProcessNewInputSystem();
#else
            ProcessLegacyInput();
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private void ProcessNewInputSystem()
        {
            var touchScreen = Touchscreen.current;
            if (touchScreen != null)
            {
                var touches = touchScreen.touches;
                bool anyTouch = false;
                bool foundActiveFinger = false;
                for (int i = 0; i < touches.Count; i++)
                {
                    var t = touches[i];
                    var phase = t.phase.ReadValue();
                    if (phase == TouchPhaseNew.None) continue;
                    anyTouch = true;

                    int id = t.touchId.ReadValue();
                    Vector2 pos = t.position.ReadValue();

                    if (_isSwiping && id == _activeFingerId)
                    {
                        foundActiveFinger = true;
                        if (phase == TouchPhaseNew.Moved || phase == TouchPhaseNew.Stationary)
                        {
                            ContinueSwipe(pos);
                        }
                        else if (phase == TouchPhaseNew.Ended || phase == TouchPhaseNew.Canceled)
                        {
                            // Always process the final flick segment before ending stroke so quick mobile flicks never drop a hit!
                            ContinueSwipe(pos);
                            EndSwipe();
                        }
                        return;
                    }

                    if (phase == TouchPhaseNew.Began && !_isSwiping)
                    {
                        if (IsScreenPointOverUI(pos)) continue;
                        BeginSwipe(pos, id);
                        return;
                    }
                }

                // Safety net: if active finger vanished without emitting Ended, release cleanly so input never sticks!
                if (_isSwiping && !foundActiveFinger)
                {
                    EndSwipe();
                }
                if (anyTouch) return;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (IsScreenPointOverUI(pos)) return;
                    BeginSwipe(pos, 0);
                }
                else if (mouse.leftButton.isPressed && _isSwiping)
                {
                    ContinueSwipe(pos);
                }
                else if (mouse.leftButton.wasReleasedThisFrame && _isSwiping)
                {
                    ContinueSwipe(pos);
                    EndSwipe();
                }
            }
        }
#else
        private void ProcessLegacyInput()
        {
            if (UnityEngine.Input.touchCount > 0)
            {
                for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    Touch touch = UnityEngine.Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began && !_isSwiping)
                    {
                        if (IsScreenPointOverUI(touch.position)) continue;
                        BeginSwipe(touch.position, touch.fingerId);
                        return;
                    }

                    if (_isSwiping && touch.fingerId == _activeFingerId)
                    {
                        if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                            ContinueSwipe(touch.position);
                        else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        {
                            ContinueSwipe(touch.position);
                            EndSwipe();
                        }
                        return;
                    }
                }
            }
            else
            {
                if (UnityEngine.Input.GetMouseButtonDown(0))
                {
                    Vector2 pos = UnityEngine.Input.mousePosition;
                    if (IsScreenPointOverUI(pos)) return;
                    BeginSwipe(pos, 0);
                }
                else if (UnityEngine.Input.GetMouseButton(0) && _isSwiping)
                {
                    ContinueSwipe(UnityEngine.Input.mousePosition);
                }
                else if (UnityEngine.Input.GetMouseButtonUp(0) && _isSwiping)
                {
                    EndSwipe();
                }
            }
        }
#endif

        private void BeginSwipe(Vector2 screenPos, int fingerId)
        {
            _isSwiping = true;
            _activeFingerId = fingerId;
            _currentStrokeId++;
            _lastWorldPos = ScreenToWorld(screenPos);

            if (_slashEffect != null)
            {
                _slashEffect.BeginStroke(_lastWorldPos);
            }
        }

        private void ContinueSwipe(Vector2 screenPos)
        {
            Vector2 currentWorld = ScreenToWorld(screenPos);
            float dist = Vector2.Distance(_lastWorldPos, currentWorld);
            if (dist < _minSwipeDistanceWorld) return;

            float dt = Mathf.Max(0.004f, Time.unscaledDeltaTime);
            float speed = dist / dt;

            if (_slashEffect != null)
            {
                _slashEffect.AddSample(currentWorld);
            }

            if (speed >= _whooshSpeedThreshold && AudioManager.Instance != null)
            {
                float pitchOffset = _slashEffect != null && _slashEffect.ActiveBlade != null
                    ? _slashEffect.ActiveBlade.WhooshPitchOffset
                    : 0f;
                AudioManager.Instance.PlaySwipeWhoosh(Mathf.Clamp01((speed - _whooshSpeedThreshold) / 28f), pitchOffset);
            }

            OnSwipeSegment?.Invoke(_lastWorldPos, currentWorld, _currentStrokeId);
            _lastWorldPos = currentWorld;
        }

        private void EndSwipe()
        {
            _isSwiping = false;
            _activeFingerId = -1;
            if (_slashEffect != null)
            {
                _slashEffect.EndStroke();
            }
        }

        private Vector2 ScreenToWorld(Vector2 screenPos)
        {
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_camera.transform.position.z));
            return new Vector2(world.x, world.y);
        }

        private bool IsScreenPointOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            _uiRaycastResults.Clear();
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            EventSystem.current.RaycastAll(ped, _uiRaycastResults);
            for (int i = 0; i < _uiRaycastResults.Count; i++)
            {
                if (_uiRaycastResults[i].gameObject != null)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
