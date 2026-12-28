using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using static StopBuggingMe.Steps.Harness;

namespace StopBuggingMe.Steps
{
    /// <summary>The player's speed and automatic pause option, and the raid (contracts/test-steps.md).
    /// The game ticks by itself: nothing here steps it or patches the tick manager.</summary>
    [PickleSteps]
    public class PauseSteps
    {
        private const int RunFrames = 10;
        private const double RunTimeoutSeconds = 10;
        private const float RaidPoints = 300f;

        private static AutomaticPauseMode optionBefore;
        private static bool optionKept;

        /// <summary>The letters there were before the raid, and who raided.</summary>
        private static HashSet<Letter> beforeRaid;
        private static Faction raider;

        /// <summary>A label key of the game's own, without placeholders, for a map trigger that is not
        /// an ancient danger.</summary>
        private const string OtherLabelKey = "LetterLabelAreaRevealed";

        /// <summary>The letters there were before the unlisted threat or good news, and its title.</summary>
        private static HashSet<Letter> beforeOther;
        private static string otherTitle;

        [AfterScenario]
        public Task Restore(PickleContext ctx)
        {
            return OnMain(() =>
            {
                if (optionKept)
                {
                    Prefs.AutomaticPauseMode = optionBefore;
                    optionKept = false;
                }

                beforeRaid = null;
                raider = null;
                beforeOther = null;
                otherTitle = null;
            });
        }

