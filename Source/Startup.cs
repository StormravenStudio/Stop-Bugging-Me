using HarmonyLib;
using Verse;

namespace StopBuggingMe
{
    /// <summary>The mod's one entry point. Every patch is applied from here, with one Harmony instance.</summary>
    [StaticConstructorOnStartup]
    internal static class Startup
    {
        internal static readonly Harmony Harmony = new Harmony("stormravenstudio.stopbuggingme");

        static Startup()
        {
            PausePatches.Apply(Harmony);
            AlertList.CheckTextKeys();
        }
    }
}
