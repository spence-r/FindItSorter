using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using FindIt.GUI;
using UnityEngine;

namespace FindItSorter.Patches
{
    [HarmonyPatch(typeof(UIFilterTagPanel), "UpdateCustomTagList")]
    public static class TagRefreshPatch
    {
        public static void Postfix()
        {
            SortConfig.LoadConfigFile();
            Debug.Log("FindItSorter: Config reloaded via custom tag refresh.");
        }
    }

    [HarmonyPatch(typeof(UISearchBox), "Search")]
    public static class SearchPrefix
    {
        public static void Prefix()
        {
            if (SortConfig.categoryOverridesPending)
            {
                SortConfig.ApplyCategoryOverrides();
                SortConfig.categoryOverridesPending = false;
            }
        }
    }

    [HarmonyPatch(typeof(UISearchBox), "Search")]
    public static class SearchPostfix
    {
        // Cached reflection for FindIt2's internal Settings fields
        private static Type settingsType;
        private static FieldInfo useRelevanceSortField;
        private static FieldInfo showInstancesCounterField;
        private static FieldInfo instanceCounterSortField;
        private static bool reflectionInitialized = false;

        private static bool IsSingleCategoryView(UISearchBox searchBox)
        {
            try
            {
                if (searchBox.typeFilter == null) return false;
                var type = (UISearchBox.DropDownOptions)searchBox.typeFilter.selectedIndex;

                switch (type)
                {
                    case UISearchBox.DropDownOptions.All:
                        return false;

                    case UISearchBox.DropDownOptions.Prop:
                        return UIFilterProp.instance != null
                            && !UIFilterProp.instance.IsAllSelected()
                            && CountSelectedToggles(UIFilterProp.instance.toggles, (int)UIFilterProp.Category.All) == 1;

                    case UISearchBox.DropDownOptions.Tree:
                        return UIFilterTree.instance != null
                            && !UIFilterTree.instance.IsAllSelected()
                            && CountSelectedToggles(UIFilterTree.instance.toggles, (int)UIFilterTree.Category.All) == 1;

                    case UISearchBox.DropDownOptions.Network:
                        return UIFilterNetwork.instance != null
                            && !UIFilterNetwork.instance.IsAllSelected()
                            && CountSelectedToggles(UIFilterNetwork.instance.toggles, (int)UIFilterNetwork.Category.All) == 1;

                    case UISearchBox.DropDownOptions.Growable:
                    case UISearchBox.DropDownOptions.Rico:
                    case UISearchBox.DropDownOptions.GrwbRico:
                        return UIFilterGrowable.instance != null
                            && !UIFilterGrowable.instance.IsAllSelected()
                            && CountSelectedToggles(UIFilterGrowable.instance.toggles, (int)UIFilterGrowable.Category.All) == 1;

                    case UISearchBox.DropDownOptions.Ploppable:
                        return UIFilterPloppable.instance != null
                            && !UIFilterPloppable.instance.IsAllSelected()
                            && CountSelectedToggles(UIFilterPloppable.instance.toggles, (int)UIFilterPloppable.Category.All) == 1;

                    case UISearchBox.DropDownOptions.Decal:
                        return true;

                    default:
                        return false;
                }
            }
            catch
            {
                return false;
            }
        }

        private static int CountSelectedToggles(ColossalFramework.UI.UICheckBox[] toggles, int categoryCount)
        {
            if (toggles == null) return 0;
            int count = 0;
            for (int i = 0; i < categoryCount && i < toggles.Length; i++)
            {
                if (toggles[i] != null && toggles[i].isChecked)
                    count++;
            }
            return count;
        }

