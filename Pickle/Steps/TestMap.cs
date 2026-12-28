using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using RimWorks.Pickle;
using RimWorld;
using RimWorld.Planet;
using Verse;
using static StopBuggingMe.Steps.Harness;

namespace StopBuggingMe.Steps
{
    /// <summary>
    /// The test colony (contracts/test-steps.md, TestMap): built by the code into this mod's
    /// Pickle/Fixtures folder when missing or out of date, and loaded fresh from a copy every time, so
    /// it is never saved over. Nothing here patches the letter stack or the tick manager.
    /// </summary>
    [PickleSteps]
    public class TestMap
    {
        /// <summary>Bump whenever the build changes, so an old save is rebuilt.</summary>
        private const int DefinitionVersion = 2;

        private const int WorldSeed = 20261226;
        internal const int MapSize = 200;

        /// <summary>The square that is bare, unfogged, walkable soil. The colonists stand in its middle,
        /// which leaves room around them for the ancient danger triggers.</summary>
        internal const int AreaMin = 40, AreaMax = 160;

        private static readonly IntVec3[] ColonistCells =
        {
            new IntVec3(98, 0, 100), new IntVec3(100, 0, 100), new IntVec3(102, 0, 100),
        };

        private const string SaveName = "StopBuggingMeTests-colony";

        private const double MenuTimeoutSeconds = 120;
        private const double GenerationTimeoutSeconds = 270;
        private const double SaveTimeoutSeconds = 60;
        private const double LoadTimeoutSeconds = 240;
        private const double ControlTimeoutSeconds = 30;
        private const int ColonistTries = 200;

        private static volatile string generationError;
        private static bool wildlifeOff;

        private static CellRect Area => CellRect.FromLimits(new IntVec3(AreaMin, 0, AreaMin), new IntVec3(AreaMax, 0, AreaMax));

        private static string WorldSeedString => WorldSeed.ToString(CultureInfo.InvariantCulture);

        private sealed class Files
        {
            public string Save;
            public string Stamp;
            public string LoadCopy;
            public string Expected;
        }

        [Given("a fresh quiet test colony is loaded", TimeoutSeconds = 600)]
        public async Task Load(PickleContext ctx)
        {
            Files files = await OnMain(() => Locate(ctx));
            if (!File.Exists(files.Save) || !File.Exists(files.Stamp) || File.ReadAllText(files.Stamp) != files.Expected)
            {
                await Build(ctx, files);
            }

            File.Copy(files.Save, files.LoadCopy, true);
            try
            {
                await LoadSave(ctx, SaveName);
            }
            finally
            {
                File.Delete(files.LoadCopy);
            }

            await OnMain(() => RequireDefinition(ctx, "loading the test colony"));
        }

        /// <summary>Main thread only.</summary>
        private static Files Locate(PickleContext ctx)
        {
            string dir = Path.Combine(RequireOwnMod(ctx).RootDir, "Pickle", "Fixtures");
            return new Files
            {
                Save = Path.Combine(dir, SaveName + ".rws"),
                Stamp = Path.Combine(dir, SaveName + ".stamp.txt"),
                LoadCopy = GenFilePaths.FilePathForSavedGame(SaveName),
                Expected = $"definition={DefinitionVersion}\ngame={VersionControl.CurrentVersionStringWithRev}\n"
                    + $"mods={string.Join(";", LoadedModManager.RunningModsListForReading.Select(m => m.PackageId))}\n",
            };
        }

