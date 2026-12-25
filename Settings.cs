using ColossalFramework;
using ColossalFramework.IO;

namespace FindItSorter
{
    public enum SortingFilterMode
    {
        Always = 0,
        SingleCategoryOnly = 1
    }

    internal static class Settings
    {
        internal const string SettingsFileName = "FindItSorterSettings";

        internal static readonly SavedBool EnableCustomSorting =
            new SavedBool("enableCustomSorting", SettingsFileName, true, true);

        internal static readonly SavedInt SortingMode =
            new SavedInt("sortingMode", SettingsFileName, (int)SortingFilterMode.Always, true);

        internal static void EnsureRegistered()
        {
            try { GameSettings.AddSettingsFile(new SettingsFile { fileName = SettingsFileName }); }
            catch { /* already registered on a prior enable */ }
        }
    }
}
