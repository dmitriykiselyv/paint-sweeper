using App.Gameplay.Board;
using App.Gameplay.Config;
using App.Gameplay.Hints;
using App.Gameplay.Hints.Signals;
using App.Gameplay.Level;
using App.Gameplay.Level.Signals;
using App.Gameplay.Streak;
using App.Gameplay.Tutorial;
using App.Gameplay.Tutorial.Signals;
using App.Gateways.Ads;
using App.Gateways.User;
using App.Services.Ads;
using App.Services.Ads.Signals;
using App.Services.Analytics;
using App.Services.Audio;
using App.Services.Audio.Signals;
using App.Services.Clock;
using App.Services.Vibration;
using App.Starter;
using App.UI;
using App.UI.AdStub;
using App.UI.HintCard;
using App.UI.Hud;
using App.UI.Toast;
using App.UI.Tutorial;
using UnityEngine;
using Zenject;
#if UNITY_EDITOR || DEVELOPMENT_BUILD || DEBUG_MENU
using App.DevTools;
#endif

namespace App.Installers
{
    public class MainInstaller : MonoInstaller
    {
        // Starts the first level, so everything that listens to it has to be subscribed by then.
        private const int LevelFlowOrder = 100;

        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioSource _musicSource;

        [Header("Scene")]
        [SerializeField] private BoardView _boardView;
        [SerializeField] private BoardHighlightView _boardHighlightView;
        [SerializeField] private BoardCameraView _boardCameraView;
        [SerializeField] private BoardInputView _boardInputView;
        [SerializeField] private HudView _hudView;
        [SerializeField] private HintCardView _hintCardView;
        [SerializeField] private TutorialCardView _tutorialCardView;
        [SerializeField] private TutorialHandView _tutorialHandView;
        [SerializeField] private ToastView _toastView;
        [SerializeField] private AdStubView _adStubView;

        [SerializeField] private ScriptableObject[] _scriptableObjects;

        public override void InstallBindings()
        {
            // No AsSingle: Zenject 6 allows it once per concrete type, and both of these are AudioSource.
            // FromInstance already hands out this exact object, so the scope added nothing.
            Container.Bind<AudioSource>().WithId(AudioSourceId.Sfx).FromInstance(_sfxSource);
            Container.Bind<AudioSource>().WithId(AudioSourceId.Music).FromInstance(_musicSource);

            InstallServices(Container);
            InstallScriptableObjects();
            InstallGateways(Container);
            InstallGameplay(Container);
            InstallDevTools(Container);
            SignalsBinding();

            Container.BindInterfacesAndSelfTo<AppStarter>().AsSingle().NonLazy();
        }

        private void InstallServices(DiContainer container)
        {
            container.BindInterfacesAndSelfTo<AudioManager>().AsSingle();
            container.BindInterfacesAndSelfTo<VibrationManager>().AsSingle();
            container.BindInterfacesAndSelfTo<UnityTimeProvider>().AsSingle();
            container.BindInterfacesAndSelfTo<LogAnalyticsService>().AsSingle();
            container.Bind<InterstitialPolicy>().AsSingle();
            container.BindInterfacesAndSelfTo<AdsService>().AsSingle();
        }

        private void InstallScriptableObjects()
        {
            for (int i = 0; i < _scriptableObjects.Length; i++)
            {
                Container.Bind(_scriptableObjects[i].GetType()).FromInstance(_scriptableObjects[i]).AsSingle();
            }
        }

        private void InstallGateways(DiContainer container)
        {
            container.BindInterfacesAndSelfTo<FileUserGateway>().FromMethod(static _ => new FileUserGateway()).AsSingle();
            container.BindInterfacesAndSelfTo<StubAdsGateway>().AsSingle().WithArguments(_adStubView);
        }

        private void InstallGameplay(DiContainer container)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            container.BindInterfacesAndSelfTo<LocalOverrideGameConfigProvider>().AsSingle();
#else
            container.BindInterfacesAndSelfTo<AssetGameConfigProvider>().AsSingle();
#endif

            container.BindInterfacesAndSelfTo<LevelSessionService>().AsSingle();
            container.BindInterfacesAndSelfTo<LevelProgressService>().AsSingle();
            container.BindInterfacesAndSelfTo<StreakService>().AsSingle();
            container.BindInterfacesAndSelfTo<TutorialService>().AsSingle();
            container.BindInterfacesAndSelfTo<LevelFlowService>().AsSingle();
            container.BindInitializableExecutionOrder<LevelFlowService>(LevelFlowOrder);
            container.BindInterfacesAndSelfTo<LevelAnalyticsHandler>().AsSingle();
            container.BindInterfacesAndSelfTo<HintService>().AsSingle();

