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
            });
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
        private static async Task<string> NotRunning(PickleContext ctx, int speed)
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
