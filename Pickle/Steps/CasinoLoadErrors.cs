using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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

        /// <summary>RimLogging takes over Log.Error with a prefix of its own, which logs the error itself.
        /// Ours must run before it; this is where it hands the text on, in case it runs anyway.</summary>
        private const string RimLoggingHooks = "RimWorks.RimLogging.Hijack.LogHooks";

        private static bool done;

        /// <summary>Call before a save is loaded. Main thread only.</summary>
        internal static void Install()
        {
            if (done)
            {
                return;
            }

            done = true;
            if (ModLister.GetActiveModWithIdentifier(CasinoWavesPackageId, ignorePostfix: true) == null)
            {
                Log.Message($"{LogPrefix}{CasinoWavesPackageId} is not active, so no error is ignored");
                return;
            }

            try
            {
                var harmony = new Harmony("stopbuggingme.pickle-steps.casino-load-errors");
                var prefix = new HarmonyMethod(typeof(CasinoLoadErrors), nameof(SkipKnownError)) { priority = int.MaxValue };
                MethodInfo error = AccessTools.Method(typeof(Log), nameof(Log.Error), new[] { typeof(string) });
                harmony.Patch(error, prefix: prefix);

                Type hooks = AccessTools.TypeByName(RimLoggingHooks);
                MethodInfo onError = hooks == null ? null : AccessTools.Method(hooks, "OnError", new[] { typeof(string) });
                if (onError != null)
                {
                    harmony.Patch(onError, prefix: prefix);
                }

                Log.Message($"{LogPrefix}ignoring {CasinoWavesPackageId}'s own load errors: patched Log.Error"
                    + (onError != null ? " and RimLogging's OnError" : ", RimLogging's OnError not found")
                    + "; prefixes on Log.Error: " + string.Join(", ", Harmony.GetPatchInfo(error).Prefixes
                        .Select(p => $"{p.owner} {p.PatchMethod.Name} (priority {p.priority}, returns {p.PatchMethod.ReturnType.Name})")));
            }
            catch (Exception ex)
            {
                Log.Warning($"{LogPrefix}could not patch, so {CasinoWavesPackageId}'s load errors will fail the scenarios: {ex}");
            }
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
