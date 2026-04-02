#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LocalizationManager.Editor
{
    /// <summary>
    /// Custom Inspector for <see cref="LocalizationManager.Runtime.LocalizationManager"/>.
    /// Shows available languages, a language picker, a key lookup tool, and a reload button.
    /// </summary>
    [CustomEditor(typeof(LocalizationManager.Runtime.LocalizationManager))]
    public class LocalizationManagerEditor : UnityEditor.Editor
    {
        private string _lookupKey = "";
        private string _lookupResult = "";

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var mgr = (LocalizationManager.Runtime.LocalizationManager)target;

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Runtime Controls", EditorStyles.boldLabel);

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to use runtime controls.", MessageType.Info);
                return;
            }

            // Available languages
            EditorGUILayout.LabelField("Available Languages", EditorStyles.miniBoldLabel);
            var langs = mgr.AvailableLanguages;
            if (langs.Count == 0)
            {
                EditorGUILayout.HelpBox("No locale tables loaded. Place JSON files in Resources/Localization/.", MessageType.Warning);
            }
            else
            {
                foreach (var lang in langs)
                {
                    EditorGUILayout.BeginHorizontal();
                    bool active = lang == mgr.CurrentLanguage;
                    EditorGUI.BeginDisabledGroup(active);
                    EditorGUILayout.LabelField($"  {lang}", active ? "(active)" : "");
                    if (!active && GUILayout.Button("Use", GUILayout.Width(55)))
                        mgr.SetLanguage(lang);
                    EditorGUI.EndDisabledGroup();
                    EditorGUILayout.EndHorizontal();
                }
            }

            EditorGUILayout.Space(4);

            // Key lookup
            EditorGUILayout.LabelField("Key Lookup", EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();
            _lookupKey = EditorGUILayout.TextField("Key", _lookupKey);
            if (GUILayout.Button("Look up", GUILayout.Width(70)) && !string.IsNullOrEmpty(_lookupKey))
                _lookupResult = mgr.GetText(_lookupKey);
            EditorGUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_lookupResult))
                EditorGUILayout.HelpBox(_lookupResult, MessageType.None);

            EditorGUILayout.Space(4);

            // Reload
            if (GUILayout.Button("Reload All Tables"))
            {
                mgr.LoadAllTables();
                Debug.Log("[LocalizationManager] Tables reloaded from Inspector.");
            }
        }
    }
}
#endif
