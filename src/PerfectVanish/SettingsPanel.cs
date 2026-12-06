using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PerfectVanish
{
    /// <summary>
    /// In-game settings page, built with UGUI to sit on top of the game's own UI.
    /// Opened with MenuKey (default F5). All edits are written straight back to the cfg.
    /// </summary>
    internal class SettingsPanel : MonoBehaviour
    {
        public static SettingsPanel Instance;
        public static bool IsOpen => Instance != null && Instance._open;

        private const float PanelW = 960f;
        private const float PanelH = 940f;

        private GameObject _root;
        private GameObject _panel;
        private Font _font;
        private bool _open;
        private bool _rebind;
        private bool _rebindFireball;
        private bool _refreshing;

        private Toggle _enabled;
        private Button _scopeButton;
        private Text _scopeLabel;
        private Slider _cooldown;
        private Slider _window;
        private Slider _normalDuration;
        private Slider _normalSpeed;
        private Slider _perfectDuration;
        private Slider _perfectSpeed;
        private Slider _uses;
        private Button _keyButton;
        private Text _keyLabel;
        private Button _fireballKeyButton;
        private Text _fireballKeyLabel;
        private Button _musicButton;
        private Text _musicLabel;
        private Button _musicPlayButton;
        private Button _musicStopButton;
        private InputField _normalLine;
        private InputField _perfectLine;

        private Slider _fireballCooldown;
        private Slider _fireballRadius;
        private Slider _fireballStun;
        private Slider _fireballSpeed;
        private Button _fireballFxButton;
        private Text _fireballFxLabel;

        private Text _cooldownValue;
        private Text _windowValue;
        private Text _normalDurationValue;
        private Text _normalSpeedValue;
        private Text _perfectDurationValue;
        private Text _perfectSpeedValue;
        private Text _usesValue;
        private Text _fireballCooldownValue;
        private Text _fireballRadiusValue;
        private Text _fireballStunValue;
        private Text _fireballSpeedValue;

        public static void Ensure()
        {
            if (Instance != null) return;

            var go = new GameObject("PerfectVanishMenu", typeof(RectTransform));
            UnityEngine.Object.DontDestroyOnLoad(go);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            Instance = go.AddComponent<SettingsPanel>();
        }

        public static void Toggle()
        {
            Ensure();
            Instance.SetOpen(!Instance._open);
        }

        private void Awake()
        {
            EnsureEventSystem();
            _font = CreateFont();
            Build();
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static void EnsureEventSystem()
        {
            var current = EventSystem.current;
            if (current != null && current.isActiveAndEnabled) return;

            var go = new GameObject("PerfectVanishEventSystem");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        private static Font CreateFont()
        {
            Font font = null;
            try
            {
                font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "SimSun", "Arial" }, 20);
            }
            catch { }

            if (font == null)
            {
                try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            }
            if (font == null)
            {
                try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            }
            return font;
        }

        private void SetOpen(bool open)
        {
            _open = open;
            if (_root != null) _root.SetActive(open);
            _rebind = false;
            _rebindFireball = false;

            if (open)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
                Refresh();
            }
        }

        private void Update()
        {
            if (!_open) return;

            Cursor.visible = true;
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;

            if (_rebind || _rebindFireball)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    _rebind = false;
                    _rebindFireball = false;
                    RefreshKeyLabel();
                    RefreshFireballKeyLabel();
                    return;
                }

                foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
                {
                    if (key == KeyCode.None) continue;
                    int code = (int)key;
                    if (code >= (int)KeyCode.Mouse0 && code <= (int)KeyCode.Mouse6) continue;
                    if (!Input.GetKeyDown(key)) continue;

                    if (_rebindFireball)
                        ModConfig.FireballKey.Value = key;
                    else
                        ModConfig.ActivateKey.Value = key;

                    _rebind = false;
                    _rebindFireball = false;
                    RefreshKeyLabel();
                    RefreshFireballKeyLabel();
                    return;
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape)) SetOpen(false);
        }

        // ---------------------------------------------------------------- build

        private void Build()
        {
            var root = (RectTransform)transform;

            var holder = NewRect("Root", root);
            Stretch(holder);
            _root = holder.gameObject;

            var dim = NewRect("Dim", holder);
            Stretch(dim);
            AddImage(dim, new Color(0f, 0f, 0f, 0.55f));

            var panel = NewRect("Panel", holder);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(PanelW, PanelH);
            panel.anchoredPosition = Vector2.zero;
            AddImage(panel, new Color(0.075f, 0.09f, 0.13f, 0.97f));
            _panel = panel.gameObject;

            var header = NewRect("Header", panel);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 64f);
            header.anchoredPosition = Vector2.zero;
            AddImage(header, new Color(0.12f, 0.18f, 0.27f, 1f));

            var title = MakeText(header, "Title", "完美虚化 · 设置", 26, new Color(0.96f, 0.97f, 1f), TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, 26f, -16f, 500f, 34f);

            var hint = MakeText(header, "Hint", "F5 开关面板", 14, new Color(0.62f, 0.7f, 0.82f), TextAnchor.MiddleRight);
            SetRect(hint.rectTransform, PanelW - 260f, -18f, 230f, 30f);

            BuildEnabled(0);
            BuildCooldown(1);
            BuildKey(2);
            BuildWindow(3);
            BuildNormalDuration(4);
            BuildNormalSpeed(5);
            BuildPerfectDuration(6);
            BuildPerfectSpeed(7);
            BuildUses(8);
            BuildNormalLine(9);
            BuildPerfectLine(10);
            BuildFireballCooldown(11);
            BuildFireballRadius(12);
            BuildFireballStun(13);
            BuildFireballSpeed(14);
            BuildFireballKey(15);
            BuildMusic(16);

            var close = MakeButton(panel, "Close", "关闭", new Color(0.85f, 0.45f, 0.2f), () => SetOpen(false));
            SetRect((RectTransform)close.transform, PanelW - 160f, -(PanelH - 56f), 130f, 42f);

            var footer = MakeText(panel, "Footer", "改动会立即写入 BepInEx 配置；0 次 = 不限制完美次数。", 14,
                new Color(0.6f, 0.66f, 0.75f), TextAnchor.MiddleLeft);
            SetRect(footer.rectTransform, 26f, -(PanelH - 52f), 620f, 34f);
        }

        private RectTransform Row(int index)
        {
            var row = NewRect("Row" + index, _panel.transform);
            SetRect(row, 0f, -(78f + index * 46f), PanelW, 44f);
            return row;
        }

        private Text RowLabel(int index, string label)
        {
            var row = Row(index);
            var text = MakeText(row, "Label", label, 18, new Color(0.9f, 0.93f, 0.98f), TextAnchor.MiddleLeft);
            SetRect(text.rectTransform, 34f, 0f, 300f, 40f);
            return text;
        }

        private void BuildEnabled(int index)
        {
            RowLabel(index, "开启模组");
            _enabled = MakeToggle(_panel.transform, new Vector2(352f, -(78f + index * 46f) - 7f), value =>
            {
                if (_refreshing) return;
                ModConfig.Enabled.Value = value;
            });
        }

        private void BuildCooldown(int index)
        {
            RowLabel(index, "虚化 CD（秒）");
            _cooldown = MakeSlider(_panel.transform, index, 0f, 30f, ModConfig.Cooldown.Value, v =>
            {
                ModConfig.Cooldown.Value = Mathf.Round(v * 10f) / 10f;
                UpdateValue(_cooldownValue, ModConfig.Cooldown.Value.ToString("0.0") + " s");
            });
            _cooldownValue = MakeValueText(index, ModConfig.Cooldown.Value.ToString("0.0") + " s");
        }

        private void BuildKey(int index)
        {
            RowLabel(index, "触发按键");
            _keyButton = MakeButton(_panel.transform, "KeyButton", ModConfig.ActivateKey.Value.ToString(),
                new Color(0.16f, 0.22f, 0.33f), () =>
                {
                    _rebind = true;
                    _keyLabel.text = "按任意键…（Esc 取消）";
                });
            SetRect((RectTransform)_keyButton.transform, 352f, -(78f + index * 46f) - 4f, 300f, 38f);
            _keyLabel = _keyButton.GetComponentInChildren<Text>();
        }

        private void BuildWindow(int index)
        {
            RowLabel(index, "判定窗口（秒）");
            _window = MakeSlider(_panel.transform, index, 0.05f, 1f, ModConfig.PerfectWindow.Value, v =>
            {
                ModConfig.PerfectWindow.Value = Mathf.Round(v * 100f) / 100f;
                UpdateValue(_windowValue, ModConfig.PerfectWindow.Value.ToString("0.00") + " s");
            });
            _windowValue = MakeValueText(index, ModConfig.PerfectWindow.Value.ToString("0.00") + " s");
        }

        private void BuildNormalDuration(int index)
        {
            RowLabel(index, "普通虚化时长（秒）");
            _normalDuration = MakeSlider(_panel.transform, index, 0.2f, 5f, ModConfig.NormalDuration.Value, v =>
            {
                ModConfig.NormalDuration.Value = Mathf.Round(v * 10f) / 10f;
                UpdateValue(_normalDurationValue, ModConfig.NormalDuration.Value.ToString("0.0") + " s");
            });
            _normalDurationValue = MakeValueText(index, ModConfig.NormalDuration.Value.ToString("0.0") + " s");
        }

        private void BuildNormalSpeed(int index)
        {
            RowLabel(index, "普通加速倍率");
            _normalSpeed = MakeSlider(_panel.transform, index, 1f, 3f, ModConfig.NormalSpeedMultiplier.Value, v =>
            {
                ModConfig.NormalSpeedMultiplier.Value = Mathf.Round(v * 10f) / 10f;
                UpdateValue(_normalSpeedValue, "×" + ModConfig.NormalSpeedMultiplier.Value.ToString("0.0"));
            });
            _normalSpeedValue = MakeValueText(index, "×" + ModConfig.NormalSpeedMultiplier.Value.ToString("0.0"));
        }

        private void BuildPerfectDuration(int index)
        {
            RowLabel(index, "完美虚化时长（秒）");
            _perfectDuration = MakeSlider(_panel.transform, index, 0.5f, 10f, ModConfig.PerfectDuration.Value, v =>
            {
                ModConfig.PerfectDuration.Value = Mathf.Round(v * 10f) / 10f;
                UpdateValue(_perfectDurationValue, ModConfig.PerfectDuration.Value.ToString("0.0") + " s");
            });
            _perfectDurationValue = MakeValueText(index, ModConfig.PerfectDuration.Value.ToString("0.0") + " s");
        }

        private void BuildPerfectSpeed(int index)
        {
            RowLabel(index, "完美加速倍率");
            _perfectSpeed = MakeSlider(_panel.transform, index, 1f, 3f, ModConfig.PerfectSpeedMultiplier.Value, v =>
            {
                ModConfig.PerfectSpeedMultiplier.Value = Mathf.Round(v * 10f) / 10f;
                UpdateValue(_perfectSpeedValue, "×" + ModConfig.PerfectSpeedMultiplier.Value.ToString("0.0"));
            });
            _perfectSpeedValue = MakeValueText(index, "×" + ModConfig.PerfectSpeedMultiplier.Value.ToString("0.0"));
        }

        private void BuildUses(int index)
        {
            RowLabel(index, "单局完美次数（0=无限）");
            _uses = MakeSlider(_panel.transform, index, 0f, 10f, ModConfig.PerfectUsesPerRound.Value, v =>
            {
                int n = Mathf.RoundToInt(v);
                ModConfig.PerfectUsesPerRound.Value = n;
                Vanish.ResetRound();
                UpdateValue(_usesValue, n <= 0 ? "无限" : n.ToString());
            });
            _uses.wholeNumbers = true;
            _usesValue = MakeValueText(index, ModConfig.PerfectUsesPerRound.Value <= 0 ? "无限" : ModConfig.PerfectUsesPerRound.Value.ToString());
        }

        private void BuildNormalLine(int index)
        {
            RowLabel(index, "释放台词");
            _normalLine = MakeInput(_panel.transform, index, ModConfig.AnnounceFormatNormal.Value, v =>
            {
                ModConfig.AnnounceFormatNormal.Value = v;
                ModConfig.AnnounceNormal.Value = !string.IsNullOrEmpty(v);
            });
        }

        private void BuildPerfectLine(int index)
        {
            RowLabel(index, "触发台词");
            _perfectLine = MakeInput(_panel.transform, index, ModConfig.AnnounceFormatPerfect.Value, v =>
            {
                ModConfig.AnnounceFormatPerfect.Value = v;
                ModConfig.AnnouncePerfect.Value = !string.IsNullOrEmpty(v);
            });
        }

        private void BuildScope(int index)
        {
            RowLabel(index, "可虚化玩家");
            _scopeButton = MakeButton(_panel.transform, "Scope", ScopeText(), new Color(0.16f, 0.22f, 0.33f), () =>
            {
                ModConfig.Scope.Value = ModConfig.Scope.Value == ScopeMode.LocalPlayer
                    ? ScopeMode.Whitelist
                    : ScopeMode.LocalPlayer;
                RefreshScopeLabel();
            });
            SetRect((RectTransform)_scopeButton.transform, 352f, -(78f + index * 46f) - 4f, 360f, 38f);
            _scopeLabel = _scopeButton.GetComponentInChildren<Text>();
        }

        private void BuildFireballCooldown(int index)
        {
            RowLabel(index, "\u706B\u9041 CD\uFF08\u79D2\uFF09");
            _fireballCooldown = MakeSlider(_panel.transform, index, 0.5f, 30f, ModConfig.FireballCooldown.Value, v =>
            {
                ModConfig.FireballCooldown.Value = Mathf.Round(v * 10f) / 10f;
                UpdateValue(_fireballCooldownValue, ModConfig.FireballCooldown.Value.ToString("0.0") + " s");
            });
            _fireballCooldownValue = MakeValueText(index, ModConfig.FireballCooldown.Value.ToString("0.0") + " s");
        }

        private void BuildFireballRadius(int index)
        {
            RowLabel(index, "\u8303\u56F4\uFF08\u7C73\uFF09");
            _fireballRadius = MakeSlider(_panel.transform, index, 1f, 10f, ModConfig.FireballRadius.Value, v =>
            {
                ModConfig.FireballRadius.Value = Mathf.Round(v * 10f) / 10f;
                UpdateValue(_fireballRadiusValue, ModConfig.FireballRadius.Value.ToString("0.0") + " m");
            });
            _fireballRadiusValue = MakeValueText(index, ModConfig.FireballRadius.Value.ToString("0.0") + " m");
        }

        private void BuildFireballStun(int index)
        {
            RowLabel(index, "\u7729\u6655\u65F6\u957F\uFF08\u79D2\uFF09");
            _fireballStun = MakeSlider(_panel.transform, index, 0.5f, 10f, ModConfig.FireballStunDuration.Value, v =>
            {
                ModConfig.FireballStunDuration.Value = Mathf.Round(v * 10f) / 10f;
                UpdateValue(_fireballStunValue, ModConfig.FireballStunDuration.Value.ToString("0.0") + " s");
            });
            _fireballStunValue = MakeValueText(index, ModConfig.FireballStunDuration.Value.ToString("0.0") + " s");
        }

        private void BuildFireballSpeed(int index)
        {
            RowLabel(index, "\u98DE\u884C\u901F\u5EA6");
            _fireballSpeed = MakeSlider(_panel.transform, index, 5f, 50f, ModConfig.FireballSpeed.Value, v =>
            {
                ModConfig.FireballSpeed.Value = Mathf.Round(v);
                UpdateValue(_fireballSpeedValue, ModConfig.FireballSpeed.Value.ToString("0"));
            });
            _fireballSpeedValue = MakeValueText(index, ModConfig.FireballSpeed.Value.ToString("0"));
        }

        private void BuildFireballEffect(int index)
        {
            RowLabel(index, "\u706B\u9041\u7279\u6548\u7248\u672C");
            _fireballFxButton = MakeButton(_panel.transform, "FireballFx", FireballFxText(),
                new Color(0.16f, 0.22f, 0.33f), () =>
                {
                    var next = (FireballEffectVersion)(((int)ModConfig.FireballEffect.Value + 1) % 3);
                    ModConfig.FireballEffect.Value = next;
                    RefreshFireballFxLabel();
                });
            SetRect((RectTransform)_fireballFxButton.transform, 352f, -(78f + index * 46f) - 4f, 360f, 38f);
            _fireballFxLabel = _fireballFxButton.GetComponentInChildren<Text>();

            if (NetManager.Instance != null && !NetManager.Instance.IsHost())
                _fireballFxButton.interactable = false;
        }

        private void BuildFireballKey(int index)
        {
            RowLabel(index, "\u706B\u9041\u6309\u952E");
            _fireballKeyButton = MakeButton(_panel.transform, "FireballKey", ModConfig.FireballKey.Value.ToString(),
                new Color(0.16f, 0.22f, 0.33f), () =>
                {
                    _rebindFireball = true;
                    _fireballKeyLabel.text = "\u6309\u4EFB\u610F\u952E\u2026\uFF08Esc \u53D6\u6D88\uFF09";
                });
            SetRect((RectTransform)_fireballKeyButton.transform, 352f, -(78f + index * 46f) - 4f, 300f, 38f);
            _fireballKeyLabel = _fireballKeyButton.GetComponentInChildren<Text>();
        }

        private void BuildMusic(int index)
        {
            RowLabel(index, "\u6B4C\u66F2");
            _musicButton = MakeButton(_panel.transform, "Music", MusicPlayer.CurrentName,
                new Color(0.16f, 0.22f, 0.33f), () =>
                {
                    int next = (MusicPlayer.CurrentIndex + 1) % MusicPlayer.Names.Length;
                    ModConfig.MusicTrack.Value = next;
                    RefreshMusicLabel();
                });
            SetRect((RectTransform)_musicButton.transform, 352f, -(78f + index * 46f) - 4f, 200f, 38f);
            _musicLabel = _musicButton.GetComponentInChildren<Text>();

            _musicPlayButton = MakeButton(_panel.transform, "MusicPlay", "\u64AD\u653E",
                new Color(0.18f, 0.32f, 0.24f), () => MusicPlayer.Play(MusicPlayer.CurrentIndex));
            SetRect((RectTransform)_musicPlayButton.transform, 560f, -(78f + index * 46f) - 4f, 80f, 38f);

            _musicStopButton = MakeButton(_panel.transform, "MusicStop", "\u505C\u6B62",
                new Color(0.35f, 0.2f, 0.2f), MusicPlayer.Stop);
            SetRect((RectTransform)_musicStopButton.transform, 648f, -(78f + index * 46f) - 4f, 80f, 38f);
        }

        private void RefreshMusicLabel()
        {
            if (_musicLabel != null) _musicLabel.text = MusicPlayer.CurrentName;
        }
        private void RefreshFireballKeyLabel()
        {
            if (_fireballKeyLabel != null) _fireballKeyLabel.text = ModConfig.FireballKey.Value.ToString();
        }

        private static string FireballFxText()
        {
            switch (ModConfig.FireballEffect.Value)
            {
                case FireballEffectVersion.Native: return "\u539F\u7248\u7D20\u6750";
                case FireballEffectVersion.Unity: return "Unity \u7279\u6548";
                default: return "\u4E24\u8005\u90FD\u5F00";
            }
        }

        private void RefreshFireballFxLabel()
        {
            if (_fireballFxLabel != null) _fireballFxLabel.text = FireballFxText();
        }

        private static string ScopeText()
        {
            switch (ModConfig.Scope.Value)
            {
                case ScopeMode.AnyStudent: return "房间内所有玩家（仅配置）";
                case ScopeMode.Whitelist: return "白名单 SteamID";
                default: return "仅自己";
            }
        }

        private void RefreshScopeLabel()
        {
            if (_scopeLabel != null) _scopeLabel.text = ScopeText();
        }

        private Text MakeValueText(int index, string value)
        {
            var text = MakeText(_panel.transform, "Value" + index, value, 16, new Color(0.98f, 0.75f, 0.35f), TextAnchor.MiddleLeft);
            SetRect(text.rectTransform, 742f, -(78f + index * 46f), 180f, 40f);
            return text;
        }

        private static void UpdateValue(Text text, string value)
        {
            if (text != null) text.text = value;
        }

        // ---------------------------------------------------------------- refresh

        private void Refresh()
        {
            if (ModConfig.Enabled == null) return;
            _refreshing = true;
            try
            {
                _enabled.isOn = ModConfig.Enabled.Value;
                _cooldown.value = ModConfig.Cooldown.Value;
                _window.value = ModConfig.PerfectWindow.Value;
                _normalDuration.value = ModConfig.NormalDuration.Value;
                _normalSpeed.value = ModConfig.NormalSpeedMultiplier.Value;
                _perfectDuration.value = ModConfig.PerfectDuration.Value;
                _perfectSpeed.value = ModConfig.PerfectSpeedMultiplier.Value;
                _uses.value = ModConfig.PerfectUsesPerRound.Value;

                _cooldownValue.text = ModConfig.Cooldown.Value.ToString("0.0") + " s";
                _windowValue.text = ModConfig.PerfectWindow.Value.ToString("0.00") + " s";
                _normalDurationValue.text = ModConfig.NormalDuration.Value.ToString("0.0") + " s";
                _normalSpeedValue.text = "×" + ModConfig.NormalSpeedMultiplier.Value.ToString("0.0");
                _perfectDurationValue.text = ModConfig.PerfectDuration.Value.ToString("0.0") + " s";
                _perfectSpeedValue.text = "×" + ModConfig.PerfectSpeedMultiplier.Value.ToString("0.0");
                _usesValue.text = ModConfig.PerfectUsesPerRound.Value <= 0 ? "无限" : ModConfig.PerfectUsesPerRound.Value.ToString();

                _normalLine.SetTextWithoutNotify(ModConfig.AnnounceFormatNormal.Value ?? string.Empty);
                _perfectLine.SetTextWithoutNotify(ModConfig.AnnounceFormatPerfect.Value ?? string.Empty);
                RefreshKeyLabel();
                RefreshScopeLabel();
            }
            finally
            {
                _refreshing = false;
            }
        }

        private void RefreshKeyLabel()
        {
            if (_keyLabel == null) return;
            _keyLabel.text = ModConfig.ActivateKey.Value.ToString();
        }

        // ---------------------------------------------------------------- widgets

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = 5; // UI
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static Image AddImage(RectTransform rt, Color color)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private Text MakeText(Transform parent, string name, string content, int size, Color color, TextAnchor anchor)
        {
            var rt = NewRect(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.color = color;
            text.text = content;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Toggle MakeToggle(Transform parent, Vector2 pos, Action<bool> onChange)
        {
            var rt = NewRect("Toggle", parent);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(32f, 32f);

            var bg = AddImage(rt, new Color(0.17f, 0.2f, 0.27f, 1f));
            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = bg;

            var checkRt = NewRect("Check", rt);
            checkRt.anchorMin = checkRt.anchorMax = new Vector2(0.5f, 0.5f);
            checkRt.sizeDelta = new Vector2(20f, 20f);
            checkRt.anchoredPosition = Vector2.zero;
            var check = AddImage(checkRt, new Color(0.98f, 0.66f, 0.25f, 1f));

            toggle.graphic = check;
            toggle.onValueChanged.AddListener(v => { if (!_refreshing) onChange(v); });
            return toggle;
        }

        private Slider MakeSlider(Transform parent, int index, float min, float max, float value, Action<float> onChange)
        {
            var rt = NewRect("Slider" + index, parent);
            SetRect(rt, 352f, -(78f + index * 46f) - 4f, 370f, 36f);

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.direction = Slider.Direction.LeftToRight;

            var bgRt = NewRect("Background", rt);
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.sizeDelta = new Vector2(0f, 8f);
            bgRt.anchoredPosition = Vector2.zero;
            AddImage(bgRt, new Color(0.16f, 0.19f, 0.25f, 1f));

            var fillArea = NewRect("Fill Area", rt);
            fillArea.anchorMin = new Vector2(0f, 0f);
            fillArea.anchorMax = new Vector2(1f, 1f);
            fillArea.offsetMin = new Vector2(10f, 10f);
            fillArea.offsetMax = new Vector2(-10f, -10f);

            var fillRt = NewRect("Fill", fillArea);
            Stretch(fillRt);
            var fill = AddImage(fillRt, new Color(0.98f, 0.66f, 0.25f, 1f));

            var handleArea = NewRect("Handle Slide Area", rt);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);

            var handleRt = NewRect("Handle", handleArea);
            handleRt.sizeDelta = new Vector2(18f, 18f);
            var handle = AddImage(handleRt, new Color(0.96f, 0.97f, 1f, 1f));

            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle;
            slider.value = value;
            slider.onValueChanged.AddListener(v => { if (!_refreshing) onChange(v); });

            if (NetManager.Instance != null && !NetManager.Instance.IsHost())
                slider.interactable = false;

            return slider;
        }

        private Button MakeButton(Transform parent, string name, string label, Color color, Action onClick)
        {
            var rt = NewRect(name, parent);
            var image = AddImage(rt, color);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());

            var text = MakeText(rt, "Text", label, 17, new Color(1f, 0.97f, 0.92f), TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            return button;
        }

        private InputField MakeInput(Transform parent, int index, string value, Action<string> onEndEdit)
        {
            var rt = NewRect("Input" + index, parent);
            SetRect(rt, 352f, -(78f + index * 46f) - 3f, 560f, 38f);
            var bg = AddImage(rt, new Color(0.14f, 0.17f, 0.23f, 1f));

            var field = rt.gameObject.AddComponent<InputField>();

            var textRt = NewRect("Text", rt);
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(10f, 4f);
            textRt.offsetMax = new Vector2(-10f, -4f);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = 16;
            text.color = new Color(0.95f, 0.96f, 1f);
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;

            var phRt = NewRect("Placeholder", rt);
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.offsetMin = new Vector2(10f, 4f);
            phRt.offsetMax = new Vector2(-10f, -4f);
            var placeholder = phRt.gameObject.AddComponent<Text>();
            placeholder.font = _font;
            placeholder.fontSize = 16;
            placeholder.color = new Color(0.55f, 0.6f, 0.68f);
            placeholder.alignment = TextAnchor.MiddleLeft;
            placeholder.text = "{0} = 玩家名；留空则不广播";

            field.targetGraphic = bg;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.lineType = InputField.LineType.SingleLine;
            field.text = value ?? string.Empty;
            field.onEndEdit.AddListener(v => { if (!_refreshing) onEndEdit(v); });
            return field;
        }
    }
}
