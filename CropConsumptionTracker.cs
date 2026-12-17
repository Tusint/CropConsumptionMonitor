using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace CropConsumptionMonitor
{
    public class ResourceConsumptionSummary
    {
        public Tag ResourceTag;
        public string DisplayName;
        public bool IsLiquid;
        public float TheoreticalKgPerCycle;
        public float ActualKgPerCycle;
        public float InventoryKg;

        public float GetRemainingCycles(bool useTheoretical)
        {
            float rate = useTheoretical ? TheoreticalKgPerCycle : ActualKgPerCycle;
            if (rate <= 0.0001f)
                return float.PositiveInfinity;

            return InventoryKg / rate;
        }
    }

    public class CropResourceDetail
    {
        public Tag ResourceTag;
        public string DisplayName;
        public float TheoreticalKgPerCycle;
        public float ActualKgPerCycle;
    }

    public class CropConsumptionBreakdown
    {
        public string PrefabId;
        public string DisplayName;
        public int TotalDomesticatedCount;
        public int ActiveCount;
        public Dictionary<Tag, CropResourceDetail> Resources = new Dictionary<Tag, CropResourceDetail>();
    }

    public class WorldConsumptionSnapshot
    {
        public int WorldId;
        public string WorldName;
        public int TotalDomesticatedPlants;
        public int ActiveDomesticatedPlants;
        public List<ResourceConsumptionSummary> Resources = new List<ResourceConsumptionSummary>();
        public List<CropConsumptionBreakdown> Crops = new List<CropConsumptionBreakdown>();
        public System.DateTime UpdatedAt;
    }

    public static class CropConsumptionTracker
    {
        private const float SecondsPerCycle = 600f;

        // 兼容《眼冒金星》变异植物经 ScaleConsumedElements 缩放后的实例消耗数组
        private static readonly FieldInfo FertInstanceConsumedField =
            typeof(FertilizationMonitor.Instance).GetField(
                "consumedElements",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public static WorldConsumptionSnapshot CaptureActiveWorldSnapshot()
        {
            var snapshot = new WorldConsumptionSnapshot
            {
                WorldId = -1,
                WorldName = "未知小行星",
                UpdatedAt = System.DateTime.Now
            };

            if (ClusterManager.Instance == null)
                return snapshot;

            WorldContainer activeWorld = ClusterManager.Instance.activeWorld;
            if (activeWorld == null)
                return snapshot;

            int worldId = ClusterManager.Instance.activeWorldId;
            snapshot.WorldId = worldId;
            snapshot.WorldName = ResolveWorldName(activeWorld);

            // 1. 收集当前小行星上所有已驯化（人工种植）植物，使用 HashSet 去重
            var domesticatedPlants = CollectDomesticatedPlants(worldId);
            snapshot.TotalDomesticatedPlants = domesticatedPlants.Count;

            var resourceMap = new Dictionary<Tag, ResourceConsumptionSummary>();
            var cropMap = new Dictionary<string, CropConsumptionBreakdown>(StringComparer.Ordinal);

            // 2. 遍历每株驯化植物，分别读取固体肥料（FertilizationMonitor）与液体灌溉（IrrigationMonitor）
            foreach (GameObject go in domesticatedPlants)
            {
                if (go == null) continue;

                KPrefabID kpid = go.GetComponent<KPrefabID>();
                string prefabId = kpid != null ? kpid.PrefabTag.Name : go.name;
                string cropName = CleanName(go.GetProperName());

                if (!cropMap.TryGetValue(prefabId, out var cropEntry))
                {
                    cropEntry = new CropConsumptionBreakdown
                    {
                        PrefabId = prefabId,
                        DisplayName = cropName
                    };
                    cropMap[prefabId] = cropEntry;
                }

                cropEntry.TotalDomesticatedCount++;

                WiltCondition wilt = go.GetComponent<WiltCondition>();
                bool isWilting = wilt != null && wilt.IsWilting();

                var fertSmi = go.GetSMI<FertilizationMonitor.Instance>();
                var irrSmi = go.GetSMI<IrrigationMonitor.Instance>();

                bool fertActive = IsFertilizationAbsorbing(fertSmi);
                bool irrActive = IsIrrigationAbsorbing(irrSmi);

                bool plantIsActive = !isWilting;
                if (fertSmi != null || irrSmi != null)
                {
                    plantIsActive = !isWilting && (fertActive || irrActive);
                }

                if (plantIsActive)
                {
                    cropEntry.ActiveCount++;
                    snapshot.ActiveDomesticatedPlants++;
                }

                // 2a. 固体肥料消耗
                if (fertSmi != null)
                {
                    PlantElementAbsorber.ConsumeInfo[] fertInfos = GetFertilizationConsumeInfos(fertSmi);
                    AccumulateConsumeInfos(fertInfos, fertActive, resourceMap, cropEntry);
                }

                // 2b. 液体灌溉消耗
                if (irrSmi != null && irrSmi.def != null)
                {
                    PlantElementAbsorber.ConsumeInfo[] irrInfos = irrSmi.def.consumedElements;
                    AccumulateConsumeInfos(irrInfos, irrActive, resourceMap, cropEntry);
                }
            }

            // 3. 查询当前小行星各消耗物资的可用库存
            WorldInventory inv = activeWorld.worldInventory;
            bool includeUnreachable = ConfigManager.Config.IncludeUnreachableInventory;

            foreach (var res in resourceMap.Values)
            {
                if (inv != null)
                {
                    res.InventoryKg = includeUnreachable
                        ? inv.GetTotalAmount(res.ResourceTag, false)
                        : inv.GetAmount(res.ResourceTag, false);
                }
            }

            snapshot.Resources = resourceMap.Values
                .OrderByDescending(r => r.TheoreticalKgPerCycle)
                .ThenBy(r => r.DisplayName, StringComparer.Ordinal)
                .ToList();

            // 仅保留实际有物资消耗的作物（或显示全部已种植作物，这里按总消耗降序排列）
            snapshot.Crops = cropMap.Values
                .Where(c => c.Resources.Count > 0)
                .OrderByDescending(c => c.Resources.Values.Sum(r => r.TheoreticalKgPerCycle))
                .ThenByDescending(c => c.TotalDomesticatedCount)
                .ToList();

            return snapshot;
        }

        private static HashSet<GameObject> CollectDomesticatedPlants(int worldId)
        {
            var result = new HashSet<GameObject>();

            // 来源 1：所有种植盆/土培砖/液培砖（覆盖含冰息萝卜等非 Crop 组件的驯化植物）
            if (Components.PlantablePlots != null)
            {
                List<PlantablePlot> plots = Components.PlantablePlots.GetItems(worldId);
                if (plots != null)
                {
                    for (int i = 0; i < plots.Count; i++)
                    {
                        PlantablePlot plot = plots[i];
                        if (plot == null) continue;

                        KPrefabID plantPrefab = plot.plant;
                        if (plantPrefab == null || plantPrefab.gameObject == null) continue;

                        GameObject plantGo = plantPrefab.gameObject;
                        ReceptacleMonitor rm = plantGo.GetComponent<ReceptacleMonitor>();
                        if (rm == null || rm.Replanted)
                        {
                            result.Add(plantGo);
                        }
                    }
                }
            }

            // 来源 2：所有挂有 Crop 组件的作物（通过 ReceptacleMonitor.Replanted 严格过滤掉野生作物）
            if (Components.Crops != null)
            {
                List<Crop> crops = Components.Crops.GetWorldItems(worldId, false);
                if (crops != null)
                {
                    for (int i = 0; i < crops.Count; i++)
                    {
                        Crop crop = crops[i];
                        if (crop == null || crop.gameObject == null) continue;

                        ReceptacleMonitor rm = crop.GetComponent<ReceptacleMonitor>();
                        if (rm != null && rm.Replanted)
                        {
                            result.Add(crop.gameObject);
                        }
                    }
                }
            }

            return result;
        }

        private static bool IsFertilizationAbsorbing(FertilizationMonitor.Instance smi)
        {
            if (smi == null || smi.sm == null)
                return false;

            return smi.IsInsideState(smi.sm.replanted.fertilized.absorbing);
        }

        private static bool IsIrrigationAbsorbing(IrrigationMonitor.Instance smi)
        {
            if (smi == null || smi.sm == null)
                return false;

            return smi.IsInsideState(smi.sm.replanted.irrigated.absorbing);
        }

        private static PlantElementAbsorber.ConsumeInfo[] GetFertilizationConsumeInfos(FertilizationMonitor.Instance smi)
        {
            if (smi == null)
                return null;

            if (FertInstanceConsumedField != null)
            {
                try
                {
                    if (FertInstanceConsumedField.GetValue(smi) is PlantElementAbsorber.ConsumeInfo[] instanceInfos &&
                        instanceInfos.Length > 0)
                    {
                        return instanceInfos;
                    }
                }
                catch
                {
                    // 回退至 def.consumedElements
                }
            }

            return smi.def?.consumedElements;
        }

        private static void AccumulateConsumeInfos(
            PlantElementAbsorber.ConsumeInfo[] infos,
            bool isCurrentlyAbsorbing,
            Dictionary<Tag, ResourceConsumptionSummary> resourceMap,
            CropConsumptionBreakdown cropEntry)
        {
            if (infos == null || infos.Length == 0)
                return;

            for (int i = 0; i < infos.Length; i++)
            {
                PlantElementAbsorber.ConsumeInfo info = infos[i];
                if (!info.tag.IsValid || info.massConsumptionRate <= 0f)
                    continue;

                float kgPerCycle = info.massConsumptionRate * SecondsPerCycle;
                float actualKgPerCycle = isCurrentlyAbsorbing ? kgPerCycle : 0f;

                if (!resourceMap.TryGetValue(info.tag, out var resSummary))
                {
                    Element elem = ElementLoader.GetElement(info.tag);
                    resSummary = new ResourceConsumptionSummary
                    {
                        ResourceTag = info.tag,
                        DisplayName = CleanName(info.tag.ProperNameStripLink()),
                        IsLiquid = elem != null && elem.IsLiquid
                    };
                    resourceMap[info.tag] = resSummary;
                }

                resSummary.TheoreticalKgPerCycle += kgPerCycle;
                resSummary.ActualKgPerCycle += actualKgPerCycle;

                if (!cropEntry.Resources.TryGetValue(info.tag, out var cropRes))
                {
                    cropRes = new CropResourceDetail
                    {
                        ResourceTag = info.tag,
                        DisplayName = resSummary.DisplayName
                    };
                    cropEntry.Resources[info.tag] = cropRes;
                }

                cropRes.TheoreticalKgPerCycle += kgPerCycle;
                cropRes.ActualKgPerCycle += actualKgPerCycle;
            }
        }

        private static string ResolveWorldName(WorldContainer world)
        {
            if (world == null) return "未知小行星";
            if (!string.IsNullOrEmpty(world.overrideName))
                return CleanName(world.overrideName);

            string proper = world.GetProperName();
            if (!string.IsNullOrEmpty(proper))
                return CleanName(proper);

            return !string.IsNullOrEmpty(world.worldName) ? world.worldName : $"World #{world.id}";
        }

        private static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return string.Empty;

            return STRINGS.UI.StripLinkFormatting(raw);
        }
    }
}
