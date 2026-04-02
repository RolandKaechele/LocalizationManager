using UnityEngine;

namespace LocalizationManager.Runtime
{
    /// <summary>
    /// <b>MapLoaderLocalizationBridge</b> connects LocalizationManager to MapLoaderFramework
    /// without creating a hard compile-time dependency in either package.
    /// <para>
    /// When <c>LOCALIZATIONMANAGER_MLF</c> is defined:
    /// <list type="bullet">
    /// <item>Subscribes to <c>MapLoaderFramework.OnMapLoaded</c> and registers inline
    /// <c>localized_names</c> from each map's JSON into the localization tables so that
    /// <c>GetText(map.localization_key)</c> returns the translated map name.</item>
    /// <item>Exposes <see cref="GetMapName(MapLoaderFramework.Runtime.MapData)"/> for on-demand
    /// resolution of a map's display name in the current language.</item>
    /// </list>
    /// </para>
    /// <para>Without the scripting symbol this component compiles as a no-op stub.</para>
    /// </summary>
    [AddComponentMenu("LocalizationManager/Map Loader Localization Bridge")]
    [DisallowMultipleComponent]
    public class MapLoaderLocalizationBridge : MonoBehaviour
    {
#if LOCALIZATIONMANAGER_MLF
        private LocalizationManager _localization;
        private MapLoaderFramework.Runtime.MapLoaderFramework _framework;

        private void Awake()
        {
            _localization = GetComponent<LocalizationManager>() ?? FindObjectOfType<LocalizationManager>();
            _framework    = GetComponent<MapLoaderFramework.Runtime.MapLoaderFramework>()
                            ?? FindObjectOfType<MapLoaderFramework.Runtime.MapLoaderFramework>();

            if (_localization == null)
            {
                Debug.LogWarning("[MapLoaderLocalizationBridge] LocalizationManager not found in scene.");
                return;
            }

            if (_framework != null)
            {
                _framework.OnMapLoaded += OnMapLoaded;
                Debug.Log("[MapLoaderLocalizationBridge] Hooked into MapLoaderFramework.OnMapLoaded.");
            }
            else
            {
                Debug.LogWarning("[MapLoaderLocalizationBridge] MapLoaderFramework not found.");
            }
        }

        private void OnDestroy()
        {
            if (_framework != null)
                _framework.OnMapLoaded -= OnMapLoaded;
        }

        private void OnMapLoaded(MapLoaderFramework.Runtime.MapData mapData)
        {
            if (mapData == null) return;
            RegisterMapNames(mapData);
        }

        // -------------------------------------------------------------------------
        // Helpers
        // -------------------------------------------------------------------------

        /// <summary>
        /// Register a map's inline <c>localized_names</c> entries into the localization tables.
        /// This means <c>GetText(map.localization_key)</c> will return the correct name
        /// based on the active language without needing a separate locale file entry.
        /// </summary>
        private void RegisterMapNames(MapLoaderFramework.Runtime.MapData mapData)
        {
            if (mapData.localized_names == null || string.IsNullOrEmpty(mapData.localization_key)) return;

            foreach (var entry in mapData.localized_names)
            {
                if (string.IsNullOrEmpty(entry.lang) || string.IsNullOrEmpty(entry.value)) continue;
                _localization.RegisterKey(mapData.localization_key, entry.lang, entry.value);
            }
        }

        /// <summary>
        /// Return the display name for <paramref name="mapData"/> in the active language.
        /// Checks <c>localization_key</c> first, then falls back to <c>name</c>.
        /// </summary>
        public string GetMapName(MapLoaderFramework.Runtime.MapData mapData)
        {
            if (mapData == null) return "";

            if (!string.IsNullOrEmpty(mapData.localization_key) &&
                _localization.HasKey(mapData.localization_key))
                return _localization.GetText(mapData.localization_key);

            return mapData.name ?? mapData.id ?? "";
        }
#else
        private void Awake()
        {
            Debug.Log("[MapLoaderLocalizationBridge] MapLoaderFramework integration is disabled. " +
                      "Add the scripting define LOCALIZATIONMANAGER_MLF to enable it.");
        }
#endif
    }
}
