using System;
using System.Collections.Generic;
using HarmonyLib;
using Verse;
using static StopBuggingMe.Steps.Harness;

namespace StopBuggingMe.Steps
{
    /// <summary>
    /// Night Horror - Casino Waves logs three errors of its own on every load of a save, and Pickle
    /// fails a scenario on any error. This drops exactly those three, only while that mod is active, and
    /// logs a plain message instead (contracts/test-steps.md). Test tooling only.
    /// </summary>
    internal static class CasinoLoadErrors
    {
        private const string CasinoWavesPackageId = "walter.nighthorror";

        private static readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.Ordinal)
        {
            "Cannot fill dictionary because there are no values. label=corpseRemovalTick",
            "Cannot fill dictionary because there are no values. label=monsterCorpseRemovalTick",
            "Cannot fill dictionary because there are no keys. label=currentBosses",
        };

        private static bool installed;

        /// <summary>Call before a save is loaded. Main thread only.</summary>
        internal static void Install()
        {
            if (installed || ModLister.GetActiveModWithIdentifier(CasinoWavesPackageId, ignorePostfix: true) == null)
            {
                return;
            }

            new Harmony("stopbuggingme.pickle-steps.casino-load-errors").Patch(
                AccessTools.Method(typeof(Log), nameof(Log.Error), new[] { typeof(string) }),
                prefix: new HarmonyMethod(typeof(CasinoLoadErrors), nameof(SkipKnownError)));
            installed = true;
        }

        private static bool SkipKnownError(string __0)
        {
            if (__0 == null || !Ignored.Contains(__0))
            {
                return true;
            }

            Log.Message($"{LogPrefix}ignored an error of {CasinoWavesPackageId}, not of this mod: {__0}");
            return false;
        }
    }
}