            container.BindInterfacesAndSelfTo<BoardView>().FromInstance(_boardView).AsSingle();
            container.BindInterfacesAndSelfTo<BoardHighlightView>().FromInstance(_boardHighlightView).AsSingle();
            container.BindInterfacesAndSelfTo<BoardCameraView>().FromInstance(_boardCameraView).AsSingle();
            container.BindInterfacesAndSelfTo<BoardInputView>().FromInstance(_boardInputView).AsSingle();
            container.Bind<BoardCameraModel>().AsSingle();
            container.BindInterfacesAndSelfTo<BoardCameraController>().AsSingle();
            container.BindInterfacesAndSelfTo<BoardController>().AsSingle();
            container.BindInterfacesAndSelfTo<BoardInputController>().AsSingle();

            container.Bind<HudView>().FromInstance(_hudView).AsSingle();
            container.BindInterfacesAndSelfTo<HudPresenter>().AsSingle();
            container.BindInterfacesAndSelfTo<HintCardView>().FromInstance(_hintCardView).AsSingle();
            container.BindInterfacesAndSelfTo<HintPresenter>().AsSingle();

            // After the board and the HUD: at the start of a level it moves what they have just laid out.
            container.BindInterfacesAndSelfTo<TutorialCardView>().FromInstance(_tutorialCardView).AsSingle();
            container.BindInterfacesAndSelfTo<TutorialHandView>().FromInstance(_tutorialHandView).AsSingle();
            container.BindInterfacesAndSelfTo<TutorialPresenter>().AsSingle();
            container.BindInterfacesAndSelfTo<LevelTipPresenter>().AsSingle();

            container.BindInterfacesAndSelfTo<ToastView>().FromInstance(_toastView).AsSingle();
            container.BindInterfacesAndSelfTo<LevelResultPresenter>().AsSingle();
            container.BindInterfacesAndSelfTo<WindowPreloader>().AsSingle();
        }

        /// <summary>DEBUG_MENU is added to the release APK by the build menu. A store build has none of this.</summary>
        private static void InstallDevTools(DiContainer container)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD || DEBUG_MENU
            container.BindInterfacesAndSelfTo<LevelAutoPlayer>().AsSingle();
            container.BindInterfacesAndSelfTo<DebugActions>().AsSingle();
            container.Bind<DebugMenuView>().FromNewComponentOnNewGameObject().WithGameObjectName("[DebugMenu]").AsSingle().NonLazy();
#endif
        }

        private void SignalsBinding()
        {
            SignalBusInstaller.Install(Container);

            Container.DeclareSignal<SoundSignal>().OptionalSubscriber();
            Container.DeclareSignal<MusicSignal>().OptionalSubscriber();

            Container.DeclareSignal<LevelStartedSignal>().OptionalSubscriber();
            Container.DeclareSignal<CellPaintedSignal>().OptionalSubscriber();
            Container.DeclareSignal<CellCrossedSignal>().OptionalSubscriber();
            Container.DeclareSignal<MistakeMadeSignal>().OptionalSubscriber();
            Container.DeclareSignal<HeartsChangedSignal>().OptionalSubscriber();
            Container.DeclareSignal<ColorSelectedSignal>().OptionalSubscriber();
            Container.DeclareSignal<LevelCompletedSignal>().OptionalSubscriber();
            Container.DeclareSignal<LevelFailedSignal>().OptionalSubscriber();
            Container.DeclareSignal<LevelRevivedSignal>().OptionalSubscriber();

            Container.DeclareSignal<HintShownSignal>().OptionalSubscriber();
            Container.DeclareSignal<HintProgressedSignal>().OptionalSubscriber();
            Container.DeclareSignal<HintClosedSignal>().OptionalSubscriber();
            Container.DeclareSignal<HintCountChangedSignal>().OptionalSubscriber();

            Container.DeclareSignal<StreakChangedSignal>().OptionalSubscriber();

            Container.DeclareSignal<TutorialStepStartedSignal>().OptionalSubscriber();
            Container.DeclareSignal<TutorialProgressedSignal>().OptionalSubscriber();
            Container.DeclareSignal<TutorialRefusedSignal>().OptionalSubscriber();
            Container.DeclareSignal<TutorialEndedSignal>().OptionalSubscriber();

            Container.DeclareSignal<AdShownSignal>().OptionalSubscriber();
        }
    }
}
