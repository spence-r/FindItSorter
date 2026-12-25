using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ColossalFramework.IO;
using ColossalFramework.UI;
using FindIt;
using FindIt.GUI;

namespace FindItSorter
{
    internal static class SortConfig
    {
        internal static readonly string ModName = "FindItSorter";
        internal static readonly string ConfigFolder = DataLocation.localApplicationData;
        internal static readonly string ConfigFileName = ModName + ".ini";
        internal static readonly string ExportFileName = ModName + "_EXPORT.ini";
        internal static readonly string IgnoreFileName = ModName + "Ignore.ini";
        internal static readonly string ConfigFilePath = ConfigFolder + "\\" + ConfigFileName;
        internal static readonly string ExportFilePath = ConfigFolder + "\\" + ExportFileName;
        internal static readonly string IgnoreFilePath = ConfigFolder + "\\" + IgnoreFileName;

        internal static readonly Dictionary<string, int> priorityLookup = new Dictionary<string, int>();
        internal static readonly Dictionary<string, string> categoryOverrides = new Dictionary<string, string>();
        internal static readonly Dictionary<string, object> originalCategories = new Dictionary<string, object>();
        internal static readonly Dictionary<string, UIFilterGrowable.Category> growableCategoryOverrides = new Dictionary<string, UIFilterGrowable.Category>();
        internal static readonly Dictionary<string, UIFilterPloppable.Category> ploppableCategoryOverrides = new Dictionary<string, UIFilterPloppable.Category>();
        internal static bool hasEntries = false;
        internal static bool hasBuildingOverrides = false;
        internal static bool categoryOverridesPending = false;

        private enum SectionKind { None, Mutable, Growable, Ploppable, BuildingsBoth, Unknown }

        private static void ClassifySection(string section, int currentLine,
            out SectionKind kind, out string sectionString,
            out UIFilterGrowable.Category growableCat,
            out UIFilterPloppable.Category ploppableCat)
        {
            sectionString = null;
            growableCat = UIFilterGrowable.Category.None;
            ploppableCat = UIFilterPloppable.Category.None;

            // Convenience aliases 
            if (section.Equals("BuildingsUnsorted", StringComparison.OrdinalIgnoreCase))
            {
                kind = SectionKind.BuildingsBoth;
                growableCat = UIFilterGrowable.Category.Unsorted;
                ploppableCat = UIFilterPloppable.Category.Unsorted;
                return;
            }
            if (section.Equals("GrowableUnsorted", StringComparison.OrdinalIgnoreCase))
            {
                kind = SectionKind.Growable;
                growableCat = UIFilterGrowable.Category.Unsorted;
                return;
            }
            if (section.Equals("PloppableUnsorted", StringComparison.OrdinalIgnoreCase))
            {
                kind = SectionKind.Ploppable;
                ploppableCat = UIFilterPloppable.Category.Unsorted;
                return;
            }

            // Mutable categories (prop / tree / network) 
            if (Enum.IsDefined(typeof(Asset.PropType), section) ||
                Enum.IsDefined(typeof(Asset.TreeType), section) ||
                Enum.IsDefined(typeof(Asset.NetworkType), section))
            {
                kind = SectionKind.Mutable;
                sectionString = section;
                return;
            }

            // Growable category
            try
            {
                UIFilterGrowable.Category gc = (UIFilterGrowable.Category)Enum.Parse(typeof(UIFilterGrowable.Category), section, true);
                if (gc != UIFilterGrowable.Category.None && gc != UIFilterGrowable.Category.All)
                {
                    kind = SectionKind.Growable;
                    growableCat = gc;
                    return;
                }
            }
            catch { }

            // Ploppable category
            try
            {
                UIFilterPloppable.Category pc = (UIFilterPloppable.Category)Enum.Parse(typeof(UIFilterPloppable.Category), section, true);
                if (pc != UIFilterPloppable.Category.None && pc != UIFilterPloppable.Category.All)
                {
                    kind = SectionKind.Ploppable;
                    ploppableCat = pc;
                    return;
                }
            }
            catch { }

            Debug.Log($"{ModName}: Line {currentLine}: unknown category \"{section}\". Entries below will be ignored until next section.");
            kind = SectionKind.Unknown;
        }

