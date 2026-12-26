using HarmonyLib;
using Verse;

namespace StopBuggingMe
{
    /// <summary>The mod's one entry point. Every patch is applied from here, with one Harmony instance.</summary>
    [StaticConstructorOnStartup]
    internal static class Startup
    {
        static Startup()
        {
            PausePatches.Apply(new Harmony("stormravenstudio.stopbuggingme"));
            AlertList.CheckTextKeys();
        }
    }
}
