using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CropConsumptionMonitor
{
    public class CropConsumptionUI : MonoBehaviour
    {
        private const int WindowId = 749218;
        private const float MinWindowWidth = 640f;
        private const float MinWindowHeight = 360f;
        private const float ResizeHandleSize = 18f;

        private static readonly KeyCode[] BindableKeys = BuildBindableKeys();
        private static CropConsumptionUI _activeInstance;

        private static KeyCode[] BuildBindableKeys()
        {
            var list = new List<KeyCode>();
            foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
            {
                if (key == KeyCode.None || key == KeyCode.Escape)
                    continue;
                // 排除鼠标按键与手柄按键
                if (key >= KeyCode.Mouse0)
                    continue;
                // 排除单独的修饰键（防止误锁死在 Shift/Ctrl/Alt 等）
                if (key == KeyCode.LeftShift || key == KeyCode.RightShift ||
                    key == KeyCode.LeftControl || key == KeyCode.RightControl ||
                    key == KeyCode.LeftAlt || key == KeyCode.RightAlt ||
                    key == KeyCode.LeftCommand || key == KeyCode.RightCommand ||
                    key == KeyCode.LeftApple || key == KeyCode.RightApple ||
                    key == KeyCode.LeftWindows || key == KeyCode.RightWindows ||
                    key == KeyCode.AltGr || key == KeyCode.CapsLock ||
                    key == KeyCode.Numlock || key == KeyCode.ScrollLock)
                    continue;

                list.Add(key);
            }
            return list.ToArray();
        }

        private bool _isVisible;
        private bool _useTheoreticalMode;
        private bool _showCropBreakdown;
        private bool _pointerCapturedByWindow;
        private bool _isBindingKey;
        private bool _isResizing;
        private Vector2 _resizeStartMouse;
        private Vector2 _resizeStartSize;

        private int _fontSize = 18;
        private int _styledFontSize = -1;
        private float _nextRefreshTime;

        private string _statusMessage;
        private bool _statusIsError;
        private float _statusExpireTime;

        private Rect _windowRect;
        private Vector2 _scrollPos = Vector2.zero;
        private WorldConsumptionSnapshot _snapshot;

        private Texture2D _outerBorderTex;
        private Texture2D _titleBarBgTex;
        private Texture2D _toolbarBgTex;
        private Texture2D _headerBarBgTex;
        private Texture2D _contentBgTex;
        private Texture2D _footerBarBgTex;
        private Texture2D _rowAltBgTex;
        private Texture2D _statusOkBgTex;
        private Texture2D _statusErrorBgTex;
        private Texture2D _buttonBgTex;
        private Texture2D _buttonHoverBgTex;
        private Texture2D _buttonActiveBgTex;
        private Texture2D _bindingButtonBgTex;
        private Texture2D _bindingButtonHoverBgTex;
        private Texture2D _scrollTrackTex;
        private Texture2D _scrollThumbTex;
        private Texture2D _scrollThumbHoverTex;
        private Texture2D _resizeGripTex;
        private Texture2D _resizeGripHoverTex;

        private GUIStyle _windowStyle;
        private GUIStyle _titleBarStyle;
        private GUIStyle _titleLabelStyle;
        private GUIStyle _closeButtonStyle;
        private GUIStyle _toolbarStyle;
        private GUIStyle _toolbarHintStyle;
        private GUIStyle _headerBarStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _headerRightStyle;
        private GUIStyle _contentAreaStyle;
        private GUIStyle _footerBarStyle;
        private GUIStyle _footerHintStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _bindingButtonStyle;
        private GUIStyle _scrollTrackStyle;
        private GUIStyle _scrollThumbStyle;
        private GUIStyle _scrollEmptyBtnStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _cellStyle;
        private GUIStyle _nameCellStyle;
        private GUIStyle _wrapCellStyle;
        private GUIStyle _rightCellStyle;
        private GUIStyle _warnCellStyle;
        private GUIStyle _criticalCellStyle;
        private GUIStyle _mutedStyle;
        private GUIStyle _statusOkStyle;
        private GUIStyle _statusErrorStyle;
        private GUIStyle _rowNormalStyle;
        private GUIStyle _rowAltStyle;

        /// <summary>
        /// 当前鼠标位于统计面板内或正在拖拽窗口/缩放手柄时返回 true，供 Harmony 补丁拦截底层游戏点击、滚轮缩放与悬停提示。
        /// </summary>
        public static bool ShouldBlockPointer
        {
            get
            {
                var inst = _activeInstance;
                if (inst == null || !inst._isVisible)
                    return false;

                return inst._pointerCapturedByWindow || inst.IsMouseOverWindowInternal();
            }
        }

        /// <summary>
        /// 当前是否正在监听新快捷键，供 Harmony 补丁避免绑定期间触发游戏快捷键。
        /// </summary>
        public static bool IsBindingKey
        {
            get
            {
                var inst = _activeInstance;
                return inst != null && inst._isVisible && inst._isBindingKey;
            }
        }

        private bool IsMouseOverWindowInternal()
        {
            Vector2 guiMousePos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            return _windowRect.Contains(guiMousePos);
        }

        private void Awake()
        {
            _activeInstance = this;
            var cfg = ConfigManager.Config;
            _useTheoreticalMode = cfg.IncludeWiltingInDefaultView;
            _showCropBreakdown = cfg.ShowCropBreakdownByDefault;
            _fontSize = Mathf.Clamp(cfg.FontSize, 10, 36);
            _windowRect = new Rect(cfg.WindowX, cfg.WindowY, cfg.WindowWidth, cfg.WindowHeight);
        }

        private void OnDestroy()
        {
            if (_activeInstance == this)
                _activeInstance = null;

            _pointerCapturedByWindow = false;
            _isBindingKey = false;
            _isResizing = false;

            DestroyTex(ref _outerBorderTex);
            DestroyTex(ref _titleBarBgTex);
            DestroyTex(ref _toolbarBgTex);
            DestroyTex(ref _headerBarBgTex);
            DestroyTex(ref _contentBgTex);
            DestroyTex(ref _footerBarBgTex);
            DestroyTex(ref _rowAltBgTex);
            DestroyTex(ref _statusOkBgTex);
            DestroyTex(ref _statusErrorBgTex);
            DestroyTex(ref _buttonBgTex);
            DestroyTex(ref _buttonHoverBgTex);
            DestroyTex(ref _buttonActiveBgTex);
            DestroyTex(ref _bindingButtonBgTex);
            DestroyTex(ref _bindingButtonHoverBgTex);
            DestroyTex(ref _scrollTrackTex);
            DestroyTex(ref _scrollThumbTex);
            DestroyTex(ref _scrollThumbHoverTex);
            DestroyTex(ref _resizeGripTex);
            DestroyTex(ref _resizeGripHoverTex);
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex != null)
            {
                Destroy(tex);
                tex = null;
            }
        }

        private static Texture2D MakeSolidTex(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeBorderedTex(Color fill, Color border, int size = 5)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    tex.SetPixel(x, y, isBorder ? border : fill);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeResizeGripTex(int size, Color lineColor)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dist = (size - 1 - x) + y;
                    bool onLine = (dist >= 2 && dist <= 3) || (dist >= 6 && dist <= 7) || (dist >= 10 && dist <= 11);
                    bool inCorner = x >= 2 && y <= size - 3 && (x + (size - 1 - y)) >= size;
                    tex.SetPixel(x, y, (onLine && inCorner) ? lineColor : clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private void SetStatus(string message, bool isError = false, float durationSeconds = 5f)
        {
            _statusMessage = message;
            _statusIsError = isError;
            _statusExpireTime = Time.unscaledTime + durationSeconds;
        }

        private void Update()
        {
            // 绑定快捷键时最优先拦截按键，避免刚绑完键就立刻关闭窗口
            if (_isVisible && _isBindingKey)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    _isBindingKey = false;
                    SetStatus("已取消绑定快捷键。");
                    return;
                }

                for (int i = 0; i < BindableKeys.Length; i++)
                {
                    KeyCode key = BindableKeys[i];
                    if (Input.GetKeyDown(key))
                    {
                        _isBindingKey = false;
                        if (ConfigManager.SetToggleKey(key, out string err))
                        {
                            if (key == KeyCode.F9)
                                SetStatus("快捷键已绑定为 F9 并自动保存（提示：F9 为 CustomizeMovespeedOnTile 默认热键，若同时安装请注意冲突）。", durationSeconds: 7f);
                            else
                                SetStatus($"快捷键已绑定为 {key} 并自动保存。");
                        }
                        else
                        {
                            SetStatus($"快捷键已切换为 {key}，但写入配置失败：{err}", isError: true);
                        }
                        return;
                    }
                }
                return;
            }

            if (Input.GetKeyDown(ConfigManager.ToggleKeyCode))
            {
                _isVisible = !_isVisible;
                if (_isVisible)
                {
                    RefreshNow();
                }
                else
                {
                    _pointerCapturedByWindow = false;
                    _isBindingKey = false;
                    _isResizing = false;
                }
            }

            if (!_isVisible)
            {
                _pointerCapturedByWindow = false;
                _isBindingKey = false;
                _isResizing = false;
                return;
            }

            // 拖拽右下角缩放窗口：使用屏幕坐标计算增量，避免窗口变化导致局部坐标抖动
            if (_isResizing)
            {
                if (Input.GetMouseButton(0))
                {
                    Vector2 guiMousePos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                    Vector2 delta = guiMousePos - _resizeStartMouse;
                    float maxW = Mathf.Max(MinWindowWidth, Screen.width - _windowRect.x - 10f);
                    float maxH = Mathf.Max(MinWindowHeight, Screen.height - _windowRect.y - 10f);
                    _windowRect.width = Mathf.Clamp(_resizeStartSize.x + delta.x, MinWindowWidth, maxW);
                    _windowRect.height = Mathf.Clamp(_resizeStartSize.y + delta.y, MinWindowHeight, maxH);
                    _pointerCapturedByWindow = true;
                }
                else
                {
                    FinishResizing();
                }
            }

            bool anyMouseDown = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
            bool anyMouseHeld = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);

            if (anyMouseDown)
            {
                if (IsMouseOverWindowInternal())
                {
                    _pointerCapturedByWindow = true;
                }
                else if (_isBindingKey)
                {
                    _isBindingKey = false;
                }
            }

            if (!anyMouseHeld && !_isResizing)
            {
                _pointerCapturedByWindow = false;
            }

            if (Time.unscaledTime >= _nextRefreshTime)
            {
                RefreshNow();
            }
        }

        private void FinishResizing()
        {
            _isResizing = false;
            bool changed = Mathf.Abs(_windowRect.width - _resizeStartSize.x) >= 1f ||
                           Mathf.Abs(_windowRect.height - _resizeStartSize.y) >= 1f;
            if (!changed)
                return;

            ConfigManager.Config.WindowWidth = Mathf.Round(_windowRect.width);
            ConfigManager.Config.WindowHeight = Mathf.Round(_windowRect.height);
            if (!ConfigManager.SaveUiPreferences(out string err))
            {
                SetStatus($"窗口尺寸自动保存失败：{err}", isError: true);
            }
        }

        private void CloseWindow()
        {
            _isVisible = false;
            _pointerCapturedByWindow = false;
            _isBindingKey = false;
            _isResizing = false;
        }

        private void RefreshNow()
        {
            _snapshot = CropConsumptionTracker.CaptureActiveWorldSnapshot();
            _nextRefreshTime = Time.unscaledTime + ConfigManager.Config.RefreshIntervalSeconds;
        }

        private void EnsureStyles()
        {
            if (_styledFontSize == _fontSize && _windowStyle != null)
                return;

            // 原版《缺氧》每日报告（P2）配色方案
            Color outerBorder = new Color(0.13f, 0.14f, 0.17f, 1f);        // #21242B
            Color plumHeader = new Color(0.49f, 0.24f, 0.35f, 1f);         // #7D3D5A
            Color charcoalToolbar = new Color(0.25f, 0.26f, 0.28f, 1f);    // #404248
            Color coolGrayHeader = new Color(0.54f, 0.56f, 0.60f, 1f);     // #8A8F99
            Color pureWhite = new Color(1.0f, 1.0f, 1.0f, 1f);             // #FFFFFF
            Color rowAltLight = new Color(0.953f, 0.961f, 0.973f, 1f);     // #F3F5F8
            Color footerGray = new Color(0.549f, 0.565f, 0.60f, 1f);       // #8C9099
            Color inkBlack = new Color(0.118f, 0.125f, 0.149f, 1f);        // #1E2026
            Color inkMuted = new Color(0.36f, 0.385f, 0.44f, 1f);          // #5C6270

            Color btnFill = new Color(0.243f, 0.271f, 0.337f, 1f);         // #3E4556
            Color btnHover = new Color(0.314f, 0.345f, 0.424f, 1f);        // #50586C
            Color btnActive = new Color(0.188f, 0.212f, 0.267f, 1f);       // #303644
            Color btnBorder = new Color(0.106f, 0.118f, 0.149f, 1f);       // #1B1E26

            if (_outerBorderTex == null)
                _outerBorderTex = MakeBorderedTex(pureWhite, outerBorder);
            if (_titleBarBgTex == null)
                _titleBarBgTex = MakeSolidTex(plumHeader);
            if (_toolbarBgTex == null)
                _toolbarBgTex = MakeSolidTex(charcoalToolbar);
            if (_headerBarBgTex == null)
                _headerBarBgTex = MakeSolidTex(coolGrayHeader);
            if (_contentBgTex == null)
                _contentBgTex = MakeSolidTex(pureWhite);
            if (_footerBarBgTex == null)
                _footerBarBgTex = MakeSolidTex(footerGray);
            if (_rowAltBgTex == null)
                _rowAltBgTex = MakeSolidTex(rowAltLight);
            if (_statusOkBgTex == null)
                _statusOkBgTex = MakeSolidTex(new Color(0.90f, 0.96f, 0.92f, 1f));
            if (_statusErrorBgTex == null)
                _statusErrorBgTex = MakeSolidTex(new Color(0.99f, 0.92f, 0.92f, 1f));

            if (_buttonBgTex == null)
                _buttonBgTex = MakeBorderedTex(btnFill, btnBorder);
            if (_buttonHoverBgTex == null)
                _buttonHoverBgTex = MakeBorderedTex(btnHover, btnBorder);
            if (_buttonActiveBgTex == null)
                _buttonActiveBgTex = MakeBorderedTex(btnActive, btnBorder);

            if (_bindingButtonBgTex == null)
                _bindingButtonBgTex = MakeBorderedTex(new Color(0.68f, 0.44f, 0.12f, 1f), btnBorder);
            if (_bindingButtonHoverBgTex == null)
                _bindingButtonHoverBgTex = MakeBorderedTex(new Color(0.79f, 0.54f, 0.16f, 1f), btnBorder);

            if (_scrollTrackTex == null)
                _scrollTrackTex = MakeSolidTex(new Color(0.15f, 0.16f, 0.18f, 1f));
            if (_scrollThumbTex == null)
                _scrollThumbTex = MakeBorderedTex(new Color(0.42f, 0.44f, 0.48f, 1f), new Color(0.12f, 0.13f, 0.15f, 1f));
            if (_scrollThumbHoverTex == null)
                _scrollThumbHoverTex = MakeBorderedTex(new Color(0.56f, 0.58f, 0.63f, 1f), new Color(0.12f, 0.13f, 0.15f, 1f));

            if (_resizeGripTex == null)
                _resizeGripTex = MakeResizeGripTex(18, new Color(0.18f, 0.20f, 0.24f, 0.85f));
            if (_resizeGripHoverTex == null)
                _resizeGripHoverTex = MakeResizeGripTex(18, pureWhite);

            int titleFont = _fontSize + 2;
            int headerFont = _fontSize;
            int sectionFont = _fontSize + 1;
            int mutedFont = Mathf.Max(10, _fontSize - 3);
            RectOffset onePx = new RectOffset(1, 1, 1, 1);

            // 外框容器（1px 深色实线描边，无默认居中标题）
            _windowStyle = new GUIStyle
            {
                border = onePx,
                padding = new RectOffset(1, 1, 1, 1),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _windowStyle.normal.background = _outerBorderTex;
            _windowStyle.onNormal.background = _outerBorderTex;
            _windowStyle.hover.background = _outerBorderTex;
            _windowStyle.onHover.background = _outerBorderTex;
            _windowStyle.active.background = _outerBorderTex;
            _windowStyle.onActive.background = _outerBorderTex;
            _windowStyle.focused.background = _outerBorderTex;
            _windowStyle.onFocused.background = _outerBorderTex;

            // Band 1：梅紫红标题栏
            _titleBarStyle = new GUIStyle
            {
                padding = new RectOffset(12, 6, 5, 5),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _titleBarStyle.normal.background = _titleBarBgTex;

            _titleLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = titleFont,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 6, 0, 0)
            };
            _titleLabelStyle.normal.textColor = pureWhite;

            // 扁平深蓝灰 1px 描边按钮
            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.Max(11, _fontSize - 1),
                fontStyle = FontStyle.Bold,
                border = onePx,
                padding = new RectOffset(8, 8, 4, 4),
                margin = new RectOffset(3, 3, 2, 2),
                alignment = TextAnchor.MiddleCenter
            };
            _buttonStyle.normal.background = _buttonBgTex;
            _buttonStyle.hover.background = _buttonHoverBgTex;
            _buttonStyle.active.background = _buttonActiveBgTex;
            _buttonStyle.focused.background = _buttonBgTex;
            _buttonStyle.normal.textColor = pureWhite;
            _buttonStyle.hover.textColor = pureWhite;
            _buttonStyle.active.textColor = pureWhite;
            _buttonStyle.focused.textColor = pureWhite;

            _closeButtonStyle = new GUIStyle(_buttonStyle)
            {
                fontSize = _fontSize + 1,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(2, 0, 0, 0)
            };

            _bindingButtonStyle = new GUIStyle(_buttonStyle);
            _bindingButtonStyle.normal.background = _bindingButtonBgTex;
            _bindingButtonStyle.hover.background = _bindingButtonHoverBgTex;
            _bindingButtonStyle.active.background = _bindingButtonHoverBgTex;
            _bindingButtonStyle.focused.background = _bindingButtonBgTex;

            // Band 2：深石墨灰工具栏
            _toolbarStyle = new GUIStyle
            {
                padding = new RectOffset(10, 10, 6, 5),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _toolbarStyle.normal.background = _toolbarBgTex;

            _toolbarHintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = mutedFont,
                wordWrap = true,
                padding = new RectOffset(2, 2, 2, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _toolbarHintStyle.normal.textColor = new Color(0.80f, 0.82f, 0.86f, 1f);

            // Band 3：冷中灰表头栏
            _headerBarStyle = new GUIStyle
            {
                padding = new RectOffset(10, 26, 4, 4),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _headerBarStyle.normal.background = _headerBarBgTex;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = headerFont,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                margin = new RectOffset(3, 3, 0, 0)
            };
            _headerStyle.normal.textColor = pureWhite;

            _headerRightStyle = new GUIStyle(_headerStyle)
            {
                alignment = TextAnchor.MiddleRight
            };

            // Band 4：纯白内容区
            _contentAreaStyle = new GUIStyle
            {
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _contentAreaStyle.normal.background = _contentBgTex;

            // Band 5：冷中灰底栏
            _footerBarStyle = new GUIStyle
            {
                padding = new RectOffset(10, 10, 7, 7),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _footerBarStyle.normal.background = _footerBarBgTex;

            _footerHintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = mutedFont,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                padding = new RectOffset(2, 6, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _footerHintStyle.normal.textColor = pureWhite;

            // 贴合 P2 的无箭头细长滚动条（显式命名匹配 Unity IMGUI ScrollView 的子样式查找规则）
            _scrollTrackStyle = new GUIStyle
            {
                name = "verticalscrollbar",
                fixedWidth = 12f,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _scrollTrackStyle.normal.background = _scrollTrackTex;

            _scrollThumbStyle = new GUIStyle
            {
                name = "verticalscrollbarthumb",
                fixedWidth = 12f,
                border = onePx,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };
            _scrollThumbStyle.normal.background = _scrollThumbTex;
            _scrollThumbStyle.hover.background = _scrollThumbHoverTex;
            _scrollThumbStyle.active.background = _scrollThumbHoverTex;

            _scrollEmptyBtnStyle = new GUIStyle
            {
                fixedWidth = 0f,
                fixedHeight = 0f,
                margin = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0)
            };

            _sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = sectionFont,
                padding = new RectOffset(10, 10, 8, 3),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _sectionStyle.normal.textColor = new Color(0.42f, 0.18f, 0.29f, 1f); // 深梅紫分组标题

            _cellStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = _fontSize,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                margin = new RectOffset(3, 3, 1, 1)
            };
            _cellStyle.normal.textColor = inkBlack;

            _nameCellStyle = new GUIStyle(_cellStyle)
            {
                clipping = TextClipping.Clip
            };

            _wrapCellStyle = new GUIStyle(_cellStyle)
            {
                wordWrap = true,
                padding = new RectOffset(0, 6, 1, 1)
            };

            _rightCellStyle = new GUIStyle(_cellStyle)
            {
                alignment = TextAnchor.MiddleRight
            };

            // 白底高对比预警色
            _warnCellStyle = new GUIStyle(_rightCellStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _warnCellStyle.normal.textColor = new Color(0.70f, 0.38f, 0.00f, 1f); // 深琥珀

            _criticalCellStyle = new GUIStyle(_rightCellStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _criticalCellStyle.normal.textColor = new Color(0.76f, 0.13f, 0.13f, 1f); // 绯红

            _mutedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = mutedFont,
                wordWrap = true,
                padding = new RectOffset(10, 10, 4, 4)
            };
            _mutedStyle.normal.textColor = inkMuted;

            _statusOkStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = Mathf.Max(11, _fontSize - 1),
                wordWrap = true,
                padding = new RectOffset(10, 10, 4, 4),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _statusOkStyle.normal.background = _statusOkBgTex;
            _statusOkStyle.normal.textColor = new Color(0.09f, 0.42f, 0.22f, 1f);

            _statusErrorStyle = new GUIStyle(_statusOkStyle);
            _statusErrorStyle.normal.background = _statusErrorBgTex;
            _statusErrorStyle.normal.textColor = new Color(0.70f, 0.14f, 0.14f, 1f);

            _rowNormalStyle = new GUIStyle
            {
                padding = new RectOffset(10, 10, 4, 4),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _rowNormalStyle.normal.background = _contentBgTex;

            _rowAltStyle = new GUIStyle
            {
                padding = new RectOffset(10, 10, 4, 4),
                margin = new RectOffset(0, 0, 0, 0)
            };
            _rowAltStyle.normal.background = _rowAltBgTex;

            _styledFontSize = _fontSize;
        }

        private void OnGUI()
        {
            if (!_isVisible)
                return;

            EnsureStyles();

            // 限制窗口不超出屏幕范围
            _windowRect.width = Mathf.Clamp(_windowRect.width, MinWindowWidth, Mathf.Max(MinWindowWidth, Screen.width - 20f));
            _windowRect.height = Mathf.Clamp(_windowRect.height, MinWindowHeight, Mathf.Max(MinWindowHeight, Screen.height - 20f));
            _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, Screen.width - 120f));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, Screen.height - 60f));

            _windowRect = GUI.Window(WindowId, _windowRect, DrawWindow, string.Empty, _windowStyle);
        }

        private void DrawWindow(int id)
        {
            float scale = _fontSize / 14f;
            float closeBtnSize = Mathf.Max(26f, _fontSize * 1.65f);
            float titleBarHeight = closeBtnSize + 10f;

            // Band 1：原版风格梅紫红标题栏（左对齐白字 + 右上角方形带框 X）
            string title = _snapshot != null
                ? $"Crop Consumption Monitor  |  {_snapshot.WorldName}  [{ConfigManager.ToggleKeyCode} 开关]"
                : $"Crop Consumption Monitor  [{ConfigManager.ToggleKeyCode} 开关]";
            GUILayout.BeginHorizontal(_titleBarStyle, GUILayout.Height(titleBarHeight));
            GUILayout.Label(title, _titleLabelStyle, GUILayout.Height(closeBtnSize));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("×", _closeButtonStyle, GUILayout.Width(closeBtnSize), GUILayout.Height(closeBtnSize)))
            {
                CloseWindow();
            }
            GUILayout.EndHorizontal();

            // Band 2：深石墨灰工具栏
            GUILayout.BeginVertical(_toolbarStyle);
            GUILayout.BeginHorizontal();

            string modeLabel = _useTheoreticalMode ? "剩余周期：理论满载" : "剩余周期：当前实耗";
            if (GUILayout.Button(modeLabel, _buttonStyle, GUILayout.Width(158f * scale)))
            {
                _useTheoreticalMode = !_useTheoreticalMode;
            }

            string breakdownLabel = _showCropBreakdown ? "隐藏作物细分" : "展开作物细分";
            if (GUILayout.Button(breakdownLabel, _buttonStyle, GUILayout.Width(112f * scale)))
            {
                _showCropBreakdown = !_showCropBreakdown;
            }

            if (GUILayout.Button("立即刷新", _buttonStyle, GUILayout.Width(80f * scale)))
            {
                RefreshNow();
            }

            GUILayout.Space(6f);

            if (GUILayout.Button("A-", _buttonStyle, GUILayout.Width(34f * scale)))
            {
                _fontSize = Mathf.Clamp(_fontSize - 2, 10, 36);
            }
            if (GUILayout.Button("A+", _buttonStyle, GUILayout.Width(34f * scale)))
            {
                _fontSize = Mathf.Clamp(_fontSize + 2, 10, 36);
            }

            GUILayout.Space(6f);

            string hotkeyLabel = _isBindingKey
                ? "请按键...(Esc取消)"
                : $"热键: {ConfigManager.ToggleKeyCode}";
            GUIStyle hotkeyStyle = _isBindingKey ? _bindingButtonStyle : _buttonStyle;
            float hotkeyWidth = _isBindingKey ? 156f * scale : 96f * scale;
            if (GUILayout.Button(hotkeyLabel, hotkeyStyle, GUILayout.Width(hotkeyWidth)))
            {
                _isBindingKey = !_isBindingKey;
                if (_isBindingKey)
                    SetStatus("请按下要绑定的键盘按键（按 Esc 取消）...", durationSeconds: 10f);
                else
                    SetStatus("已取消绑定快捷键。");
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            if (_snapshot != null)
            {
                string invScope = ConfigManager.Config.IncludeUnreachableInventory ? "全部已发现库存" : "仅可达库存";
                GUILayout.Label(
                    $"驯化作物总数：{_snapshot.TotalDomesticatedPlants} 株（活跃：{_snapshot.ActiveDomesticatedPlants} 株）  |  库存口径：{invScope}  |  字号：{_fontSize}  |  刷新于 {_snapshot.UpdatedAt:HH:mm:ss}",
                    _toolbarHintStyle);
            }
            GUILayout.EndVertical();

            // 动态列宽：外框(2) + 细滚动条预留(16) + 行内 padding(20) + 控件外边距/间距(36)
            float colTheory = 116f * scale;
            float colActual = 116f * scale;
            float colInv = 96f * scale;
            float colCycles = 100f * scale;
            float fixedColsWidth = colTheory + colActual + colInv + colCycles + 36f;
            float availableWidth = _windowRect.width - 2f - 16f - 20f;
            float colName = Mathf.Max(140f * scale, availableWidth - fixedColsWidth);

            // Band 3：冷中灰表头栏（对齐表格列）
            GUILayout.BeginHorizontal(_headerBarStyle);
            GUILayout.Label("物资名称", _headerStyle, GUILayout.Width(colName));
            GUILayout.Label("理论满载(kg/周)", _headerRightStyle, GUILayout.Width(colTheory));
            GUILayout.Label("当前实耗(kg/周)", _headerRightStyle, GUILayout.Width(colActual));
            GUILayout.Label("当前库存(kg)", _headerRightStyle, GUILayout.Width(colInv));
            GUILayout.Label("预计剩余周期", _headerRightStyle, GUILayout.Width(colCycles));
            GUILayout.EndHorizontal();

            // Band 4：纯白黑字内容区（临时替换 GUI.skin 滚动条样式并在 finally 中还原，不污染游戏及其他 Mod）
            GUILayout.BeginVertical(_contentAreaStyle, GUILayout.ExpandHeight(true));

            GUIStyle origHScroll = GUI.skin.horizontalScrollbar;
            GUIStyle origVScroll = GUI.skin.verticalScrollbar;
            GUIStyle origVThumb = GUI.skin.verticalScrollbarThumb;
            GUIStyle origVUp = GUI.skin.verticalScrollbarUpButton;
            GUIStyle origVDown = GUI.skin.verticalScrollbarDownButton;

            try
            {
                GUI.skin.horizontalScrollbar = GUIStyle.none;
                GUI.skin.verticalScrollbar = _scrollTrackStyle;
                GUI.skin.verticalScrollbarThumb = _scrollThumbStyle;
                GUI.skin.verticalScrollbarUpButton = _scrollEmptyBtnStyle;
                GUI.skin.verticalScrollbarDownButton = _scrollEmptyBtnStyle;

                _scrollPos = GUILayout.BeginScrollView(_scrollPos, false, true, GUIStyle.none, _scrollTrackStyle, _contentAreaStyle);

                if (_snapshot == null)
                {
                    GUILayout.Label("正在读取当前小行星作物数据...", _mutedStyle);
                }
                else
                {
                    // 模块 1：按物资汇总消耗与续航预估
                    GUILayout.Label("一、按物资汇总消耗与续航预估", _sectionStyle);

                    if (_snapshot.Resources.Count == 0)
                    {
                        GUILayout.Label("当前小行星没有需要肥料或液体灌溉的已种植驯化作物。", _mutedStyle);
                    }
                    else
                    {
                        var cfg = ConfigManager.Config;
                        bool hasAnyLiquid = false;

                        for (int i = 0; i < _snapshot.Resources.Count; i++)
                        {
                            var res = _snapshot.Resources[i];
                            if (res.IsLiquid) hasAnyLiquid = true;

                            float cycles = res.GetRemainingCycles(_useTheoreticalMode);
                            GUIStyle cycleStyle = _rightCellStyle;
                            string cycleText;

                            if (float.IsInfinity(cycles))
                            {
                                cycleText = "∞";
                            }
                            else
                            {
                                cycleText = $"{cycles:F1} 周期";
                                if (cycles < cfg.CriticalCyclesThreshold)
                                    cycleStyle = _criticalCellStyle;
                                else if (cycles < cfg.WarningCyclesThreshold)
                                    cycleStyle = _warnCellStyle;
                            }

                            string nameText = res.IsLiquid ? $"{res.DisplayName} [液]" : res.DisplayName;

                            GUILayout.BeginHorizontal(i % 2 == 1 ? _rowAltStyle : _rowNormalStyle);
                            GUILayout.Label(nameText, _nameCellStyle, GUILayout.Width(colName));
                            GUILayout.Label($"{res.TheoreticalKgPerCycle:F1}", _rightCellStyle, GUILayout.Width(colTheory));
                            GUILayout.Label($"{res.ActualKgPerCycle:F1}", _rightCellStyle, GUILayout.Width(colActual));
                            GUILayout.Label($"{res.InventoryKg:F1}", _rightCellStyle, GUILayout.Width(colInv));
                            GUILayout.Label(cycleText, cycleStyle, GUILayout.Width(colCycles));
                            GUILayout.EndHorizontal();
                        }

                        if (hasAnyLiquid)
                        {
                            GUILayout.Label("* 注：[液] 物资的库存口径为原版 WorldInventory（仅计已装瓶/可搬运液体，不含蓄水池与管道内散装液体）。", _mutedStyle);
                        }
                    }

                    // 模块 2：按作物种类细分消耗
                    if (_showCropBreakdown)
                    {
                        GUILayout.Space(8f);
                        GUILayout.Label("二、按作物种类细分消耗", _sectionStyle);

                        if (_snapshot.Crops.Count == 0)
                        {
                            GUILayout.Label("暂无消耗物资的驯化作物。", _mutedStyle);
                        }
                        else
                        {
                            for (int i = 0; i < _snapshot.Crops.Count; i++)
                            {
                                var crop = _snapshot.Crops[i];
                                string details = string.Join("；", crop.Resources.Values
                                    .OrderByDescending(r => r.TheoreticalKgPerCycle)
                                    .Select(r => $"{r.DisplayName}: 满载 {r.TheoreticalKgPerCycle:F1} / 实耗 {r.ActualKgPerCycle:F1} kg/周期"));

                                GUILayout.BeginHorizontal(i % 2 == 1 ? _rowAltStyle : _rowNormalStyle);
                                GUILayout.Label(
                                    $"• {crop.DisplayName}（活跃 {crop.ActiveCount}/{crop.TotalDomesticatedCount} 株） → {details}",
                                    _wrapCellStyle);
                                GUILayout.EndHorizontal();
                            }
                        }
                    }
                }

                GUILayout.EndScrollView();
            }
            finally
            {
                GUI.skin.horizontalScrollbar = origHScroll;
                GUI.skin.verticalScrollbar = origVScroll;
                GUI.skin.verticalScrollbarThumb = origVThumb;
                GUI.skin.verticalScrollbarUpButton = origVUp;
                GUI.skin.verticalScrollbarDownButton = origVDown;
            }

            GUILayout.EndVertical();

            // 状态反馈条（有提示时才显示）
            if (!string.IsNullOrEmpty(_statusMessage) && Time.unscaledTime <= _statusExpireTime)
            {
                GUILayout.Label(_statusMessage, _statusIsError ? _statusErrorStyle : _statusOkStyle);
            }

            // Band 5：冷中灰底栏（右侧原版风格深蓝灰关闭按钮 + 缩放手柄安全间距）
            GUILayout.BeginHorizontal(_footerBarStyle);
            GUILayout.Label("提示：拖动右下角角标可自由调整窗口大小并自动保存。", _footerHintStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("关闭", _buttonStyle, GUILayout.Width(84f * scale)))
            {
                CloseWindow();
            }
            GUILayout.Space(ResizeHandleSize + 4f);
            GUILayout.EndHorizontal();

            // 右下角缩放拖拽手柄（在 DragWindow 之前拦截左键按下事件）
            DrawResizeHandle();

            // 仅梅紫红标题栏（避开右侧 × 按钮）允许拖拽移动窗口
            GUI.DragWindow(new Rect(0, 0, Mathf.Max(40f, _windowRect.width - closeBtnSize - 14f), titleBarHeight));
        }

        private void DrawResizeHandle()
        {
            Rect resizeRect = new Rect(
                _windowRect.width - ResizeHandleSize - 2f,
                _windowRect.height - ResizeHandleSize - 2f,
                ResizeHandleSize,
                ResizeHandleSize);

            Event evt = Event.current;
            bool hoverResize = evt != null && resizeRect.Contains(evt.mousePosition);
            if (_resizeGripTex != null && _resizeGripHoverTex != null)
            {
                GUI.DrawTexture(resizeRect, (_isResizing || hoverResize) ? _resizeGripHoverTex : _resizeGripTex);
            }

            if (evt != null && evt.type == EventType.MouseDown && evt.button == 0 && hoverResize)
            {
                _isResizing = true;
                _pointerCapturedByWindow = true;
                _resizeStartMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
                _resizeStartSize = new Vector2(_windowRect.width, _windowRect.height);
                evt.Use();
            }
        }
    }
}
