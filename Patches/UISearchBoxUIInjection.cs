using ColossalFramework.UI;
using FindIt.GUI;
using HarmonyLib;
using System;
using UnityEngine;

namespace FindItSorter.Patches
{
    [HarmonyPatch(typeof(UISearchBox), "Start")]
    internal static class UISearchBoxStartInject
    {
        // Combined width of new controls + internal gaps + right padding.
        // priorityToggle(80) + gap(4) + reloadIcon(26) + rightPad(8) = 118
        internal const float InjectedWidth = 120f;

        internal static UICheckBox priorityToggle;
        internal static UISprite reloadConfigIcon;

        internal static void Postfix(UISearchBox __instance)
        {
            try
            {
                UIPanel inputPanel = __instance.inputPanel;
                if (inputPanel == null) return;

                // prio toggle checkbox
                priorityToggle = SamsamTS.UIUtils.CreateCheckBox(inputPanel);
                priorityToggle.name = "FindItSorter_PriorityToggle";
                priorityToggle.isChecked = Settings.EnableCustomSorting.value;
                priorityToggle.width = 80f;
                priorityToggle.label.text = "Priority";
                priorityToggle.label.textScale = 0.8f;
                priorityToggle.tooltip = "Find It Sorter: toggle custom priority sorting";
                priorityToggle.anchor = UIAnchorStyle.Top | UIAnchorStyle.Right;
				
                priorityToggle.eventCheckChanged += (c, isChecked) =>
                {
                    Settings.EnableCustomSorting.value = isChecked;
                    Mod.TriggerFindItSearch();
                };

                // refresh from xml button
                reloadConfigIcon = inputPanel.AddUIComponent<UISprite>();
                reloadConfigIcon.name = "FindItSorter_ReloadConfig";
                reloadConfigIcon.size = new Vector2(26f, 22f);
                reloadConfigIcon.atlas = FindIt.FindIt.atlas;
                reloadConfigIcon.spriteName = "Refresh";
                reloadConfigIcon.tooltip = "Find It Sorter: reload config file";
                reloadConfigIcon.opacity = 0.45f;
                reloadConfigIcon.anchor = UIAnchorStyle.Top | UIAnchorStyle.Right;
				
                reloadConfigIcon.eventClicked += (c, p) =>
                {
                    SortConfig.LoadConfigFile();
                    Mod.TriggerFindItSearch();
                };
                reloadConfigIcon.eventMouseEnter += (c, p) => reloadConfigIcon.opacity = 0.9f;
                reloadConfigIcon.eventMouseLeave += (c, p) => reloadConfigIcon.opacity = 0.45f;

                // extend inputPanel so our controls don't overlap existing filter controls.
                inputPanel.width += InjectedWidth;
                Reposition(inputPanel);

                // FindIt resets inputPanel.width in Show/HideBuildingFilters, always reposition on resize.
                inputPanel.eventSizeChanged += (c, s) => Reposition(inputPanel);
            }
            catch (Exception ex)
            {
                Debug.Log("FindItSorter: UISearchBoxStartInject failed");
                Debug.LogException(ex);
            }
        }

        private static void Reposition(UIPanel inputPanel)
        {
            const float rightPad = 8f;
            const float gap = 4f;
            if (reloadConfigIcon != null) 
				reloadConfigIcon.relativePosition = new Vector3(inputPanel.width - rightPad - reloadConfigIcon.width, 6.5f);
            if (priorityToggle != null && reloadConfigIcon != null) 
				priorityToggle.relativePosition = new Vector3(reloadConfigIcon.relativePosition.x - gap - priorityToggle.width, 10f);
        }
    }

	
	// ****************************************************************************************************
	// FindIt sets inputPanel.width = 859 in ShowBuildingFilters and inputPanel.width = sizeFilterX.position.x in HideBuildingFilters, patch these to alawys apply our injected width. 
	// ****************************************************************************************************
	
    [HarmonyPatch(typeof(UISearchBox), "ShowBuildingFilters")]
    internal static class ShowBuildingFiltersInject
    {
        internal static void Postfix(UISearchBox __instance)
        {
            if (__instance.inputPanel != null) __instance.inputPanel.width += UISearchBoxStartInject.InjectedWidth;
        }
    }

    [HarmonyPatch(typeof(UISearchBox), "HideBuildingFilters")]
    internal static class HideBuildingFiltersInject
    {
        internal static void Postfix(UISearchBox __instance)
        {
            if (__instance.inputPanel != null) __instance.inputPanel.width += UISearchBoxStartInject.InjectedWidth;
        }
    }
}
