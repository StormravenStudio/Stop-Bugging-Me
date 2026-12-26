using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;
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
        private const double WindowTimeoutSeconds = 10;

        private const float FarCells = 50f;
        private const float NearCells = 10f;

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

        /// <summary>The trigger set off last.</summary>
        private static RectTrigger last;

        /// <summary>The colonist who set it off; the game's text names them.</summary>
        private static Pawn tripper;

        /// <summary>The sounds asked to play on the camera since the last trigger was set off.</summary>
        internal static readonly List<SoundDef> Sounds = new List<SoundDef>();

        private static bool soundsObserved;

        [AfterScenario]
        public Task Forget(PickleContext ctx)
        {
            return OnMain(() =>
            {
                CloseLetterWindows();
                Triggers.Clear();
                Sounds.Clear();
                last = null;
                tripper = null;
                before = new HashSet<Letter>();
            });
        }

        [Given("an undiscovered ancient danger is on the map")]
        public Task OneOnTheMap(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ObserveSounds(ctx);
                before = Letters();
                Place(ctx);
            });
        }

        [Given("{int} undiscovered ancient dangers are on the map")]
        public Task ManyOnTheMap(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                ObserveSounds(ctx);
                before = Letters();
                while (Triggers.Count < count)
                {
                    Place(ctx);
                }

                int undiscovered = Triggers.Count(t => !t.Destroyed);
                ctx.Require(undiscovered == count, $"there are {undiscovered} undiscovered ancient dangers, not {count}");
            });
        }

        [When("a colonist walks up to the ancient danger")]
        public Task WalkUp(PickleContext ctx) => WalkToNext(ctx);

        [When("a colonist walks up to the next ancient danger")]
        public Task WalkUpToNext(PickleContext ctx) => WalkToNext(ctx);

        [When("an ancient danger is discovered")]
        public Task Discovered(PickleContext ctx)
        {
            return OnMain(() => Discover(ctx));
        }

        [Then("colonists discover the ancient dangers one after another, and the game keeps running at speed {int} each time")]
        public async Task KeepRunningEachTime(PickleContext ctx, int speed)
        {
            int count = await OnMain(() => Triggers.Count(t => !t.Destroyed));
            ctx.Require(count > 0, "there is no undiscovered ancient danger on the map");
            for (int i = 1; i <= count; i++)
            {
                await WalkToNext(ctx);
                string problem = await PauseSteps.NotRunning(ctx, speed);
                ctx.Assert(problem == null, $"after ancient danger {i} of {count}: {problem}");
            }
        }

        [Then("colonists discover the ancient dangers one after another, and the game pauses each time")]
        public async Task PauseEachTime(PickleContext ctx)
        {
            int count = await OnMain(() => Triggers.Count(t => !t.Destroyed));
            ctx.Require(count > 0, "there is no undiscovered ancient danger on the map");
            for (int i = 1; i <= count; i++)
            {
                int speed = await OnMain(() => (int)Find.TickManager.CurTimeSpeed);
                string problem = await PauseSteps.NotRunning(ctx, speed);
                ctx.Require(speed > 0 && problem == null, $"before ancient danger {i} of {count}: {problem ?? "the game is paused"}");
                await WalkToNext(ctx);
                await OnMain(() =>
                {
                    ctx.Assert(Find.TickManager.Paused, $"ancient danger {i} of {count} did not pause the game: " + DescribePlay());
                    PauseSteps.Unpause(ctx);
                });
            }
        }

        [Then("{int} ancient danger messages have arrived")]
        public Task HaveArrived(PickleContext ctx, int count)
        {
            return OnMain(() =>
            {
                int arrived = Letters().Count(IsMessage);
                ctx.Assert(arrived == count, $"{arrived} ancient danger messages have arrived, not {count}: " + DescribePlay());
            });
        }

        [Then("the ancient danger message has arrived")]
        public Task HasArrived(PickleContext ctx)
        {
            return OnMain(() => ctx.Assert(NewMessages().Any(), "no new ancient danger message: " + DescribePlay()));
        }

        [Then("the ancient danger message has the game's own title, text, colour and sound")]
        public Task IsTheGamesOwn(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Letter letter = Message(ctx);
                ctx.Require(LabelKey.CanTranslate() && TextKey.CanTranslate(), "the game's own text keys were not found");

                string title = LabelKey.Translate().CapitalizeFirst().Resolve();
                ctx.Assert(letter.Label.Resolve() == title, $"the title is \"{letter.Label.Resolve()}\", not \"{title}\"");

                ctx.Require(letter is ChoiceLetter, "the message has no text: it is a " + letter.GetType().Name);
                // Both without the colour tags round the colonist's name.
                string text = ((ChoiceLetter)letter).Text.Resolve().StripTags();
                ctx.Require(tripper != null, "no colonist set off an ancient danger in this scenario");
                string expected = TextKey.Translate(tripper.Named("PAWN")).CapitalizeFirst().Resolve().StripTags();
                ctx.Assert(text == expected, $"the text is \"{text}\", not \"{expected}\"");

                ctx.Assert(letter.def == LetterDefOf.ThreatBig, $"the message is a {letter.def.defName}, not ThreatBig");

                int played = Sounds.Count(s => s == LetterDefOf.ThreatBig.arriveSound);
                ctx.Assert(played == 1, $"the arrive sound was asked to play {played} times, not once");
            });
        }

        [Then("the ancient danger message is in the message history")]
        public Task IsInHistory(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Letter letter = Message(ctx);
                ctx.Assert(Find.Archive.Contains(letter), "the message is not in the message history");
                ctx.Assert(Find.LetterStack.LettersListForReading.Contains(letter), "the message is not in the letter stack");
            });
        }

        [Given("the camera is looking far away from the ancient danger")]
        public async Task LookAway(PickleContext ctx)
        {
            IntVec3 danger = await OnMain(() =>
            {
                ctx.Require(last != null, "no ancient danger was discovered in this scenario");
                IntVec3 at = last.Position;
                int low = 20, high = TestMap.MapSize - 20;
                var away = new IntVec3(at.x < TestMap.MapSize / 2 ? high : low, 0, at.z < TestMap.MapSize / 2 ? high : low);
                Find.CameraDriver.JumpToCurrentMapLoc(away);
                return at;
            });

            bool there = await PollUntil(ctx, () => Find.CameraDriver.MapPosition.DistanceTo(danger) >= FarCells, WindowTimeoutSeconds);
            if (!there)
            {
                ctx.Require(false, "the camera did not move away from the ancient danger: it is at "
                    + await OnMain(() => Find.CameraDriver.MapPosition.ToString()));
            }
        }

        [When("the player opens the ancient danger message")]
        public async Task Open(PickleContext ctx)
        {
            await OnMain(() => Message(ctx).OpenLetter());
            bool open = await PollUntil(ctx, () => Find.WindowStack.Windows.OfType<Dialog_NodeTree>().Any(), WindowTimeoutSeconds);
            ctx.Require(open, "the message's window did not open");
        }

        [When("the player chooses to jump to the location")]
        public async Task JumpToLocation(PickleContext ctx)
        {
            Window window = await OnMain(() =>
            {
                Dialog_NodeTree dialog = Find.WindowStack.Windows.OfType<Dialog_NodeTree>().LastOrDefault();
                ctx.Require(dialog != null, "the message's window is not open");

                FieldInfo node = AccessTools.Field(typeof(Dialog_NodeTree), "curNode");
                FieldInfo text = AccessTools.Field(typeof(DiaOption), "text");
                MethodInfo activate = AccessTools.Method(typeof(DiaOption), "Activate");
                ctx.Require(node != null && text != null && activate != null, "the game's dialog was not found as expected");

                string wanted = "JumpToLocation".Translate().ToString();
                List<DiaOption> options = ((DiaNode)node.GetValue(dialog)).options;
                DiaOption jump = options.FirstOrDefault(o => (string)text.GetValue(o) == wanted);
                ctx.Require(jump != null, $"the window has no \"{wanted}\" option, only: "
                    + string.Join(", ", options.Select(o => (string)text.GetValue(o))));
                ctx.Require(!jump.disabled, $"the \"{wanted}\" option is switched off");
                activate.Invoke(jump, null);
                return (Window)dialog;
            });

            bool closed = await PollUntil(ctx, () => !Find.WindowStack.Windows.Contains(window), WindowTimeoutSeconds);
            ctx.Require(closed, "the message's window did not close");
        }

        [Then("the view is at the ancient danger")]
        public async Task ViewIsThere(PickleContext ctx)
        {
            IntVec3 danger = await OnMain(() =>
            {
                ctx.Require(last != null, "no ancient danger was discovered in this scenario");
                return last.Position;
            });

            bool there = await PollUntil(ctx, () => Find.CameraDriver.MapPosition.DistanceTo(danger) <= NearCells, WindowTimeoutSeconds);
            if (!there)
            {
                ctx.Assert(false, $"the camera is at {await OnMain(() => Find.CameraDriver.MapPosition.ToString())}, "
                    + $"not at the ancient danger at {danger}");
            }
        }

        /// <summary>The signal tags of the undiscovered ancient dangers, in the order they were placed.
        /// Main thread only.</summary>
        internal static List<string> UndiscoveredTags() =>
            Triggers.Where(t => !t.Destroyed).Select(t => t.signalTag).ToList();

        /// <summary>After a load the triggers are new objects: takes them from the loaded map, and
        /// requires each to be there still with its letter action. Main thread only.</summary>
        internal static void FindAgain(PickleContext ctx, List<string> tags)
        {
            List<Thing> things = Find.CurrentMap.listerThings.AllThings;
            List<RectTrigger> loaded = things.OfType<RectTrigger>().ToList();
            ctx.Assert(loaded.Count == tags.Count,
                $"after loading there are {loaded.Count} undiscovered ancient dangers, not {tags.Count}");

            Triggers.Clear();
            last = null;
            tripper = null;
            foreach (string tag in tags)
            {
                RectTrigger trigger = loaded.FirstOrDefault(t => t.signalTag == tag);
                ctx.Assert(trigger != null, $"the ancient danger with signal {tag} is gone after loading");
                ctx.Assert(things.OfType<SignalAction_Letter>().Any(a => a.signalTag == tag),
                    $"the message of the ancient danger with signal {tag} is gone after loading");
                Triggers.Add(trigger);
            }
        }

        /// <summary>Sends the signal of the next undiscovered trigger, as the trigger does when the
        /// nearest colonist enters it. Works while the game is paused. Main thread only.</summary>
        internal static void Discover(PickleContext ctx)
        {
            RectTrigger trigger = Next(ctx);
            Pawn pawn = NearestColonist(ctx, trigger.Position);
            before = Letters();
            Sounds.Clear();
            last = trigger;
            tripper = pawn;
            Find.SignalManager.SendSignal(new Signal(trigger.signalTag, pawn.Named("SUBJECT")));
            // The real trigger destroys itself once it has sent its signal.
            trigger.Destroy(DestroyMode.Vanish);
        }

        private static async Task WalkToNext(PickleContext ctx)
        {
            await OnMain(() =>
            {
                ctx.Require(!Find.TickManager.Paused, "the game is paused, so nobody can walk: " + DescribePlay());
                RectTrigger trigger = Next(ctx);
                before = Letters();
                Sounds.Clear();
                last = trigger;
                tripper = Send(ctx, trigger);
            });

            bool arrived = await PollUntil(ctx, () => NewMessages().Any(), WalkTimeoutSeconds);
            if (!arrived)
            {
                ctx.Require(false, $"the ancient danger message did not arrive within {WalkTimeoutSeconds} seconds: "
                    + await OnMain(DescribePlay));
            }
        }

        /// <summary>Main thread only.</summary>
        private static RectTrigger Next(PickleContext ctx)
        {
            RectTrigger trigger = Triggers.FirstOrDefault(t => !t.Destroyed);
            ctx.Require(trigger != null, "there is no undiscovered ancient danger on the map");
            return trigger;
        }

        /// <summary>Main thread only.</summary>
        private static bool IsMessage(Letter letter) =>
            letter.Label.ToString() == LabelKey.Translate().CapitalizeFirst().ToString();

        /// <summary>Main thread only.</summary>
        private static IEnumerable<Letter> NewMessages() => Letters().Where(l => !before.Contains(l) && IsMessage(l));

        /// <summary>The message that arrived last. Main thread only.</summary>
        private static Letter Message(PickleContext ctx)
        {
            Letter letter = NewMessages().FirstOrDefault();
            ctx.Require(letter != null, "no new ancient danger message: " + DescribePlay());
            return letter;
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

        /// <summary>Main thread only.</summary>
        private static Pawn NearestColonist(PickleContext ctx, IntVec3 cell)
        {
            Pawn pawn = Find.CurrentMap.mapPawns.FreeColonistsSpawned
                .OrderBy(p => p.Position.DistanceToSquared(cell))
                .FirstOrDefault();
            ctx.Require(pawn != null, "there is no colonist to walk up to the ancient danger");
            return pawn;
        }

        /// <summary>Orders the nearest colonist into the middle of the trigger. Main thread only.</summary>
        private static Pawn Send(PickleContext ctx, RectTrigger trigger)
        {
            IntVec3 cell = trigger.Position;
            Pawn pawn = NearestColonist(ctx, cell);
            Job job = JobMaker.MakeJob(JobDefOf.Goto, cell);
            ctx.Require(pawn.jobs.TryTakeOrderedJob(job, JobTag.DraftedOrder), $"{pawn.LabelShort} did not take the order to walk");
            return pawn;
        }

        /// <summary>Notes every sound asked to play on the camera; it changes nothing. Main thread
        /// only.</summary>
        internal static void ObserveSounds(PickleContext ctx)
        {
            if (soundsObserved)
            {
                return;
            }

            MethodInfo play = AccessTools.Method(typeof(SoundStarter), nameof(SoundStarter.PlayOneShotOnCamera));
            ctx.Require(play != null, "the game's sound call was not found");
            new Harmony("stopbuggingme.pickle-steps.sounds").Patch(play,
                prefix: new HarmonyMethod(typeof(AncientDangerSteps), nameof(NoteSound)));
            soundsObserved = true;
        }

        private static void NoteSound(SoundDef __0)
        {
            // Bounded: the patch stays for the rest of the run.
            if (Sounds.Count < 1000)
            {
                Sounds.Add(__0);
            }
        }

        /// <summary>Main thread only.</summary>
        private static void CloseLetterWindows()
        {
            if (Find.WindowStack == null)
            {
                return;
            }

            foreach (Window window in Find.WindowStack.Windows.OfType<Dialog_NodeTree>().Cast<Window>().ToList())
            {
                Find.WindowStack.TryRemove(window, false);
            }
        }
    }
}
