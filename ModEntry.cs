using CitiesHarmony.API;
using ICities;
using System;
using System.Reflection;
using ColossalFramework.UI;
using UnityEngine;

namespace FindItSorter
{
    public class Mod : IUserMod
    {
        public const string version = "1.0.0";
        public string Name => "Find It Sorter " + version;
        public string Description => "Custom priority sorting and category overrides for Find It 2";

        public void OnEnabled()
        {
            Settings.EnsureRegistered();
        }

        public void OnDisabled()
        {
            if (HarmonyHelper.IsHarmonyInstalled) Patcher.UnpatchAll();
        }

        public void OnSettingsUI(UIHelperBase helper)
        {
            try
            {
                UIHelper group = helper.AddGroup(Name) as UIHelper;

                group.AddCheckbox("Enable priority sorting", Settings.EnableCustomSorting.value, (b) =>
                {
                    Settings.EnableCustomSorting.value = b;
                    TriggerFindItSearch();
                });

                group.AddDropdown("Priority sort mode",
                    new[] { "Always", "Single Category" },
                    Settings.SortingMode.value,
                    (index) =>
                    {
                        Settings.SortingMode.value = index;
                        TriggerFindItSearch();
                    });

                group.AddSpace(10);

                group.AddButton("Reload Config", () =>
                {
                    SortConfig.LoadConfigFile();
                    TriggerFindItSearch();
                });

                group.AddButton("Edit Config File", () =>
                {
                    SortConfig.EditConfigFile();
                });

                group.AddButton("Export Find It 2 Assets to File", () =>
                {
                    SortConfig.ExportFindItAssets(false);
                });

                group.AddButton("Export Uncategorized Assets Only", () =>
                {
                    SortConfig.ExportFindItAssets(true);
                });
            }
            catch (Exception e)
            {
                Debug.Log("FindItSorter: OnSettingsUI failed");
                Debug.LogException(e);
            }
        }

        internal static void TriggerFindItSearch()
        {
            try
            {
                Type searchBoxType = Type.GetType("FindIt.GUI.UISearchBox, FindIt");
                if (searchBoxType == null) return;

                FieldInfo instanceField = searchBoxType.GetField("instance", BindingFlags.Public | BindingFlags.Static);
                if (instanceField == null) return;

                object instance = instanceField.GetValue(null);
                if (instance == null) return;

                MethodInfo searchMethod = searchBoxType.GetMethod("Search", BindingFlags.Public | BindingFlags.Instance);
                if (searchMethod == null) return;

                searchMethod.Invoke(instance, null);
            }
            catch (Exception ex)
            {
                Debug.Log($"FindItSorter: Failed to trigger Find It 2 search: {ex.Message}");
            }
        }
    }

    public class LoadingExtension : LoadingExtensionBase
    {
        public override void OnLevelLoaded(LoadMode mode)
        {
            if (mode == LoadMode.LoadAsset || mode == LoadMode.NewAsset)
                return;

            HarmonyHelper.DoOnHarmonyReady(() => Patcher.PatchAll());
            SortConfig.LoadConfigFile();
        }

        public override void OnLevelUnloading()
        {
            Patcher.UnpatchAll();
            SortConfig.priorityLookup.Clear();
            SortConfig.categoryOverrides.Clear();
            SortConfig.originalCategories.Clear();
            SortConfig.growableCategoryOverrides.Clear();
            SortConfig.ploppableCategoryOverrides.Clear();
            SortConfig.hasEntries = false;
            SortConfig.hasBuildingOverrides = false;
        }
    }
}
