using UnityEngine;
using Verse;

namespace StopBuggingMe
{
    /// <summary>Loads the settings and draws the options page (contracts/options-page.md).</summary>
    public class StopBuggingMeMod : Mod
    {
        // The page from top to bottom, in pixels. The text and line colours and these gaps are the layout.
        private const float TopGap = 3f;
        private const float TextGap = 2f;
        private const float GapAboveListLine = 11f;
        private const float GapBelowListLine = 8f;
        private const float GapAboveClosingLine = 10f;
        private const float GapBelowClosingLine = 5f;
        private const float MinRowHeight = 24f;

        private static readonly Color GreyText = new Color(0.6f, 0.6f, 0.6f);
        private static readonly Color LineColor = new Color(1f, 1f, 1f, 0.4f);

        public StopBuggingMeMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<StopBuggingMeSettings>();
        }

        /// <summary>The settings in use.</summary>
        public static StopBuggingMeSettings Settings { get; private set; }

        public override string SettingsCategory() => "SBM_Title".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Small;
            float y = inRect.y + TopGap;

            Paragraph(inRect, ref y, "SBM_Question".Translate(), Color.white);
            y += TextGap;
            Paragraph(inRect, ref y, "SBM_Explanation".Translate(), GreyText);

            y += GapAboveListLine;
            Line(inRect, y);
            y += GapBelowListLine;

            foreach (ListedAlert alert in AlertList.Shown)
            {
                Row(inRect, ref y, alert);
            }

            y += GapAboveClosingLine;
            Line(inRect, y);
            y += GapBelowClosingLine;

            Paragraph(inRect, ref y, "SBM_Unlisted".Translate(), GreyText);
        }

        /// <summary>One alert: its name, and the game's tick (may pause) or cross. The whole row switches
        /// it.</summary>
        private static void Row(Rect inRect, ref float y, ListedAlert alert)
        {
            string name = alert.NameKey.Translate();
            Rect row = new Rect(inRect.x, y, inRect.width, Mathf.Max(MinRowHeight, Text.CalcHeight(name, inRect.width - Widgets.CheckboxSize)));
            bool before = Settings.MayPause(alert);
            bool mayPause = before;

            Widgets.DrawHighlightIfMouseover(row);
            Widgets.CheckboxLabeled(row, name, ref mayPause);
            if (mayPause != before)
            {
                Settings.SetMayPause(alert, mayPause);
            }

            y += row.height;
        }

        private static void Paragraph(Rect inRect, ref float y, string text, Color color)
        {
            Rect rect = new Rect(inRect.x, y, inRect.width, Text.CalcHeight(text, inRect.width));
            GUI.color = color;
            Widgets.Label(rect, text);
            GUI.color = Color.white;
            y += rect.height;
        }

        private static void Line(Rect inRect, float y)
        {
            GUI.color = LineColor;
            Widgets.DrawLineHorizontal(inRect.x, y, inRect.width);
            GUI.color = Color.white;
        }
    }
}