        private static void InitReflection()
        {
            if (reflectionInitialized) return;
            reflectionInitialized = true;

            try
            {
                settingsType = Type.GetType("FindIt.Settings, FindIt");
                if (settingsType == null) return;

                useRelevanceSortField = settingsType.GetField("useRelevanceSort", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                showInstancesCounterField = settingsType.GetField("showInstancesCounter", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                instanceCounterSortField = settingsType.GetField("instanceCounterSort", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            }
            catch (Exception ex)
            {
                Debug.Log($"FindItSorter: Failed to init reflection: {ex.Message}");
            }
        }

        public static void Postfix(UISearchBox __instance)
        {
            try
            {
                // Skip reordering when there are no entries or priority sorting is off.
                if (!SortConfig.hasEntries) return;
                if (!Settings.EnableCustomSorting.value) return;

                InitReflection();

                // Early exit: instance count sorting active
                if (showInstancesCounterField != null && instanceCounterSortField != null)
                {
                    bool showCounter = (bool)showInstancesCounterField.GetValue(null);
                    int counterSort = (int)instanceCounterSortField.GetValue(null);
                    if (showCounter && counterSort != 0) return;
                }

                // Early exit: recent download sorting active (useRelevanceSort == false)
                if (useRelevanceSortField != null)
                {
                    bool useRelevance = (bool)useRelevanceSortField.GetValue(null);
                    if (!useRelevance) return;
                }

                // Early exit: single-category-only mode skips sorting when multiple sub-categories are selected
                if ((SortingFilterMode)Settings.SortingMode.value == SortingFilterMode.SingleCategoryOnly)
                {
                    if (!IsSingleCategoryView(__instance)) return;
                }

                var scrollPanel = __instance.scrollPanel;
                if (scrollPanel == null) return;

                var itemsData = scrollPanel.itemsData;
                if (itemsData == null || itemsData.m_size == 0) return;

                // Copy current items to a temp list
                int count = itemsData.m_size;
                List<UIScrollPanelItem.ItemData> tempList = new List<UIScrollPanelItem.ItemData>(count);
                Dictionary<UIScrollPanelItem.ItemData, int> originalIndex = new Dictionary<UIScrollPanelItem.ItemData, int>(count);

                for (int i = 0; i < count; i++)
                {
                    var item = itemsData.m_buffer[i];
                    tempList.Add(item);
                    originalIndex[item] = i;
                }

                // Detect if there's active search text (affects tiebreaker strategy)
                bool hasSearchText = __instance.input != null
                    && !string.IsNullOrEmpty(__instance.input.text)
                    && __instance.input.text.Trim().Length > 0;

                // Sort with custom comparer
                tempList.Sort(new FindItSortComparer(originalIndex, hasSearchText));

                // Copy sorted data back into the buffer
                for (int i = 0; i < count; i++)
                {
                    itemsData.m_buffer[i] = tempList[i];
                }

                // Rebuild searchResultList to match new order (critical for Picker)
                __instance.searchResultList.Clear();
                for (int i = 0; i < count; i++)
                {
                    __instance.searchResultList.Add(itemsData.m_buffer[i].name);
                }

                // Refresh display
                scrollPanel.DisplayAt(0);
            }
            catch (Exception ex)
            {
                Debug.Log($"FindItSorter: Postfix error: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Hybrid sort comparer.
    ///
    /// Without search text (browsing):
    ///   - Prioritized items first, sorted by priority value
    ///   - Unprioritized items after, in original FindIt2 order 
    ///
    /// With search text (searching):
    ///   - Primary: relevance score descending (best matches first)
    ///   - Tiebreaker: custom priority (lower = earlier), then original index
    ///   Priority enhances ordering among equally-relevant results, but a low-relevance item never leapfrogs a high-relevance one.
    /// </summary>
    internal class FindItSortComparer : IComparer<UIScrollPanelItem.ItemData>
    {
        private readonly Dictionary<UIScrollPanelItem.ItemData, int> originalIndex;
        private readonly bool hasSearchText;

        public FindItSortComparer(Dictionary<UIScrollPanelItem.ItemData, int> originalIndex, bool hasSearchText)
        {
            this.originalIndex = originalIndex;
            this.hasSearchText = hasSearchText;
        }

        public int Compare(UIScrollPanelItem.ItemData x, UIScrollPanelItem.ItemData y)
        {
            string nameX = GetLookupName(x);
            string nameY = GetLookupName(y);

            int priX = 0, priY = 0;
            bool hasX = nameX != null && SortConfig.priorityLookup.TryGetValue(nameX, out priX);
            bool hasY = nameY != null && SortConfig.priorityLookup.TryGetValue(nameY, out priY);

            if (hasSearchText)
            {
                // Searching: relevance score is primary, priority is tiebreaker
                float scoreX = x.asset != null ? x.asset.score : 0f;
                float scoreY = y.asset != null ? y.asset.score : 0f;
                int scoreCmp = scoreY.CompareTo(scoreX); // descending — best matches first
                if (scoreCmp != 0) return scoreCmp;

                // Same relevance: prioritized items before unprioritized
                if (hasX && !hasY) return -1;
                if (!hasX && hasY) return 1;

                // Both prioritized at same relevance: lower priority value wins
                if (hasX && hasY)
                {
                    int priCmp = priX.CompareTo(priY);
                    if (priCmp != 0) return priCmp;
                }

                // Final fallback: original FindIt order
                return originalIndex[x].CompareTo(originalIndex[y]);
            }
            else
            {
                // Browsing: priority is primary, original order is tiebreaker
                if (hasX && !hasY) return -1;
                if (!hasX && hasY) return 1;

                if (hasX && hasY)
                {
                    int priCmp = priX.CompareTo(priY);
                    if (priCmp != 0) return priCmp;
                }

                return originalIndex[x].CompareTo(originalIndex[y]);
            }
        }

        private static string GetLookupName(UIScrollPanelItem.ItemData item)
        {
            if (item.asset == null || item.asset.prefab == null) return null;
            string name = item.asset.prefab.name;
            if (name.EndsWith("_Data")) name = name.Substring(0, name.Length - 5);
            return name.Trim();
        }
    }
}
