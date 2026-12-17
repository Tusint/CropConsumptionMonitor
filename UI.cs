using System.Linq;
using UnityEngine;

namespace CropConsumptionMonitor
{
    public class CropConsumptionUI : MonoBehaviour
    {
        private const int WindowId = 749218;

        private bool _isVisible;
        private bool _useTheoreticalMode;
        private bool _showCropBreakdown;
        private int _fontSize = 18;
        private int _styledFontSize = -1;
        private float _nextRefreshTime;

        private Rect _windowRect;
        private Vector2 _scrollPos = Vector2.zero;
        private WorldConsumptionSnapshot _snapshot;

        private Texture2D _windowBgTex;
        private Texture2D _rowAltBgTex;
        private Texture2D _buttonBgTex;
        private Texture2D _buttonHoverBgTex;

        private GUIStyle _windowStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _cellStyle;
        private GUIStyle _wrapCellStyle;
        private GUIStyle _rightCellStyle;
        private GUIStyle _warnCellStyle;
        private GUIStyle _criticalCellStyle;
        private GUIStyle _mutedStyle;
        private GUIStyle _rowAltStyle;

        private void Awake()
        {
            var cfg = ConfigManager.Config;
            _useTheoreticalMode = cfg.IncludeWiltingInDefaultView;
            _showCropBreakdown = cfg.ShowCropBreakdownByDefault;
            _fontSize = Mathf.Clamp(cfg.FontSize, 10, 36);
            _windowRect = new Rect(cfg.WindowX, cfg.WindowY, cfg.WindowWidth, cfg.WindowHeight);
        }

        private void OnDestroy()
        {
            DestroyTex(ref _windowBgTex);
            DestroyTex(ref _rowAltBgTex);
            DestroyTex(ref _buttonBgTex);
            DestroyTex(ref _buttonHoverBgTex);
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

        private void Update()
        {
            if (Input.GetKeyDown(ConfigManager.ToggleKeyCode))
            {
                _isVisible = !_isVisible;
                if (_isVisible)
                {
                    RefreshNow();
                }
            }

            if (_isVisible && Time.unscaledTime >= _nextRefreshTime)
            {
                RefreshNow();
            }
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

            float opacity = ConfigManager.Config.BackgroundOpacity;

            if (_windowBgTex == null)
                _windowBgTex = MakeSolidTex(new Color(0.09f, 0.11f, 0.15f, opacity));
            if (_rowAltBgTex == null)
                _rowAltBgTex = MakeSolidTex(new Color(1f, 1f, 1f, 0.06f));
            if (_buttonBgTex == null)
                _buttonBgTex = MakeSolidTex(new Color(0.20f, 0.25f, 0.33f, 0.96f));
            if (_buttonHoverBgTex == null)
                _buttonHoverBgTex = MakeSolidTex(new Color(0.28f, 0.36f, 0.48f, 0.98f));

            int titleFont = _fontSize + 1;
            int headerFont = _fontSize;
            int sectionFont = _fontSize + 2;
            int mutedFont = Mathf.Max(10, _fontSize - 2);
            int topPadding = Mathf.RoundToInt(titleFont * 1.9f);

            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                fontSize = titleFont,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(14, 14, topPadding, 12)
            };
            _windowStyle.normal.background = _windowBgTex;
            _windowStyle.onNormal.background = _windowBgTex;
            _windowStyle.focused.background = _windowBgTex;
            _windowStyle.onFocused.background = _windowBgTex;
            _windowStyle.normal.textColor = new Color(0.95f, 0.97f, 1.0f);
            _windowStyle.onNormal.textColor = new Color(0.95f, 0.97f, 1.0f);

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.Max(11, _fontSize - 1),
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(8, 8, 4, 4)
            };
            _buttonStyle.normal.background = _buttonBgTex;
            _buttonStyle.hover.background = _buttonHoverBgTex;
            _buttonStyle.active.background = _buttonHoverBgTex;
            _buttonStyle.normal.textColor = Color.white;
            _buttonStyle.hover.textColor = Color.white;
            _buttonStyle.active.textColor = Color.white;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = headerFont,
                wordWrap = false
            };
            _headerStyle.normal.textColor = new Color(0.90f, 0.94f, 1.0f);