        internal static bool LoadConfigFile()
        {
            priorityLookup.Clear();
            categoryOverrides.Clear();
            growableCategoryOverrides.Clear();
            ploppableCategoryOverrides.Clear();
            hasBuildingOverrides = false;

            if (!File.Exists(ConfigFilePath))
            {
                hasEntries = false;
                return false;
            }

            int currentLine = 0;
            try
            {
                string line;
                SectionKind currentSectionKind = SectionKind.None;
                string currentSectionString = null;
                UIFilterGrowable.Category currentGrowableCat = UIFilterGrowable.Category.None;
                UIFilterPloppable.Category currentPloppableCat = UIFilterPloppable.Category.None;
                StreamReader reader = new StreamReader(ConfigFilePath);
                while ((line = reader.ReadLine()) != null)
                {
                    currentLine++;
                    line = line.Trim();

                    if (line.Equals(""))
                        continue;

                    // full-line comments
                    if (line.StartsWith("#"))
                        continue;

                    // section heading: @@CategoryName
                    if (line.StartsWith("@@"))
                    {
                        string section = line.Substring(2).Trim();
                        if (string.IsNullOrEmpty(section))
                        {
                            currentSectionKind = SectionKind.None;
                            currentSectionString = null;
                            continue;
                        }
                        ClassifySection(section, currentLine,
                            out currentSectionKind,
                            out currentSectionString,
                            out currentGrowableCat,
                            out currentPloppableCat);
                        continue;
                    }

                    // split only on the first ", " — prefab names are allowed to contain commas
                    int sep = line.IndexOf(", ");
                    if (sep < 0)
                    {
                        Debug.Log($"{ModName}: Line {currentLine}: expected \"priority, prefabName\". Skipping.");
                        continue;
                    }

                    if (!int.TryParse(line.Substring(0, sep).Trim(), out int priority))
                    {
                        Debug.Log($"{ModName}: Line {currentLine}: first field must be a number. Skipping.");
                        continue;
                    }

                    string prefabName = line.Substring(sep + 2).Trim();
                    if (prefabName.Length == 0)
                    {
                        Debug.Log($"{ModName}: Line {currentLine}: missing prefab name. Skipping.");
                        continue;
                    }

                    priorityLookup[prefabName] = priority;

                    switch (currentSectionKind)
                    {
                        case SectionKind.Mutable:
                            categoryOverrides[prefabName] = currentSectionString;
                            break;
                        case SectionKind.Growable:
                            growableCategoryOverrides[prefabName] = currentGrowableCat;
                            break;
                        case SectionKind.Ploppable:
                            ploppableCategoryOverrides[prefabName] = currentPloppableCat;
                            break;
                        case SectionKind.BuildingsBoth:
                            growableCategoryOverrides[prefabName] = currentGrowableCat;
                            ploppableCategoryOverrides[prefabName] = currentPloppableCat;
                            break;
                        // None / Unknown: priority still handled without a category override
                    }
                }
                reader.Close();

                hasEntries = priorityLookup.Count > 0;
                hasBuildingOverrides = growableCategoryOverrides.Count > 0 || ploppableCategoryOverrides.Count > 0;
                Debug.Log($"{ModName}: Loaded {priorityLookup.Count} priority entries, {categoryOverrides.Count} prop/tree/network overrides, {growableCategoryOverrides.Count} growable overrides, {ploppableCategoryOverrides.Count} ploppable overrides.");

                if (categoryOverrides.Count > 0 && (AssetTagList.instance == null || AssetTagList.instance.assets == null || AssetTagList.instance.assets.Count == 0))
                {
                    categoryOverridesPending = true;
                    Debug.Log($"{ModName}: Find It 2 not ready yet, deferring category overrides.");
                }
                else
                {
                    ApplyCategoryOverrides();
                    categoryOverridesPending = false;
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.Log($"{ModName}: Error reading config at line {currentLine}: {ex.Message}");
                hasEntries = priorityLookup.Count > 0;
                return false;
            }
        }

        private static bool TryFindAsset(string configName, out Asset asset)
        {
            asset = null;
            if (AssetTagList.instance == null || AssetTagList.instance.assets == null) return false;

            var assets = AssetTagList.instance.assets;
            string name = configName;

            // strip _Data suffix if present
            if (name.EndsWith("_Data")) name = name.Substring(0, name.Length - 5);

            // try exact match first
            if (assets.TryGetValue(name, out asset)) return true;

            // trimmed fallback (handles asset names with trailing spaces, which are allowed)
            string trimmed = name.Trim();
            foreach (var kvp in assets)
            {
                if (kvp.Key.Trim() == trimmed)
                {
                    asset = kvp.Value;
                    return true;
                }
            }

            return false;
        }

        internal static void RestoreCategoryOverrides()
        {
            if (AssetTagList.instance == null || AssetTagList.instance.assets == null) return;

            foreach (var kvp in originalCategories)
            {
                Asset asset;
                if (!TryFindAsset(kvp.Key, out asset))
                    continue;

                if (kvp.Value is Asset.PropType)
                    asset.propType = (Asset.PropType)kvp.Value;
                else if (kvp.Value is Asset.TreeType)
                    asset.treeType = (Asset.TreeType)kvp.Value;
                else if (kvp.Value is Asset.NetworkType)
                    asset.networkType = (Asset.NetworkType)kvp.Value;
            }
            originalCategories.Clear();
        }

        internal static void ApplyCategoryOverrides()
        {
            if (AssetTagList.instance == null || AssetTagList.instance.assets == null) return;

            RestoreCategoryOverrides();

            foreach (var kvp in categoryOverrides)
            {
                Asset asset;
                if (!TryFindAsset(kvp.Key, out asset))
                {
                    Debug.Log($"{ModName}: Category override: asset \"{kvp.Key}\" not found in Find It 2.");
                    continue;
                }

                string categoryName = kvp.Value;

                // try PropType
                if (asset.assetType == Asset.AssetType.Prop || asset.assetType == Asset.AssetType.Decal)
                {
                    try
                    {
                        Asset.PropType newType = (Asset.PropType)Enum.Parse(typeof(Asset.PropType), categoryName, true);
                        originalCategories[kvp.Key] = asset.propType;
                        asset.propType = newType;
                        continue;
                    }
                    catch { }
                }

                // try TreeType
                if (asset.assetType == Asset.AssetType.Tree)
                {
                    try
                    {
                        Asset.TreeType newType = (Asset.TreeType)Enum.Parse(typeof(Asset.TreeType), categoryName, true);
                        originalCategories[kvp.Key] = asset.treeType;
                        asset.treeType = newType;
                        continue;
                    }
                    catch { }
                }

                // try NetworkType
                if (asset.assetType == Asset.AssetType.Network)
                {
                    try
                    {
                        Asset.NetworkType newType = (Asset.NetworkType)Enum.Parse(typeof(Asset.NetworkType), categoryName, true);
                        originalCategories[kvp.Key] = asset.networkType;
                        asset.networkType = newType;
                        continue;
                    }
                    catch { }
                }

                Debug.Log($"{ModName}: Category override: \"{categoryName}\" is not a valid category for asset \"{kvp.Key}\" (type: {asset.assetType}). Cross-type moves are not supported.");
            }
        }

        internal static void ExportFindItAssets(bool onlyUncategorized = false)
        {
            if (AssetTagList.instance == null || AssetTagList.instance.assets == null)
            {
                Debug.Log($"{ModName}: Cannot export - Find It 2 asset list not available.");
                return;
            }

            try
            {
                IEnumerable<Asset> source = AssetTagList.instance.assets.Values.Where(a => a.prefab != null);
                HashSet<string> ignoredPrefabNames = LoadExportIgnoreNames();

                if (ignoredPrefabNames.Count > 0)
                {
                    source = source.Where(a => !ignoredPrefabNames.Contains(NormalizePrefabName(a.name)));
                }

                if (onlyUncategorized)
                {
                    source = source.Where(a =>
                    {
                        string key = a.name;
                        if (key != null && key.EndsWith("_Data"))
                            key = key.Substring(0, key.Length - 5);
                        return !priorityLookup.ContainsKey(key)
                            && !priorityLookup.ContainsKey(a.name)
                            && (key == null || !priorityLookup.ContainsKey(key.Trim()));
                    });
                }

                var sorted = source
                    .OrderBy(a => a.assetType.ToString())
                    .ThenBy(a => GetCategoryName(a))
                    .ThenBy(a => a.title)
                    .ToList();

                StreamWriter writer = new StreamWriter(ExportFilePath);
                writer.WriteLine("# FindItSorter - Exported Find It 2 Assets");
                if (onlyUncategorized) writer.WriteLine("# (Uncategorized only: assets not present in FindItSorter.ini)");
                writer.WriteLine("# Format: priority, prefabName");
                writer.WriteLine("# Use @@CategoryName headings to recategorize assets beneath them.");
                writer.WriteLine("# Lower numbers appear first. Assets without entries keep Find It 2's default order.");
                writer.WriteLine("# Copy desired lines into your FindItSorter.ini and adjust priorities.");

                string lastSection = null;
                foreach (Asset asset in sorted)
                {
                    string category = GetCategoryName(asset);
                    string section = !string.IsNullOrEmpty(category)
                        ? asset.assetType.ToString() + " | " + category
                        : asset.assetType.ToString();

                    if (section != lastSection)
                    {
                        writer.WriteLine();
                        writer.WriteLine("# ============================================================");
                        writer.WriteLine($"#   {asset.assetType}");
                        writer.WriteLine("# ============================================================");
                        if (!string.IsNullOrEmpty(category))
                            writer.WriteLine($"@@{category}");
                        lastSection = section;
                    }

                    writer.WriteLine($"99999, {asset.name}");
                }

                writer.Close();
                Debug.Log($"{ModName}: Exported {sorted.Count} assets to {ExportFilePath}");

                System.Diagnostics.Process.Start(ExportFilePath);
            }
            catch (Exception ex)
            {
                Debug.Log($"{ModName}: Export failed: {ex.Message}");
                if (UIView.GetAView() != null)
                {
                    ExceptionPanel panel = UIView.library.ShowModal<ExceptionPanel>("ExceptionPanel");
                    panel.SetMessage("Find It Sorter", $"Export failed:\n{ex.Message}", false);
                }
            }
        }

        private static HashSet<string> LoadExportIgnoreNames()
        {
            HashSet<string> ignoredPrefabNames = new HashSet<string>(StringComparer.Ordinal);
            if (!File.Exists(IgnoreFilePath)) return ignoredPrefabNames;

            try
            {
                using (StreamReader reader = new StreamReader(IgnoreFilePath))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        line = line.Trim();
                        if (line.Length == 0 || line.StartsWith("#"))
                            continue;

                        string prefabName = NormalizePrefabName(line);
                        if (prefabName.Length > 0)
                            ignoredPrefabNames.Add(prefabName);
                    }
                }
            }
            catch (Exception ex)
            {
                ignoredPrefabNames.Clear();
                Debug.Log($"{ModName}: Could not read {IgnoreFileName}; export ignore list will not be applied: {ex.Message}");
            }

