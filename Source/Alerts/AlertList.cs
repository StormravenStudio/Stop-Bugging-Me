using System.Collections.Generic;
using System.Linq;
using Verse;

namespace StopBuggingMe
{
    /// <summary>The alerts the mod can quiet. A new one is added here.</summary>
    public static class AlertList
    {
        private const string AncientDangerLabelKey = "LetterLabelAncientShrineWarning";

        private const string IsekaiCreaturesPackageId = "Poupun.IsekaiCreaturesAddon";
        private const string HuntEngagedTextKey = "IsekaiCreatures.Quest.EngagedLetterText";

        private static readonly ListedAlert[] All =
        {
            // Recognised by its source: the title alone could be another mod's alert.
            new ListedAlert("AncientDanger", "SBM_AncientDanger", pausesByDefault: false, requiredPackageId: null,
                (letter, sourceLabelKey) => sourceLabelKey == AncientDangerLabelKey),
            // Recognised by its text: the title holds the quest's name.
            new ListedAlert("IsekaiHuntEngaged", "SBM_IsekaiHuntEngaged", pausesByDefault: false,
                requiredPackageId: IsekaiCreaturesPackageId,
                (letter, sourceLabelKey) => HasText(letter, HuntEngagedTextKey), textKey: HuntEngagedTextKey),
        };

        private static List<ListedAlert> shown;

        /// <summary>The alerts the options page lists, in order. Kept from the first use: the mod list
        /// can't change while the game runs.</summary>
        public static IReadOnlyList<ListedAlert> Shown => shown ?? (shown = All.Where(a => a.Available).ToList());

        /// <summary>The alert with this id, shown or not; null when there is none.</summary>
        public static ListedAlert ById(string id) => All.FirstOrDefault(a => a.Id == id);

        /// <summary>The listed alert this letter is, or null.</summary>
        internal static ListedAlert Find(Letter letter, string sourceLabelKey)
        {
            foreach (ListedAlert alert in All)
            {
                if (alert.Matches(letter, sourceLabelKey))
                {
                    return alert;
                }
            }

            return null;
        }

        /// <summary>The start-up check of the alerts recognised by a text.</summary>
        internal static void CheckTextKeys()
        {
            foreach (ListedAlert alert in All)
            {
                alert.CheckTextKey();
            }
        }

        /// <summary>Whether the letter's text is this key's, in the language in use. The game
        /// capitalises the first letter of a letter's text, so the same is done here.</summary>
        private static bool HasText(Letter letter, string textKey) => letter is ChoiceLetter choice
            && choice.Text.Resolve() == textKey.Translate().CapitalizeFirst().Resolve();
    }
}
