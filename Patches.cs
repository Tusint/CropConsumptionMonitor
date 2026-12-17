using HarmonyLib;
using UnityEngine;

namespace CropConsumptionMonitor
{
    public static class Patches
    {
        [HarmonyPatch(typeof(Game), "OnSpawn")]
        public static class Game_OnSpawn_Patch
        {
            public static void Postfix(Game __instance)
            {
                if (__instance == null || __instance.gameObject == null)
                    return;

                if (__instance.gameObject.GetComponent<CropConsumptionUI>() == null)
                {
                    __instance.gameObject.AddComponent<CropConsumptionUI>();
                    Debug.Log($"[CropConsumptionMonitor] UI 控制器已挂载，按 {ConfigManager.ToggleKeyCode} 开关作物消耗面板。");
                }
            }
        }
    }
}
