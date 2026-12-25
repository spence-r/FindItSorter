using FindIt;
using FindIt.GUI;
using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;

namespace FindItSorter.Patches
{
    internal static class AssetTagListProxy
    {
        private static MethodInfo checkBuildingSizeMethod;
        private static bool initialized;

        private static void Init()
        {
            if (initialized) return;
            initialized = true;
            try
            {
                checkBuildingSizeMethod = typeof(AssetTagList).GetMethod("CheckBuildingSize", BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(Vector2), typeof(Vector2) }, null);
            }
            catch (Exception ex)
            {
                Debug.Log($"FindItSorter: Failed to resolve CheckBuildingSize: {ex.Message}");
            }
        }

        internal static bool CheckBuildingSize(Vector2 assetSize, Vector2 filterIndex)
        {
            Init();
            if (checkBuildingSizeMethod == null) return true; // fail open
            try
            {
                return (bool)checkBuildingSizeMethod.Invoke(null, new object[] { assetSize, filterIndex });
            }
            catch
            {
                return true;
            }
        }
    }

	// ****************************************************************************************************
	// patches on CheckGrowableRICOFilter and CheckPloppableFilter - when the assets have a user override, replace the category check with the override's category, while preserving some original gates
	// ****************************************************************************************************
	
    [HarmonyPatch(typeof(AssetTagList), "CheckGrowableRICOFilter", new[] { typeof(Asset), typeof(UISearchBox.DropDownOptions) })]
    public static class CheckGrowableRICOFilterPatch
    {
        public static bool Prefix(Asset asset, UISearchBox.DropDownOptions filter, ref bool __result)
        {
            if (!SortConfig.hasBuildingOverrides) return true;
            if (asset == null || asset.prefab == null) return true;
            BuildingInfo buildingInfo = asset.prefab as BuildingInfo;
            if (buildingInfo == null) return true;

            string key = buildingInfo.name;
            if (key == null) return true;
            if (key.EndsWith("_Data")) key = key.Substring(0, key.Length - 5);
            key = key.Trim();

            UIFilterGrowable.Category overrideCat;
            if (!SortConfig.growableCategoryOverrides.TryGetValue(key, out overrideCat)) return true;
			
            if (filter == UISearchBox.DropDownOptions.Growable && asset.assetType == Asset.AssetType.Rico) { __result = false; return false; }
            if (filter == UISearchBox.DropDownOptions.Rico && asset.assetType == Asset.AssetType.Growable) { __result = false; return false; }
            if (!AssetTagListProxy.CheckBuildingSize(asset.size, UISearchBox.instance.BuildingSizeFilterIndex)) { __result = false; return false; }
            if (UIFilterGrowable.instance == null) { __result = true; return false; }
            if (UIFilterGrowable.instance.IsAllSelected()) { __result = true; return false; }
            __result = UIFilterGrowable.instance.IsSelected(overrideCat);
            return false;
        }
    }

    [HarmonyPatch(typeof(AssetTagList), "CheckPloppableFilter", new[] { typeof(Asset) })]
    public static class CheckPloppableFilterPatch
    {
        public static bool Prefix(Asset asset, ref bool __result)
        {
            if (!SortConfig.hasBuildingOverrides) return true;
            if (asset == null || asset.prefab == null) return true;
            BuildingInfo buildingInfo = asset.prefab as BuildingInfo;
            if (buildingInfo == null) return true;

            string key = buildingInfo.name;
            if (key == null) return true;
            if (key.EndsWith("_Data")) key = key.Substring(0, key.Length - 5);
            key = key.Trim();

            UIFilterPloppable.Category overrideCat;
            if (!SortConfig.ploppableCategoryOverrides.TryGetValue(key, out overrideCat)) return true;
			
            if (!AssetTagListProxy.CheckBuildingSize(asset.size, UISearchBox.instance.BuildingSizeFilterIndex)) { __result = false; return false; }
            if (UIFilterPloppable.instance == null) { __result = true; return false; }
            if (UIFilterPloppable.instance.IsAllSelected()) { __result = true; return false; }
            __result = UIFilterPloppable.instance.IsSelected(overrideCat);
            return false;
        }
    }
}
