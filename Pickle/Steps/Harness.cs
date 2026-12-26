using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorks.Pickle.Runtime;
using Verse;
using static StopBuggingMe.Steps.Harness;

namespace StopBuggingMe.Steps
{
    /// <summary>
    /// Shared plumbing for the steps. Test tooling only, never shipped in the mod's DLL.
    ///
    /// Threading: once a game is running, Pickle calls steps on a thread-pool thread, and RimWorld
    /// refuses map access there. Every step does ALL of its game access inside OnMain, which posts the
    /// work to Pickle's main-thread queue and hands back the result. Nothing touches the game after an
    /// await. Waiting is done by polling with OnMain between awaits, never by blocking the main thread.
    /// </summary>
    internal static class Harness
    {
        internal const string LogPrefix = "[StopBuggingMe tests] ";
        internal const string PackageId = "stormravenstudio.stopbuggingme";

        /// <summary>Runs <paramref name="work"/> on the game's main thread and returns its result. An
        /// exception it throws (including a failed ctx.Assert/Require) faults the returned task.</summary>
        internal static Task<T> OnMain<T>(Func<T> work)
        {
            var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            PickleDriver.Post(() =>
            {
                try
                {
                    tcs.SetResult(work());
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });
            return tcs.Task;
        }

        internal static Task OnMain(Action work) => OnMain(() => { work(); return true; });

        /// <summary>Polls the condition on the main thread until it is true. False when the timeout
        /// (real time) passes first.</summary>
        internal static async Task<bool> PollUntil(PickleContext ctx, Func<bool> condition, double timeoutSeconds, int framesBetween = 5)
        {
            Stopwatch clock = Stopwatch.StartNew();
            while (true)
            {
                if (await OnMain(condition))
                {
                    return true;
                }

                if (clock.Elapsed.TotalSeconds > timeoutSeconds)
                {
                    return false;
                }

                await ctx.WaitFrames(framesBetween);
            }
        }

        /// <summary>Every letter in the stack or the message history. Main thread only.</summary>
        internal static HashSet<Letter> Letters()
        {
            var letters = new HashSet<Letter>(Find.LetterStack.LettersListForReading);
            letters.UnionWith(Find.Archive.ArchivablesListForReading.OfType<Letter>());
            return letters;
        }

        /// <summary>Speed, pause state, option and letters on the stack, for failure messages. Main
        /// thread only.</summary>
        internal static string DescribePlay()
        {
            if (Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
            {
                return $"no game is being played (program state {Current.ProgramState})";
            }

            TickManager ticks = Find.TickManager;
            return $"speed {ticks.CurTimeSpeed}, paused {ticks.Paused}, forced normal speed {ticks.slower.ForcedNormalSpeed}, "
                + $"tick {ticks.TicksGame}, automatic pause option {Prefs.AutomaticPauseMode}, letters on the stack: "
                + string.Join(", ", Find.LetterStack.LettersListForReading.Select(l => l.Label.ToString()));
        }

        /// <summary>This mod as it is running, or a failed setup. Main thread only.</summary>
        internal static ModContentPack RequireOwnMod(PickleContext ctx)
        {
            ModContentPack mod = OwnMod();
            ctx.Require(mod != null, $"the mod {PackageId} is not among the running mods");
            return mod;
        }

        internal static ModContentPack OwnMod() => LoadedModManager.RunningModsListForReading
            .FirstOrDefault(m => string.Equals(m.PackageId, PackageId, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>A copy of the errors and warnings logged while the game started, taken when Pickle
    /// builds its step table, before any scenario.</summary>
    [PickleEntry]
    public static class StartupLogSnapshot
    {
        private static List<LogMessage> messages;

        public static void Init()
        {
            messages ??= Log.Messages
                .Where(m => m.type == LogMessageType.Warning || m.type == LogMessageType.Error)
                .ToList();
        }

        /// <summary>Main thread only.</summary>
        internal static List<LogMessage> Messages
        {
            get
            {
                Init();
                return messages;
            }
        }
    }

    /// <summary>The load checks of loads-cleanly.feature. A line involves this mod when its text or
    /// stack trace names the mod's namespace, package ID, folder, assemblies or name.</summary>
    [PickleSteps]
    public class LoadCheckSteps
    {
        [Then("the text key {string} exists")]
        public Task TextKeyExists(PickleContext ctx, string key)
        {
            return OnMain(() => ctx.Assert(key.CanTranslate(), $"no text for the key \"{key}\""));
        }

        [Then("no errors involving Stop Bugging Me were logged while the game started")]
        public Task NoOwnStartupErrors(PickleContext ctx)
        {
            return OnMain(() => CheckStartup(ctx, LogMessageType.Error, "errors"));
        }

        [Then("no warnings involving Stop Bugging Me were logged while the game started")]
        public Task NoOwnStartupWarnings(PickleContext ctx)
        {
            return OnMain(() => CheckStartup(ctx, LogMessageType.Warning, "warnings"));
        }

        private static void CheckStartup(PickleContext ctx, LogMessageType type, string what)
        {
            List<string> markers = Markers();
            var failing = new List<string>();
            var ignored = new StringBuilder();
            int ignoredCount = 0;

            foreach (LogMessage message in StartupLogSnapshot.Messages.Where(m => m.type == type))
            {
                string text = message.text ?? string.Empty;
                string stack = message.StackTrace ?? string.Empty;
                if (markers.Any(marker => text.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0
                    || stack.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    failing.Add($"{text.Trim()}\n{stack}");
                }
                else
                {
                    ignored.Append('\n').Append(++ignoredCount).Append(". ").Append(text.Trim());
                }
            }

            ctx.Attach("startup-ignored-" + what, $"{ignoredCount} {what} not involving Stop Bugging Me ignored; {failing.Count} failure(s).{ignored}");
            ctx.Assert(failing.Count == 0, $"{what} involving Stop Bugging Me were logged while the game started:\n" + string.Join("\n", failing));
        }

        private static List<string> Markers()
        {
            var markers = new List<string> { "StopBuggingMe", "SBM_", "Stop Bugging Me", PackageId };
            ModContentPack mod = OwnMod();
            if (mod != null && !string.IsNullOrEmpty(mod.RootDir))
            {
                markers.Add(mod.RootDir.Replace('\\', '/'));
                markers.Add(mod.RootDir.Replace('/', '\\'));
                foreach (Assembly asm in mod.assemblies?.loadedAssemblies ?? new List<Assembly>())
                {
                    markers.Add(asm.GetName().Name);
                }
            }

            return markers;
        }
    }
}
