# Paint Sweeper

A logic puzzle for Android: an HTML prototype ported to Unity, with a win streak added on top and
[seven bugs of the prototype fixed](#bugs-of-the-prototype-that-are-fixed-here).

- Unity **6000.3.30f1** (6.3 LTS), URP 2D, C# 9, IL2CPP, ARMv7 + ARM64
- Scene: `Assets/App/Scenes/Main.unity`
- Build: menu **Build → Android**, output goes to `Desktop\Builds\PaintSweeper\`
- Tests: **Window → General → Test Runner → EditMode**

## What is in the game

| | |
|---|---|
| Levels | all 100 of the prototype, saved in the middle of a level, played from level 4 again after the last one |
| Board | hold to paint, tap to mark, drag, pinch, Zoom; numbers that sleep, fade and disappear; mistakes that blink the numbers they break |
| Hint | the next move with a frame, marks and an explanation in words; 3 for free, then for a rewarded video |
| Tutorial | levels 1–3 step by step, a card about gestures on level 4 |
| Lives | 3 hearts, revive for a rewarded video (free on levels 1–5), restart |
| Ads | banner, interstitial and rewarded behind one interface, shown by a stub; the rules are the ones of the prototype APK |
| **Win streak** | grows on the win screen, celebrates every fifth win, warns on the lose screen; a revive keeps it, a restart burns it, levels 1–3 do not count |
| Feel | win wave, the board flying into the picture, confetti, paint running off the lose screen, vibration patterns, sounds |

## Bugs of the prototype that are fixed here

Found while porting it and playing the two side by side. All of them are reproduced on their APK 1.0.1, on a Pixel 6a with
Android 17. Each has a test here, except for the order of the windows in the first one and the picture in the last one.

| # | In the prototype | Here | How to see it in the prototype |
|---|---|---|---|
| 1 | **Revive without a ready ad leaves the player stuck.** The lose screen hides first, the ad does not come, and the board takes no more paint. Getting the internet back does not help. | The lose screen stays until the life is really given and says that the ad is not ready. | run out of hearts on level 6 with the ad SDK started but no rewarded video loaded, press Revive |
| 2 | **The board jumps in the middle of a pinch.** Once it outgrows the screen, it is allowed 80 px past the edge all at once. | The freedom to move grows with every bit of zoom. | zoom in slowly on level 4, with the fingers low on the board. The same recorded gesture: 41 px within one frame there, 9 px at most here |
| 3 | **A hint says "needs 0 more".** When the first of two numbers is complete, the text still asks for tiles: "The left 3 needs 0 more, only the dotted tiles can give it". | "The left 3 is complete, so the dotted tiles are not this colour." | level 4: follow the hints, the eighth says it. Over levels 4-100 it is about one hint in ten |
| 4 | **Zoom does not zoom back in on levels 4-9.** The second press does nothing. | It returns to where the player was on every level. | press Zoom twice on level 4 |
| 5 | **A touch taken away by the system leaves a cross**, for example when a system gesture interrupts it. | Such a touch is not a tap. | cancel a touch: `adb shell "input motionevent DOWN x y; input motionevent CANCEL x y"` |
| 6 | **Crosses can still be put after the last heart**, for 0.65 s until the lose screen opens. | The last heart ends the level at once. | lose the last heart and tap another cell right away, then revive |
| 7 | **Hint marks get into the picture on the lose screen**: check marks and dotted frames over the faded board. | The picture is drawn from the board alone. | ask for a hint and lose without making the move |

One more was not a bug but looked like one: after a restart and after reopening the app the camera flew to the first move, as if
to a random place. Now it does that only on a new level. A level left in the middle opens on the same view, a restarted one stays
whole.

## For whoever checks it

**The DEBUG button in the corner** opens a menu:

- **Level** opens any level, wins or loses the current one, leaves one cell or one heart, sets the win streak. After "Set 4"
  the next win is the celebrated one.
- **Hints** sets how many are left and shows a hint of several cells.
- **Ads** makes ads ready or not and resets the pause between interstitials.
- **Game** restarts the app from its save, erases the progress, slows the time down, shows the frame rate and can play all
  100 levels by itself.

The menu is compiled into both APKs with the `DEBUG_MENU` define and is not in the store build. The button can be hidden: a
long press on "Level N" opens the menu too.

## Architecture

```
App.Core      rules, solver, hints, tutorial steps, level format. Plain C#, no UnityEngine.
App           services, gateways, board, windows. Zenject for wiring, SignalBus between systems.
UISystem      window system (came with the project template).
App.Tests     EditMode tests.
```

- **Core knows nothing about Unity.** `BoardState` holds a level being played, `LogicSolver` and `HintProcessor` answer what
  can be deduced from it, `TutorialStep` judges a move. That is why the whole of it is checked in seconds.
- **Services own state and fire signals, presenters listen and draw.** `LevelSessionService` is the only one that changes
  the board; the streak, analytics, hints, HUD and sounds react to its signals and do not know about each other. The streak
  was added without touching the code of the board.
- **The outside world is behind gateways**: `IAdsGateway` (a stub now, a network later), `IUserGateway` (a JSON file),
  `IAnalyticsService` (the log).
- **Levels, pictures, palettes, tutorial steps are data.** A new level is a JSON file and a line in `LevelCatalog.asset`;
  **Levels → Validate** checks that it can be solved without guessing.
- **Balance and monetization are one serializable class**, `GameConfig`, read through `IGameConfigProvider`. A development
  build can lay a JSON file over it (see `CLAUDE.md`); a remote config would be one more provider doing the same.
- **How the game feels is one asset**, `FeelConfig`: gesture thresholds, camera, timings, vibration.
- The board is sprites and a camera, the rest is uGUI. One unit of the canvas is one CSS pixel of the prototype, so its
  numbers went into the game as they are.

Rules for changing the project are in [`CLAUDE.md`](CLAUDE.md).

### How the port was checked

The prototype's own JavaScript runs in Node (`Tools/prototype-export`) and writes down what it answers on all 100 levels:
neighbours, states of numbers, every solver move, every hint. `PrototypeGoldenTests` compares the C# version with that, move
by move. The other tests cover what costs a player money or progress: ad rules, rewards, hints, the streak, saves.

## AI tools and what was done by hand

The code, the editor work and most of the checking were done by **Claude Code** (Claude Opus) working from a plan we had
agreed on stage by stage.

| Tool | Used for |
|---|---|
| Claude Code, plan mode | reading the prototype, the plan of nine stages, then one stage at a time |
| Rules and skills of my studio | architecture, naming and performance rules that are loaded into every session; a read-only code audit (`/check-code`) before the hand-in |
| UnityMCP | compiling, running tests, editing the scene and prefabs, playing the game and taking screenshots in the Editor |
| adb | installing builds, playing and taking screenshots on a Pixel 6a |
| Node scripts | data and reference answers out of the prototype |

By hand: the choice of the Unity version, the project template and the scope, answers to open questions, rules for the
repository, playing the builds on a phone.

Art, sounds, levels and texts come from the prototype. Tiles, panels, rings and confetti are drawn by an editor script
(**Art → Bake Shape Sprites**), because in the prototype they are CSS.

## Time

Time of the AI from the log I kept, rounded. It includes waiting for Unity: imports, builds and test runs, more than a third
of the total.

| Stage | Time |
|---|---|
| Project from a template, first builds | 45 min |
| Data and reference answers out of the prototype | 15 min |
| Rules, solver, hints in plain C# | 10 min |
| Board, gestures, camera, HUD | 50 min |
| Win, lose, ads, config, saves, analytics | 35 min |
| Hint on the board | 35 min |
| Win streak | 10 min |
| Tutorial | 25 min |
| Win and lose screens, sounds | 15 min |
| Debug menu, screen sizes, frame rate, code review, this file | 60 min |
| Fixes after I played it on a phone next to the prototype | 40 min |
| Second check of both games on the phone, a smoother pinch | 30 min |
| Last check against the task, nine screen sizes, small fixes | 45 min |
| **Total** | **6 h 55 min** |

Planning the work, my decisions and my own checks on the phone are not in the table.

## Not done and known issues

- **How to play** and the **level map** are not ported. The hand of the tutorial took over what How to play shows.
- Ads, analytics and the remote config are interfaces with local stand-ins. There are no SDKs and no keys in the repository.
- A hint on the board is not saved: after a restart of the app it has to be asked for again. The prototype does the same.
- iOS is not configured.

### Different from the prototype on purpose

Besides the [bugs fixed here](#bugs-of-the-prototype-that-are-fixed-here):

- **After level 100** the prototype opens the map; here the game goes on from level 4.
- `attempt_number` in analytics counts a level that is continued after a restart of the app as the same attempt.
- **The rays on the win screen** start from the middle of the picture. In the prototype they have a fixed height on the screen
  and come out from under its edge.
- A livelier paint splash that the prototype has in the code but never turns on is here too, behind a switch in
  `FeelConfig` and in the debug menu.

### What I would do next

A real ad network behind `IAdsGateway`, a remote config provider, a settings screen with sound and vibration switches, and
a device farm run: so far the game has been seen on one phone and in the Editor at nine screen sizes, from 480×800 to a
tablet and an unfolded foldable.
