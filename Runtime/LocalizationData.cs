using System;
using System.Collections.Generic;
using UnityEngine;

namespace LocalizationManager.Runtime
{
    // -------------------------------------------------------------------------
    // LocaleEntry
    // -------------------------------------------------------------------------

    /// <summary>
    /// A single localized string entry: a key and its translated value.
    /// </summary>
    [Serializable]
    public class LocaleEntry
    {
        /// <summary>Unique string key used throughout the game (e.g. <c>"map.town_square"</c>).</summary>
        public string key;

        /// <summary>The translated text for this entry's language.</summary>
        public string value;
    }

    // -------------------------------------------------------------------------
    // LocaleTable
    // -------------------------------------------------------------------------

    /// <summary>
    /// A complete translation table for one language.
    /// Loaded from a JSON file in <c>Resources/Localization/</c>.
    /// </summary>
    [Serializable]
    public class LocaleTable
    {
        /// <summary>Human-readable language name (e.g. <c>"English"</c>).</summary>
        public string language;

        /// <summary>BCP-47 language code (e.g. <c>"en"</c>, <c>"de"</c>, <c>"fr"</c>).</summary>
        public string languageCode;

        /// <summary>All key/value translation pairs for this language.</summary>
        public List<LocaleEntry> entries = new();
    }
}
