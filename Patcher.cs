using HarmonyLib;
using System.Reflection;
using UnityEngine;

namespace FindItSorter
{
    internal static class Patcher
    {
        private const string HarmonyId = "spence.FindItSorter";
        private static bool patched = false;

        public static void PatchAll()
        {
            if (patched) return;

            Debug.Log("FindItSorter: Patching...");
            patched = true;

            var harmony = new Harmony(HarmonyId);
            harmony.PatchAll(Assembly.GetExecutingAssembly());
        }

        public static void UnpatchAll()
        {
            if (!patched) return;

            var harmony = new Harmony(HarmonyId);
            harmony.UnpatchAll(HarmonyId);
            patched = false;

            Debug.Log("FindItSorter: Reverted...");
        }
    }
}
