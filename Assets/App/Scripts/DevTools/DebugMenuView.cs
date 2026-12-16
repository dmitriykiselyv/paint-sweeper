#if UNITY_EDITOR || DEVELOPMENT_BUILD || DEBUG_MENU
using System;
using App.Gameplay.Config;
using App.Gameplay.Level;
using App.UI.Hud;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace App.DevTools
{
    /// <summary>
    /// Opens with the DEBUG button in the corner or a long press on the level name. For those who check the game: any level,
    /// outcome and ad without playing to it. Drawn with IMGUI, so there is nothing of it in the scene or in a build without
    /// the define.
    /// </summary>
    public class DebugMenuView : MonoBehaviour
    {
        private const float DesignWidth = 411f;

        // The longest tab still fits. Phones are taller than that, tablets are not and get a smaller menu.
        private const float DesignHeight = 720f;
        private const float Width = 380f;
        private const float Padding = 12f;
        private const float ButtonHeight = 44f;
        private const int BlockerOrder = 1000;
        private const int LevelsInRow = 6;
        private const float SlowSpeed = .25f;

        private static readonly string[] Tabs = { "Level", "Hints", "Ads", "Game" };

        // Tutorial, first usual level, interstitials from 10, the biggest board at 28, the last one.
        private static readonly int[] UsefulLevels = { 1, 2, 3, 4, 5, 6, 10, 15, 28, 50, 75, 100 };

        private static readonly Color PanelColor = new Color32(28, 24, 34, 250);
        private static readonly Color ButtonColor = new Color32(66, 59, 80, 255);
        private static readonly Color PressedColor = new Color32(110, 99, 134, 255);
        private static readonly Color ChosenColor = new Color32(47, 162, 106, 255);

        private DebugActions _actions;
        private LevelCatalogSO _catalog;
        private FeelConfigSO _feel;
        private LevelAutoPlayer _autoPlayer;
        private DebugButtonView _openButton;

        private GameObject _touchBlocker;
        private GUIStyle _panel;
        private GUIStyle _button;
        private GUIStyle _chosenButton;
        private GUIStyle _label;
        private GUIStyle _note;
        private int _tab;
        private int _level;
        private string _message = string.Empty;
        private bool _isOpen;
        private bool _hadSplash;

        [Inject]
        private void Construct(DebugActions actions, LevelCatalogSO catalog, FeelConfigSO feel, HudView hud, LevelAutoPlayer autoPlayer)
        {
            _actions = actions;
            _catalog = catalog;
            _feel = feel;
            _autoPlayer = autoPlayer;

            _openButton = DebugButtonView.Create(hud.LevelName);
            _openButton.Clicked += Open;
            hud.LevelName.raycastTarget = true;
            hud.LevelName.gameObject.AddComponent<LongPressArea>().Pressed += Open;
        }

        private void Awake()
        {
            _touchBlocker = CreateTouchBlocker();
            _hadSplash = _feel.Tiles.HasSplash;

            // A component with OnGUI costs an allocation every frame, so it sleeps while there is nothing to draw.
            enabled = false;
        }

        private void OnDestroy()
        {
            // In the Editor the config is the asset itself, and a change would outlive Play Mode.
            _feel.Tiles.HasSplash = _hadSplash;
            Time.timeScale = 1f;
        }

        private void OnGUI()
        {
            PrepareGui();
            if (_autoPlayer.IsRunning)
                DrawAutoPlay();
            else if (_isOpen)
                DrawMenu();
            else
                enabled = false;
        }

        private void Open()
        {
            if (_autoPlayer.IsRunning)
                return;

            _level = _actions.LevelNumber;
            _message = string.Empty;
            _isOpen = true;
            enabled = true;
            _touchBlocker.SetActive(true);
        }

        private void Close()
        {
            _isOpen = false;
            _touchBlocker.SetActive(false);
        }

        private void DrawMenu()
        {
            Vector2 screen = new Vector2(Screen.width, Screen.height) / GUI.matrix.m00;
            GUILayout.BeginArea(new Rect((screen.x - Width) * .5f, screen.y * .1f, Width, screen.y * .8f), _panel);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < Tabs.Length; i++)
            {
                if (Button(Tabs[i], _tab == i))
                    _tab = i;
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(Padding);

            switch (_tab)
            {
                case 0: DrawLevel(); break;
                case 1: DrawHints(); break;
                case 2: DrawAds(); break;
                default: DrawGame(); break;
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(_message, _label);
            if (Button("Close"))
                Close();
            GUILayout.EndArea();
        }

        private void DrawLevel()
        {
            GUILayout.Label("Open a level", _label);
            for (int row = 0; row < UsefulLevels.Length; row += LevelsInRow)
            {
                GUILayout.BeginHorizontal();
                for (int i = row; i < row + LevelsInRow; i++)
                {
                    int number = UsefulLevels[i];
                    if (Button(number.ToString(), number == _actions.LevelNumber))
                        CloseAnd(() => _actions.OpenLevel(number));
                }

                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            StepButton(-10);
            StepButton(-1);
            if (Button($"Open {_level}", true))
                CloseAnd(() => _actions.OpenLevel(_level));
            StepButton(1);
            StepButton(10);
            GUILayout.EndHorizontal();

            GUILayout.Space(Padding);
            GUILayout.Label($"This level: {_actions.LevelNumber}", _label);
            GUI.enabled = _actions.IsPlaying;
            GUILayout.BeginHorizontal();
            if (Button("Win"))
                CloseAnd(() => _actions.PaintAllBut(0));
            if (Button("One cell left"))
                CloseAnd(() => _actions.PaintAllBut(1));
            GUILayout.EndHorizontal();
            GUI.enabled = _actions.IsPlaying && _actions.HasHearts;
            GUILayout.BeginHorizontal();
            if (Button("Lose"))
                CloseAnd(() => _actions.LoseAllHeartsBut(0));
            if (Button("One heart left"))
                CloseAnd(() => _actions.LoseAllHeartsBut(1));
            GUILayout.EndHorizontal();
            GUI.enabled = true;
            Note("Levels 1-3 are the tutorial: no hearts, so no losing there.");

            GUILayout.Space(Padding);
            GUILayout.Label($"Win streak: {_actions.WinStreak}", _label);
            GUILayout.BeginHorizontal();
            foreach (int streak in new[] { 0, 1, 4, 9 })
            {
                if (Button($"Set {streak}", streak == _actions.WinStreak))
                    _actions.SetStreak(streak);
            }

            GUILayout.EndHorizontal();
            Note("The next win adds one. 5 and 10 are celebrated.");
        }

        private void DrawHints()
        {
            GUILayout.Label($"Hints left: {_actions.HintsLeft}", _label);
            GUILayout.BeginHorizontal();
            foreach (int count in new[] { 0, 1, 3, 99 })
            {
                if (Button($"Set {count}", count == _actions.HintsLeft))
                    _actions.SetHints(count);
            }

            GUILayout.EndHorizontal();
            Note("With 0 the Hint button says AD and asks for a rewarded video.");

            GUILayout.Space(Padding);
            GUI.enabled = _actions.IsPlaying && _actions.HasHearts;
            if (Button("Show a hint of several cells"))
            {
                if (_actions.ShowLongHint())
                    Close();
                else
                    _message = "No such move is left on this level";
            }

            GUI.enabled = true;
            Note("Plays on to such a move. Paint one cell of it: the card goes, the rest keep blinking. Not on levels 1-3.");
        }

        private void DrawAds()
        {
            GUILayout.Label("Is there an ad to show?", _label);
            GUILayout.BeginHorizontal();
            if (Button("By internet", _actions.ForcedAds == null))
                _actions.ForcedAds = null;
            if (Button("Always", _actions.ForcedAds == true))
                _actions.ForcedAds = true;
            if (Button("Never", _actions.ForcedAds == false))
                _actions.ForcedAds = false;
            GUILayout.EndHorizontal();
            Note("Never is the same as airplane mode: Revive and Hint say that the ad is not ready.");

            GUILayout.Space(Padding);
            GUILayout.Label(_actions.InterstitialStatus, _label);
            GUILayout.BeginHorizontal();
            if (Button("Reset the pause"))
                _actions.ForgetShownAds();
            if (Button("Show now"))
                CloseAnd(_actions.ShowInterstitial);
            GUILayout.EndHorizontal();
            Note("It comes on Next and on Restart.");
        }

        private void DrawGame()
        {
            if (Button("Close and open the app"))
                CloseAnd(_actions.RestartApp);
            Note("Everything is created anew and reads the save.");
            if (Button("Erase the progress, start from level 1"))
                CloseAnd(_actions.EraseProgress);

            GUILayout.Space(Padding);
            bool isSlow = Time.timeScale < 1f;
            if (Button($"Slow motion: {OnOff(isSlow)}", isSlow))
                Time.timeScale = isSlow ? 1f : SlowSpeed;
            if (Button($"FPS on the DEBUG button: {OnOff(_openButton.ShowsFps)}", _openButton.ShowsFps))
                _openButton.ShowsFps = !_openButton.ShowsFps;
            if (Button($"Paint splash: {OnOff(_feel.Tiles.HasSplash)}", _feel.Tiles.HasSplash))
                _feel.Tiles.HasSplash = !_feel.Tiles.HasSplash;
            if (Button("Hide the DEBUG button"))
                CloseAnd(_openButton.Hide);
            Note("Until the next start. A long press on the level name opens this menu too.");

            GUILayout.Space(Padding);
            if (Button($"Play all {_catalog.Levels.Count} levels"))
            {
                Close();
                _autoPlayer.Start();
                enabled = true;
            }

            Note(_autoPlayer.Status);
        }

        private void DrawAutoPlay()
        {
            GUILayout.BeginArea(new Rect(10f, 40f, DesignWidth - 20f, 100f), _panel);
            GUILayout.Label(_autoPlayer.Status, _label);
            if (Button("Stop"))
                _autoPlayer.Stop();
            GUILayout.EndArea();
        }

        private void StepButton(int step)
        {
            if (Button(step > 0 ? $"+{step}" : step.ToString()))
                _level = Mathf.Clamp(_level + step, 1, _catalog.Levels.Count);
        }

        private void CloseAnd(Action action)
        {
            Close();
            action();
        }

        private bool Button(string text, bool isChosen = false) =>
            GUILayout.Button(text, isChosen ? _chosenButton : _button, GUILayout.Height(ButtonHeight));

        private void Note(string text) => GUILayout.Label(text, _note);

        private static string OnOff(bool isOn) => isOn ? "on" : "off";

        private void PrepareGui()
        {
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Mathf.Min(Screen.width / DesignWidth, Screen.height / DesignHeight));
            if (_panel != null)
                return;

            int padding = Mathf.RoundToInt(Padding);
            _panel = new GUIStyle { padding = new RectOffset(padding, padding, padding, padding) };
            _panel.normal.background = Fill(PanelColor);
            _button = CreateButton(ButtonColor);
            _chosenButton = CreateButton(ChosenColor);
            _label = new GUIStyle { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _label.normal.textColor = Color.white;
            _label.margin = new RectOffset(0, 0, 2, 4);
            _note = new GUIStyle(_label) { fontSize = 12, fontStyle = FontStyle.Normal };
            _note.normal.textColor = new Color(1f, 1f, 1f, .6f);
        }

        private GUIStyle CreateButton(Color color)
        {
            var style = new GUIStyle { fontSize = 15, alignment = TextAnchor.MiddleCenter, margin = new RectOffset(3, 3, 3, 3) };
            style.normal.background = Fill(color);
            style.normal.textColor = Color.white;
            style.active.background = Fill(PressedColor);
            style.active.textColor = Color.white;
            return style;
        }

        private static Texture2D Fill(Color color)
        {
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        /// <summary>IMGUI does not stop touches from reaching the game under it.</summary>
        private GameObject CreateTouchBlocker()
        {
            var blocker = new GameObject("TouchBlocker", typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
            blocker.transform.SetParent(transform);
            blocker.GetComponent<Image>().color = new Color(0f, 0f, 0f, .6f);

            var canvas = blocker.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = BlockerOrder;
            blocker.SetActive(false);
            return blocker;
        }
    }
}
#endif
