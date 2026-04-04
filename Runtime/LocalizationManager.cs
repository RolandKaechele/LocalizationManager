using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif

namespace LocalizationManager.Runtime
{
    /// <summary>
    /// <b>LocalizationManager</b> is the central text localization system.
    /// <para>
    /// <b>Responsibilities:</b>
    /// <list type="number">
    /// <item>Load <see cref="LocaleTable"/> JSON files from <c>Resources/Localization/</c>
    /// and an optional external folder.</item>
    /// <item>Expose <see cref="GetText(string)"/> for key-based text lookup in the active language.</item>
    /// <item>Switch language at runtime and notify all <see cref="LocalizedText"/> components.</item>
    /// <item>Fall back to the <c>"en"</c> table (then the raw key) when a translation is missing.</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Setup:</b> Add to a persistent manager GameObject. Place locale JSON files in
    /// <c>Assets/Resources/Localization/</c>.
    /// </para>
    /// </summary>
    [AddComponentMenu("LocalizationManager/Localization Manager")]
    [DisallowMultipleComponent]
#if ODIN_INSPECTOR
    public class LocalizationManager : SerializedMonoBehaviour
#else
    public class LocalizationManager : MonoBehaviour
#endif
    {
        // -------------------------------------------------------------------------
        // Inspector
        // -------------------------------------------------------------------------

        [Header("Default language")]
        [Tooltip("BCP-47 code used on first run (e.g. 'en', 'de').")]
        [SerializeField] private string defaultLanguage = "en";

        [Tooltip("Fallback language code when a key is missing in the active language.")]
        [SerializeField] private string fallbackLanguage = "en";

        [Header("Loaded languages (read-only)")]
#if ODIN_INSPECTOR
        [ReadOnly]
#endif
        [SerializeField] private List<string> loadedLanguageCodes = new();

        // -------------------------------------------------------------------------
        // Events
        // -------------------------------------------------------------------------

        /// <summary>Fired when the active language changes. Parameter: new language code.</summary>
        public event Action<string> OnLanguageChanged;

        // -------------------------------------------------------------------------
        // Delegate hooks
        // -------------------------------------------------------------------------

        /// <summary>
        /// Optional override for text lookup.
        /// Signature: (key, languageCode) → translated string or null.
        /// When non-null and it returns a non-null value, the built-in table lookup is skipped.
        /// </summary>
        public Func<string, string, string> TextOverride;

        // -------------------------------------------------------------------------
        // State
        // -------------------------------------------------------------------------

        private readonly Dictionary<string, Dictionary<string, string>> _tables = new();
        private string _currentLanguage;

        /// <summary>BCP-47 code of the currently active language.</summary>
        public string CurrentLanguage => _currentLanguage;

        /// <summary>Read-only list of all loaded language codes.</summary>
        public IReadOnlyList<string> AvailableLanguages => loadedLanguageCodes;

        // -------------------------------------------------------------------------
        // Unity lifecycle
        // -------------------------------------------------------------------------

        private void Awake()
        {
            LoadAllTables();

            // Restore language from PlayerPrefs or fall back to default
            string saved = PlayerPrefs.GetString("LocalizationManager.Language", defaultLanguage);
            SetLanguage(saved, notify: false);
        }

        // -------------------------------------------------------------------------
        // Loading
        // -------------------------------------------------------------------------

        /// <summary>
        /// Reload all locale JSON files from <c>Resources/Localization/</c> and the external folder.
        /// Call to hot-reload after adding or modding locale files.
        /// </summary>
        public void LoadAllTables()
        {
            _tables.Clear();
            loadedLanguageCodes.Clear();

            // Built-in (Resources)
            var assets = Resources.LoadAll<TextAsset>("Localization");
            foreach (var asset in assets)
                RegisterTableJson(asset.text);

            // External (mods / DLC / user overrides)
            string externalDir = Path.Combine(Application.persistentDataPath, "Localization");
            if (Directory.Exists(externalDir))
            {
                foreach (var file in Directory.GetFiles(externalDir, "*.json", SearchOption.AllDirectories))
                {
                    try   { RegisterTableJson(File.ReadAllText(file)); }
                    catch (Exception ex) { Debug.LogError($"[LocalizationManager] Failed to load {file}: {ex.Message}"); }
                }
            }

            Debug.Log($"[LocalizationManager] Loaded {_tables.Count} language table(s): [{string.Join(", ", loadedLanguageCodes)}]");
        }

        private void RegisterTableJson(string json)
        {
            try
            {
                var table = JsonUtility.FromJson<LocaleTable>(json);
                if (table == null || string.IsNullOrEmpty(table.languageCode)) return;

                var dict = new Dictionary<string, string>(StringComparer.Ordinal);
                if (table.entries != null)
                    foreach (var e in table.entries)
                        if (!string.IsNullOrEmpty(e.key)) dict[e.key] = e.value ?? "";

                _tables[table.languageCode] = dict;

                if (!loadedLanguageCodes.Contains(table.languageCode))
                    loadedLanguageCodes.Add(table.languageCode);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LocalizationManager] Failed to parse locale JSON: {ex.Message}");
            }
        }