            return ignoredPrefabNames;
        }

        private static string NormalizePrefabName(string prefabName)
        {
            if (string.IsNullOrEmpty(prefabName)) return string.Empty;

            string normalized = prefabName.Trim();
            if (normalized.EndsWith("_Data")) normalized = normalized.Substring(0, normalized.Length - 5);

            return normalized.Trim();
        }

        private static string GetCategoryName(Asset asset)
        {
            switch (asset.assetType)
            {
                case Asset.AssetType.Prop:
                case Asset.AssetType.Decal:
                    return asset.propType.ToString();
                case Asset.AssetType.Tree:
                    return asset.treeType.ToString();
                case Asset.AssetType.Network:
                    return asset.networkType.ToString();
                case Asset.AssetType.Growable:
                case Asset.AssetType.Rico:
                {
                    BuildingInfo bi = asset.prefab as BuildingInfo;
                    if (bi == null) return "";
                    UIFilterGrowable.Category gc = UIFilterGrowable.GetCategory(bi.m_class);
                    if (gc == UIFilterGrowable.Category.Unsorted) return "GrowableUnsorted";
                    return gc.ToString();
                }
                case Asset.AssetType.Ploppable:
                {
                    BuildingInfo bi = asset.prefab as BuildingInfo;
                    if (bi == null) return "";
                    UIFilterPloppable.Category pc = UIFilterPloppable.GetCategory(bi.m_class);
                    if (pc == UIFilterPloppable.Category.Unsorted) return "PloppableUnsorted";
                    return pc.ToString();
                }
                default:
                    return "";
            }
        }

