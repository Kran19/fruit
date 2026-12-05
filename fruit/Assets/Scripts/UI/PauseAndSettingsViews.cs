using System;
using FruitSlash.Audio;
using FruitSlash.Core;
using FruitSlash.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Pause and Settings as small centred cream modals over a blurred snapshot of the game.
    /// Settings uses big round icon toggles (music, sound, vibration, motion, quality) with
    /// chunky volume sliders under music and sound.
    /// </summary>
    public class PauseAndSettingsViews : MonoBehaviour
    {
        private class Toggle
        {
            public JuicyButton Button;
            public TextMeshProUGUI Caption;
            public Image Slash;
        }

        private UIRoots _roots;
        private GameObject _pauseRoot;
        private RectTransform _pauseCard;
        private Toggle _pauseMusic, _pauseSound, _pauseHaptics;

        private GameObject _settingsRoot;
        private RectTransform _settingsCard;
        private Toggle _music, _sound, _haptics, _motion, _quality;
        private Slider _musicSlider, _sfxSlider;
        private GameState _returnState = GameState.MainMenu;
        private float _lastMusic = 0.72f, _lastSfx = 0.9f;

        public void Build(UIRoots roots)
        {
            _roots = roots;
            BuildPause(roots.OverlaySafe);
            BuildSettings(roots.OverlaySafe);
        }

        // ---------------------------------------------------------------- pause
        private void BuildPause(RectTransform parent)
        {
            var root = UIStyleHelper.Stretch(parent, "Pause");
            _pauseRoot = root.gameObject;

            _pauseCard = UIStyleHelper.Card(root, "Card", new Vector2(780f, 980f));
            var ribbon = UIStyleHelper.Ribbon(_pauseCard, "Ribbon", "PAUSED", UITheme.JuicyOrange, 700f, 160f);
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
            ribbon.anchoredPosition = new Vector2(0f, 10f);

            var resume = UIStyleHelper.MakeButton(_pauseCard, "Resume", "RESUME", UITheme.Lime, new Vector2(600f, 150f),
                () => GameManager.Instance.ResumeGame(),
                new ButtonOptions { Icon = UIStyleHelper.UISprite("ic_play"), Sound = UiSound.Play, Burst = true, Breathing = true });
            Pos(resume, new Vector2(0f, 230f));

            var restart = UIStyleHelper.MakeButton(_pauseCard, "Restart", "RESTART", UITheme.Orange, new Vector2(600f, 130f),
                () => GameManager.Instance.RetryCurrentMode(), new ButtonOptions { Icon = UIStyleHelper.UISprite("ic_retry") });
            Pos(restart, new Vector2(0f, 60f));

            var home = UIStyleHelper.MakeButton(_pauseCard, "Home", "HOME", UITheme.CreamBtn, new Vector2(600f, 130f),
                () => GameManager.Instance.ReturnToMainMenu(), new ButtonOptions { Icon = UIStyleHelper.UISprite("ic_home"), Sound = UiSound.Back });
            Pos(home, new Vector2(0f, -100f));
            home.IconImage.color = UITheme.InkBrown;

            _pauseMusic = MakeToggle(_pauseCard, "ic_music", "MUSIC", new Vector2(-230f, -310f), 130f, ToggleMusic);
            _pauseSound = MakeToggle(_pauseCard, "ic_speaker", "SOUND", new Vector2(-77f, -310f), 130f, ToggleSound);
            _pauseHaptics = MakeToggle(_pauseCard, "ic_vibrate", "BUZZ", new Vector2(77f, -310f), 130f, ToggleHaptics);
            var more = MakeToggle(_pauseCard, "ic_settings", "MORE", new Vector2(230f, -310f), 130f, () =>
            {
                GameManager.Instance.SetState(GameState.Settings);
            });
            more.Button.ApplyStyle(UITheme.CreamBtn);
            more.Button.IconImage.color = UITheme.InkBrown;
            more.Slash.enabled = false;

            _pauseRoot.SetActive(false);
        }

        // ---------------------------------------------------------------- settings
        private void BuildSettings(RectTransform parent)
        {
            var root = UIStyleHelper.Stretch(parent, "Settings");
            _settingsRoot = root.gameObject;

            _settingsCard = UIStyleHelper.Card(root, "Card", new Vector2(900f, 1180f));
            var ribbon = UIStyleHelper.Ribbon(_settingsCard, "Ribbon", "SETTINGS", UITheme.Aqua, 760f, 160f);
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
            ribbon.anchoredPosition = new Vector2(0f, 10f);

            var close = UIStyleHelper.IconButton(_settingsCard, "Close", UIStyleHelper.UISprite("ic_close"), UITheme.Berry, 96f, Close, UiSound.Back);
            var crt = (RectTransform)close.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
            crt.anchoredPosition = new Vector2(-20f, -10f);

            _music = MakeToggle(_settingsCard, "ic_music", "MUSIC", new Vector2(-200f, 300f), 190f, ToggleMusic);
            _sound = MakeToggle(_settingsCard, "ic_speaker", "SOUND", new Vector2(200f, 300f), 190f, ToggleSound);
            _musicSlider = MakeSlider(_settingsCard, new Vector2(-200f, 100f), v =>
            {
                SaveManager.Instance.Data.Settings.MusicVolume = v;
                if (v > 0.01f) _lastMusic = v;
                Commit();
            });
            _sfxSlider = MakeSlider(_settingsCard, new Vector2(200f, 100f), v =>
            {
                SaveManager.Instance.Data.Settings.SfxVolume = v;
                if (v > 0.01f) _lastSfx = v;
                Commit();
            });

            _haptics = MakeToggle(_settingsCard, "ic_vibrate", "VIBRATE", new Vector2(-270f, -150f), 170f, ToggleHaptics);
            _motion = MakeToggle(_settingsCard, "ic_motion", "MOTION", new Vector2(0f, -150f), 170f, () =>
            {
                var s = SaveManager.Instance.Data.Settings;
                s.ReducedMotion = !s.ReducedMotion;
                Commit();
            });
            _quality = MakeToggle(_settingsCard, "ic_quality", "HIGH", new Vector2(270f, -150f), 170f, () =>
            {
                var s = SaveManager.Instance.Data.Settings;
                s.GraphicsQuality = (s.GraphicsQuality + 1) % 3;
                Commit();
            });

            var done = UIStyleHelper.MakeButton(_settingsCard, "Done", "DONE", UITheme.Lime, new Vector2(460f, 130f), Close,
                new ButtonOptions { Sound = UiSound.Pop, Icon = UIStyleHelper.UISprite("ic_check") });
            Pos(done, new Vector2(0f, -440f));

            _settingsRoot.SetActive(false);
        }

        private static void Pos(JuicyButton b, Vector2 p)
        {
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = p;
        }

        private Toggle MakeToggle(RectTransform parent, string icon, string caption, Vector2 pos, float size, Action onTap)
        {
            var b = UIStyleHelper.IconButton(parent, "Toggle_" + caption, UIStyleHelper.UISprite(icon), UITheme.AquaBtn, size, () =>
            {
                onTap();
                RefreshToggles();
            }, UiSound.Pop);
            Pos(b, pos);

            var slash = UIStyleHelper.MakeImage(b.Face, "Off", null, UITheme.InkBrown);
            slash.rectTransform.sizeDelta = new Vector2(size * 0.85f, 12f);
            slash.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var cap = UIStyleHelper.MakeText(parent, "Caption_" + caption, caption, 30, TextStyle.Display, UITheme.InkBrown);
            var crt = cap.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = pos + new Vector2(0f, -size * 0.5f - 34f);
            crt.sizeDelta = new Vector2(240f, 40f);
            return new Toggle { Button = b, Caption = cap, Slash = slash.GetComponent<Image>() };
        }

        private static Slider MakeSlider(RectTransform parent, Vector2 pos, Action<float> onChanged)
        {
            var root = UIStyleHelper.Rect(parent, "Slider");
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = pos;
            root.sizeDelta = new Vector2(320f, 70f);

            var fill = UIStyleHelper.JuiceBar(root, "Track", new Vector2(320f, 40f), UITheme.Lime.Top, UITheme.Lime.Bottom, out RectTransform track);
            var fillArea = (RectTransform)fill.parent;
            fill.anchorMax = new Vector2(0.5f, 1f);

            var handleArea = UIStyleHelper.Stretch(root, "HandleArea", 24f, 0f, 24f, 0f);
            var knobRing = UIStyleHelper.MakeImage(handleArea, "Knob", UIStyleHelper.Circle, UITheme.InkBrown, true);
            knobRing.rectTransform.sizeDelta = new Vector2(70f, 0f); // height follows the 70px handle area
            var knob = UIStyleHelper.MakeImage(knobRing.rectTransform, "Fill", UIStyleHelper.Circle, Color.white);
            UIStyleHelper.Fill(knob.rectTransform, 6f);
            UIStyleHelper.AddGradient(knob, UITheme.HeroYellow, UITheme.HeroOrange);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = knobRing.rectTransform;
            slider.targetGraphic = knobRing;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.transition = Selectable.Transition.None;
            slider.onValueChanged.AddListener(v => onChanged(v));
            _ = fillArea;
            _ = track;
            return slider;
        }

        // ---------------------------------------------------------------- behaviour
        private void ToggleMusic()
        {
            var s = SaveManager.Instance.Data.Settings;
            if (s.MusicVolume > 0.01f) { _lastMusic = s.MusicVolume; s.MusicVolume = 0f; }
            else s.MusicVolume = Mathf.Max(0.2f, _lastMusic);
            Commit();
        }

        private void ToggleSound()
        {
            var s = SaveManager.Instance.Data.Settings;
            if (s.SfxVolume > 0.01f) { _lastSfx = s.SfxVolume; s.SfxVolume = 0f; }
            else s.SfxVolume = Mathf.Max(0.2f, _lastSfx);
            Commit();
        }

        private void ToggleHaptics()
        {
            var s = SaveManager.Instance.Data.Settings;
            s.HapticsEnabled = !s.HapticsEnabled;
            if (s.HapticsEnabled) AudioManager.Instance?.TriggerHapticLight();
            Commit();
        }

        private void Commit()
        {
            SaveManager.Instance.Save();
            GameEvents.RaiseSettingsChanged();
            RefreshToggles();
        }

        private void RefreshToggles()
        {
            var s = SaveManager.Instance.Data.Settings;
            SetToggle(_music, s.MusicVolume > 0.01f, UITheme.Lime);
            SetToggle(_sound, s.SfxVolume > 0.01f, UITheme.Lime);
            SetToggle(_haptics, s.HapticsEnabled, UITheme.AquaBtn);
            SetToggle(_motion, !s.ReducedMotion, UITheme.AquaBtn);
            _motion.Caption.text = s.ReducedMotion ? "CALM" : "MOTION";
            var q = (GraphicsQualityLevel)s.GraphicsQuality;
            _quality.Button.ApplyStyle(q == GraphicsQualityLevel.High ? UITheme.Violet : q == GraphicsQualityLevel.Medium ? UITheme.AquaBtn : UITheme.CreamBtn);
            _quality.Button.IconImage.color = q == GraphicsQualityLevel.Low ? UITheme.InkBrown : Color.white;
            _quality.Slash.enabled = false;
            _quality.Caption.text = q.ToString().ToUpper();

            SetToggle(_pauseMusic, s.MusicVolume > 0.01f, UITheme.Lime);
            SetToggle(_pauseSound, s.SfxVolume > 0.01f, UITheme.Lime);
            SetToggle(_pauseHaptics, s.HapticsEnabled, UITheme.AquaBtn);

            _musicSlider.SetValueWithoutNotify(s.MusicVolume);
            _sfxSlider.SetValueWithoutNotify(s.SfxVolume);
        }

        private static void SetToggle(Toggle t, bool on, ButtonStyle onStyle)
        {
            if (t == null) return;
            t.Button.ApplyStyle(on ? onStyle : UITheme.Disabled);
            t.Button.IconImage.color = on ? Color.white : UITheme.MutedBrown;
            t.Slash.enabled = !on;
        }

        // ---------------------------------------------------------------- lifecycle
        public void ShowPause()
        {
            _settingsRoot.SetActive(false);
            _roots.Blur.Show(() =>
            {
                if (GameManager.Instance.CurrentState != GameState.Paused) return;
                _pauseRoot.SetActive(true);
                RefreshToggles();
                UIAnim.PopIn(_pauseCard, 0.42f);
            });
        }

        public void ShowSettings(GameState returnState)
        {
            _returnState = returnState;
            _pauseRoot.SetActive(false);
            _roots.Blur.Show(() =>
            {
                if (GameManager.Instance.CurrentState != GameState.Settings) return;
                _settingsRoot.SetActive(true);
                RefreshToggles();
                UIAnim.PopIn(_settingsCard, 0.42f);
            });
        }

        private void Close()
        {
            GameManager.Instance.SetState(_returnState);
        }

        public void HideAll()
        {
            _pauseRoot.SetActive(false);
            _settingsRoot.SetActive(false);
        }
    }
}
