#if UNITY_EDITOR || DEVELOPMENT_BUILD || DEBUG_MENU
using System;
using App.Gameplay.Config;
using App.Gameplay.Hints;
using App.Gameplay.Hints.Signals;
using App.Gameplay.Level;
using App.Gateways.User;
using App.UI.Hud;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace App.DevTools
{
    /// <summary>
    /// Opens with a long press on the level name. For those who check the game: any level and any outcome without playing
    /// to it. Drawn with IMGUI, so there is nothing of it in the scene or in a build without the define.
    /// </summary>
    public class DebugMenuView : MonoBehaviour
    {
        private const float DesignWidth = 411f;
        private const float Width = 340f;
        private const float ButtonHeight = 40f;
        private const int BlockerOrder = 1000;

        private ILevelSessionService _session;
        private ILevelFlowService _flow;
        private IHintService _hints;
        private IUserGateway _user;
        private LevelCatalogSO _catalog;
        private FeelConfigSO _feel;
        private HudView _hud;
        private LevelAutoPlayer _autoPlayer;
        private SignalBus _signalBus;

        private GameObject _touchBlocker;
        private GUIStyle _button;
        private GUIStyle _label;
        private int _level;
        private bool _hadSplash;

        [Inject]
        private void Construct(ILevelSessionService session, ILevelFlowService flow, IHintService hints, IUserGateway user,
            LevelCatalogSO catalog, FeelConfigSO feel, HudView hud, LevelAutoPlayer autoPlayer, SignalBus signalBus)
        {
            _session = session;
            _flow = flow;
            _hints = hints;
            _user = user;
            _catalog = catalog;
            _feel = feel;
            _hud = hud;
            _autoPlayer = autoPlayer;
            _signalBus = signalBus;
        }

        private bool IsOpen => _touchBlocker.activeSelf;

        private void Awake()
        {
            _touchBlocker = CreateTouchBlocker();
            _hadSplash = _feel.Tiles.HasSplash;
            _hud.LevelName.raycastTarget = true;
            _hud.LevelName.gameObject.AddComponent<LongPressArea>().Pressed += Open;
        }

        // In the Editor the config is the asset itself, and a change would outlive Play Mode.
        private void OnDestroy() => _feel.Tiles.HasSplash = _hadSplash;

        private void OnGUI()
        {
            if (_autoPlayer.IsRunning)
            {
                PrepareGui();
                DrawAutoPlay();
                return;
            }

            if (!IsOpen)
                return;

            PrepareGui();
            float height = Screen.height / GUI.matrix.m00;
            GUILayout.BeginArea(new Rect((DesignWidth - Width) * .5f, height * .12f, Width, height * .8f), GUI.skin.box);
            DrawLevels();
            DrawOutcomes();
            DrawProfile();
            GUILayout.Label(_autoPlayer.Status, _label);
            if (Button("Play all levels"))
            {
                Close();
                _autoPlayer.Start();
            }

            GUILayout.FlexibleSpace();
            if (Button("Close"))
                Close();
            GUILayout.EndArea();
        }

        private void Open()
        {
            _level = _session.LevelNumber;
            _touchBlocker.SetActive(true);
        }

        private void Close() => _touchBlocker.SetActive(false);

        private void DrawLevels()
        {
            GUILayout.Label($"Level {_level} of {_catalog.Levels.Count}", _label);
            GUILayout.BeginHorizontal();
            foreach (int step in new[] { -10, -1, 1, 10 })
            {
                if (Button(step > 0 ? $"+{step}" : step.ToString()))
                    _level = Mathf.Clamp(_level + step, 1, _catalog.Levels.Count);
            }

            GUILayout.EndHorizontal();
            if (Button("Open"))
                CloseAnd(() => _flow.OpenLevel(_level - 1));
        }

        private void DrawOutcomes()
        {
            GUILayout.Label("This level", _label);
            GUI.enabled = _session.IsPlaying;
            GUILayout.BeginHorizontal();
            if (Button("Win"))
                CloseAnd(() => PaintAllBut(0));
            if (Button("One cell left"))
                CloseAnd(() => PaintAllBut(1));
            if (Button("Lose"))
                CloseAnd(Lose);
            GUILayout.EndHorizontal();
            GUI.enabled = true;
        }

        private void DrawProfile()
        {
            GUILayout.Label($"Win streak {_user.Profile.WinStreak}", _label);
            GUILayout.BeginHorizontal();
            if (Button("Streak 0"))
                SetStreak(0);
            if (Button("Streak 4"))
                SetStreak(4);
            if (Button("+3 hints"))
                AddHints(3);
            GUILayout.EndHorizontal();
            if (Button($"Paint splash: {(_feel.Tiles.HasSplash ? "on" : "off")}"))
                _feel.Tiles.HasSplash = !_feel.Tiles.HasSplash;
        }

        private void DrawAutoPlay()
        {
            GUILayout.BeginArea(new Rect(10f, 40f, DesignWidth - 20f, 80f), GUI.skin.box);
            GUILayout.Label(_autoPlayer.Status, _label);
            if (Button("Stop"))
                _autoPlayer.Stop();
            GUILayout.EndArea();
        }

        private void PaintAllBut(int count)
        {
            for (int cell = 0; cell < _session.Board.Level.CellCount && _session.Board.EmptyCount > count; cell++)
            {
                if (!_session.Board.Level.IsInside(cell) || !_session.Board.IsEmpty(cell))
                    continue;

                _session.SelectColor(_session.Board.Level.SolutionAt(cell));
                _session.Paint(cell);
            }
        }

        private void Lose()
        {
            int cell = 0;
            while (!_session.Board.Level.IsInside(cell) || !_session.Board.IsEmpty(cell))
                cell++;

            _session.SelectColor((_session.Board.Level.SolutionAt(cell) + 1) % _session.Board.Level.ColorCount);

            // Tutorial levels have no hearts to lose.
            for (int hearts = _session.Hearts; hearts > 0 && _session.IsPlaying; hearts--)
                _session.Paint(cell);
        }

        private void SetStreak(int streak)
        {
            _user.Profile.WinStreak = streak;
            _user.Save();
        }

        private void AddHints(int count)
        {
            _user.Profile.HintsLeft = _hints.HintsLeft + count;
            _user.Save();
            _signalBus.Fire(new HintCountChangedSignal { Count = _hints.HintsLeft });
        }

        private void CloseAnd(Action action)
        {
            Close();
            action();
        }

        private bool Button(string text) => GUILayout.Button(text, _button, GUILayout.Height(ButtonHeight));

        private void PrepareGui()
        {
            GUI.matrix = Matrix4x4.Scale(Vector3.one * (Screen.width / DesignWidth));
            _button ??= new GUIStyle(GUI.skin.button) { fontSize = 15 };
            _label ??= new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
        }

        /// <summary>IMGUI does not stop touches from reaching the game under it.</summary>
        private GameObject CreateTouchBlocker()
        {
            var blocker = new GameObject("TouchBlocker", typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
            blocker.transform.SetParent(transform);
            blocker.GetComponent<Image>().color = new Color(0f, 0f, 0f, .75f);

            var canvas = blocker.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = BlockerOrder;
            blocker.SetActive(false);
            return blocker;
        }
    }
}
#endif