        private static async Task Build(PickleContext ctx, Files files)
        {
            await OnMain(() => Log.Message(LogPrefix + "building the test colony"));
            Directory.CreateDirectory(Path.GetDirectoryName(files.Save));
            File.Delete(files.Stamp);

            if (await OnMain(() => Current.ProgramState != ProgramState.Entry || Current.Game != null))
            {
                await OnMain(() => GenScene.GoToMainMenu());
            }

            bool atMenu = await PollUntil(ctx, () =>
                Current.ProgramState == ProgramState.Entry && Current.Game == null && !LongEventHandler.AnyEventNowOrWaiting,
                MenuTimeoutSeconds);
            ctx.Require(atMenu, "building the test colony: the game did not get back to the main menu in time: " + await OnMain(DescribeGameState));

            generationError = null;
            await OnMain(StartTestGame);

            bool playing = await PollUntil(ctx, () =>
                generationError != null
                || (Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null && !LongEventHandler.AnyEventNowOrWaiting),
                GenerationTimeoutSeconds, framesBetween: 10);
            ctx.Require(generationError == null, "building the test colony: setting up the game failed: " + generationError);
            ctx.Require(playing, "building the test colony: the game did not start in time: " + await OnMain(DescribeGameState));

            await ctx.WaitFrames(10);
            await QuietWhenInControl(ctx);

            // Let the drop pods land first, so nothing arrives after the map has been shaped.
            await RunUntilColonistsLanded(ctx);

            List<Pawn> colonists = await OnMain(() => ShapeTheMap(ctx));
            await ctx.WaitFrames(5);
            await QuietWhenInControl(ctx);
            await OnMain(() =>
            {
                // Again, in the same call as the check: something may have spawned a pawn since the map was shaped.
                RemovePawnsExcept(Find.CurrentMap, colonists, "after the map was shaped");
                RequireDefinition(ctx, "building the test colony");
            });

            File.Delete(files.LoadCopy);
            await OnMain(() => GameDataSaveLoader.SaveGame(SaveName));
            bool saved = await PollUntil(ctx, () => File.Exists(files.LoadCopy) && !LongEventHandler.AnyEventNowOrWaiting, SaveTimeoutSeconds);
            ctx.Require(saved, $"building the test colony: the game did not write {files.LoadCopy}");
            File.Move(files.LoadCopy, files.Save, true);
            File.WriteAllText(files.Stamp, files.Expected);
        }

        private static void StartTestGame()
        {
            try
            {
                Rand.PushState(WorldSeed);
                try
                {
                    SetUpQuickTestPlay();
                }
                finally
                {
                    Rand.PopState();
                }

                PageUtility.InitGameStart();
            }
            catch (Exception ex)
            {
                generationError = ex.ToString();
                Log.Error($"{LogPrefix}setting up the test game failed: {ex}");
            }
        }

        /// <summary>RimWorld 1.7's Root_Play.SetupForQuickTestPlay with a fixed world seed and a flat
        /// temperate forest tile.</summary>
        private static void SetUpQuickTestPlay()
        {
            Current.ProgramState = ProgramState.Entry;
            Game.ClearCaches();
            Current.Game = new Game();
            Current.Game.InitData = new GameInitData();
            Current.Game.Scenario = ScenarioDefOf.Crashlanded.scenario;
            Find.Scenario.PreConfigure();
            Current.Game.storyteller = new Storyteller(StorytellerDefOf.Cassandra, DifficultyDefOf.Rough);
            Current.Game.World = WorldGenerator.GenerateWorld(0.3f, WorldSeedString,
                (OverallRainfall)3, (OverallTemperature)3, (OverallPopulation)3, (LandmarkDensity)3, null, 0f);
            Find.GameInitData.ChooseRandomStartingTile();
            Find.Scenario.PostIdeoChosen();
            Find.GameInitData.mapSize = MapSize;
            Find.GameInitData.startingSeason = Season.Summer;

            PlanetLayer surface = Find.WorldGrid.Surface;
            for (int i = 0; i < surface.TilesCount; i++)
            {
                PlanetTile tile = new PlanetTile(i, surface);
                Tile info = Find.WorldGrid[tile];
                if (info.PrimaryBiome == BiomeDefOf.TemperateForest
                    && info.hilliness == Hilliness.Flat
                    && TileFinder.IsValidTileForNewSettlement(tile))
                {
                    Find.GameInitData.startingTile = tile;
                    break;
                }
            }
        }