        [Given("the game is paused by the player")]
        public Task PausedByPlayer(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(!Find.TickManager.Paused, "the game is already paused: " + DescribePlay());
                Find.TickManager.TogglePaused();
                ctx.Require(Find.TickManager.Paused, "the game did not pause: " + DescribePlay());
            });
        }

        [When("the player unpauses the game")]
        public Task PlayerUnpauses(PickleContext ctx)
        {
            return OnMain(() => Unpause(ctx));
        }

        [Given("the game is forcing normal speed because enemies are near")]
        public Task ForceNormalSpeed(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Find.TickManager.slower.SignalForceNormalSpeed();
                ctx.Require(Find.TickManager.slower.ForcedNormalSpeed, "normal speed is not forced: " + DescribePlay());
            });
        }

        [Then("the game is still forcing normal speed")]
        public Task StillForced(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(Find.TickManager.slower.ForcedNormalSpeed,
                "normal speed is no longer forced: " + DescribePlay()));
        }

        [When("an ancient danger discovery and a raid arrive in the same moment, the ancient danger first")]
        public Task AncientDangerThenRaid(PickleContext ctx)
        {
            return OnMain(() =>
            {
                AncientDangerSteps.Discover(ctx);
                FireRaid(ctx);
            });
        }

        [When("an ancient danger discovery and a raid arrive in the same moment, the raid first")]
        public Task RaidThenAncientDanger(PickleContext ctx)
        {
            return OnMain(() =>
            {
                FireRaid(ctx);
                AncientDangerSteps.Discover(ctx);
            });
        }

        [When("a major threat message that is not on the list arrives")]
        public Task UnlistedThreat(PickleContext ctx)
        {
            return OnMain(() => SendLetter("Test threat", "A threat that is not on the list.", LetterDefOf.ThreatBig));
        }

        [When("a major threat message titled like an ancient danger arrives from another source")]
        public Task SameTitle(PickleContext ctx)
        {
            return OnMain(() =>
            {
                const string key = "LetterLabelAncientShrineWarning";
                ctx.Require(key.CanTranslate(), $"the game has no text key {key}");
                SendLetter(key.Translate(), "A different threat from another source.", LetterDefOf.ThreatBig);
            });
        }

        /// <summary>For casino-warning.feature: the other mod's title, but not sent by its method.</summary>
        [When("a major threat message with the warning's title arrives from elsewhere")]
        public Task WarningTitle(PickleContext ctx)
        {
            return OnMain(() => SendLetter(CasinoSteps.Title, "A different message with the same title.", LetterDefOf.ThreatBig));
        }

        [When("a map trigger of the game's own sends a different major threat")]
        public Task OtherTrigger(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(OtherLabelKey.CanTranslate(), $"the game has no text key {OtherLabelKey}");

                Map map = Find.CurrentMap;
                var action = (SignalAction_Letter)ThingMaker.MakeThing(ThingDefOf.SignalAction_Letter);
                action.signalTag = $"stopBuggingMeTest-{Find.UniqueIDsManager.GetNextSignalTagID()}";
                action.letterDef = LetterDefOf.ThreatBig;
                action.letterLabelKey = OtherLabelKey;
                action.letterMessageKey = "AncientShrineWarning";
                GenSpawn.Spawn(action, map.Center, map);
                ctx.Require(action.Spawned, "the letter action could not be placed");

                beforeOther = Letters();
                otherTitle = OtherLabelKey.Translate().CapitalizeFirst().ToString();
                Pawn pawn = map.mapPawns.FreeColonistsSpawned.First();
                Find.SignalManager.SendSignal(new Signal(action.signalTag, pawn.Named("SUBJECT")));
            });
        }

        /// <summary>For isekai-hunt.feature: the other mod's title, but not its text.</summary>
        [When("a major threat message with an engaged title and different text arrives")]
        public Task EngagedTitle(PickleContext ctx)
        {
            return OnMain(() =>
            {
                const string key = "IsekaiCreatures.Quest.EngagedLetterLabel";
                ctx.Require(key.CanTranslate(), $"there is no text key {key}");
                SendLetter(key.Translate("Test hunt".Named("TITLE")), "A different message with the same title.",
                    LetterDefOf.ThreatBig);
            });
        }

        [Then("the unlisted threat message has arrived")]
        public Task UnlistedArrived(PickleContext ctx)
        {
            return OnMain(() => AssertOtherArrived(ctx));
        }

        [When("a good news message arrives")]
        public Task GoodNews(PickleContext ctx)
        {
            return OnMain(() => SendLetter("Test good news", "Something good happened.", LetterDefOf.PositiveEvent));
        }

        [Then("the good news message has arrived")]
        public Task GoodNewsArrived(PickleContext ctx)
        {
            return OnMain(() => AssertOtherArrived(ctx));
        }

        [When("the game makes its pause for a newly made hostile map")]
        public Task NewHostileMap(PickleContext ctx)
        {
            return OnMain(() => Find.TickManager.Notify_GeneratedPotentiallyHostileMap());
        }

        /// <summary>Unpauses as the space bar does. Main thread only.</summary>
        internal static void Unpause(PickleContext ctx)
        {
            ctx.Require(Find.TickManager.Paused, "the game is not paused: " + DescribePlay());
            ctx.Require(!Find.WindowStack.WindowsForcePause, "an open window is keeping the game paused");
            Find.TickManager.TogglePaused();
            ctx.Require(!Find.TickManager.Paused, "the game did not unpause: " + DescribePlay());
        }

        /// <summary>A letter of the step's own, through the game's letter stack. Main thread only.</summary>
        private static void SendLetter(TaggedString label, TaggedString text, LetterDef def)
        {
            beforeOther = Letters();
            otherTitle = label.CapitalizeFirst().ToString();
            Find.LetterStack.ReceiveLetter(label, text, def);
        }

        /// <summary>Main thread only.</summary>
        private static void AssertOtherArrived(PickleContext ctx)
        {
            ctx.Require(beforeOther != null, "no such message was sent in this scenario");
            ctx.Assert(Find.LetterStack.LettersListForReading.Any(l => !beforeOther.Contains(l) && l.Label.ToString() == otherTitle),
                $"no new message \"{otherTitle}\" on the stack: " + DescribePlay());
        }

        [Given("the automatic pause option is set to {string}")]
        public Task SetOption(PickleContext ctx, string option)
        {
            return OnMain(() =>
            {
                AutomaticPauseMode mode = Mode(ctx, option);
                if (!optionKept)
                {
                    optionBefore = Prefs.AutomaticPauseMode;
                    optionKept = true;
                }

                Prefs.AutomaticPauseMode = mode;
                ctx.Require(Prefs.AutomaticPauseMode == mode, $"the automatic pause option is {Prefs.AutomaticPauseMode}, not {mode}");
            });
        }

        [Then("the automatic pause option is still {string}")]
        public Task OptionIsStill(PickleContext ctx, string option)
        {
            return OnMain(() => ctx.Assert(Prefs.AutomaticPauseMode == Mode(ctx, option),
                $"the automatic pause option is {Prefs.AutomaticPauseMode}"));
        }

        [Given("the game is running at speed {int}")]
        public async Task RunAt(PickleContext ctx, int speed)
        {
            await OnMain(() =>
            {
                ctx.Require(speed >= 1 && speed <= 3, "the speed must be 1, 2 or 3, not " + speed);
                Find.TickManager.CurTimeSpeed = (TimeSpeed)speed;
            });
            string problem = await NotRunning(ctx, speed);
            ctx.Require(problem == null, problem);
        }

        [Then("the game is still running at speed {int}")]
        public async Task StillRunningAt(PickleContext ctx, int speed)
        {
            string problem = await NotRunning(ctx, speed);
            ctx.Assert(problem == null, problem);
        }

        [Then("the game is paused")]
        public Task IsPaused(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(Find.TickManager.Paused, "the game is not paused: " + DescribePlay()));
        }

        [Then("the game is not being forced to normal speed")]
        public Task NotForced(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(!Find.TickManager.slower.ForcedNormalSpeed,
                "the game is being forced to normal speed: " + DescribePlay()));
        }

        [When("a raid arrives")]
        public Task Raid(PickleContext ctx)
        {
            return OnMain(() => FireRaid(ctx));
        }

        [Then("the raid message has arrived")]
        public Task RaidMessageArrived(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(beforeRaid != null, "no raid was sent in this scenario");
                ctx.Assert(Letters().Any(l => !beforeRaid.Contains(l) && l.def == LetterDefOf.ThreatBig && l.relatedFaction == raider),
                    $"no new raid message from {raider.Name}: " + DescribePlay());
            });
        }

        private static AutomaticPauseMode Mode(PickleContext ctx, string option)
        {
            switch (option)
            {
                case "never":
                    return AutomaticPauseMode.Never;
                case "major threats":
                    return AutomaticPauseMode.MajorThreat;
                case "any threat":
                    return AutomaticPauseMode.AnyThreat;
                case "any letter":
                    return AutomaticPauseMode.AnyLetter;
                default:
                    ctx.Require(false, "unknown automatic pause option: " + option);
                    return default;
            }
        }

        /// <summary>Null when the game is running at the speed: that setting, not paused, and ticking
        /// over real frames. Otherwise what is wrong.</summary>
        internal static async Task<string> NotRunning(PickleContext ctx, int speed)
        {
            int start = await OnMain(() => Find.TickManager.TicksGame);
            await ctx.WaitFrames(RunFrames);
            bool ticked = await PollUntil(ctx, () => Find.TickManager.TicksGame > start, RunTimeoutSeconds);
            return await OnMain(() =>
                ticked && !Find.TickManager.Paused && Find.TickManager.CurTimeSpeed == (TimeSpeed)speed
                    ? null
                    : $"the game is not running at speed {speed} (ticked: {ticked}): {DescribePlay()}");
        }

        /// <summary>A small raid on the colony through the incident's own worker. Main thread only.</summary>
        private static void FireRaid(PickleContext ctx)
        {
            Faction faction = Find.FactionManager.AllFactions
                .Where(f => !f.Hidden && !f.defeated && !f.deactivated && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer)
                    && f.def.pawnGroupMakers != null && f.def.pawnGroupMakers.Any(m => m.kindDef == PawnGroupKindDefOf.Combat)
                    && f.def.MinPointsToGeneratePawnGroup(PawnGroupKindDefOf.Combat) <= RaidPoints)
                .OrderBy(f => f.loadID)
                .FirstOrDefault();
            ctx.Require(faction != null, "there is no hostile faction that can raid with " + RaidPoints + " points");

            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, Find.CurrentMap);
            parms.faction = faction;
            parms.points = RaidPoints;
            parms.forced = true;
            parms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
            parms.raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;

            beforeRaid = Letters();
            raider = faction;
            ctx.Require(IncidentDefOf.RaidEnemy.Worker.TryExecute(parms), "the raid did not fire");
        }
    }
}
