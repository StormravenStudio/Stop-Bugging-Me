using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml;
using RimWorks.Pickle;
using Verse;
using static StopBuggingMe.Steps.Harness;

namespace StopBuggingMe.Steps
{
    /// <summary>
    /// Saving and loading (contracts/test-steps.md, SaveSteps). Every save is written under a name of
    /// the steps' own in the game's save folder and deleted again by the step that wrote it.
    /// </summary>
    [PickleSteps]
    public class SaveSteps
    {
        private const string SaveName = "StopBuggingMeTests-scenario";
        private const double SaveTimeoutSeconds = 60;

        /// <summary>The mod list in a save's header: three lists with one entry per mod, in the same
        /// order.</summary>
        private const string IdList = "/savegame/meta/modIds";
        private static readonly string[] ModLists = { IdList, "/savegame/meta/modSteamIds", "/savegame/meta/modNames" };

        [Given("the test colony is saved as a save made without the mod, and loaded", TimeoutSeconds = 600)]
        public async Task SaveWithoutModAndLoad(PickleContext ctx)
        {
            string file = await Save(ctx);
            try
            {
                List<string> tags = await OnMain(() =>
                {
                    TakeOutOfModList(ctx, file);
                    ctx.Require(Traces(File.ReadAllText(file)) == null,
                        "the save still holds something of this mod's: " + Traces(File.ReadAllText(file)));
                    return AncientDangerSteps.UndiscoveredTags();
                });
                await TestMap.LoadSave(ctx, SaveName);
                await OnMain(() => AncientDangerSteps.FindAgain(ctx, tags));
            }
            finally
            {
                File.Delete(file);
            }
        }

        [Then("the game saved now holds nothing of Stop Bugging Me beyond the mod list", TimeoutSeconds = 120)]
        public async Task HoldsNothingOfOurs(PickleContext ctx)
        {
            string file = await Save(ctx);
            try
            {
                await OnMain(() =>
                {
                    XmlDocument save = Read(file);
                    foreach (string path in ModLists)
                    {
                        XmlNode list = save.SelectSingleNode(path);
                        ctx.Require(list != null, $"the save has no {path}");
                        list.RemoveAll();
                    }

                    string found = Traces(save.OuterXml);
                    ctx.Assert(found == null, "the save holds something of this mod's: " + found);
                });
            }
            finally
            {
                File.Delete(file);
            }
        }

        [Given("the game is saved and loaded again", TimeoutSeconds = 600)]
        public async Task SaveAndLoad(PickleContext ctx)
        {
            string file = await Save(ctx);
            try
            {
                Dictionary<LogMessage, int> errorsBefore = null;
                List<string> tags = await OnMain(() =>
                {
                    errorsBefore = Errors().ToDictionary(m => m, m => m.repeats);
                    return AncientDangerSteps.UndiscoveredTags();
                });
                await TestMap.LoadSave(ctx, SaveName);
                await OnMain(() =>
                {
                    // A repeat of an earlier error only raises that line's count.
                    List<string> logged = Errors()
                        .Where(m => !errorsBefore.TryGetValue(m, out int repeats) || m.repeats > repeats)
                        .Select(m => m.text)
                        .ToList();
                    ctx.Assert(logged.Count == 0, "errors were logged while loading:\n" + string.Join("\n", logged));
                    AncientDangerSteps.FindAgain(ctx, tags);
                });
            }
            finally
            {
                File.Delete(file);
            }
        }

        /// <summary>Saves the game being played and returns the file.</summary>
        private static async Task<string> Save(PickleContext ctx)
        {
            string file = await OnMain(() =>
            {
                string path = GenFilePaths.FilePathForSavedGame(SaveName);
                File.Delete(path);
                GameDataSaveLoader.SaveGame(SaveName);
                return path;
            });
            bool saved = await PollUntil(ctx, () => File.Exists(file) && !LongEventHandler.AnyEventNowOrWaiting, SaveTimeoutSeconds);
            ctx.Require(saved, $"the game did not write {file}");
            return file;
        }

        private static IEnumerable<LogMessage> Errors() => Log.Messages.Where(m => m.type == LogMessageType.Error);

        private static XmlDocument Read(string file)
        {
            var save = new XmlDocument { PreserveWhitespace = true };
            save.Load(file);
            return save;
        }

        /// <summary>Removes this mod's entry from the save's mod list, as if it had never been there.</summary>
        private static void TakeOutOfModList(PickleContext ctx, string file)
        {
            XmlDocument save = Read(file);
            List<XmlElement>[] lists = ModLists
                .Select(path => save.SelectNodes(path + "/li").Cast<XmlElement>().ToList())
                .ToArray();
            int at = lists[0].FindIndex(li => string.Equals(li.InnerText, PackageId, StringComparison.OrdinalIgnoreCase));
            ctx.Require(at >= 0, $"{PackageId} is not in the save's {IdList}");
            ctx.Require(lists.All(list => list.Count == lists[0].Count), "the lists of the save's mod list differ in length");

            foreach (List<XmlElement> list in lists)
            {
                list[at].ParentNode.RemoveChild(list[at]);
            }

            save.Save(file);
        }

        /// <summary>The first thing of this mod's in the text, with what is around it; null when there
        /// is none.</summary>
        private static string Traces(string text)
        {
            int at = text.IndexOf("stopbuggingme", StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                at = text.IndexOf("SBM_", StringComparison.Ordinal);
            }

            if (at < 0)
            {
                return null;
            }

            int start = Math.Max(0, at - 100);
            return text.Substring(start, Math.Min(250, text.Length - start));
        }
    }
}
