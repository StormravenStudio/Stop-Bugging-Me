using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace StopBuggingMe
{
    /// <summary>
    /// Skips the game's automatic pause while a quieted alert's letter is being received
    /// (research.md, R1). Main thread only. Whatever goes wrong, the game pauses as usual.
    /// </summary>
    internal static class PausePatches
    {
        /// <summary>What is sending a letter right now (see <see cref="ListedAlert.Matches"/>), until
        /// the first letter it sends.</summary>
        private static string source;

        /// <summary>True while a quieted letter is being received.</summary>
        private static bool quieting;

        internal static void Apply(Harmony harmony)
        {
            // Pause() first: it is short enough to be inlined into a caller compiled before it is patched.
            Patch(harmony, AccessTools.Method(typeof(TickManager), nameof(TickManager.Pause), Type.EmptyTypes),
                "TickManager.Pause", nameof(PausePrefix), null);
            Patch(harmony, AccessTools.Method(typeof(LetterStack), nameof(LetterStack.ReceiveLetter),
                    new[] { typeof(Letter), typeof(string), typeof(int), typeof(bool) }),
                "LetterStack.ReceiveLetter", nameof(ReceiveLetterPrefix), nameof(ReceiveLetterFinalizer));
            Patch(harmony, AccessTools.Method(typeof(SignalAction_Letter), "DoAction", new[] { typeof(SignalArgs) }),
                "SignalAction_Letter.DoAction", nameof(DoActionPrefix), nameof(SourceFinalizer));

            // Another mod's method, found by name: only looked for when that mod is loaded.
            if (AlertList.ById(AlertList.CasinoWarningId).Available)
            {
                Type type = AccessTools.TypeByName(AlertList.CasinoWarningType);
                Patch(harmony, type == null ? null : AccessTools.Method(type, AlertList.CasinoWarningMethod, Type.EmptyTypes),
                    AlertList.CasinoWarningSource, nameof(CasinoWarningPrefix), nameof(SourceFinalizer));
            }
        }

        private static void Patch(Harmony harmony, MethodInfo target, string name, string prefix, string finalizer)
        {
            string problem = "it was not found";
            if (target != null)
            {
                try
                {
                    harmony.Patch(target,
                        prefix: new HarmonyMethod(typeof(PausePatches), prefix),
                        finalizer: finalizer == null ? null : new HarmonyMethod(typeof(PausePatches), finalizer));
                    return;
                }
                catch (Exception ex)
                {
                    problem = ex.ToString();
                }
            }

            Log.Warning($"[Stop Bugging Me] Could not patch {name}, so the alerts that depend on it pause as usual: {problem}");
        }

        private static bool PausePrefix() => !quieting;

        private static void ReceiveLetterPrefix(Letter __0, out bool __state)
        {
            __state = quieting;
            string sender = source;
            source = null;
            quieting = ShouldQuiet(__0, sender);
        }

        private static void ReceiveLetterFinalizer(bool __state) => quieting = __state;

        private static void DoActionPrefix(SignalAction_Letter __instance, out string __state)
        {
            __state = source;
            source = __instance.letterLabelKey;
        }

        private static void CasinoWarningPrefix(out string __state)
        {
            __state = source;
            source = AlertList.CasinoWarningSource;
        }

        private static void SourceFinalizer(string __state) => source = __state;

        private static bool ShouldQuiet(Letter letter, string sender)
        {
            try
            {
                StopBuggingMeSettings settings = StopBuggingMeMod.Settings;
                if (settings == null || letter == null)
                {
                    return false;
                }

                ListedAlert alert = AlertList.Find(letter, sender);
                return alert != null && !settings.MayPause(alert);
            }
            catch (Exception ex)
            {
                Log.ErrorOnce($"[Stop Bugging Me] Could not check a letter, so it pauses as usual: {ex}", 0x53424D01);
                return false;
            }
        }
    }
}
