using Verse;

namespace StopBuggingMe
{
    /// <summary>Loads the settings.</summary>
    public class StopBuggingMeMod : Mod
    {
        public StopBuggingMeMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<StopBuggingMeSettings>();
        }

        /// <summary>The settings in use.</summary>
        public static StopBuggingMeSettings Settings { get; private set; }
    }
}
