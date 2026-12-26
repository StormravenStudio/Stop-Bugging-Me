using System.Collections.Generic;
using System.Linq;
using Verse;

namespace StopBuggingMe
{
    /// <summary>The alerts the mod can quiet. A new one is added here.</summary>
    public static class AlertList
    {
        private const string AncientDangerLabelKey = "LetterLabelAncientShrineWarning";

        private static readonly ListedAlert[] All =
        {
            // Recognised by its source: the title alone could be another mod's alert.
            new ListedAlert("AncientDanger", "SBM_AncientDanger", pausesByDefault: false, requiredPackageId: null,
                (letter, sourceLabelKey) => sourceLabelKey == AncientDangerLabelKey),
        };

        /// <summary>The alerts the options page lists now, in order.</summary>
        public static List<ListedAlert> Shown => All.Where(a => a.Available).ToList();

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
    }
}
