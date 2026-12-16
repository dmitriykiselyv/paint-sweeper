using System;
using UnityEngine;

namespace App.Gameplay.Config
{
    /// <summary>
    /// How the game feels: gestures, camera, animation and vibration. Distances are in screen units of the UI canvas,
    /// where one unit is one CSS pixel of the prototype; times are in seconds.
    /// </summary>
    [CreateAssetMenu(fileName = "FeelConfig", menuName = "Paint Sweeper/Feel Config")]
    public class FeelConfigSO : ScriptableObject
    {
        public GestureFeel Gestures = new GestureFeel();
        public CameraFeel Camera = new CameraFeel();
        public TileFeel Tiles = new TileFeel();
        public HintFeel Hints = new HintFeel();
        public TutorialFeel Tutorial = new TutorialFeel();
        public ScreenFeel Screens = new ScreenFeel();
        public WinFeel Win = new WinFeel();
        public StreakFeel Streak = new StreakFeel();
        public SoundFeel Sounds = new SoundFeel();
        public HapticFeel Haptics = new HapticFeel();

        [Serializable]
        public class GestureFeel
        {
            [Tooltip("How long a finger has to stay on a cell to paint it.")]
            public float HoldTime = .48f;

            [Tooltip("How far a holding finger may drift inside its cell. A thumb always does over half a second.")]
            public float HoldSlop = 18f;

            [Tooltip("How far a finger moves before it drags the board.")]
            public float DragSlop = 8f;

            [Tooltip("Share of the distance beyond the edge the board still follows during a pinch.")]
            [Range(0f, 1f)] public float PinchRubber = .4f;

            [Tooltip("Mouse wheel zoom, for the Editor.")]
            public float WheelZoom = .15f;
        }

        [Serializable]
        public class CameraFeel
        {
            [Tooltip("Cell size a finger hits reliably; the play zoom is chosen to reach it.")]
            public float TargetCellSize = 56f;

            [Tooltip("Screen width the target cell size is meant for.")]
            public float DesignWidth = 390f;

            public float MinPlayScale = 1.15f;
            public float MaxPlayScale = 1.8f;
            public float MaxScale = 2.4f;

            [Tooltip("Free space around the whole shape, both sides together.")]
            public float FitMargin = 24f;

            [Header("A board over the tutorial card")]
            public Vector2 CardFitMargin = new Vector2(16f, 12f);

            [Tooltip("Around the card, above and below together.")]
            public float CardMargin = 22f;

            [Range(0f, 1f)] public float MaxCardShare = .42f;

            [Tooltip("Share of the free height above the board, unless the level has its own.")]
            [Range(0f, 1f)] public float CardDrop = .6f;

            [Header("Moving")]
            [Tooltip("How far past its edge the board can be dragged.")]
            public float EdgeMargin = 80f;

            [Tooltip("Up to this ratio to the whole-shape scale the board still counts as zoomed out.")]
            public float OverviewRatio = 1.15f;

            [Tooltip("A shape that fits the screen at this scale or larger has no overview: its cells are playable as they are.")]
            public float OverviewMaxFitScale = .7f;

            public float FlightTime = .55f;

            [Tooltip("How long the whole shape is shown before the camera flies to the first move.")]
            public float IntroDelay = .55f;
        }

        [Serializable]
        public class TileFeel
        {
            public float PlaceTime = .26f;
            public float PlaceScale = .74f;
            public float PlaceRingTime = .3f;

            public float NumberInTime = .45f;
            public float NumberOutTime = .5f;
            public float NumberFadeTime = .3f;
            [Range(0f, 1f)] public float UsedNumberAlpha = .32f;

            public float MistakeTime = .42f;

            [Tooltip("The contradicted numbers blink a moment after the cell itself, so the eye gets to follow.")]
            public float BrokenClueDelay = .09f;

            [Header("Paint splash")]
            [Tooltip("A livelier way to paint a cell: it squashes, throws drops and pushes its neighbours. The prototype has it "
                     + "in the code but never turns it on.")]
            public bool HasSplash;
            public float SplashTime = .55f;
            public float PushTime = .38f;
            public float PushDistance = 3f;
        }

