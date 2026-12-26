using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static StopBuggingMe.Steps.Harness;

namespace StopBuggingMe.Steps
{
    /// <summary>
    /// The Isekai Creatures letters (contracts/test-steps.md): made from that mod's own text keys, with
    /// its letter def, and sent through the game's letter stack. No reference to its assembly.
    /// </summary>
    [PickleSteps]
    public class IsekaiSteps
    {
        private const string KeyPrefix = "IsekaiCreatures.Quest.";
        private const string Engaged = "Engaged";
        private const string IncomingRaid = "IncomingRaid";
        private const string Raid = "Raid";
        private const string QuestTitle = "Test hunt";

        /// <summary>The letters there were before the one sent last, and which one that was.</summary>
        private static HashSet<Letter> before;

        private static string sent;

        [AfterScenario]
        public Task Forget(PickleContext ctx)
        {
            return OnMain(() =>
            {
                before = null;
                sent = null;
            });
        }

        [When("Isekai Creatures announces that the creature has noticed you")]
        public Task Noticed(PickleContext ctx)
        {
            return OnMain(() => Send(ctx, Engaged));
        }

        [When("Isekai Creatures announces an incoming raid")]
        public Task Incoming(PickleContext ctx)
        {
            return OnMain(() => Send(ctx, IncomingRaid));
        }

        [When("Isekai Creatures announces a raid")]
        public Task Raiding(PickleContext ctx)
        {
            return OnMain(() => Send(ctx, Raid));
        }

        [Then("the creature's message has arrived as the other mod wrote it, with its sound")]
        public Task EngagedArrived(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Letter letter = Arrived(ctx, Engaged);
                ctx.Assert(letter.def == LetterDefOf.ThreatBig, $"the message is a {letter.def.defName}, not ThreatBig");

                int played = AncientDangerSteps.Sounds.Count(s => s == LetterDefOf.ThreatBig.arriveSound);
                ctx.Assert(played == 1, $"the arrive sound was asked to play {played} times, not once");
            });
        }

        [Then("the other mod's incoming raid message has arrived")]
        public Task IncomingArrived(PickleContext ctx)
        {
            return OnMain(() => { Arrived(ctx, IncomingRaid); });
        }

        [Then("the other mod's raid message has arrived")]
        public Task RaidArrived(PickleContext ctx)
        {
            return OnMain(() => { Arrived(ctx, Raid); });
        }

        /// <summary>The letter as the other mod sends it: the quest's title in the label only, a major
        /// threat, with a place on the map. Main thread only.</summary>
        private static void Send(PickleContext ctx, string letter)
        {
            RequireKeys(ctx, letter);
            AncientDangerSteps.ObserveSounds(ctx);
            before = Letters();
            sent = letter;
            AncientDangerSteps.Sounds.Clear();

            Map map = Find.CurrentMap;
            Find.LetterStack.ReceiveLetter(Label(letter), Text(letter), LetterDefOf.ThreatBig,
                new LookTargets(map.Center, map));
        }

        /// <summary>The new letter with that title and text. Main thread only.</summary>
        private static Letter Arrived(PickleContext ctx, string letter)
        {
            ctx.Require(sent == letter, $"no \"{letter}\" message was sent in this scenario");
            string title = Label(letter).CapitalizeFirst().Resolve();
            string text = Text(letter).CapitalizeFirst().Resolve();
            Letter arrived = Letters().FirstOrDefault(l => !before.Contains(l) && l.Label.Resolve() == title
                && l is ChoiceLetter choice && choice.Text.Resolve() == text);
            ctx.Assert(arrived != null, $"no new message \"{title}\" with the other mod's text: " + DescribePlay());
            return arrived;
        }

        /// <summary>Main thread only.</summary>
        private static void RequireKeys(PickleContext ctx, string letter)
        {
            foreach (string key in new[] { KeyPrefix + letter + "LetterLabel", KeyPrefix + letter + "LetterText" })
            {
                ctx.Require(key.CanTranslate(), $"there is no text key {key}");
            }
        }

        private static TaggedString Label(string letter) =>
            (KeyPrefix + letter + "LetterLabel").Translate(QuestTitle.Named("TITLE"));

        private static TaggedString Text(string letter) => (KeyPrefix + letter + "LetterText").Translate();
    }
}
