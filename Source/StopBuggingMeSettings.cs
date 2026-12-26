using System.Collections.Generic;
using Verse;

namespace StopBuggingMe
{
    /// <summary>The player's choices. Only alerts the player has changed are stored; the others use
    /// their own default. Ids that aren't listed at the moment are kept.</summary>
    public class StopBuggingMeSettings : ModSettings
    {
        private Dictionary<string, bool> choices = new Dictionary<string, bool>();

        /// <summary>Whether this alert may pause the game.</summary>
        public bool MayPause(ListedAlert alert) =>
            choices.TryGetValue(alert.Id, out bool mayPause) ? mayPause : alert.PausesByDefault;

        public void SetMayPause(ListedAlert alert, bool mayPause) => choices[alert.Id] = mayPause;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref choices, "choices", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && choices == null)
            {
                choices = new Dictionary<string, bool>();
            }
        }
    }
}
