using App.Services.Audio;
using App.Services.Audio.Signals;
using App.Services.Vibration;
using App.Services.Vibration.Signals;
using App.Starter;
using UnityEngine;
using Zenject;

namespace App.Installers
{
    public class MainInstaller : MonoInstaller
    {
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioSource _musicSource;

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
            SignalsBinding();

            Container.BindInterfacesAndSelfTo<AppStarter>().AsSingle().NonLazy();
        }

        private void InstallServices(DiContainer container)
        {
            container.BindInterfacesAndSelfTo<AudioManager>().AsSingle();
            container.BindInterfacesAndSelfTo<VibrationManager>().AsSingle();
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
        }

        private void SignalsBinding()
        {
            SignalBusInstaller.Install(Container);

            Container.DeclareSignal<SoundSignal>().OptionalSubscriber();
            Container.DeclareSignal<MusicSignal>().OptionalSubscriber();

            Container.DeclareSignal<LightFeedbackSignal>().OptionalSubscriber();
            Container.DeclareSignal<MediumFeedbackSignal>().OptionalSubscriber();
            Container.DeclareSignal<HeavyFeedbackSignal>().OptionalSubscriber();
        }
    }
}
