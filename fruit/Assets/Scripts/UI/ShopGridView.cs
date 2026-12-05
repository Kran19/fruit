using System.Collections.Generic;
using FruitSlash.Audio;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Blades and Themes shop: 2-column grid of cards with rarity frames (legendary shimmer),
    /// live previews, offline coin purchases with an unlock celebration, and a "try slice"
    /// strip so blades can be tested before buying.
    /// </summary>
    public class ShopGridView : MonoBehaviour
    {
        public enum Kind { Blades, Themes }

        private class CardRefs
        {
            public string Id;
            public RectTransform Root;
            public Image Frame;
            public Rarity Rarity;
            public JuicyButton Action;
            public RectTransform Shimmer;
        }

        private Kind _kind;
        private UIRoots _roots;
        private GameObject _root;
        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _walletText;
        private RectTransform _walletIcon;
        private RectTransform _wallet;
        private readonly List<CardRefs> _cards = new List<CardRefs>();

        // Try-slice sheet (blades only)
        private GameObject _sheet;
        private RectTransform _sheetPanel;
        private TextMeshProUGUI _sheetTitle;
        private TrySliceArea _tryArea;
        private JuicyButton _sheetAction;
        private BladeDefinitionSO _sheetBlade;

        public void Build(UIRoots roots, Kind kind)
        {
            _roots = roots;
            _kind = kind;
            var rt = UIStyleHelper.Stretch(roots.Safe, kind == Kind.Blades ? "BladeShop" : "ThemeShop");
            _root = rt.gameObject;

            var ribbon = UIStyleHelper.Ribbon(rt, "Header", kind == Kind.Blades ? "BLADES" : "THEMES",
                kind == Kind.Blades ? UITheme.NeonViolet : UITheme.Aqua, 560f);
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
            ribbon.anchoredPosition = new Vector2(-120f, -90f);

            _walletText = UIStyleHelper.Counter(rt, "Wallet", UIStyleHelper.UISprite("ic_coin"), "0", new Vector2(250f, 90f), out _wallet, out _walletIcon);
            _wallet.anchorMin = _wallet.anchorMax = new Vector2(1f, 1f);
            _wallet.anchoredPosition = new Vector2(-155f, -86f);

            var viewImg = UIStyleHelper.MakeImage(rt, "Viewport", null, new Color(1f, 1f, 1f, 0f), true);
            var viewport = viewImg.rectTransform;
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(0f, 190f);
            viewport.offsetMax = new Vector2(0f, -190f);
            viewport.gameObject.AddComponent<RectMask2D>();

            _content = UIStyleHelper.Rect(viewport, "Content");
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.offsetMin = _content.offsetMax = Vector2.zero;
            var grid = _content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(470f, 600f);
            grid.spacing = new Vector2(36f, 44f);
            grid.padding = new RectOffset(30, 30, 40, 60);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _content;
            _scroll.viewport = viewport;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.scrollSensitivity = 40f;

            if (kind == Kind.Blades)
            {
                var blades = GameDatabase.Instance.Blades;
                for (int i = 0; i < blades.Count; i++) _cards.Add(BuildBladeCard(blades[i], i));
                BuildTrySheet(roots);
            }
            else
            {
                var themes = GameDatabase.Instance.Backgrounds;
                for (int i = 0; i < themes.Count; i++) _cards.Add(BuildThemeCard(themes[i]));
            }

            _root.SetActive(false);
        }

        // ---------------------------------------------------------------- cards
        private CardRefs BuildCardShell(string id, string title, Rarity rarity, out RectTransform previewArea)
        {
            var holder = UIStyleHelper.Rect(_content, "Item_" + id);
            var card = UIStyleHelper.Card(holder, "Card", new Vector2(470f, 600f));
            UIStyleHelper.Fill(card);

            Color rc = UITheme.RarityColor(rarity);
            var frame = UIStyleHelper.MakeImage(card, "RarityFrame", UIStyleHelper.UISprite("frame_rarity"), rc, false, true);
            UIStyleHelper.Fill(frame.rectTransform, 10f);
            frame.pixelsPerUnitMultiplier = 1.4f;

            var preview = UIStyleHelper.MakeImage(card, "Preview", UIStyleHelper.Panel, Color.white, false, true);
            previewArea = preview.rectTransform;
            previewArea.anchorMin = new Vector2(0f, 1f);
            previewArea.anchorMax = new Vector2(1f, 1f);
            previewArea.pivot = new Vector2(0.5f, 1f);
            previewArea.offsetMin = new Vector2(30f, -330f);
            previewArea.offsetMax = new Vector2(-30f, -30f);

            var tag = UIStyleHelper.Card(card, "RarityTag", new Vector2(190f, 54f), rc, 4f, false, UITheme.InkBrown);
            tag.anchorMin = tag.anchorMax = new Vector2(0f, 1f);
            tag.anchoredPosition = new Vector2(120f, -26f);
            var tagText = UIStyleHelper.MakeText(tag, "Text", rarity.ToString().ToUpper(), 26, TextStyle.StickerSmall, Color.white);
            UIStyleHelper.Fill(tagText.rectTransform);

            var name = UIStyleHelper.MakeText(card, "Name", title.ToUpper(), 40, TextStyle.Display, UITheme.InkBrown, TextAlignmentOptions.Center, true);
            name.rectTransform.anchorMin = new Vector2(0f, 0f);
            name.rectTransform.anchorMax = new Vector2(1f, 0f);
            name.rectTransform.pivot = new Vector2(0.5f, 0f);
            name.rectTransform.sizeDelta = new Vector2(-40f, 56f);
            name.rectTransform.anchoredPosition = new Vector2(0f, 150f);

            RectTransform shimmer = null;
            if (rarity == Rarity.Legendary)
            {
                var mask = UIStyleHelper.Stretch(card, "ShimmerMask", 10f, 10f, 10f, 10f);
                mask.gameObject.AddComponent<RectMask2D>();
                var glint = UIStyleHelper.MakeImage(mask, "Shimmer", UIStyleHelper.UISprite("fx_glint"), new Color(1f, 0.95f, 0.6f, 0.55f));
                shimmer = glint.rectTransform;
                shimmer.sizeDelta = new Vector2(180f, 900f);
                shimmer.localRotation = Quaternion.Euler(0f, 0f, -24f);
            }

            var refs = new CardRefs { Id = id, Root = holder, Frame = frame, Rarity = rarity, Shimmer = shimmer };
            refs.Action = UIStyleHelper.MakeButton(card, "Action", "EQUIP", UITheme.Lime, new Vector2(380f, 110f), null, new ButtonOptions { FontSize = 40 });
            var art = (RectTransform)refs.Action.transform;
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0f);
            art.anchoredPosition = new Vector2(0f, 84f);
            return refs;
        }

        private CardRefs BuildBladeCard(BladeDefinitionSO blade, int index)
        {
            var refs = BuildCardShell(blade.Id, blade.DisplayName, blade.Rarity, out RectTransform preview);
            preview.GetComponent<Image>().color = Color.white;
            UIStyleHelper.AddGradient(preview.GetComponent<Image>(), UITheme.GrapeTop, UITheme.GrapeBottom);
            string[] fruits = { "watermelon", "orange", "kiwi", "dragonfruit", "pineapple" };
            BladePreviewWidget.Create(preview, blade, fruits[index % fruits.Length]);

            var tap = preview.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.targetGraphic = preview.GetComponent<Image>();
            preview.GetComponent<Image>().raycastTarget = true;
            tap.onClick.AddListener(() => OpenTrySheet(blade));

            var hint = UIStyleHelper.MakeText(preview, "Hint", "TAP TO TRY", 24, TextStyle.StickerSmall, Color.white);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, 26f);
            hint.rectTransform.sizeDelta = new Vector2(300f, 36f);

            refs.Action.Button.onClick.AddListener(() => OnBladeAction(blade, refs));
            return refs;
        }

        private CardRefs BuildThemeCard(BackgroundThemeSO theme)
        {
            var refs = BuildCardShell(theme.Id, theme.DisplayName, theme.Rarity, out RectTransform preview);
            preview.GetComponent<Image>().color = UITheme.InkBrown;
            var maskRt = UIStyleHelper.Stretch(preview, "Mask", 6f, 6f, 6f, 6f);
            maskRt.gameObject.AddComponent<RectMask2D>();
            var thumb = UIStyleHelper.MakeImage(maskRt, "Thumb", theme.GetSprite(), Color.white);
            UIStyleHelper.Fill(thumb.rectTransform);
            var fruit = UIStyleHelper.MakeImage(maskRt, "Fruit", UIStyleHelper.Fruit("watermelon"), Color.white, false, false, true);
            fruit.rectTransform.sizeDelta = new Vector2(130f, 130f);
            fruit.rectTransform.anchoredPosition = new Vector2(-90f, -30f);
            var fruit2 = UIStyleHelper.MakeImage(maskRt, "Fruit2", UIStyleHelper.Fruit("orange", "left"), Color.white, false, false, true);
            fruit2.rectTransform.sizeDelta = new Vector2(110f, 110f);
            fruit2.rectTransform.anchoredPosition = new Vector2(90f, 40f);
            fruit2.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 30f);

            refs.Action.Button.onClick.AddListener(() => OnThemeAction(theme, refs));
            return refs;
        }

        // ---------------------------------------------------------------- actions
        private void OnBladeAction(BladeDefinitionSO blade, CardRefs refs)
        {
            var save = SaveManager.Instance;
            if (save.IsBladeUnlocked(blade.Id))
            {
                save.SelectBlade(blade.Id);
                AudioManager.Instance?.PlayUi(UiSound.Pop);
            }
            else if (save.TryUnlockBlade(blade.Id, blade.Cost))
            {
                Celebrate(refs);
            }
            else
            {
                UIAnim.Shake(refs.Root, 14f, 0.3f);
                UIAnim.Punch(_wallet, 0.2f, 0.3f);
            }
            Refresh();
        }

        private void OnThemeAction(BackgroundThemeSO theme, CardRefs refs)
        {
            var save = SaveManager.Instance;
            if (save.IsBackgroundUnlocked(theme.Id))
            {
                save.SelectBackground(theme.Id);
                AudioManager.Instance?.PlayUi(UiSound.Pop);
            }
            else if (save.TryUnlockBackground(theme.Id, theme.Cost))
            {
                Celebrate(refs);
            }
            else
            {
                UIAnim.Shake(refs.Root, 14f, 0.3f);
                UIAnim.Punch(_wallet, 0.2f, 0.3f);
            }
            Refresh();
        }

        private void Celebrate(CardRefs refs)
        {
            AudioManager.Instance?.PlayUi(UiSound.Coin);
            AudioManager.Instance?.PlayReward();
            UIAnim.Punch(refs.Root, 0.22f, 0.4f);
            UIJuiceFX.Instance?.Sparkles(refs.Root, UITheme.RarityColor(refs.Rarity), 16, 180f);
            UIJuiceFX.Instance?.Confetti(24);
        }

        public void Refresh()
        {
            var save = SaveManager.Instance;
            _walletText.text = save.Data.Coins.ToString("N0");
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                bool unlocked, equipped;
                int cost;
                if (_kind == Kind.Blades)
                {
                    var b = GameDatabase.Instance.GetBladeById(c.Id);
                    unlocked = save.IsBladeUnlocked(c.Id);
                    equipped = save.Data.EquippedBladeId == c.Id;
                    cost = b.Cost;
                }
                else
                {
                    var t = GameDatabase.Instance.GetBackgroundById(c.Id);
                    unlocked = save.IsBackgroundUnlocked(c.Id);
                    equipped = save.Data.EquippedBackgroundId == c.Id;
                    cost = t.Cost;
                }
                ApplyActionState(c.Action, unlocked, equipped, cost, save.Data.Coins);
            }
            if (_sheetBlade != null && _sheet != null && _sheet.activeSelf) RefreshSheet();
        }

        private static void ApplyActionState(JuicyButton btn, bool unlocked, bool equipped, int cost, int coins)
        {
            if (equipped)
            {
                btn.ApplyStyle(UITheme.CreamBtn);
                btn.SetLabel("EQUIPPED");
                btn.Sound = UiSound.Pop;
            }
            else if (unlocked)
            {
                btn.ApplyStyle(UITheme.AquaBtn);
                btn.SetLabel("EQUIP");
                btn.Sound = UiSound.Pop;
            }
            else
            {
                btn.ApplyStyle(coins >= cost ? UITheme.Sun : UITheme.Disabled);
                btn.SetLabel($"{cost:N0}  COINS");
                btn.Sound = UiSound.Coin;
            }
        }

        // ---------------------------------------------------------------- try sheet
        private void BuildTrySheet(UIRoots roots)
        {
            var root = UIStyleHelper.Stretch(roots.OverlaySafe, "TrySliceSheet");
            _sheet = root.gameObject;
            var dim = UIStyleHelper.MakeImage(root, "Dim", null, UITheme.Scrim, true);
            var drt = dim.rectTransform;
            drt.anchorMin = new Vector2(-1f, -1f);
            drt.anchorMax = new Vector2(2f, 2f);
            drt.offsetMin = drt.offsetMax = Vector2.zero;
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(CloseTrySheet);

            _sheetPanel = UIStyleHelper.Card(root, "Panel", new Vector2(1000f, 760f));
            _sheetPanel.anchorMin = _sheetPanel.anchorMax = new Vector2(0.5f, 0f);
            _sheetPanel.pivot = new Vector2(0.5f, 0f);
            _sheetPanel.anchoredPosition = new Vector2(0f, 40f);

            _sheetTitle = UIStyleHelper.MakeText(_sheetPanel, "Title", "TRY IT", 52, TextStyle.Display, UITheme.InkBrown, TextAlignmentOptions.Center, true);
            _sheetTitle.rectTransform.anchorMin = _sheetTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _sheetTitle.rectTransform.anchoredPosition = new Vector2(0f, -60f);
            _sheetTitle.rectTransform.sizeDelta = new Vector2(760f, 70f);

            var hint = UIStyleHelper.MakeText(_sheetPanel, "Hint", "Swipe across the fruit to test this blade", 28, TextStyle.Body, UITheme.MutedBrown);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            hint.rectTransform.anchoredPosition = new Vector2(0f, -112f);
            hint.rectTransform.sizeDelta = new Vector2(800f, 40f);

            var areaImg = UIStyleHelper.MakeImage(_sheetPanel, "Area", UIStyleHelper.Panel, Color.white, true, true);
            var area = areaImg.rectTransform;
            area.anchorMin = area.anchorMax = new Vector2(0.5f, 1f);
            area.anchoredPosition = new Vector2(0f, -330f);
            area.sizeDelta = new Vector2(900f, 380f);
            UIStyleHelper.AddGradient(areaImg, UITheme.GrapeTop, UITheme.GrapeBottom);
            area.gameObject.AddComponent<RectMask2D>().padding = new Vector4(6f, 6f, 6f, 6f);
            _tryArea = TrySliceArea.Create(area);

            _sheetAction = UIStyleHelper.MakeButton(_sheetPanel, "Action", "EQUIP", UITheme.Lime, new Vector2(520f, 120f), () =>
            {
                if (_sheetBlade == null) return;
                int idx = _cards.FindIndex(c => c.Id == _sheetBlade.Id);
                if (idx >= 0) OnBladeAction(_sheetBlade, _cards[idx]);
            }, new ButtonOptions { Burst = true });
            var art = (RectTransform)_sheetAction.transform;
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0f);
            art.anchoredPosition = new Vector2(-90f, 100f);

            var close = UIStyleHelper.IconButton(_sheetPanel, "Close", UIStyleHelper.UISprite("ic_close"), UITheme.Berry, 110f, CloseTrySheet, UiSound.Back);
            var crt = (RectTransform)close.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0f);
            crt.anchoredPosition = new Vector2(280f, 104f);

            _sheet.SetActive(false);
        }

        private void OpenTrySheet(BladeDefinitionSO blade)
        {
            if (_sheet == null) return;
            _sheetBlade = blade;
            _sheet.SetActive(true);
            _sheetTitle.text = "TRY: " + blade.DisplayName.ToUpper();
            _tryArea.SetBlade(blade);
            RefreshSheet();
            AudioManager.Instance?.PlayUi(UiSound.Pop);
            UIAnim.MoveFrom(_sheetPanel, new Vector2(0f, -900f), 0.45f, 0f, t => UIAnim.OutBack(t, 1.2f));
        }

        private void RefreshSheet()
        {
            var save = SaveManager.Instance;
            ApplyActionState(_sheetAction, save.IsBladeUnlocked(_sheetBlade.Id), save.Data.EquippedBladeId == _sheetBlade.Id, _sheetBlade.Cost, save.Data.Coins);
        }

        private void CloseTrySheet()
        {
            if (_sheet == null || !_sheet.activeSelf) return;
            UIAnim.MoveTo(_sheetPanel, new Vector2(0f, -900f), 0.25f, UIAnim.InCubic, () =>
            {
                if (_sheet == null) return;
                _sheet.SetActive(false);
                _sheetPanel.anchoredPosition = new Vector2(0f, 40f);
            });
        }

        // ---------------------------------------------------------------- lifecycle
        public void Show()
        {
            _root.SetActive(true);
            Refresh();
            _scroll.verticalNormalizedPosition = 1f;
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = (RectTransform)_cards[i].Root.GetChild(0);
                UIAnim.PopIn(card, 0.45f, 0.04f + i * 0.06f);
            }
        }

        public void Hide()
        {
            _root.SetActive(false);
            if (_sheet != null) _sheet.SetActive(false);
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                if (c.Rarity != Rarity.Legendary) continue;
                float pulse = Mathf.Sin(t * 3f) * 0.5f + 0.5f;
                c.Frame.color = Color.Lerp(UITheme.RarityLegendary, new Color(1f, 0.97f, 0.7f), pulse * 0.6f);
                if (c.Shimmer != null && !UIAnim.ReducedMotion)
                {
                    float k = (t * 0.45f) % 1.4f;
                    c.Shimmer.anchoredPosition = new Vector2(Mathf.Lerp(-420f, 420f, k / 1.4f), 0f);
                }
            }
        }
    }
}
