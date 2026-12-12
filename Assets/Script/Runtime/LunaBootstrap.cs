using System;
using System.Collections;
using GameFramework;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    /// <summary>Scene-authored presentation and one-time setup; the native Procedure component owns flow.</summary>
    [DefaultExecutionOrder(-1100)]
    public sealed class LunaBootstrap : GameFrameworkComponent
    {
        public Canvas rootCanvas;
        public Camera gameplayCamera;
        public SpriteRenderer fadeRenderer;
        public GameObject[] playerPrefabs;
        private Coroutine mFade;
        private bool mbReady;
        private bool mbShutdownStarted;
        private bool mbShutdownCompleted;
        private bool mbModulesStopped;
        private bool mbQuitRequested;
        private bool mbAllowQuit;
        private bool mbShutdownFaulted;
        private int mQuitExitCode;
        private static LunaBootstrap mPresentation;
        private static LunaBootstrap Presentation => mPresentation != null ? mPresentation : GameEntry.GetComponentOrNull<LunaBootstrap>();
        public static bool IsReady => Presentation != null && Presentation.mbReady;
        public static bool IsShuttingDown => Presentation != null && Presentation.mbShutdownStarted;
        public static bool IsShutdownComplete => Presentation != null && Presentation.mbShutdownCompleted;
        public static Canvas RootCanvas => Presentation != null ? Presentation.rootCanvas : null;
        public static Camera GameplayCamera => Presentation != null ? Presentation.gameplayCamera : null;

        protected override void Awake()
        {
            LunaBootstrap existing = Presentation;
            if (existing != null && existing != this)
            {
                Destroy(gameObject);
                return;
            }
            base.Awake();
            mPresentation = this;
            Application.wantsToQuit += onWantsToQuit;
            DontDestroyOnLoad(gameObject);
            GameObject prefab = Resources.Load<GameObject>("Luna/GameFramework");
            if (prefab == null)
            {
                throw new InvalidOperationException("Missing supplied GameFramework prefab.");
            }

            GameObject framework = Instantiate(prefab, transform);
            framework.name = "GameFramework";
            framework.GetComponentInChildren<BaseComponent>().FrameRate = 60;
            AudioListener listener = framework.GetComponentInChildren<SoundComponent>().GetComponent<AudioListener>();
            if (listener != null)
            {
                listener.enabled = false;
            }
        }

        // Called by LunaLaunchProcedure after the native components have completed Start.
        internal void InitializeGame()
        {
            if (mbReady || mbShutdownStarted)
            {
                return;
            }

            if (rootCanvas == null || gameplayCamera == null)
            {
                throw new InvalidOperationException("Luna presentation references are missing.");
            }

            LunaSpawn.Initialize();
            LunaSession.Initialize(playerPrefabs);
            LunaRuntimeData.Initialize();
            AudioListener.volume = GameFrameworkEntry.GetModule<GameFramework.Setting.ISettingManager>()
                .GetBool("Luna.Sound.Enabled", true) ? 1f : 0f;
            LunaStageTables.Initialize();
            LunaUI.Initialize();
            LunaScenes.Initialize();
            LunaDeveloperMode.Initialize();
            SoundComponent sound = GameEntry.GetComponentOrNull<SoundComponent>();
            if (!sound.HasSoundGroup("LunaMusic"))
            {
                sound.AddSoundGroup("LunaMusic", false, false, 0.5f, 1);
            }

            mbReady = true;
        }

        internal static void Fade(float target, float seconds, Action completed)
        {
            LunaBootstrap presentation = Presentation;
            if (presentation == null)
            {
                completed?.Invoke();
                return;
            }
            if (presentation.mFade != null)
            {
                presentation.StopCoroutine(presentation.mFade);
            }

            presentation.mFade = presentation.StartCoroutine(presentation.fadeRoutine(target, seconds, completed));
        }
        private IEnumerator fadeRoutine(float target, float seconds, Action completed)
        {
            if (fadeRenderer != null)
            {
                float start = fadeRenderer.color.a;
                for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
                {
                    Color color = fadeRenderer.color;
                    color.a = Mathf.Lerp(start, target, elapsed / seconds);
                    fadeRenderer.color = color;
                    yield return null;
                }
                Color final = fadeRenderer.color;
                final.a = target;
                fadeRenderer.color = final;
            }
            mFade = null;
            completed?.Invoke();
        }
        /// <summary>Stops native consumers before destroying their owned runtime assets.</summary>
        public static IEnumerator Shutdown()
        {
            LunaBootstrap owner = Presentation;
            if (owner == null)
            {
                yield break;
            }

            if (owner.mbShutdownStarted)
            {
                while (!owner.mbShutdownCompleted)
                {
                    yield return null;
                }

                yield break;
            }
            owner.mbShutdownStarted = true;
            owner.quiesce();
            // Sound helpers reset stopped agents in Update, returning their AudioClip handles.
            yield return null;
            var resources = GameEntry.GetComponentOrNull<ResourceComponent>()?.ResourceManager as UnityGameFramework.Runtime.ResourceManager;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (resources != null && resources.PendingLoadCount > 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            owner.stopNativeModules(resources);
            // Addressables scene unloads are asynchronous even after all consumers stop.
            // Keep helpers alive until accepted operations have returned their final leases.
            deadline = Time.realtimeSinceStartup + 10f;
            while (resources != null && (resources.PendingLoadCount > 0 || resources.PendingUnloadCount > 0) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (resources != null && (resources.LoadedHandleCount != 0 || resources.PendingLoadCount != 0 || resources.PendingUnloadCount != 0))
            {
                Debug.LogError("Luna shutdown did not drain native resource leases within 10 seconds.");
            }

            LunaResourcesProvider.Unregister();
            GameEntry.Shutdown(EShutdownType.None);
            owner.releaseOwnedAssets(false);
            // Destroy is deferred. Keep the player alive until the native objects are actually gone.
            yield return null;
            yield return Resources.UnloadUnusedAssets();
            owner.mbShutdownCompleted = true;
        }

        public static void Quit(int exitCode = 0)
        {
            LunaBootstrap owner = Presentation;
            if (owner == null)
            {
                Application.Quit(exitCode);
                return;
            }
            owner.mQuitExitCode = exitCode;
            if (owner.mbQuitRequested)
            {
                return;
            }

            owner.mbQuitRequested = true;
            owner.StartCoroutine(owner.quitRoutine());
        }
        private IEnumerator quitRoutine()
        {
            // Drive this bounded shutdown explicitly: an exception in a nested Unity
            // coroutine must not leave wantsToQuit vetoing every subsequent close.
            IEnumerator shutdown = Shutdown();
            Exception failure = null;
            float deadline = Time.realtimeSinceStartup + 20f;
            try
            {
                while (failure == null)
                {
                    if (Time.realtimeSinceStartup >= deadline)
                    {
                        failure = new TimeoutException("Luna coordinated shutdown exceeded 20 seconds.");
                        break;
                    }
                    bool bAdvanced;
                    object step = null;
                    try
                    {
                        bAdvanced = shutdown.MoveNext();
                        if (bAdvanced)
                        {
                            step = shutdown.Current;
                        }
                    }
                    catch (Exception error) { failure = error; break; }
                    if (!bAdvanced)
                    {
                        break;
                    }

                    if (step is AsyncOperation operation)
                    {
                        while (!operation.isDone && Time.realtimeSinceStartup < deadline)
                        {
                            yield return null;
                        }
                    }
                    else
                    {
                        yield return step;
                    }
                }
            }
            finally
            {
                try
                {
                    (shutdown as IDisposable)?.Dispose();
                }
                catch (Exception error) { failure = (((failure) is { } coalescedValue1) ? (Exception)coalescedValue1 : (Exception)(error)); }
            }
            if (failure == null && !mbShutdownCompleted)
            {
                failure = new InvalidOperationException("Luna shutdown returned without reaching its terminal state.");
            }

            if (failure != null)
            {
                // Do not claim clean shutdown or destroy data with potentially live
                // consumers. Preserve the failure and let the process terminate.
                mbShutdownFaulted = true;
                if (mQuitExitCode == 0)
                {
                    mQuitExitCode = 1;
                }

                Debug.LogError("Luna shutdown failed; exiting with code " + mQuitExitCode + ": " + failure);
            }
            mbAllowQuit = true;
#if UNITY_EDITOR
            if (Application.isEditor)
            {
                UnityEditor.EditorApplication.isPlaying = false;
                yield break;
            }
#endif
            Application.Quit(mQuitExitCode);
        }
        private bool onWantsToQuit()
        {
            // Editor stop cannot be postponed; its synchronous fallback is below.
            if (Application.isEditor || mbAllowQuit)
            {
                return true;
            }

            Quit(mQuitExitCode);
            return false;
        }
        private void quiesce()
        {
            bool bWasReady = mbReady;
            mbReady = false;
            if (mFade != null)
            {
                StopCoroutine(mFade);
                mFade = null;
            }
            BaseComponent nativeBase = GameEntry.GetComponentOrNull<BaseComponent>();
            if (nativeBase != null)
            {
                nativeBase.enabled = false;
            }

            ProcedureComponent procedures = GameEntry.GetComponentOrNull<ProcedureComponent>();
            if (procedures != null)
            {
                procedures.enabled = false;
                procedures.StopAllCoroutines();
            }
            // Disabling native ticks prevents a pending Procedure transition from starting
            // another round. Accepted loads are cancelled/drained without dispatching gameplay.
            // CurrentProcedure/HasProcedure throw until Procedure.Start initializes
            // its FSM. Before game setup completes there cannot be an active round.
            if (bWasReady)
            {
                LunaScenes.CurrentGame?.Shutdown();
                LunaScenes.CurrentLobbyGame?.Shutdown();
            }
            LunaUI.CloseSceneForms();
            LunaSpawn.BeginShutdown();
            SoundComponent sound = GameEntry.GetComponentOrNull<SoundComponent>();
            if (sound != null)
            {
                sound.StopAllLoadingSounds();
                sound.StopAllLoadedSounds(0f);
            }
            LunaRuntimeData.SaveNow();
            (GameEntry.GetComponentOrNull<ResourceComponent>()?.ResourceManager as UnityGameFramework.Runtime.ResourceManager)?.BeginShutdown();
        }
        private void stopNativeModules(UnityGameFramework.Runtime.ResourceManager resources)
        {
            if (mbModulesStopped)
            {
                return;
            }
            // Unlike GameEntry.Shutdown(None), this keeps the component registry and all
            // release helpers alive until ObjectPool, Sound, Entity and UI finish releasing.
            // Return unclaimed requests before Core clears ReferencePool. Claimed data
            // stays with its entity and is returned by the native OnHide below.
            LunaSpawn.FinishShutdown();
            GameFrameworkEntry.Shutdown();
            mbModulesStopped = true;
            resources?.Shutdown();
        }
        private void releaseOwnedAssets(bool bImmediate)
        {
            if (!mbModulesStopped)
            {
                throw new InvalidOperationException("Runtime assets still have active native consumers.");
            }

            LunaUI.Shutdown();
            LunaUIViews.ReleaseRuntimeSprites(bImmediate);
            LunaRuntimeData.Shutdown(bImmediate);
            LunaSession.Shutdown();
        }
        private void OnApplicationQuit()
        {
            if (mbShutdownCompleted || mbShutdownFaulted)
            {
                return;
            }
            // Some platforms/editor stop cannot defer quitting. Only owner-created
            // DontSave objects are destroyed immediately, after native consumers stop.
            if (!Application.isEditor && mbShutdownStarted && !mbAllowQuit)
            {
                return;
            }

            shutdownImmediate();
        }
        private void shutdownImmediate()
        {
            if (mbShutdownCompleted || mPresentation != this)
            {
                return;
            }

            mbShutdownStarted = true;
            quiesce();
            stopNativeModules(GameEntry.GetComponentOrNull<ResourceComponent>()?.ResourceManager as UnityGameFramework.Runtime.ResourceManager);
            LunaResourcesProvider.Unregister();
            releaseOwnedAssets(true);
            GameEntry.Shutdown(EShutdownType.None);
            mbShutdownCompleted = true;
        }
        private void OnDestroy()
        {
            Application.wantsToQuit -= onWantsToQuit;
            if (mPresentation != this)
            {
                return;
            }

            try
            {
                if (!mbShutdownFaulted)
                {
                    shutdownImmediate();
                }
            }
            finally { mbReady = false; mPresentation = null; }
        }
    }
}
