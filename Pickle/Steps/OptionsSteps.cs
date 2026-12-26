using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static StopBuggingMe.Steps.Harness;

namespace StopBuggingMe.Steps
{
    /// <summary>The mod's options (contracts/test-steps.md). The live switches and the settings file
    /// are put back after the scenario.</summary>
    [PickleSteps]
    public class OptionsSteps
    {
        private static bool kept;

        /// <summary>The settings file as it was; null if there was none.</summary>
        private static byte[] fileBefore;

        private static Dictionary<string, bool> choicesBefore;

        [AfterScenario]
        public Task Restore(PickleContext ctx)
        {
            return OnMain(() =>
            {
                if (!kept)
                {
                    return;
                }

                // Closing the options window writes the file, so it comes before the file is put back.
                Find.WindowStack?.TryRemove(typeof(Dialog_ModSettings), false);

                IDictionary choices = Choices(ctx);
                choices.Clear();
                foreach (KeyValuePair<string, bool> choice in choicesBefore)
                {
                    choices[choice.Key] = choice.Value;
                }

                if (fileBefore != null)
                {
                    File.WriteAllBytes(SettingsFile(ctx), fileBefore);
                }
                else
                {
                    File.Delete(SettingsFile(ctx));
                }

                kept = false;
            });
        }

        [Given("the mod has no saved choices, as on a fresh install")]
        public Task FreshInstall(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Keep(ctx);
                File.Delete(SettingsFile(ctx));
                Choices(ctx).Clear();
            });
        }

        /// <summary>Notes the file and the switches once per scenario. Main thread only.</summary>
        private static void Keep(PickleContext ctx)
        {
            if (kept)
            {
                return;
            }

            string file = SettingsFile(ctx);
            fileBefore = File.Exists(file) ? File.ReadAllBytes(file) : null;
            choicesBefore = Choices(ctx).Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (bool)e.Value);
            kept = true;
        }

        /// <summary>The live settings' stored choices (contracts/test-hooks.md).</summary>
        private static IDictionary Choices(PickleContext ctx)
        {
            FieldInfo field = AccessTools.Field(typeof(StopBuggingMeSettings), "choices");
            ctx.Require(field != null && StopBuggingMeMod.Settings != null, "the mod's settings were not found");
            return (IDictionary)field.GetValue(StopBuggingMeMod.Settings);
        }

        /// <summary>Where the game keeps this mod's settings. Main thread only.</summary>
        private static string SettingsFile(PickleContext ctx)
        {
            ModContentPack mod = RequireOwnMod(ctx);
            return Path.Combine(GenFilePaths.ConfigFolderPath,
                GenText.SanitizeFilename($"Mod_{mod.FolderName}_{nameof(StopBuggingMeMod)}.xml"));
        }
    }
}
