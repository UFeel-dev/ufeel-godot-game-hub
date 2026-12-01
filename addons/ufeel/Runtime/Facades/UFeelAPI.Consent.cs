namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        /// <summary>UFeel opens no camera or microphone before the player consents.</summary>
        public static class Consent
        {
            private const string PreferenceKey = "Consent";

            public static bool IsGiven => UFeelPreferences.GetString(PreferenceKey) == "1";

            /// <summary>Saves the consent and starts UFeel.</summary>
            public static void Give()
            {
                UFeelPreferences.SetString(PreferenceKey, "1");
                StartUFeel();
            }

            /// <summary>Forgets the consent and stops UFeel.</summary>
            public static void Withdraw()
            {
                UFeelPreferences.Remove(PreferenceKey);
                Shutdown();
            }
        }
    }
}
