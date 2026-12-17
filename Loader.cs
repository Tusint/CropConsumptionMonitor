using System.Reflection;
using HarmonyLib;
using KMod;
using UnityEngine;

namespace CropConsumptionMonitor
{
    public class Loader : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);

            Debug.Log("[CropConsumptionMonitor] === Mod Loading Started ===");

            ConfigManager.LoadConfig();
            harmony.PatchAll(Assembly.GetExecutingAssembly());

            Debug.Log("[CropConsumptionMonitor] === Patches Applied Successfully ===");
        }
    }
}
