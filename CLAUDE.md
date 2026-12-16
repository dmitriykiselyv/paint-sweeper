# Paint Sweeper

Unity port of an HTML logic-puzzle prototype. Android, portrait, Unity 6000.3.30f1 (6.3 LTS), URP 2D.

## Stack

Zenject (Extenject) for DI and `SignalBus`, UniTask for async, DOTween for tweens, Newtonsoft JSON for data.

## Layout

| Path | Holds |
|---|---|
| `Assets/App/Core/` | rules, solver and level format, assembly `App.Core`, no `UnityEngine` |
| `Assets/App/Content/` | levels, tutorial steps, pictures, sounds, fonts |
| `Assets/App/Settings/LevelCatalog.asset` | level order; each entry holds its file, palette and picture |
| `Assets/App/Settings/GameConfig.asset` | balance and monetization, read through `IGameConfigProvider` |
| `Assets/App/Settings/FeelConfig.asset` | gesture, camera and animation numbers, vibration patterns |
| `Assets/App/Scripts/` | runtime code, assembly `App`; bindings in `Installers/MainInstaller.cs` |
| `Assets/App/Modules/UIScenarioSystem/` | window system, assembly `UISystem` |
| `Assets/Editor/` | editor tooling, Android builds (`AndroidBuild.cs`) |
| `Assets/Tests/` | EditMode tests, assembly `App.Tests`; `Golden/` holds reference answers of the prototype |
| `ArtSource/` | victory pictures in their original palettes, outside Unity's import |
| `Tools/prototype-export/` | Node script that takes data and goldens out of the prototype |

## Rules of this repository

- The prototype is the reference for behaviour. Its "why" comments are carried over with the code they explain.
- Level data, balance and monetization are data, never constants in code.
- Game rules and the solver must not depend on `UnityEngine`, so they run in fast EditMode tests.
- `PrototypeGoldenTests` compares rules, solver and hints with the prototype on all 100 levels. A failure there means
  the game answers differently from the prototype: change the code, not the golden, unless that is the intention.
- One unit of the HUD canvas is one CSS pixel of the prototype on a phone, and one world unit is one at scale 1, so its
  numbers go into the game as they are. Change the canvas reference resolution and every gesture changes with it.
- The project is in gamma colour space on purpose: transparency blends as in a browser.
- A window canvas is a screen space overlay with the same reference resolution as the HUD: the main camera moves with the
  board and would take a camera canvas along. Order: HUD 0, windows 10, toast 100, ads 200.
- Whoever changes the save adds a field with an initial value; `FileUserGateway` reads older files as they are.
- Tiles, digits and UI panels come from **Art → Bake Shape Sprites**; edit the script, not the PNG.
- Sorting orders of the board live in `TileLayer`: a hint draws its veil, frame and marks between the layers of tiles. A new
  part of a tile needs an order from 0 to 7 and has to move with `TileView.SetLayer`.
- A hint finds the move in `HintProcessor`, lights it up through `HintHighlight` and is put into words by `HintTextBuilder`.
  Colours inside the text are sprites of `Content/Fonts/Text Glyphs.asset`.
- The tutorial is data: `TutorialParser` reads the steps of a level, `TutorialStep` judges a move, `TutorialService` walks
  through the steps. Every way to make a move or choose a colour asks `ITutorialService.Allows` / `AllowsColor` first.
- `BoardHighlight` and `IBoardHighlightView` are shared by the hint and the tutorial; tutorial levels have no hint button, so
  the two never draw at the same time.
- Analytics events and their parameters are the ones of the prototype. It reports that an ad was shown and has no event for a
  granted reward, so there is none here either.
- The win streak grows on `LevelCompletedSignal` and burns only in `LevelFlowService.RestartAsync`. The lose screen is
  "at risk": the save reopens on it, so closing the game does not get around a restart.
- A new window prefab has to be added to `UiScenarioInstaller.windowPrefabs` on `SceneContext`; without it
  `OpenWindow` only logs an error.

- The debug menu (`Scripts/DevTools/`, the DEBUG button or a long press on the level name) is compiled under
  `UNITY_EDITOR || DEVELOPMENT_BUILD || DEBUG_MENU`. `AndroidBuild` adds the last one to both APKs and not to the AAB.
- Stop the game before installing a build over it. Android 17 restarts an app that is updated while open, and a second start
  in the same second crashes Unity inside `UnityInitApplication`.

## Levels

One JSON per level, row 0 at the bottom. After editing one run **Levels → Validate**; after changing a palette run
**Levels → Repaint Victory Art**.

## Tuning on a phone

A development build lays `config.json` over `GameConfig`, only the values it mentions:

```powershell
Set-Content config.json '{ "Ads": { "InterstitialFromLevel": 1 } }'
adb push config.json /sdcard/Android/data/com.kiselyv.paintsweeper/files/
```

## Build

Menu **Build → Android**, or headless:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe" -batchmode -quit -buildTarget Android `
    -projectPath . -executeMethod App.Editor.AndroidBuild.BuildApkDevelopment -logFile build.log
```

Development and release builds share one C++ cache, and switching between them recompiles everything: about
8 minutes against 30 seconds (measured 2026-12-15, no code changes between builds). Stay on development builds while iterating.

## Commits

Conventional Commits in English: `type(scope): what changed`, the body says why. Linear history: one branch per
stage, `merge --ff-only` into `main`. Pushed commits are never rewritten.