        private static async Task RunUntilColonistsLanded(PickleContext ctx)
        {
            const int MaxTicks = 5000;
            const int StableTicks = 250;
            int ran = 0;
            int lastCount = -1;
            int stableFor = 0;
            while (!await OnMain(() =>
            {
                Map map = Find.CurrentMap;
                for (int i = 0; i < 60 && ran < MaxTicks; i++)
                {
                    int count = map.mapPawns.FreeColonistsSpawnedCount;
                    bool arriving = map.listerThings.AllThings.Any(IsArrivalVehicle);
                    stableFor = count > 0 && !arriving && count == lastCount ? stableFor + 1 : 0;
                    if (stableFor >= StableTicks)
                    {
                        return true;
                    }

                    lastCount = count;
                    Find.TickManager.DoSingleTick();
                    ran++;
                }

                return ran >= MaxTicks;
            }))
            {
                await ctx.WaitFrames(1);
            }

            // Running out of ticks must not pass for a landing: a late pod would bring pawns after the map is shaped.
            ctx.Require(stableFor >= StableTicks, $"building the test colony: the colonists had not landed after {MaxTicks} ticks: "
                + await OnMain(() => string.Join(", ", Find.CurrentMap.listerThings.AllThings.Where(IsArrivalVehicle).Select(DescribeThing))));
        }

        private static string DescribeThing(Thing t) => $"{t.def.defName} at {t.Position}";

        private static string DescribePawn(Pawn p) =>
            $"{p.LabelShort} (kind {p.kindDef?.defName}, faction {p.Faction?.def.defName ?? "none"}, at {p.Position})";

        /// <summary>Destroys every spawned pawn not in <paramref name="keep"/> and logs what it was. Repeated,
        /// because removing one pawn can put another on the map. Main thread only.</summary>
        private static void RemovePawnsExcept(Map map, ICollection<Pawn> keep, string when)
        {
            const int Passes = 5;
            for (int pass = 0; pass < Passes; pass++)
            {
                List<Pawn> others = map.mapPawns.AllPawnsSpawned.Where(p => !keep.Contains(p)).ToList();
                if (others.Count == 0)
                {
                    return;
                }

                Log.Message($"{LogPrefix}removing pawns {when}: " + string.Join(", ", others.Select(DescribePawn)));
                foreach (Pawn p in others)
                {
                    if (!p.Destroyed)
                    {
                        p.Destroy(DestroyMode.Vanish);
                    }
                }
            }
        }

        private static bool IsArrivalVehicle(Thing t)
        {
            string cls = t.def.thingClass?.Name ?? string.Empty;
            return t is Skyfaller || cls.Contains("DropPod") || cls.Contains("ActiveTransporter");
        }

        /// <summary>All in one frame, so the game never sees a colony without colonists.</summary>
        private static List<Pawn> ShapeTheMap(PickleContext ctx)
        {
            Map map = Find.CurrentMap;
            var colonists = new List<Pawn>();
            RemovePawnsExcept(map, colonists, "before shaping the map");

            // Whatever map generation set up to go off later, an ancient danger of its own included.
            foreach (Thing t in map.listerThings.AllThings.Where(IsMapTrigger).ToList())
            {
                t.Destroy(DestroyMode.Vanish);
            }

            // Twice: removing the first lot can leave filth or dropped contents behind.
            Clear(map);
            Clear(map);

            foreach (IntVec3 cell in ColonistCells)
            {
                Pawn pawn = GenerateColonist(ctx);
                GenSpawn.Spawn(pawn, cell, map, WipeMode.Vanish);
                pawn.workSettings.EnableAndInitialize();
                // Drafted colonists stay where they are until a step orders them.
                pawn.drafter.Drafted = true;
                colonists.Add(pawn);
            }

            // Clearing the area may have released pawns that something was holding.
            RemovePawnsExcept(map, colonists, "after clearing the area");

            foreach (Letter letter in Find.LetterStack.LettersListForReading.ToList())
            {
                Find.LetterStack.RemoveLetter(letter);
            }

            Find.CameraDriver.JumpToCurrentMapLoc(ColonistCells[1]);
            return colonists;
        }

