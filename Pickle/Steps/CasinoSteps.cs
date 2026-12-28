using System;
using System.Collections.Generic;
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
    /// <summary>
    /// The Casino Waves warning (contracts/test-steps.md), sent by that mod's own method. No reference
    /// to its assembly.
    /// </summary>
    [PickleSteps]
    public class CasinoSteps
    {
        private const string TypeName = "NightHorror.MapComponent_NightHorror";
        private const string MethodName = "SendArrivalLetter";
        internal const string Title = "Una sombra se acerca";

        /// <summary>The letters there were before the trigger.</summary>
        private static HashSet<Letter> before;

        [AfterScenario]
        public Task Forget(PickleContext ctx)
        {
            return OnMain(() => { before = null; });
        }

        [When("Casino Waves sends its arrival warning")]
        public Task Warn(PickleContext ctx)
        {
            return OnMain(() =>
            {
                Type type = AccessTools.TypeByName(TypeName);
                ctx.Require(type != null, $"there is no type {TypeName}");
                MethodInfo method = AccessTools.Method(type, MethodName, Type.EmptyTypes);
                ctx.Require(method != null, $"{TypeName} has no method {MethodName}()");
                MapComponent component = Find.CurrentMap.GetComponent(type);
                ctx.Require(component != null, $"the map has no {TypeName}");

                AncientDangerSteps.ObserveSounds(ctx);
                before = Letters();
                AncientDangerSteps.Sounds.Clear();
                method.Invoke(component, null);
            });
        }

        [Then("the Casino Waves warning has arrived as the other mod wrote it, with its sound")]
        public Task Arrived(PickleContext ctx)
        {
            return OnMain(() =>
            {
                ctx.Require(before != null, "the warning was not triggered in this scenario");
                List<Letter> arrived = Letters().Where(l => !before.Contains(l) && l.Label.Resolve() == Title).ToList();
                ctx.Assert(arrived.Count == 1, $"{arrived.Count} new messages \"{Title}\", not one: " + DescribePlay());

                Letter letter = arrived[0];
                ctx.Assert(letter.def == LetterDefOf.ThreatBig, $"the message is a {letter.def.defName}, not ThreatBig");
                ctx.Assert(letter is ChoiceLetter choice && !choice.Text.Resolve().NullOrEmpty(), "the message has no text");

                int played = AncientDangerSteps.Sounds.Count(s => s == LetterDefOf.ThreatBig.arriveSound);
                ctx.Assert(played == 1, $"the arrive sound was asked to play {played} times, not once");
            });
        }
    }
}
