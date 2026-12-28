using System;
using Verse;

namespace StopBuggingMe
{
    /// <summary>One alert of the list in <see cref="AlertList"/>. Fixed in code.</summary>
    public sealed class ListedAlert
    {
        private readonly Func<Letter, string, bool> matches;

        /// <summary>The translation key the alert is recognised by, or null when it isn't recognised
        /// by a text.</summary>
        private readonly string textKey;

        /// <summary>True when the start-up check found no text for <see cref="textKey"/>.</summary>
        private bool textMissing;

        internal ListedAlert(string id, string nameKey, bool pausesByDefault, string requiredPackageId,
            Func<Letter, string, bool> matches, string textKey = null)
        {
            Id = id;
            NameKey = nameKey;
            PausesByDefault = pausesByDefault;
            RequiredPackageId = requiredPackageId;
            this.matches = matches;
            this.textKey = textKey;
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

        /// <summary>The start-up check: an alert recognised by a text that neither the language in use
        /// nor English has never matches, so it pauses. Says so once in the log.</summary>
        internal void CheckTextKey()
        {
            if (textKey == null || !Available
                || LanguageDatabase.activeLanguage.HaveTextForKey(textKey)
                || LanguageDatabase.defaultLanguage.HaveTextForKey(textKey))
            {
                return;
            }

            textMissing = true;
            Log.Warning($"[Stop Bugging Me] There is no text for {textKey}, so the alert {Id} pauses as usual.");
        }

        /// <param name="source">What is sending the letter: the label key of a map trigger's letter
        /// action, or <see cref="AlertList.CasinoWarningSource"/>; null when it is neither.</param>
        internal bool Matches(Letter letter, string source) =>
            !textMissing && Available && matches(letter, source);
    }
}