        private static bool IsMapTrigger(Thing t) => t is RectTrigger || t is SignalAction;

        private static void Clear(Map map)
        {
            foreach (IntVec3 c in Area)
            {
                foreach (Thing t in c.GetThingList(map).ToList())
                {
                    if (t.Destroyed || !t.Spawned)
                    {
                        continue;
                    }

                    if (t.def.destroyable)
                    {
                        t.Destroy(DestroyMode.Vanish);
                    }
                    else
                    {
                        t.DeSpawn(DestroyMode.Vanish);
                    }
                }

                map.zoneManager.ZoneAt(c)?.RemoveCell(c);
                map.terrainGrid.SetTerrain(c, TerrainDefOf.Soil);
                map.roofGrid.SetRoof(c, null);
                map.fogGrid.Unfog(c);
            }
        }

        /// <summary>A healthy adult who can walk and can be drafted.</summary>
        private static Pawn GenerateColonist(PickleContext ctx)
        {
            for (int i = 0; i < ColonistTries; i++)
            {
                var request = new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                    forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false,
                    mustBeCapableOfViolence: true,
                    fixedBiologicalAge: 25,
                    fixedChronologicalAge: 25,
                    developmentalStages: DevelopmentalStage.Adult,
                    forcedXenotype: ModsConfig.BiotechActive ? XenotypeDefOf.Baseliner : null);
                Pawn pawn = PawnGenerator.GeneratePawn(request);
                if (IsHealthy(pawn))
                {
                    return pawn;
                }

                Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
            }

            ctx.Require(false, $"building the test colony: no healthy colonist in {ColonistTries} tries");
            return null;
        }

        private static bool IsHealthy(Pawn pawn) => !pawn.health.Downed && !pawn.health.hediffSet.hediffs.Any(h => h.def.isBad);

        /// <summary>Everything the contract promises about the colony. Main thread only.</summary>
        private static void RequireDefinition(PickleContext ctx, string what)
        {
            Map map = Find.CurrentMap;
            var problems = new List<string>();
            if (map.Size.x != MapSize || map.Size.z != MapSize)
            {
                problems.Add($"the map is {map.Size.x} by {map.Size.z}");
            }
            else
            {
                List<IntVec3> blocked = Area.Cells.Where(c => c.Fogged(map) || !c.Standable(map)).ToList();
                if (blocked.Count > 0)
                {
                    IntVec3 first = blocked[0];
                    problems.Add($"the test area has {blocked.Count} cells with fog or that nobody can stand on, the first at {first} "
                        + $"(fogged {first.Fogged(map)}, terrain {first.GetTerrain(map).defName}, "
                        + $"things: {string.Join(", ", first.GetThingList(map).Select(t => t.def.defName))})");
                }

                List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned.ToList();
                if (colonists.Count != ColonistCells.Length || !colonists.All(p => IsHealthy(p) && p.Drafted))
                {
                    problems.Add($"expected {ColonistCells.Length} healthy drafted colonists, found {colonists.Count}: "
                        + string.Join(", ", colonists.Select(p => $"{DescribePawn(p)} healthy {IsHealthy(p)} drafted {p.Drafted}")));
                }

                List<Pawn> others = map.mapPawns.AllPawnsSpawned.Where(p => !colonists.Contains(p)).ToList();
                if (others.Count > 0)
                {
                    problems.Add($"there are {others.Count} other pawns on the map: " + string.Join(", ", others.Select(DescribePawn)));
                }
            }

            List<Thing> triggers = map.listerThings.AllThings.Where(IsMapTrigger).ToList();
            if (triggers.Count > 0)
            {
                problems.Add("there are map triggers on the map: " + string.Join(", ", triggers.Select(DescribeThing)));
            }

            if (!Find.FactionManager.AllFactions.Any(f => !f.Hidden && !f.defeated && f.def.humanlikeFaction && f.HostileTo(Faction.OfPlayer)))
            {
                problems.Add("there is no hostile faction to raid with");
            }

            if (!Find.TickManager.Paused)
            {
                problems.Add("the game is not paused");
            }

            if (Find.LetterStack.LettersListForReading.Count > 0)
            {
                problems.Add("there are letters on the stack: "
                    + string.Join(", ", Find.LetterStack.LettersListForReading.Select(l => l.Label.ToString())));
            }

            ctx.Require(problems.Count == 0, $"{what}: the colony does not match its definition: " + string.Join("; ", problems));
        }