        internal static void EditConfigFile()
        {
            if (!File.Exists(ConfigFilePath))
            {
                try
                {
                    StreamWriter writer = new StreamWriter(ConfigFilePath);
                    writer.WriteLine("# FindItSorter configuration file");
                    writer.WriteLine("# Format: priority, prefabName");
                    writer.WriteLine("#");
                    writer.WriteLine("# priority   = sort order number (lower = earlier in list)");
                    writer.WriteLine("# prefabName = internal prefab name (use Export to get these)");
                    writer.WriteLine("#");
                    writer.WriteLine("# To recategorize assets into a different sub-tab, place them under");
                    writer.WriteLine("# a @@CategoryName heading. All entries below the heading inherit");
                    writer.WriteLine("# that category until the next heading or end of file.");
                    writer.WriteLine("#");
                    writer.WriteLine("# Valid categories:");
                    writer.WriteLine("#   Props: PropsIndustrial, PropsParks, PropsCommon, PropsResidential,");
                    writer.WriteLine("#          PropsBillboards, PropsSpecialBillboards, PropsLights, Natural,");
                    writer.WriteLine("#          Unsorted, PropsMarker, PropsTree, PropsMoterVehicle,");
                    writer.WriteLine("#          PropsRailwayVehicle, PropsAircraft, PropsWaterCraft, PropsUnsortedVehicle");
                    writer.WriteLine("#   Trees: SmallTree, MediumTree, LargeTree");
                    writer.WriteLine("#   Networks: TinyRoads, SmallRoads, MediumRoads, LargeRoads, Highway,");
                    writer.WriteLine("#             Path, ZonablePath, Fence, WaterStructures, Utility,");
                    writer.WriteLine("#             Train, Metro, Aircraft, Unsorted");
                    writer.WriteLine("#   Growable/RICO: ResidentialLow, ResidentialHigh, ResidentialLowEco,");
                    writer.WriteLine("#             ResidentialHighEco, ResidentialWallToWall, CommercialLow,");
                    writer.WriteLine("#             CommercialHigh, CommercialEco, CommercialWallToWall,");
                    writer.WriteLine("#             OfficeGeneric, OfficeHightech, OfficeFinancial, OfficeWallToWall,");
                    writer.WriteLine("#             Industrial, Farming, Forestry, Oil, Ore,");
                    writer.WriteLine("#             CommercialLeisure, CommercialTourism, GrowableUnsorted");
                    writer.WriteLine("#   Ploppable: Electricity, Water, Garbage, Healthcare, FireDepartment,");
                    writer.WriteLine("#             Police, Education, PublicTransport, Beautification, Monuments,");
                    writer.WriteLine("#             PlayerIndustry, Disaster, PlayerEducation, VarsitySports,");
                    writer.WriteLine("#             Fishing, ServicePoint, PloppableUnsorted");
                    writer.WriteLine("#   Aliases: BuildingsUnsorted (= both Growable + Ploppable Unsorted)");
                    writer.WriteLine("#");
                    writer.WriteLine("# NOTE: Plain @@Unsorted routes to PropType.Unsorted (backward compat).");
                    writer.WriteLine("# Use @@GrowableUnsorted / @@PloppableUnsorted / @@BuildingsUnsorted");
                    writer.WriteLine("# for the building-tab Unsorted buckets.");
                    writer.WriteLine("#");
                    writer.WriteLine("# Buildings use filter-time remapping (m_class untouched); zoning, RICO");
                    writer.WriteLine("# demand, park area, and monument groups are unaffected. Picker still");
                    writer.WriteLine("# auto-selects the real sub-tab. Cross-type moves (growable->ploppable)");
                    writer.WriteLine("# are silently ignored.");
                    writer.WriteLine("#");
                    writer.WriteLine("# NOTE: Only the FIRST \", \" splits priority from prefab name,");
                    writer.WriteLine("# so asset names containing commas or '#' are fine. Only lines");
                    writer.WriteLine("# starting with '#' are treated as comments.");
                    writer.WriteLine("#");
                    writer.WriteLine("# Examples:");
                    writer.WriteLine("# 00010, Road Sign 01");
                    writer.WriteLine("# 00010, Road Sign 02");
                    writer.WriteLine("#");
                    writer.WriteLine("# @@PropsLights");
                    writer.WriteLine("# 00100, My Custom Light");
                    writer.Close();
                }
                catch (Exception ex)
                {
                    Debug.Log($"{ModName}: Failed to create config template: {ex.Message}");
                }
            }

            System.Diagnostics.Process.Start(ConfigFilePath);
        }
    }
}
