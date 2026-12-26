using System;
using Verse;

namespace StopBuggingMe
{
    /// <summary>One alert of the list in <see cref="AlertList"/>. Fixed in code.</summary>
    public sealed class ListedAlert
    {
        private readonly Func<Letter, string, bool> matches;

        internal ListedAlert(string id, string nameKey, bool pausesByDefault, string requiredPackageId,
            Func<Letter, string, bool> matches)
        {
            Id = id;
            NameKey = nameKey;
            PausesByDefault = pausesByDefault;
            RequiredPackageId = requiredPackageId;
            this.matches = matches;
        }

        /// <summary>The name used in the settings file. Never changes once players have the mod.</summary>
        public string Id { get; }

        /// <summary>Translation key of its name on the options page.</summary>
        public string NameKey { get; }

        /// <summary>Whether it may pause before the player has chosen.</summary>
        public bool PausesByDefault { get; }

        /// <summary>The mod it comes from, or null for the game itself.</summary>
        public string RequiredPackageId { get; }

        /// <summary>Whether its mod is loaded. An alert that isn't available is not shown and never
        /// matches.</summary>
        internal bool Available => RequiredPackageId == null
            || ModLister.GetActiveModWithIdentifier(RequiredPackageId, ignorePostfix: true) != null;

        /// <param name="sourceLabelKey">The label key of the map trigger's letter action that is
        /// sending the letter, or null when it doesn't come from one.</param>
        internal bool Matches(Letter letter, string sourceLabelKey) => Available && matches(letter, sourceLabelKey);
    }
}