        // -------------------------------------------------------------------------
        // Language switching
        // -------------------------------------------------------------------------

        /// <summary>
        /// Switch the active language to <paramref name="languageCode"/> and notify all listeners.
        /// The selection is persisted to PlayerPrefs.
        /// </summary>
        public void SetLanguage(string languageCode, bool notify = true)
        {
            if (string.IsNullOrEmpty(languageCode)) return;

            _currentLanguage = languageCode;
            PlayerPrefs.SetString("LocalizationManager.Language", languageCode);

            if (notify)
            {
                OnLanguageChanged?.Invoke(languageCode);
                Debug.Log($"[LocalizationManager] Language changed to '{languageCode}'.");
            }
        }

        // -------------------------------------------------------------------------
        // Text lookup
        // -------------------------------------------------------------------------

        /// <summary>
        /// Return the localized string for <paramref name="key"/> in the active language.
        /// Falls back to <see cref="fallbackLanguage"/> when the key is missing, then returns
        /// <paramref name="key"/> itself as a last resort.
        /// </summary>
        public string GetText(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            return GetText(key, _currentLanguage);
        }

        /// <summary>
        /// Return the localized string for <paramref name="key"/> in a specific
        /// <paramref name="languageCode"/>.
        /// </summary>
        public string GetText(string key, string languageCode)
        {
            if (string.IsNullOrEmpty(key)) return "";

            // Try TextOverride first
            if (TextOverride != null)
            {
                string overrideResult = TextOverride(key, languageCode);
                if (overrideResult != null) return overrideResult;
            }

            // Try active language
            if (!string.IsNullOrEmpty(languageCode) &&
                _tables.TryGetValue(languageCode, out var dict) &&
                dict.TryGetValue(key, out var value))
                return value;

            // Fallback language
            if (languageCode != fallbackLanguage &&
                _tables.TryGetValue(fallbackLanguage, out var fallback) &&
                fallback.TryGetValue(key, out var fbValue))
                return fbValue;

            // Return key as last resort
            return key;
        }

        /// <summary>
        /// Returns true if a translation exists for <paramref name="key"/> in the active language.
        /// </summary>
        public bool HasKey(string key) =>
            !string.IsNullOrEmpty(key) &&
            _tables.TryGetValue(_currentLanguage, out var d) &&
            d.ContainsKey(key);

        /// <summary>Returns all keys available in the active language table.</summary>
        public IEnumerable<string> GetAllKeys()
        {
            if (_tables.TryGetValue(_currentLanguage, out var d))
                return d.Keys;
            return System.Linq.Enumerable.Empty<string>();
        }

        // -------------------------------------------------------------------------
        // Dynamic key registration (used by MapLoaderLocalizationBridge)
        // -------------------------------------------------------------------------

        /// <summary>
        /// Programmatically register or overwrite a single key/value pair for a specific language.
        /// Useful for registering map localized_names at runtime.
        /// </summary>
        public void RegisterKey(string key, string languageCode, string value)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(languageCode)) return;

            if (!_tables.TryGetValue(languageCode, out var dict))
            {
                dict = new Dictionary<string, string>(StringComparer.Ordinal);
                _tables[languageCode] = dict;
                if (!loadedLanguageCodes.Contains(languageCode))
                    loadedLanguageCodes.Add(languageCode);
            }

            dict[key] = value ?? "";
        }
    }
}
