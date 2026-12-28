using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using UnityEngine;
using Verse;
using static StopBuggingMe.Steps.Harness;

namespace StopBuggingMe.Steps
{
    /// <summary>The mod's options (contracts/test-steps.md). The live switches and the settings file
    /// are put back after the scenario. What the page draws is watched with patches that only observe,
    /// except that a row "click" switches the tick box the page passed in, as the game's own would.</summary>
    [PickleSteps]
    public class OptionsSteps
    {
        private const string HarmonyId = "stormravenstudio.stopbuggingme.steps.options";
        private const double DrawTimeoutSeconds = 10;

        private sealed class Drawn
        {
            public string text;
            public float y;
            public bool isRow;
            public bool ticked;
        }

        private static bool watching;

        /// <summary>What the page is drawing right now; null outside its own draw method.</summary>
        private static List<Drawn> drawing;

        /// <summary>The last complete draw of the page; null until there is one.</summary>
        private static List<Drawn> page;

        private static string rowToClick;

        /// <summary>The settings as last read from the file.</summary>
        private static StopBuggingMeSettings readFromDisk;

        private static bool kept;

        /// <summary>The settings file as it was; null if there was none.</summary>
        private static byte[] fileBefore;

        private static Dictionary<string, bool> choicesBefore;

        [AfterScenario]
        public Task Restore(PickleContext ctx)
        {
            return OnMain(() =>
            {
                rowToClick = null;
                page = null;
                readFromDisk = null;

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

        [When("the player opens the mod's options")]
        public async Task Open(PickleContext ctx)
        {
            await OnMain(() =>
            {
                Keep(ctx);
                Watch();
                page = null;
                Find.WindowStack.Add(new Dialog_ModSettings(TheMod(ctx)));
            });
            await WaitForDraw(ctx);
        }

        [When("the player closes the mod's options")]
        public Task Close(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Dialog_ModSettings window = Find.WindowStack.WindowOfType<Dialog_ModSettings>();
                ctx.Require(window != null, "the mod options window is not open");
                window.Close();
                page = null;
            });
        }

        [Then("the options page lists {int} alert(s)")]
        public Task Lists(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                int rows = Rows(ctx).Count;
                ctx.Assert(rows == count, $"{rows} rows were drawn, not {count}");
                ctx.Assert(AlertList.Shown.Count == count, $"the alert list shows {AlertList.Shown.Count}, not {count}");
            });
        }

        [Then("the options page shows {string} with a {word}")]
        public Task ShowsRow(PickleContext ctx, string nameKey, string word)
        {
            return OnMain(() =>
            {
                ctx.Require(word == "tick" || word == "cross", "tick or cross, not " + word);
                Drawn row = Row(ctx, nameKey);
                ctx.Assert(row.ticked == (word == "tick"), $"\"{row.text}\" has a {(row.ticked ? "tick" : "cross")}");
            });
        }

        [Then("the options page lists {string} first")]
        public Task ListsFirst(PickleContext ctx, string nameKey)
        {
            return OnMain(() =>
            {
                string top = Rows(ctx).OrderBy(r => r.y).Select(r => r.text).FirstOrDefault();
                ctx.Assert(top == (string)nameKey.Translate(), $"the topmost row is \"{top}\"");
            });
        }

        [Then("the options page lists {string} below {string}")]
        public Task ListsBelow(PickleContext ctx, string lowerKey, string upperKey)
        {
            return OnMain(() => ctx.Assert(Row(ctx, lowerKey).y > Row(ctx, upperKey).y,
                $"\"{lowerKey}\" is not below \"{upperKey}\""));
        }

        [Then("the options page shows the question {string}, the explanation {string} and the closing line {string} around the rows")]
        public Task TextsAroundRows(PickleContext ctx, string questionKey, string explanationKey, string closingKey)
        {
            return OnMain(() =>
            {
                List<Drawn> rows = Rows(ctx);
                ctx.Require(rows.Count > 0, "no rows were drawn");
                Drawn question = Text(ctx, questionKey);
                Drawn explanation = Text(ctx, explanationKey);
                Drawn closing = Text(ctx, closingKey);
                ctx.Assert(question.y < explanation.y, "the question is not above the explanation");
                ctx.Assert(explanation.y < rows.Min(r => r.y), "the explanation is not above the rows");
                ctx.Assert(closing.y > rows.Max(r => r.y), "the closing line is not below the rows");
            });
        }

        [When("the player clicks the {string} row")]
        public async Task ClickRow(PickleContext ctx, string nameKey)
        {
            await OnMain(() => { rowToClick = Row(ctx, nameKey).text; });
            bool clicked = await PollUntil(ctx, () => rowToClick == null, DrawTimeoutSeconds);
            ctx.Require(clicked, $"the row \"{nameKey}\" was not drawn again, so it wasn't clicked");
            await OnMain(() => { page = null; });
            await WaitForDraw(ctx);
        }

