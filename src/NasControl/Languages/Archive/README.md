# Archived languages

Dictionaries in this folder are **not** built into the app and not offered in *Settings → Language*
(only `Languages/*.json` is embedded, not subfolders). They are also not checked by the tests,
so they may miss keys added after they were archived.

| File | Language | Archived | Last release that contained it |
|---|---|---|---|
| `sk.json` | Slovenčina (Slovak) | 2026-11-10 | v1.4.0 |

## Restoring a language

1. Move the file back to `src/NasControl/Languages/`.
2. Add it to `languages.json`, e.g. `{ "code": "sk", "name": "Slovenčina" }`.
3. Run `dotnet test` – it lists missing or extra keys; add the missing translations.
