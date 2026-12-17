using System;
using System.IO;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

namespace CropConsumptionMonitor
{
    public class ModConfig
    {
        public string Description { get; set; } =
            "Crop Consumption Monitor 配置：ToggleKey 为开关面板快捷键（如 F8），FontSize 为界面字号（默认 18，范围 10~36，面板顶部也可实时 A-/A+ 调节），BackgroundOpacity 为面板背景不透明度（0.3~1.0），RefreshIntervalSeconds 为自动刷新间隔（秒），IncludeWiltingInDefaultView 控制默认按理论满载(true)还是当前实耗(false)计算剩余周期，IncludeUnreachableInventory 控制库存是否计入暂不可达物资。";

        /// <summary>
        /// 开关统计面板的快捷键（Unity KeyCode 名称，默认 F8）
        /// </summary>
        public string ToggleKey { get; set; } = "F8";

        /// <summary>
        /// 界面基础字体大小（默认 18，支持 10~36）
        /// </summary>
        public int FontSize { get; set; } = 18;

        /// <summary>
        /// 面板深色背景不透明度（默认 0.94，范围 0.3~1.0，数值越高越不透底）
        /// </summary>
        public float BackgroundOpacity { get; set; } = 0.94f;

        /// <summary>
        /// 面板打开时的自动刷新间隔（秒，最小 0.5 秒）
        /// </summary>
        public float RefreshIntervalSeconds { get; set; } = 1.5f;

        /// <summary>
        /// true = 默认按“理论满载消耗”（含枯萎/停产驯化作物）计算剩余周期；
        /// false = 默认按“当前实际消耗”（仅活跃吸收中作物）计算剩余周期。
        /// </summary>
        public bool IncludeWiltingInDefaultView { get; set; } = true;

        /// <summary>
        /// true = 使用 WorldInventory.GetTotalAmount（含暂不可达库存）；
        /// false = 使用 WorldInventory.GetAmount（仅复制人可达可用库存，与右侧资源栏一致）。
        /// </summary>
        public bool IncludeUnreachableInventory { get; set; } = false;

        /// <summary>
        /// 黄色预警阈值（预计剩余周期低于此值标黄）
        /// </summary>
        public float WarningCyclesThreshold { get; set; } = 10f;

        /// <summary>
        /// 红色严重预警阈值（预计剩余周期低于此值标红）
        /// </summary>
        public float CriticalCyclesThreshold { get; set; } = 3f;

        /// <summary>
        /// 是否默认展开“按作物细分”列表
        /// </summary>
        public bool ShowCropBreakdownByDefault { get; set; } = true;

        /// <summary>
        /// 窗口初始位置与尺寸
        /// </summary>
        public float WindowX { get; set; } = 60f;
        public float WindowY { get; set; } = 100f;
        public float WindowWidth { get; set; } = 900f;
        public float WindowHeight { get; set; } = 680f;
    }

    public static class ConfigManager
    {
        public static ModConfig Config { get; private set; } = new ModConfig();
        public static KeyCode ToggleKeyCode { get; private set; } = KeyCode.F8;

        public static void LoadConfig()
        {
            try
            {
                string dllPath = Assembly.GetExecutingAssembly().Location;
                string modFolder = Path.GetDirectoryName(dllPath);
                string configPath = Path.Combine(modFolder, "config.json");

                if (File.Exists(configPath))
                {
                    string json = File.ReadAllText(configPath, Encoding.UTF8);
                    ModConfig loaded = JsonConvert.DeserializeObject<ModConfig>(json);
                    if (loaded != null)
                    {
                        Config = loaded;
                        Debug.Log("[CropConsumptionMonitor] 成功加载 config.json。");
                    }
                    else
                    {
                        Debug.LogWarning("[CropConsumptionMonitor] config.json 内容无效，使用默认配置。");
                        Config = new ModConfig();
                    }
                }
                else
                {
                    Config = new ModConfig();
                    SaveDefaultConfig(configPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CropConsumptionMonitor] 读取配置失败: {ex.Message}，使用默认配置。");
                Config = new ModConfig();
            }

            SanitizeConfig();
        }

        private static void SaveDefaultConfig(string configPath)
        {
            try
            {
                string json = JsonConvert.SerializeObject(Config, Formatting.Indented);
                File.WriteAllText(configPath, json, new UTF8Encoding(false));
                Debug.Log($"[CropConsumptionMonitor] 已自动生成默认配置文件: {configPath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CropConsumptionMonitor] 生成默认配置文件失败: {ex.Message}");
            }
        }

        private static void SanitizeConfig()
        {
            if (Config.RefreshIntervalSeconds < 0.5f)
                Config.RefreshIntervalSeconds = 0.5f;

            Config.FontSize = Mathf.Clamp(Config.FontSize, 10, 36);
            Config.BackgroundOpacity = Mathf.Clamp(Config.BackgroundOpacity, 0.3f, 1.0f);

            if (Config.WindowWidth < 500f)
                Config.WindowWidth = 500f;

            if (Config.WindowHeight < 320f)
                Config.WindowHeight = 320f;

            if (!string.IsNullOrEmpty(Config.ToggleKey) &&
                Enum.TryParse(Config.ToggleKey.Trim(), true, out KeyCode parsed))
            {
                ToggleKeyCode = parsed;
            }
            else
            {
                ToggleKeyCode = KeyCode.F8;
                Debug.LogWarning($"[CropConsumptionMonitor] 无法解析快捷键 '{Config.ToggleKey}'，已回退为 F8。");
            }
        }
    }
}