        [Serializable]
        public class HintFeel
        {
            [Tooltip("How much of the board around the hint is washed out.")]
            [Range(0f, 1f)] public float VeilAlpha = .74f;
            public float VeilTime = .45f;

            public float FrameTime = .35f;

            [Tooltip("From the outermost cells to the frame, in board units.")]
            public float FrameMargin = 5f;

            [Tooltip("One beat of the colour on a cell to paint.")]
            public float PulseTime = 1.1f;

            [Tooltip("One beat of the outline around a number.")]
            public float OutlineTime = 1.6f;

            public float CardTime = .5f;

            [Tooltip("Between the card and the frame.")]
            public float CardGap = 10f;

            [Tooltip("The card and the frame keep this far from the edges of the field.")]
            public float ScreenMargin = 8f;
        }

        [Serializable]
        public class TutorialFeel
        {
            [Tooltip("First the player sees the board, then it is veiled, then the card comes.")]
            public float StartDelay = .65f;
            public float FirstCardDelay = .32f;

            [Tooltip("Softer than under a hint: the board has to be readable.")]
            [Range(0f, 1f)] public float VeilAlpha = .5f;

            [Header("From the last move of a goal to the next step")]
            public float CrossGoalPause = .5f;
            public float PaintGoalPause = .7f;
            public float NumberGoalPause = 1.1f;

            [Header("When the next move is shown to a player who is stuck")]
            public float GhostIdleTime = 10f;
            [Min(1)] public int GhostMistakes = 3;

            [Header("The tip on the first usual level")]
            public float TipDelay = .95f;
        }

        [Serializable]
        public class ScreenFeel
        {
            [Tooltip("From the last cell to the win screen: the player gets to see the finished picture.")]
            public float WinDelay = 1.15f;

            [Tooltip("From the last heart to the lose screen: the player gets to see the mistake.")]
            public float LoseDelay = .65f;

            public float ToastTime = 1.8f;

            [Tooltip("The greeting waits until the camera has shown the level.")]
            public float WelcomeBackDelay = .7f;
        }

        [Serializable]
        public class WinFeel
        {
            [Header("On the board")]
            [Tooltip("One tile swelling and coming back.")]
            public float WaveTime = .55f;
            public float WaveScale = 1.26f;

            [Tooltip("From a cell to the next one. On a big shape the wave is faster, so that it fits into the longest time.")]
            public float WaveStep = .055f;
            public float LongestWave = .65f;

            [Tooltip("The camera shows the whole shape a moment after the last cell.")]
            public float CameraDelay = .3f;

            [Header("On the win screen")]
            public float BoardFlightTime = .75f;
            public float TitleDelay = .5f;
            public float ConfettiDelay = .9f;

            [Tooltip("The mosaic the player has made is seen for a while before it turns into the picture.")]
            public float PictureDelay = 1.4f;
            public float PictureTime = .7f;
        }

        [Serializable]
        public class SoundFeel
        {
            public AudioClip Win;
            [Range(0f, 1f)] public float WinVolume = 1f;
            public AudioClip Lose;
            [Range(0f, 1f)] public float LoseVolume = 1f;
        }

        [Serializable]
        public class StreakFeel
        {
            [Tooltip("The old number stays this long, so the player sees it grow.")]
            public float CountDelay = 1.1f;

            public float CountTime = .45f;
            public float MilestoneTime = .9f;
        }

        /// <summary>Milliseconds: off, on, off, on… The same pulses the prototype gives to navigator.vibrate.</summary>
        [Serializable]
        public class HapticFeel
        {
            public int[] Place = { 0, 14 };
            public int[] Mistake = { 0, 26, 55, 26 };
            public int[] Heart = { 0, 12, 45, 22 };
            public int[] Win = { 0, 18, 60, 18, 60, 34 };
            public int[] Streak = { 0, 14 };
            public int[] StreakMilestone = { 0, 20, 50, 20, 50, 20, 50, 45 };
        }
    }
}