            _sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                fontSize = sectionFont
            };
            _sectionStyle.normal.textColor = new Color(0.55f, 0.85f, 1.0f);

            _cellStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = _fontSize,
                wordWrap = false
            };
            _cellStyle.normal.textColor = new Color(0.94f, 0.95f, 0.97f);

            _wrapCellStyle = new GUIStyle(_cellStyle)
            {
                wordWrap = true
            };

            _rightCellStyle = new GUIStyle(_cellStyle)
            {
                alignment = TextAnchor.MiddleRight
            };

            _warnCellStyle = new GUIStyle(_rightCellStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _warnCellStyle.normal.textColor = new Color(1.0f, 0.86f, 0.25f);

            _criticalCellStyle = new GUIStyle(_rightCellStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _criticalCellStyle.normal.textColor = new Color(1.0f, 0.36f, 0.36f);

            _mutedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = mutedFont,
                wordWrap = true
            };
            _mutedStyle.normal.textColor = new Color(0.76f, 0.80f, 0.86f);

            _rowAltStyle = new GUIStyle();
            _rowAltStyle.normal.background = _rowAltBgTex;

            _styledFontSize = _fontSize;
        }

        private void OnGUI()
        {
            if (!_isVisible)
                return;

            EnsureStyles();

            // 限制窗口不超出屏幕范围
            _windowRect.width = Mathf.Min(_windowRect.width, Screen.width - 20f);
            _windowRect.height = Mathf.Min(_windowRect.height, Screen.height - 20f);
            _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, Screen.width - 120f));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, Screen.height - 60f));

            string title = _snapshot != null
                ? $"Crop Consumption Monitor  |  {_snapshot.WorldName}  [{ConfigManager.ToggleKeyCode} 开关]"
                : $"Crop Consumption Monitor  [{ConfigManager.ToggleKeyCode} 开关]";

            _windowRect = GUI.Window(WindowId, _windowRect, DrawWindow, title, _windowStyle);
        }

        private void DrawWindow(int id)
        {
            float scale = _fontSize / 12f;
            float dragBarHeight = Mathf.Max(26f, _fontSize * 1.9f);

            // 顶部控制栏
            GUILayout.BeginHorizontal();

            string modeLabel = _useTheoreticalMode ? "剩余周期：理论满载" : "剩余周期：当前实耗";
            if (GUILayout.Button(modeLabel, _buttonStyle, GUILayout.Width(145f * scale)))
            {
                _useTheoreticalMode = !_useTheoreticalMode;
            }

            string breakdownLabel = _showCropBreakdown ? "隐藏作物细分" : "展开作物细分";
            if (GUILayout.Button(breakdownLabel, _buttonStyle, GUILayout.Width(100f * scale)))
            {
                _showCropBreakdown = !_showCropBreakdown;
            }

            if (GUILayout.Button("立即刷新", _buttonStyle, GUILayout.Width(72f * scale)))
            {
                RefreshNow();
            }

            GUILayout.Space(6);

            if (GUILayout.Button("A-", _buttonStyle, GUILayout.Width(32f * scale)))
            {
                _fontSize = Mathf.Clamp(_fontSize - 2, 10, 36);
            }
            if (GUILayout.Button("A+", _buttonStyle, GUILayout.Width(32f * scale)))
            {
                _fontSize = Mathf.Clamp(_fontSize + 2, 10, 36);
            }

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("X", _buttonStyle, GUILayout.Width(28f * scale)))
            {
                _isVisible = false;
            }

            GUILayout.EndHorizontal();

            if (_snapshot == null)
            {
                GUILayout.Label("正在读取当前小行星作物数据...", _cellStyle);
                GUI.DragWindow(new Rect(0, 0, 10000, dragBarHeight));
                return;
            }

            // 概览状态栏
            string invScope = ConfigManager.Config.IncludeUnreachableInventory ? "全部已发现库存" : "仅可达库存";
            GUILayout.Label(
                $"驯化作物总数：{_snapshot.TotalDomesticatedPlants} 株（活跃：{_snapshot.ActiveDomesticatedPlants} 株）  |  库存口径：{invScope}  |  字号：{_fontSize}  |  刷新于 {_snapshot.UpdatedAt:HH:mm:ss}",
                _mutedStyle);

            GUILayout.Space(6);

            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            // 模块 1：按物资汇总表
            GUILayout.Label("一、按物资汇总消耗与续航预估", _sectionStyle);
            GUILayout.Space(4);

            if (_snapshot.Resources.Count == 0)
            {
                GUILayout.Label("当前小行星没有需要肥料或液体灌溉的已种植驯化作物。", _wrapCellStyle);
            }
            else
            {
                float colName = 145f * scale;
                float colTheory = 115f * scale;
                float colActual = 115f * scale;
                float colInv = 100f * scale;
                float colCycles = 105f * scale;

                // 表头
                GUILayout.BeginHorizontal();
                GUILayout.Label("物资名称", _headerStyle, GUILayout.Width(colName));
                GUILayout.Label("理论满载(kg/周)", _headerStyle, GUILayout.Width(colTheory));
                GUILayout.Label("当前实耗(kg/周)", _headerStyle, GUILayout.Width(colActual));
                GUILayout.Label("当前库存(kg)", _headerStyle, GUILayout.Width(colInv));
                GUILayout.Label("预计剩余周期", _headerStyle, GUILayout.Width(colCycles));
                GUILayout.EndHorizontal();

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

                    if (i % 2 == 1)
                        GUILayout.BeginHorizontal(_rowAltStyle);
                    else
                        GUILayout.BeginHorizontal();

                    GUILayout.Label(nameText, _cellStyle, GUILayout.Width(colName));
                    GUILayout.Label($"{res.TheoreticalKgPerCycle:F1}", _rightCellStyle, GUILayout.Width(colTheory));
                    GUILayout.Label($"{res.ActualKgPerCycle:F1}", _rightCellStyle, GUILayout.Width(colActual));
                    GUILayout.Label($"{res.InventoryKg:F1}", _rightCellStyle, GUILayout.Width(colInv));
                    GUILayout.Label(cycleText, cycleStyle, GUILayout.Width(colCycles));
                    GUILayout.EndHorizontal();
                }

                if (hasAnyLiquid)
                {
                    GUILayout.Space(4);
                    GUILayout.Label("* 注：[液] 物资的库存口径为原版 WorldInventory（仅计已装瓶/可搬运液体，不含蓄水池与管道内散装液体）。", _mutedStyle);
                }
            }

            // 模块 2：按作物细分表
            if (_showCropBreakdown)
            {
                GUILayout.Space(12);
                GUILayout.Label("二、按作物种类细分消耗", _sectionStyle);
                GUILayout.Space(4);

                if (_snapshot.Crops.Count == 0)
                {
                    GUILayout.Label("暂无消耗物资的驯化作物。", _wrapCellStyle);
                }
                else
                {
                    for (int i = 0; i < _snapshot.Crops.Count; i++)
                    {
                        var crop = _snapshot.Crops[i];
                        string details = string.Join("；", crop.Resources.Values
                            .OrderByDescending(r => r.TheoreticalKgPerCycle)
                            .Select(r => $"{r.DisplayName}: 满载 {r.TheoreticalKgPerCycle:F1} / 实耗 {r.ActualKgPerCycle:F1} kg/周期"));

                        if (i % 2 == 1)
                            GUILayout.BeginHorizontal(_rowAltStyle);
                        else
                            GUILayout.BeginHorizontal();

                        GUILayout.Label(
                            $"• {crop.DisplayName}（活跃 {crop.ActiveCount}/{crop.TotalDomesticatedCount} 株） → {details}",
                            _wrapCellStyle);

                        GUILayout.EndHorizontal();
                    }
                }
            }

            GUILayout.EndScrollView();

            // 允许拖拽标题栏移动窗口
            GUI.DragWindow(new Rect(0, 0, 10000, dragBarHeight));
        }
    }
}
