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

        private static bool IsPointerOrScrollAction(KButtonEvent e)
        {
            return e.IsAction(Action.MouseLeft)
                || e.IsAction(Action.ShiftMouseLeft)
                || e.IsAction(Action.MouseRight)
                || e.IsAction(Action.MouseMiddle)
                || e.IsAction(Action.ZoomIn)
                || e.IsAction(Action.ZoomOut);
        }

        [HarmonyPatch(typeof(PlayerController), "OnKeyDown")]
        public static class PlayerController_OnKeyDown_Patch
        {
            public static bool Prefix(KButtonEvent e)
            {
                if (e == null)
                    return true;

                if (CropConsumptionUI.IsBindingKey ||
                    (CropConsumptionUI.ShouldBlockPointer && IsPointerOrScrollAction(e)))
                {
                    e.Consumed = true;
                    return false;
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(PlayerController), "UpdateHover")]
        public static class PlayerController_UpdateHover_Patch
        {
            public static bool Prefix(InterfaceTool ___activeTool)
            {
                if (CropConsumptionUI.ShouldBlockPointer)
                {
                    if (___activeTool != null)
                        ___activeTool.OnFocus(false);
                    return false;
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(InterfaceTool), "ShowHoverUI")]
        public static class InterfaceTool_ShowHoverUI_Patch
        {
            public static bool Prefix(ref bool __result)
            {
                if (CropConsumptionUI.ShouldBlockPointer)
                {
                    __result = false;
                    return false;
                }

                return true;
            }
        }

        [HarmonyPatch(typeof(CameraController), "OnKeyDown")]
        public static class CameraController_OnKeyDown_Patch
        {
            public static bool Prefix(KButtonEvent e)
            {
                if (e == null)
                    return true;

                if (CropConsumptionUI.IsBindingKey ||
                    (CropConsumptionUI.ShouldBlockPointer &&
                     (e.IsAction(Action.ZoomIn) || e.IsAction(Action.ZoomOut) || e.IsAction(Action.MouseMiddle))))
                {
                    e.Consumed = true;
                    return false;
                }

                return true;
            }
        }
    }
}
