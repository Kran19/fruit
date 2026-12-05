using FruitSlash.Audio;
using FruitSlash.Core;
using FruitSlash.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    public class PauseAndSettingsViews : MonoBehaviour
    {
        private GameObject _pauseRoot;
        private GameObject _settingsRoot;

        private Slider _musicSlider;
        private Text _musicValText;
        private Slider _sfxSlider;
        private Text _sfxValText;
        private Text _hapticsBtnLabel;
        private Image _hapticsBtnBg;
        private Text _reducedMotionBtnLabel;
        private Image _reducedMotionBtnBg;
        private Text _qualityBtnLabel;

        private GameState _returnStateFromSettings = GameState.MainMenu;

        public void Build(Transform parent)
        {
            BuildPauseMenu(parent);
            BuildSettingsMenu(parent);
        }

        private void BuildPauseMenu(Transform parent)
        {
            var overlay = UIStyleHelper.CreatePanel(parent, "PauseScreen", UITheme.OverlayScrim);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;
            _pauseRoot = overlay.gameObject;

            var card = UIStyleHelper.CreatePanel(overlay, "PauseCard", UITheme.CardSurface);
            card.sizeDelta = new Vector2(760f, 820f);

            var title = UIStyleHelper.CreateLabel(card, "Title", "PAUSED", 64, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            var trt = title.GetComponent<RectTransform>();
            trt.anchoredPosition = new Vector2(0f, 300f);
            trt.sizeDelta = new Vector2(600f, 90f);

            var resumeBtn = UIStyleHelper.CreateGlossyButton(card, "ResumeBtn", "RESUME", UITheme.FreshLime, UITheme.DeepNavy, 42,
                new Vector2(560f, 118f), () => GameManager.Instance.ResumeGame(), icon: UIStyleHelper.LoadIcon("play"));
            resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 140f);

            var restartBtn = UIStyleHelper.CreateGlossyButton(card, "RestartBtn", "RESTART", UITheme.JuicyOrange, Color.white, 38,
                new Vector2(560f, 112f), () => GameManager.Instance.RetryCurrentMode(), icon: UIStyleHelper.LoadIcon("retry"));
            restartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -6f);

            var settingsBtn = UIStyleHelper.CreateGlossyButton(card, "SettingsBtn", "SETTINGS", UITheme.CyberCyan, UITheme.DeepNavy, 38,
                new Vector2(560f, 112f), () =>
                {
                    _returnStateFromSettings = GameState.Paused;
                    GameManager.Instance.SetState(GameState.Settings);
                }, icon: UIStyleHelper.LoadIcon("settings"));
            settingsBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -152f);

            var homeBtn = UIStyleHelper.CreateGlossyButton(card, "HomeBtn", "MAIN MENU", UITheme.WatermelonRed, Color.white, 36,
                new Vector2(560f, 112f), () => GameManager.Instance.ReturnToMainMenu(), isBack: true, icon: UIStyleHelper.LoadIcon("home"));
            homeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -298f);

            _pauseRoot.SetActive(false);
        }

        private void BuildSettingsMenu(Transform parent)
        {
            var overlay = UIStyleHelper.CreatePanel(parent, "SettingsScreen", UITheme.OverlayScrim);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;
            _settingsRoot = overlay.gameObject;

            var card = UIStyleHelper.CreatePanel(overlay, "SettingsCard", UITheme.CardSurface);
            card.sizeDelta = new Vector2(860f, 1120f);

            var title = UIStyleHelper.CreateLabel(card, "Title", "SETTINGS", 58, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 455f);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 80f);

            // Music Volume Slider
            (_musicSlider, _musicValText) = CreateSliderRow(card, "MUSIC VOLUME", 300f, val =>
            {
                SaveManager.Instance.Data.Settings.MusicVolume = val;
                SaveManager.Instance.Save();
                _musicValText.text = $"{Mathf.RoundToInt(val * 100)}%";
                GameEvents.RaiseSettingsChanged();
            });

            // SFX Volume Slider
            (_sfxSlider, _sfxValText) = CreateSliderRow(card, "SFX VOLUME", 130f, val =>
            {
                SaveManager.Instance.Data.Settings.SfxVolume = val;
                SaveManager.Instance.Save();
                _sfxValText.text = $"{Mathf.RoundToInt(val * 100)}%";
                GameEvents.RaiseSettingsChanged();
            });

            // Haptic Feedback Toggle
            (_hapticsBtnBg, _hapticsBtnLabel) = CreateToggleRow(card, "HAPTIC FEEDBACK", -45f, () =>
            {
                var s = SaveManager.Instance.Data.Settings;
                s.HapticsEnabled = !s.HapticsEnabled;
                SaveManager.Instance.Save();
                GameEvents.RaiseSettingsChanged();
                RefreshSettingsUI();
            });

            // Reduced Motion Toggle
            (_reducedMotionBtnBg, _reducedMotionBtnLabel) = CreateToggleRow(card, "REDUCED MOTION", -190f, () =>
            {
                var s = SaveManager.Instance.Data.Settings;
                s.ReducedMotion = !s.ReducedMotion;
                SaveManager.Instance.Save();
                GameEvents.RaiseSettingsChanged();
                RefreshSettingsUI();
            });

            // Graphics Quality Cycle Button
            var (_, qualLbl) = CreateToggleRow(card, "GRAPHICS QUALITY", -335f, () =>
            {
                var s = SaveManager.Instance.Data.Settings;
                s.GraphicsQuality = (s.GraphicsQuality + 1) % 3;
                SaveManager.Instance.Save();
                GameEvents.RaiseSettingsChanged();
                RefreshSettingsUI();
            });
            _qualityBtnLabel = qualLbl;

            // Done / Back button
            var doneBtn = UIStyleHelper.CreateGlossyButton(card, "DoneBtn", "SAVE & BACK", UITheme.FreshLime, UITheme.DeepNavy, 38,
                new Vector2(460f, 112f), () => GameManager.Instance.SetState(_returnStateFromSettings), isBack: true);
            doneBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -475f);

            _settingsRoot.SetActive(false);
        }

        private (Slider, Text) CreateSliderRow(Transform parent, string label, float yPos, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var row = new GameObject("Row_" + label, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rt = row.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, yPos);
            rt.sizeDelta = new Vector2(740f, 120f);

            var lbl = UIStyleHelper.CreateLabel(rt, "Label", label, 30, UITheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, false, false);
            var lrt = lbl.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0f, 0.55f);
            lrt.anchorMax = new Vector2(0.75f, 1f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            var valTxt = UIStyleHelper.CreateLabel(rt, "Val", "100%", 30, UITheme.ElectricYellow, TextAnchor.MiddleRight, FontStyle.Bold, false, false);
            var vrt = valTxt.GetComponent<RectTransform>();
            vrt.anchorMin = new Vector2(0.75f, 0.55f);
            vrt.anchorMax = new Vector2(1f, 1f);
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;

            // Slider widget
            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(rt, false);
            var srt = sliderGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0.08f);
            srt.anchorMax = new Vector2(1f, 0.48f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            var bg = UIStyleHelper.CreatePanel(sliderGo.transform, "Background", UITheme.DeepNavy, UIStyleHelper.PillSprite);
            bg.anchorMin = new Vector2(0f, 0.25f);
            bg.anchorMax = new Vector2(1f, 0.75f);
            bg.offsetMin = Vector2.zero;
            bg.offsetMax = Vector2.zero;

            var fillArea = UIStyleHelper.CreateFullStretch(sliderGo.transform, "FillArea");
            var fill = UIStyleHelper.CreatePanel(fillArea, "Fill", UITheme.CyberCyan, UIStyleHelper.PillSprite);
            fill.anchorMin = new Vector2(0f, 0.25f);
            fill.anchorMax = new Vector2(1f, 0.75f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            var handleArea = UIStyleHelper.CreateFullStretch(sliderGo.transform, "HandleArea");
            var handle = UIStyleHelper.CreateImage(handleArea, "Handle", UIStyleHelper.CircleSprite, UITheme.ElectricYellow);
            var hrt = handle.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(54f, 54f);
            handle.raycastTarget = true;

            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fill;
            slider.handleRect = hrt;
            slider.targetGraphic = handle;
            slider.onValueChanged.AddListener(onChanged);

            return (slider, valTxt);
        }

        private (Image, Text) CreateToggleRow(Transform parent, string label, float yPos, System.Action onClick)
        {
            var row = UIStyleHelper.CreatePanel(parent, "Toggle_" + label, UITheme.CardSurfaceLight);
            row.anchoredPosition = new Vector2(0f, yPos);
            row.sizeDelta = new Vector2(740f, 112f);

            var lbl = UIStyleHelper.CreateLabel(row, "Label", label, 30, UITheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, false, false);
            var lrt = lbl.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(0.60f, 1f);
            lrt.offsetMin = new Vector2(28f, 0f);
            lrt.offsetMax = Vector2.zero;

            var btn = UIStyleHelper.CreateGlossyButton(row, "Btn", "ON", UITheme.FreshLime, UITheme.DeepNavy, 28,
                new Vector2(220f, 76f), onClick);
            var brt = btn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 0.5f);
            brt.anchorMax = new Vector2(1f, 0.5f);
            brt.anchoredPosition = new Vector2(-134f, 0f);

            return (btn.GetComponent<Image>(), btn.GetComponentInChildren<Text>());
        }

        public void ShowPause()
        {
            _pauseRoot.SetActive(true);
            _settingsRoot.SetActive(false);
        }

        public void ShowSettings(GameState returnState)
        {
            _returnStateFromSettings = returnState;
            _pauseRoot.SetActive(false);
            _settingsRoot.SetActive(true);
            RefreshSettingsUI();
        }

        public void HideAll()
        {
            _pauseRoot.SetActive(false);
            _settingsRoot.SetActive(false);
        }

        private void RefreshSettingsUI()
        {
            var s = SaveManager.Instance.Data.Settings;
            _musicSlider.SetValueWithoutNotify(s.MusicVolume);
            _musicValText.text = $"{Mathf.RoundToInt(s.MusicVolume * 100)}%";

            _sfxSlider.SetValueWithoutNotify(s.SfxVolume);
            _sfxValText.text = $"{Mathf.RoundToInt(s.SfxVolume * 100)}%";

            _hapticsBtnLabel.text = s.HapticsEnabled ? "ON" : "OFF";
            _hapticsBtnBg.color = s.HapticsEnabled ? UITheme.FreshLime : UITheme.Charcoal;
            _hapticsBtnLabel.color = s.HapticsEnabled ? UITheme.DeepNavy : UITheme.TextSecondary;

            _reducedMotionBtnLabel.text = s.ReducedMotion ? "ON" : "OFF";
            _reducedMotionBtnBg.color = s.ReducedMotion ? UITheme.CyberCyan : UITheme.Charcoal;
            _reducedMotionBtnLabel.color = s.ReducedMotion ? UITheme.DeepNavy : UITheme.TextSecondary;

            var q = (GraphicsQualityLevel)s.GraphicsQuality;
            _qualityBtnLabel.text = q.ToString().ToUpper();
            _qualityBtnLabel.color = UITheme.DeepNavy;
        }
    }
}