        [Given("the player has switched the pause for {string} {word}")]
        public Task Switch(PickleContext ctx, string id, string word)
        {
            return OnMain(() =>
            {
                bool on = OnOrOff(ctx, word);
                Keep(ctx);
                StopBuggingMeMod.Settings.SetMayPause(Alert(ctx, id), on);
            });
        }

        [Then("the alert {string} starts with its pause switched off")]
        public Task StartsOff(PickleContext ctx, string id)
        {
            return OnMain(() => ctx.Assert(!Alert(ctx, id).PausesByDefault, $"\"{id}\" pauses by default"));
        }

        [When("the mod options are saved and read back from disk")]
        public Task SaveAndRead(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Keep(ctx);
                Mod mod = TheMod(ctx);
                mod.WriteSettings();
                ctx.Require(File.Exists(SettingsFile(ctx)), "no settings file was written where the steps look for it");
                readFromDisk = LoadedModManager.ReadModSettings<StopBuggingMeSettings>(
                    mod.Content.FolderName, nameof(StopBuggingMeMod));
            });
        }

        [Then("the settings read from disk have {string} switched {word}")]
        public Task ReadSwitched(PickleContext ctx, string id, string word)
        {
            return OnMain(() =>
            {
                bool on = OnOrOff(ctx, word);
                ctx.Require(readFromDisk != null, "the settings have not been read from disk");
                ctx.Assert(readFromDisk.MayPause(Alert(ctx, id)) == on, $"\"{id}\" is not switched {word} on disk");
            });
        }

        private static bool OnOrOff(PickleContext ctx, string word)
        {
            ctx.Require(word == "on" || word == "off", "on or off, not " + word);
            return word == "on";
        }

        private static ListedAlert Alert(PickleContext ctx, string id)
        {
            ListedAlert alert = AlertList.ById(id);
            ctx.Require(alert != null, $"there is no alert \"{id}\"");
            return alert;
        }

        private static Mod TheMod(PickleContext ctx)
        {
            Mod mod = LoadedModManager.GetMod<StopBuggingMeMod>();
            ctx.Require(mod != null, "the mod was not created");
            return mod;
        }

        // --- watching the page draw ----------------------------------------------------------------

        private static async Task WaitForDraw(PickleContext ctx)
        {
            bool drawn = await PollUntil(ctx, () => page != null, DrawTimeoutSeconds);
            ctx.Require(drawn, "the mod options page was not drawn");
        }

        private static List<Drawn> Rows(PickleContext ctx)
        {
            ctx.Require(page != null, "the mod options window is not open");
            return page.Where(d => d.isRow).ToList();
        }

        private static Drawn Row(PickleContext ctx, string nameKey)
        {
            string name = nameKey.Translate();
            List<Drawn> rows = Rows(ctx);
            Drawn row = rows.FirstOrDefault(r => r.text == name);
            ctx.Assert(row != null, $"no row \"{name}\"; shown: {string.Join("; ", rows.Select(r => r.text))}");
            return row;
        }

        private static Drawn Text(PickleContext ctx, string key)
        {
            string text = key.Translate();
            Drawn drawn = page.FirstOrDefault(d => !d.isRow && d.text == text);
            ctx.Assert(drawn != null, $"the page did not draw \"{text}\"");
            return drawn;
        }

        /// <summary>Main thread only. The game's widgets are patched before the page's own draw method,
        /// so that method is compiled again and can't keep an inlined copy of them.</summary>
        private static void Watch()
        {
            if (watching)
            {
                return;
            }

            var harmony = new Harmony(HarmonyId);
            harmony.Patch(AccessTools.Method(typeof(Widgets), nameof(Widgets.Label),
                new[] { typeof(Rect), typeof(string) }), prefix: Own(nameof(TextDrawn)));
            harmony.Patch(AccessTools.Method(typeof(Widgets), nameof(Widgets.CheckboxLabeled)),
                postfix: Own(nameof(RowDrawn)));
            harmony.Patch(AccessTools.Method(typeof(StopBuggingMeMod), nameof(StopBuggingMeMod.DoSettingsWindowContents)),
                prefix: Own(nameof(PageStarted)), postfix: Own(nameof(PageDrawn)));
            watching = true;
        }

        private static HarmonyMethod Own(string name) => new HarmonyMethod(typeof(OptionsSteps), name);

        private static void PageStarted() => drawing = new List<Drawn>();

        private static void PageDrawn()
        {
            page = drawing;
            drawing = null;
        }

        private static void TextDrawn(Rect __0, string __1) => drawing?.Add(new Drawn { text = __1, y = __0.y });

        private static void RowDrawn(Rect __0, string __1, ref bool __2)
        {
            if (drawing == null)
            {
                return;
            }

            drawing.Add(new Drawn { text = __1, y = __0.y, isRow = true, ticked = __2 });
            if (__1 == rowToClick)
            {
                rowToClick = null;
                __2 = !__2;
            }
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
