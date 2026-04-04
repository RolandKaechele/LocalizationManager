# LocalizationManager

A modular text localization system for Unity.  
Loads per-language JSON tables from `Resources` or disk, exposes key-based text lookup, and switches language at runtime with automatic UI refresh.  
Optionally integrates with [MapLoaderFramework](https://github.com/RolandKaechele/MapLoaderFramework) to resolve localized map names.


## Features

- **JSON locale tables** — one JSON file per language in `Resources/Localization/`; hot-loadable from `persistentDataPath/Localization/` at runtime
- **Key-based lookup** — `GetText("map.town_square")` returns the translated string for the active language
- **Language switching** — call `SetLanguage("de")` at runtime; persisted to PlayerPrefs
- **Fallback chain** — missing key → fallback language (default `"en"`) → raw key string
- **LocalizedText component** — attach to any TMP or UI.Text GameObject; auto-updates on language change
- **Dynamic key registration** — register extra keys at runtime (used by `MapLoaderLocalizationBridge`)
- **MapLoaderFramework integration** — `MapLoaderLocalizationBridge` registers inline `localized_names` from map JSON so map names resolve correctly (activated via `LOCALIZATIONMANAGER_MLF`)
- **DialogueManager integration** — `LocalizationDialogueBridge` (in the DialogueManager package) wires `TextResolver` so all node text, speaker names, and choice labels are auto-localized (activated via `DIALOGUEMANAGER_LM`)
- **InventoryManager integration** — `LocalizationInventoryBridge` (in the InventoryManager package) resolves item labels and descriptions through `GetText` (activated via `INVENTORYMANAGER_LM`)
- **Custom Inspector** — language picker, key lookup field, reload button
- **Odin Inspector integration** — `SerializedMonoBehaviour` base for full Inspector serialization of complex types; runtime-display fields marked `[ReadOnly]` in Play Mode (activated via `ODIN_INSPECTOR`)


## Installation

### Option A — Unity Package Manager (Git URL)

1. Open **Window → Package Manager**
2. Click **+** → **Add package from git URL…**
3. Enter:

   ```
   https://github.com/RolandKaechele/LocalizationManager.git
   ```

### Option B — Clone into Assets

```bash
git clone https://github.com/RolandKaechele/LocalizationManager.git Assets/LocalizationManager
```

### Option C — Manual copy

Copy the `LocalizationManager/` folder into your project's `Assets/` directory.


## Folder Structure

After installation the post-install script creates:

```
Assets/
  Localization/             ← external / mod locale JSON files (loaded from disk)
  Resources/
    Localization/           ← bundled locale JSON files (loaded via Resources.Load)
```


## Quick Start

### 1. Add LocalizationManager to your scene

Create a persistent GameObject and add `LocalizationManager`.

### 2. Create a locale JSON

Place a `.json` file in `Resources/Localization/`:

```json
{
  "language": "Deutsch",
  "languageCode": "de",
  "entries": [
    { "key": "map.town_square",     "value": "Stadtplatz"   },
    { "key": "chapter.01.title",    "value": "Kapitel 1"    },
    { "key": "ui.save",             "value": "Speichern"    }
  ]
}
```

### 3. Look up text from code

```csharp
var loc = FindFirstObjectByType<LocalizationManager.Runtime.LocalizationManager>();

string text = loc.GetText("map.town_square");
loc.SetLanguage("de");
```

### 4. Auto-refreshing UI text

Add `LocalizedText` to any `TMP_Text` or `UI.Text` GameObject and set `localizationKey` in the Inspector. The text updates automatically on language change.


## Locale JSON Format

| Field | Type | Description |
| ----- | ---- | ----------- |
| `language` | string | Human-readable language name |
| `languageCode` | string | BCP-47 code (e.g. `"en"`, `"de"`, `"fr"`) |
| `entries` | array | Array of `{ "key", "value" }` pairs |


## MapLoaderFramework Integration

`MapLoaderLocalizationBridge` subscribes to `OnMapLoaded` and registers each map's inline `localized_names` entries so that `GetText(map.localization_key)` returns the correct translated name.

### Enable

1. Add `LOCALIZATIONMANAGER_MLF` to **Edit → Project Settings → Player → Scripting Define Symbols**
2. Attach `MapLoaderLocalizationBridge` to any GameObject in your scene

```csharp
// Get a map's display name in the current language
var bridge = FindFirstObjectByType<MapLoaderLocalizationBridge>();
string mapName = bridge.GetMapName(mapData);
```

Map JSON with inline localized names:

```json
{
  "id": "town_square",
  "localization_key": "map.town_square",
  "localized_names": [
    { "lang": "en", "value": "Town Square" },
    { "lang": "de", "value": "Stadtplatz"  }
  ]
}
```


## Cross-Package Integrations

The following bridges live in their **respective packages** and depend on LocalizationManager:

| Bridge | Package | Define | What it does |
| ------ | ------- | ------ | ------------ |
| `LocalizationDialogueBridge` | DialogueManager | `DIALOGUEMANAGER_LM` | Wires `DialogueManager.TextResolver` so node text, speaker names, and choice labels are looked up via `GetText` before display |
| `LocalizationInventoryBridge` | InventoryManager | `INVENTORYMANAGER_LM` | Exposes `GetLabel` / `GetDescription` helpers that resolve `labelLocalizationKey` / `descriptionLocalizationKey` via `GetText` |
| `LocalizationEventBridge` | EventManager | `EVENTMANAGER_LM` | Fires a `"language.changed"` `GameEvent` whenever `OnLanguageChanged` fires |


## Runtime API

### `LocalizationManager`

| Member | Description |
| ------ | ----------- |
| `GetText(key)` | Return translated string for key in the active language |
| `GetText(key, languageCode)` | Return translated string for key in a specific language |
| `SetLanguage(code)` | Switch the active language; persisted to PlayerPrefs |
| `HasKey(key)` | True if a translation exists for the key in the active language |
| `GetAllKeys()` | All keys in the active language table |
| `RegisterKey(key, lang, value)` | Dynamically add or overwrite a key/value for a language |
| `LoadAllTables()` | Reload all JSON tables from Resources and disk |
| `CurrentLanguage` | BCP-47 code of the active language |
| `AvailableLanguages` | Read-only list of all loaded language codes |
| `OnLanguageChanged` | `event Action<string>` — fires on language switch |
| `TextOverride` | `Func<string, string, string>` — intercept key lookup |

### `LocalizedText`

| Member | Description |
| ------ | ----------- |
| `LocalizationKey` | Get/set the key and trigger a refresh |
| `Refresh()` | Force re-lookup and update the attached text component |

### `MapLoaderLocalizationBridge` *(requires `LOCALIZATIONMANAGER_MLF`)*

| Member | Description |
| ------ | ----------- |
| `GetMapName(mapData)` | Return the localized display name for a map |


## Examples

| File | Description |
| ---- | ----------- |
| `Localization/example_locale_en.json` | English locale table with map names, chapter titles, and UI strings |
| `Localization/example_locale_de.json` | German locale table (same keys) |


## Dependencies

| Dependency | Required | Notes |
| ---------- | -------- | ----- |
| Unity 2022.3+ | ✓ | |
| TextMeshPro | optional | Used by `LocalizedText` if a TMP_Text component is present |
| MapLoaderFramework | optional | Required when `LOCALIZATIONMANAGER_MLF` is defined |
| DialogueManager | optional | Required when `DIALOGUEMANAGER_LM` is defined (bridge lives in DialogueManager package) |
| InventoryManager | optional | Required when `INVENTORYMANAGER_LM` is defined (bridge lives in InventoryManager package) |
| Odin Inspector | optional | Required when `ODIN_INSPECTOR` is defined |


## Repository

[https://github.com/RolandKaechele/LocalizationManager](https://github.com/RolandKaechele/LocalizationManager)


## License

MIT — see [LICENSE](LICENSE).
