using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Persistence;
using UnityEngine;

namespace FruitSlash.Audio
{
    /// <summary>
    /// Centralized AudioManager with separate Music and pooled SFX channels,
    /// layered slash audio, pitch variation, cooldown anti-spam throttling, and volume balancing.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const int SfxVoicePoolSize = 12;

        private AudioSource _musicSource;
        private readonly List<AudioSource> _sfxPool = new List<AudioSource>(SfxVoicePoolSize);
        private int _nextVoiceIndex;

        private AudioClip _bgmMenu;
        private AudioClip _bgmGameplay;
        private AudioClip[] _whooshClips;
        private AudioClip[] _sliceClips;
        private AudioClip _juiceWet;
        private AudioClip _juiceCrunch;
        private AudioClip _juiceSquish;
        private AudioClip[] _comboChimes;
        private AudioClip _bombFuse;
        private AudioClip _bombExplode;
        private AudioClip _missClip;
        private AudioClip _uiClick;
        private AudioClip _uiBack;
        private AudioClip _powerUpClip;
        private AudioClip _levelCompleteClip;
        private AudioClip _gameOverClip;
        private AudioClip _highScoreClip;
        private AudioClip _rewardClip;

        private float _lastWhooshTime = -10f;
        private float _lastSliceTime = -10f;
        private float _lastButtonTime = -10f;
        private float _musicVolume = 0.72f;
        private float _sfxVolume = 0.90f;
        private bool _isMenuMusic = true;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeChannels();
            LoadAudioClips();
            RefreshVolumesFromSettings();
            GameEvents.OnSettingsChanged += RefreshVolumesFromSettings;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                GameEvents.OnSettingsChanged -= RefreshVolumesFromSettings;
                Instance = null;
            }
        }

        private void InitializeChannels()
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;
            _musicSource.priority = 32;

            for (int i = 0; i < SfxVoicePoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.loop = false;
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.priority = 128;
                _sfxPool.Add(src);
            }
        }

        private void LoadAudioClips()
        {
            _bgmMenu = Resources.Load<AudioClip>("FruitSlash/Audio/Music/bgm_menu");
            _bgmGameplay = Resources.Load<AudioClip>("FruitSlash/Audio/Music/bgm_gameplay");

            _whooshClips = new[]
            {
                Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_whoosh_1"),
                Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_whoosh_2"),
                Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_whoosh_3")
            };

            _sliceClips = new[]
            {
                Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_slice_1"),
                Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_slice_2"),
                Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_slice_3")
            };

            _juiceWet = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_juice_wet");
            _juiceCrunch = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_juice_crunch");
            _juiceSquish = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_juice_squish");

            _comboChimes = new AudioClip[6];
            for (int i = 0; i < 6; i++)
            {
                _comboChimes[i] = Resources.Load<AudioClip>($"FruitSlash/Audio/SFX/sfx_combo_{i + 1}");
            }

            _bombFuse = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_bomb_fuse");
            _bombExplode = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_bomb_explode");
            _missClip = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_miss");
            _uiClick = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_ui_click");
            _uiBack = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_ui_back");
            _powerUpClip = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_powerup");
            _levelCompleteClip = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_level_complete");
            _gameOverClip = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_game_over");
            _highScoreClip = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_high_score");
            _rewardClip = Resources.Load<AudioClip>("FruitSlash/Audio/SFX/sfx_reward");
        }

        public void RefreshVolumesFromSettings()
        {
            var settings = SaveManager.Instance.Data.Settings;
            _musicVolume = Mathf.Clamp01(settings.MusicVolume);
            _sfxVolume = Mathf.Clamp01(settings.SfxVolume);
            if (_musicSource != null)
            {
                _musicSource.volume = _musicVolume * 0.42f;
            }
        }

        public void PlayMenuMusic()
        {
            if (_isMenuMusic && _musicSource.isPlaying && _musicSource.clip == _bgmMenu) return;
            _isMenuMusic = true;
            PlayMusicClip(_bgmMenu);
        }

        public void PlayGameplayMusic()
        {
            if (!_isMenuMusic && _musicSource.isPlaying && _musicSource.clip == _bgmGameplay) return;
            _isMenuMusic = false;
            PlayMusicClip(_bgmGameplay);
        }

        public void PauseMusic(bool pause)
        {
            if (_musicSource == null) return;
            if (pause) _musicSource.Pause();
            else _musicSource.UnPause();
        }

        private void PlayMusicClip(AudioClip clip)
        {
            if (_musicSource == null || clip == null) return;
            _musicSource.clip = clip;
            _musicSource.volume = _musicVolume * 0.42f;
            _musicSource.Play();
        }

        public void PlaySwipeWhoosh(float speedNormalized, float bladePitchOffset = 0f)
        {
            if (Time.unscaledTime - _lastWhooshTime < 0.13f) return;
            _lastWhooshTime = Time.unscaledTime;
            var clip = PickRandom(_whooshClips);
            float pitch = Mathf.Clamp(0.92f + speedNormalized * 0.28f + bladePitchOffset + Random.Range(-0.04f, 0.04f), 0.7f, 1.45f);
            PlaySfx(clip, 0.45f, pitch);
        }

        public void PlayFruitSlice(FruitDefinitionSO fruit, float bladePitchOffset = 0f)
        {
            if (Time.unscaledTime - _lastSliceTime < 0.035f) return;
            _lastSliceTime = Time.unscaledTime;

            float basePitch = fruit != null ? fruit.SlicePitch : 1f;
            float pitch = Mathf.Clamp(basePitch + bladePitchOffset + Random.Range(-0.06f, 0.06f), 0.75f, 1.45f);

            // Layer 1: crisp blade slice
            PlaySfx(PickRandom(_sliceClips), 0.72f, pitch);

            // Layer 2: fruit-specific juicy impact
            AudioClip impact = _juiceWet;
            if (fruit != null)
            {
                if (fruit.ImpactSound == FruitImpactSoundType.Crunch) impact = _juiceCrunch;
                else if (fruit.ImpactSound == FruitImpactSoundType.Squish) impact = _juiceSquish;
            }
            PlaySfx(impact, 0.68f, Mathf.Clamp(pitch * 0.98f, 0.75f, 1.35f));
        }

        public void PlayComboChime(int tierIndex)
        {
            if (_comboChimes == null || _comboChimes.Length == 0) return;
            int idx = Mathf.Clamp(tierIndex, 0, _comboChimes.Length - 1);
            PlaySfx(_comboChimes[idx], 0.85f, 1.0f);
        }

        public void PlayBombFuse() => PlaySfx(_bombFuse, 0.40f, Random.Range(0.95f, 1.08f));
        public void PlayBombExplosion() => PlaySfx(_bombExplode, 0.95f, Random.Range(0.94f, 1.04f));
        public void PlayMiss() => PlaySfx(_missClip, 0.72f, 1.0f);
        public void PlayPowerUp() => PlaySfx(_powerUpClip, 0.85f, 1.0f);
        public void PlayLevelComplete() => PlaySfx(_levelCompleteClip, 0.90f, 1.0f);
        public void PlayGameOver() => PlaySfx(_gameOverClip, 0.85f, 1.0f);
        public void PlayHighScore() => PlaySfx(_highScoreClip, 0.92f, 1.0f);
        public void PlayReward() => PlaySfx(_rewardClip, 0.88f, 1.0f);

        public void PlayButtonClick()
        {
            if (Time.unscaledTime - _lastButtonTime < 0.05f) return;
            _lastButtonTime = Time.unscaledTime;
            PlaySfx(_uiClick, 0.65f, Random.Range(0.97f, 1.04f));
        }

        public void PlayButtonBack()
        {
            if (Time.unscaledTime - _lastButtonTime < 0.05f) return;
            _lastButtonTime = Time.unscaledTime;
            PlaySfx(_uiBack, 0.62f, 1.0f);
        }

        public void TriggerHapticLight()
        {
            if (!SaveManager.Instance.Data.Settings.HapticsEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        private void PlaySfx(AudioClip clip, float volumeScale, float pitch)
        {
            if (clip == null || _sfxVolume <= 0.001f || _sfxPool.Count == 0) return;

            AudioSource voice = _sfxPool[_nextVoiceIndex];
            _nextVoiceIndex = (_nextVoiceIndex + 1) % _sfxPool.Count;

            voice.Stop();
            voice.clip = clip;
            voice.volume = Mathf.Clamp01(_sfxVolume * volumeScale);
            voice.pitch = pitch;
            voice.Play();
        }

        private static AudioClip PickRandom(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return null;
            return clips[Random.Range(0, clips.Length)];
        }
    }
}
