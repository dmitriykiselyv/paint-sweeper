# Prototype export

Takes levels, tutorial steps, pictures, icons and sounds out of the HTML prototype, and records reference answers of
its solver and hint engine. The prototype's own code is executed, not rewritten.

```powershell
node Tools/prototype-export/export.mjs <path to paintsweeper.html>
```

Needs Node 22 or later and Microsoft Edge (run headless for WebP, SVG and Web Audio); no npm packages. Running it
twice gives byte-identical files.

| Output | What |
|---|---|
| `Assets/App/Content/Levels/` | one JSON per level |
| `Assets/App/Content/Tutorial/` | tutorial steps, markup converted to TextMeshPro tags |
| `Assets/App/Content/Audio/` | win sound as is, lose sound rendered from the prototype's synthesiser |
| `Assets/App/UI/Sprites/` | interface icons, white and split into layers for tinting |
| `ArtSource/Victory/` | victory pictures in the palette they were drawn in, plus `catalog.json`: order and palettes |
| `Assets/Tests/Golden/` | reference answers for the C# port, described in `goldens.mjs` |

Then in Unity: **Levels → Rebuild Catalog From Prototype Export**. It overwrites `LevelCatalog.asset`, so it is meant
for a new export from the prototype, not for everyday work.
