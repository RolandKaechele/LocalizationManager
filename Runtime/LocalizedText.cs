using UnityEngine;

namespace LocalizationManager.Runtime
{
    /// <summary>
    /// <b>LocalizedText</b> is a helper component that automatically updates a UI text element
    /// whenever the active language changes.
    /// <para>
    /// Attach this to any GameObject that has a <c>TMPro.TMP_Text</c> or
    /// <c>UnityEngine.UI.Text</c> component. Set <see cref="localizationKey"/> in the Inspector
    /// and the text will refresh each time <see cref="LocalizationManager.OnLanguageChanged"/> fires.
    /// </para>
    /// </summary>
    [AddComponentMenu("LocalizationManager/Localized Text")]
    public class LocalizedText : MonoBehaviour
    {
        [Tooltip("The localization key to look up (e.g. 'map.town_square').")]
        [SerializeField] private string localizationKey;

        [Tooltip("Optional format string. Use {0} for the translated text. Leave empty for plain text.")]
        [SerializeField] private string formatString;

        private LocalizationManager _manager;

        // -------------------------------------------------------------------------
        // Cached text component references (checked once on Awake)
        // -------------------------------------------------------------------------

#if UNITY_EDITOR || !UNITY_WEBGL
        private TMPro.TMP_Text _tmpText;
#endif
        private UnityEngine.UI.Text _legacyText;

        private void Awake()
        {
            _manager = FindObjectOfType<LocalizationManager>();
            if (_manager == null)
            {
                Debug.LogWarning("[LocalizedText] LocalizationManager not found in scene.");
                return;
            }

            // Try TMP first, fall back to legacy Text
#if UNITY_EDITOR || !UNITY_WEBGL
            _tmpText = GetComponent<TMPro.TMP_Text>();
#endif
            if (_legacyText == null) _legacyText = GetComponent<UnityEngine.UI.Text>();

            _manager.OnLanguageChanged += _ => Refresh();
            Refresh();
        }

        private void OnDestroy()
        {
            if (_manager != null)
                _manager.OnLanguageChanged -= _ => Refresh();
        }

        // -------------------------------------------------------------------------
        // Public API
        // -------------------------------------------------------------------------

        /// <summary>The localization key this component is bound to.</summary>
        public string LocalizationKey
        {
            get => localizationKey;
            set { localizationKey = value; Refresh(); }
        }

        /// <summary>Force a text refresh using the current language.</summary>
        public void Refresh()
        {
            if (_manager == null || string.IsNullOrEmpty(localizationKey)) return;

            string translated = _manager.GetText(localizationKey);
            string display = string.IsNullOrEmpty(formatString)
                ? translated
                : string.Format(formatString, translated);

            SetText(display);
        }

        // -------------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------------

        private void SetText(string text)
        {
#if UNITY_EDITOR || !UNITY_WEBGL
            if (_tmpText != null) { _tmpText.text = text; return; }
#endif
            if (_legacyText != null) _legacyText.text = text;
        }
    }
}