        /// <summary>Loads a save from the save list and leaves the game paused and quiet.</summary>
        internal static async Task LoadSave(PickleContext ctx, string saveName)
        {
            Game before = await OnMain(() =>
            {
                Game game = Current.Game;
                CasinoLoadErrors.Install();
                GameDataSaveLoader.LoadGame(saveName);
                return game;
            });

            bool settled = await PollUntil(ctx, () =>
                !LongEventHandler.AnyEventNowOrWaiting
                && ((Current.ProgramState == ProgramState.Entry && Current.Game == null)
                    || (Current.ProgramState == ProgramState.Playing && Current.Game != null && !ReferenceEquals(Current.Game, before) && Find.CurrentMap != null)),
                LoadTimeoutSeconds, framesBetween: 10);
            bool loaded = settled && await OnMain(() => Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null);
            ctx.Require(loaded, $"the save {saveName} did not load: " + await OnMain(DescribeGameState));

            await ctx.WaitFrames(10);
            await QuietWhenInControl(ctx);
        }

        /// <summary>
        /// Waits until the player has control, then pauses, stops incidents and wildlife, and closes
        /// dialogs. After a load the screen fades in, and until it has, the game silently ignores a
        /// pause request. The storyteller's parts come back on every load.
        /// </summary>
        private static async Task QuietWhenInControl(PickleContext ctx)
        {
            bool quieted = await PollUntil(ctx, () =>
            {
                if (LongEventHandler.AnyEventNowOrWaiting || Current.ProgramState != ProgramState.Playing
                    || Find.CurrentMap == null || !Current.Game.PlayerHasControl)
                {
                    return false;
                }

                // In the same main-thread callback, so nothing can take control away in between.
                QuietTheGame();
                return true;
            }, ControlTimeoutSeconds, framesBetween: 2);
            if (!quieted)
            {
                ctx.Require(false, $"the player did not get control within {ControlTimeoutSeconds} seconds: " + await OnMain(DescribeGameState));
            }
        }

        private static void QuietTheGame()
        {
            TurnOffWildlife();
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            Find.Storyteller.storytellerComps.Clear();
            Find.Storyteller.incidentQueue.Clear();
            foreach (Window w in Find.WindowStack.Windows.ToList())
            {
                if (!(w.GetType().Namespace ?? string.Empty).StartsWith("RimWorks", StringComparison.Ordinal)
                    && (w.layer == WindowLayer.Dialog || w is Dialog_NodeTree || w is Dialog_MessageBox))
                {
                    Find.WindowStack.TryRemove(w, false);
                }
            }
        }

        /// <summary>Wild animals wandering in could set off a trigger or send a letter.</summary>
        private static void TurnOffWildlife()
        {
            if (wildlifeOff)
            {
                return;
            }

            var animals = AccessTools.Method(typeof(WildAnimalSpawner), nameof(WildAnimalSpawner.WildAnimalSpawnerTick));
            if (animals == null)
            {
                throw new InvalidOperationException("the game's wild animal spawner was not found");
            }

            new Harmony("stopbuggingme.pickle-steps.wildlife").Patch(animals, prefix: new HarmonyMethod(typeof(TestMap), nameof(SkipSpawner)));
            wildlifeOff = true;
        }

        private static bool SkipSpawner() => false;

        private static string DescribeGameState()
        {
            return $"program state {Current.ProgramState}, game {(Current.Game == null ? "none" : "exists")}, "
                + $"long event running or waiting {LongEventHandler.AnyEventNowOrWaiting}, screen fading {ScreenFader.IsFading()}";
        }
    }
}
