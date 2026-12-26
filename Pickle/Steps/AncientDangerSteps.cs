using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using static StopBuggingMe.Steps.Harness;

namespace StopBuggingMe.Steps
{
    /// <summary>
    /// The ancient danger (contracts/test-steps.md): the game's own map trigger and letter action, set
    /// up as SymbolResolver_AncientTemple does, so the message goes through the game's real letter path.
    /// Nothing here patches the letter stack or the tick manager.
    /// </summary>
    [PickleSteps]
    public class AncientDangerSteps
    {
        private const string LabelKey = "LetterLabelAncientShrineWarning";
        private const string TextKey = "AncientShrineWarning";

        /// <summary>Half the side of a trigger, so each is 5 by 5.</summary>
        private const int TriggerRadius = 2;

        private const double WalkTimeoutSeconds = 60;

        /// <summary>Where the triggers go, in the order they are placed: each a short walk from the one
        /// before, inside the test area, none overlapping or holding a colonist's starting cell.</summary>
        private static readonly IntVec3[] TriggerCells =
        {
            new IntVec3(100, 0, 80), new IntVec3(120, 0, 80), new IntVec3(140, 0, 80), new IntVec3(140, 0, 120),
            new IntVec3(120, 0, 120), new IntVec3(100, 0, 120), new IntVec3(80, 0, 120), new IntVec3(60, 0, 120),
            new IntVec3(60, 0, 80), new IntVec3(80, 0, 80),
        };

        private static readonly List<RectTrigger> Triggers = new List<RectTrigger>();

        /// <summary>The letters there were before the step that sends the next one.</summary>
        private static HashSet<Letter> before = new HashSet<Letter>();

        [AfterScenario]
        public Task Forget(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Triggers.Clear();
                before = new HashSet<Letter>();
            });
        }

        [Given("an undiscovered ancient danger is on the map")]
        public Task OneOnTheMap(PickleContext ctx)
        {
            return OnMain(() =>
            {
                before = Letters();
                Place(ctx);
            });
        }

        [When("a colonist walks up to the ancient danger")]
        public async Task WalkUp(PickleContext ctx)
        {
            await OnMain(() =>
            {
                ctx.Require(!Find.TickManager.Paused, "the game is paused, so nobody can walk: " + DescribePlay());
                RectTrigger trigger = Triggers.FirstOrDefault(t => !t.Destroyed);
                ctx.Require(trigger != null, "there is no undiscovered ancient danger on the map");
                before = Letters();
                Send(ctx, trigger);
            });

            bool arrived = await PollUntil(ctx, () => NewMessages().Any(), WalkTimeoutSeconds);
            if (!arrived)
            {
                ctx.Require(false, $"the ancient danger message did not arrive within {WalkTimeoutSeconds} seconds: "
                    + await OnMain(DescribePlay));
            }
        }

        [Then("the ancient danger message has arrived")]
        public Task HasArrived(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(NewMessages().Any(), "no new ancient danger message: " + DescribePlay()));
        }

        /// <summary>Main thread only.</summary>
        private static IEnumerable<Letter> NewMessages()
        {
            string title = LabelKey.Translate().CapitalizeFirst().ToString();
            return Letters().Where(l => !before.Contains(l) && l.Label.ToString() == title);
        }

        /// <summary>Main thread only.</summary>
        private static void Place(PickleContext ctx)
        {
            ctx.Require(Triggers.Count < TriggerCells.Length, $"there is room for {TriggerCells.Length} ancient dangers only");
            Map map = Find.CurrentMap;
            IntVec3 centre = TriggerCells[Triggers.Count];
            string signalTag = $"ancientTempleApproached-{Find.UniqueIDsManager.GetNextSignalTagID()}";

            var trigger = (RectTrigger)ThingMaker.MakeThing(ThingDefOf.RectTrigger);
            trigger.signalTag = signalTag;
            trigger.Rect = CellRect.CenteredOn(centre, TriggerRadius);
            // The game's own is destroyed once its middle is unfogged. The test map has no fog.
            trigger.destroyIfUnfogged = false;
            GenSpawn.Spawn(trigger, centre, map);

            var action = (SignalAction_Letter)ThingMaker.MakeThing(ThingDefOf.SignalAction_Letter);
            action.signalTag = signalTag;
            action.letterDef = LetterDefOf.ThreatBig;
            action.letterLabelKey = LabelKey;
            action.letterMessageKey = TextKey;
            GenSpawn.Spawn(action, centre, map);

            ctx.Require(trigger.Spawned && action.Spawned, "the ancient danger could not be placed");
            Triggers.Add(trigger);
        }

        /// <summary>Orders the nearest colonist into the middle of the trigger. Main thread only.</summary>
        private static void Send(PickleContext ctx, RectTrigger trigger)
        {
            IntVec3 cell = trigger.Position;
            Pawn pawn = Find.CurrentMap.mapPawns.FreeColonistsSpawned
                .OrderBy(p => p.Position.DistanceToSquared(cell))
                .FirstOrDefault();
            ctx.Require(pawn != null, "there is no colonist to walk up to the ancient danger");
            Job job = JobMaker.MakeJob(JobDefOf.Goto, cell);
            ctx.Require(pawn.jobs.TryTakeOrderedJob(job, JobTag.DraftedOrder), $"{pawn.LabelShort} did not take the order to walk");
        }
    }
}
