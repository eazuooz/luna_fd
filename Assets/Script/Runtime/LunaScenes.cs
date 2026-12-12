using System;
using GameFramework.Event;
using GameFramework.Procedure;
using UnityEngine;
using UnityGameFramework.Runtime;
using ProcedureOwner = GameFramework.Fsm.IFsm<GameFramework.Procedure.IProcedureManager>;

namespace Luna.Gameplay
{
    /// <summary>Game navigation requests and queries. Native Procedure and Scene components own transitions.</summary>
    public static class LunaScenes
    {
        internal static string RequestedScene;
        public static string CurrentScene { get; internal set; } = "Loading";
        public static bool IsTransitioning
        {
            get; internal set;
        }
        public static string LastError
        {
            get; internal set;
        }
        public static LunaGame CurrentGame
        {
            get
            {
                ProcedureComponent procedures = GameEntry.GetComponentOrNull<ProcedureComponent>();
                return procedures != null && procedures.HasProcedure<LunaBattleProcedure>()
                    ? ((LunaBattleProcedure)procedures.GetProcedure<LunaBattleProcedure>()).Game : null;
            }
        }
        public static LunaLobbyGame CurrentLobbyGame =>
            (GameEntry.GetComponentOrNull<ProcedureComponent>()?.CurrentProcedure as LunaLobbyProcedure)?.Game;
        internal static void Initialize()
        {
            RequestedScene = null;
            CurrentScene = "Loading";
            IsTransitioning = false;
            LastError = null;
        }
        public static void Load(string sceneName)
        {
            if (sceneName != "Lobby" && sceneName != "Game" && sceneName != "Dungeon")
            {
                throw new ArgumentException("Unknown game scene: " + sceneName);
            }

            if (IsTransitioning || RequestedScene != null)
            {
                return;
            }

            RequestedScene = sceneName;
        }
        public static bool IsScenes(params string[] names) => Array.IndexOf(names, CurrentScene) >= 0;
        public static void FadeIn(float seconds, Action completed = null) => LunaBootstrap.Fade(1f, seconds, completed);
        public static void FadeOut(float seconds, Action completed = null) => LunaBootstrap.Fade(0f, seconds, completed);
    }
    public abstract class LunaProcedure : ProcedureBase
    {
        private EventComponent mEvents;
        protected override void OnUpdate(ProcedureOwner owner, float elapsed, float realElapsed)
        {
            base.OnUpdate(owner, elapsed, realElapsed);
            LunaDeveloperMode.Tick();
        }
        protected override void OnEnter(ProcedureOwner owner)
        {
            base.OnEnter(owner);
            mEvents = GameEntry.GetComponentOrNull<EventComponent>();
            mEvents.Subscribe(OpenUIFormFailureEventArgs.EVENT_ID, onUIFailure);
        }
        private void onUIFailure(object sender, GameEventArgs args)
        {
            var failure = (OpenUIFormFailureEventArgs)args;
            Debug.LogError("Luna UI could not open " + failure.UIFormAssetName + ": " + failure.ErrorMessage);
        }
        protected override void OnLeave(ProcedureOwner owner, bool bShutdown)
        {
            if (mEvents != null)
            {
                mEvents.Unsubscribe(OpenUIFormFailureEventArgs.EVENT_ID, onUIFailure);
            }

            mEvents = null;
            base.OnLeave(owner, bShutdown);
        }
    }
    public sealed class LunaLaunchProcedure : LunaProcedure
    {
        protected override void OnEnter(ProcedureOwner owner)
        {
            base.OnEnter(owner);
            LunaBootstrap bootstrap = GameEntry.GetComponentOrNull<LunaBootstrap>();
            if (bootstrap == null)
            {
                throw new InvalidOperationException("Luna presentation component is missing.");
            }

            bootstrap.InitializeGame();
        }
        protected override void OnUpdate(ProcedureOwner owner, float elapsed, float realElapsed)
        {
            base.OnUpdate(owner, elapsed, realElapsed);
            if (LunaBootstrap.IsReady)
            {
                ChangeState<LunaLoadingProcedure>(owner);
            }
        }
    }
    public sealed class LunaLoadingProcedure : LunaProcedure
    {
        protected override void OnEnter(ProcedureOwner owner)
        {
            base.OnEnter(owner);
            LunaUI.Open(EUI_TYPE.LOADING);
            LunaScenes.FadeOut(0.5f);
        }
        protected override void OnUpdate(ProcedureOwner owner, float elapsed, float realElapsed)
        {
            base.OnUpdate(owner, elapsed, realElapsed);
            if (LunaScenes.RequestedScene != null)
            {
                ChangeState<LunaTransitionProcedure>(owner);
            }
        }
        protected override void OnLeave(ProcedureOwner owner, bool bShutdown)
        {
            LunaUI.Close(EUI_TYPE.LOADING);
            base.OnLeave(owner, bShutdown);
        }
    }
    public sealed class LunaTransitionProcedure : LunaProcedure
    {
        private string mTarget;
        private string mAssetName;
        private bool mbLoading;
        private bool mbLoaded;
        private bool mbFailed;
        private SceneComponent mScenes;
        private EventComponent mEvents;
        protected override void OnEnter(ProcedureOwner owner)
        {
            base.OnEnter(owner);
            mTarget = (((LunaScenes.RequestedScene) is { } coalescedValue1) ? (string)coalescedValue1 : throw new InvalidOperationException("Scene transition has no destination."));
            LunaScenes.RequestedScene = null;
            LunaScenes.IsTransitioning = true;
            LunaScenes.LastError = null;
            mbLoading = mbLoaded = mbFailed = false;
            mAssetName = "Assets/Scenes/" + mTarget + ".unity";
            mScenes = GameEntry.GetComponentOrNull<SceneComponent>();
            mEvents = GameEntry.GetComponentOrNull<EventComponent>();
            mEvents.Subscribe(LoadSceneSuccessEventArgs.EVENT_ID, onLoaded);
            mEvents.Subscribe(LoadSceneFailureEventArgs.EVENT_ID, onLoadFailed);
            mEvents.Subscribe(UnloadSceneFailureEventArgs.EVENT_ID, onUnloadFailed);
            // The leaving procedure has already shut down its round before any scene is unloaded.
            LunaUI.CloseSceneForms();
            LunaSpawn.CancelRound(0);
            Time.timeScale = 1f;
            foreach (string oldScene in mScenes.GetLoadedSceneAssetNames())
            {
                mScenes.UnloadScene(oldScene, this);
            }
        }
        protected override void OnUpdate(ProcedureOwner owner, float elapsed, float realElapsed)
        {
            base.OnUpdate(owner, elapsed, realElapsed);
            if (mbFailed)
            {
                LunaScenes.CurrentScene = "Loading";
                LunaScenes.IsTransitioning = false;
                ChangeState<LunaLoadingProcedure>(owner);
                return;
            }
            if (!mbLoading && mScenes.GetUnloadingSceneAssetNames().Length == 0)
            {
                mbLoading = true;
                mScenes.LoadScene(mAssetName, this);
            }
            if (!mbLoaded)
            {
                return;
            }

            LunaScenes.CurrentScene = mTarget;
            LunaScenes.IsTransitioning = false;
            if (mTarget == "Lobby")
            {
                ChangeState<LunaLobbyProcedure>(owner);
            }
            else
            {
                ChangeState<LunaBattleProcedure>(owner);
            }
        }
        private void onLoaded(object sender, GameEventArgs args)
        {
            var result = (LoadSceneSuccessEventArgs)args;
            if (result.SceneAssetName == mAssetName && ReferenceEquals(result.UserData, this))
            {
                mbLoaded = true;
            }
        }
        private void onLoadFailed(object sender, GameEventArgs args)
        {
            var failure = (LoadSceneFailureEventArgs)args;
            if (failure.SceneAssetName != mAssetName || !ReferenceEquals(failure.UserData, this))
            {
                return;
            }

            fail("Scene load failed: " + failure.ErrorMessage);
        }
        private void onUnloadFailed(object sender, GameEventArgs args)
        {
            var failure = (UnloadSceneFailureEventArgs)args;
            if (ReferenceEquals(failure.UserData, this))
            {
                fail("Scene unload failed: " + failure.SceneAssetName);
            }
        }
        private void fail(string message)
        {
            mbFailed = true;
            LunaScenes.LastError = message;
            Debug.LogError(message);
        }
        protected override void OnLeave(ProcedureOwner owner, bool bShutdown)
        {
            if (mEvents != null)
            {
                mEvents.Unsubscribe(LoadSceneSuccessEventArgs.EVENT_ID, onLoaded);
                mEvents.Unsubscribe(LoadSceneFailureEventArgs.EVENT_ID, onLoadFailed);
                mEvents.Unsubscribe(UnloadSceneFailureEventArgs.EVENT_ID, onUnloadFailed);
            }
            mEvents = null;
            mScenes = null;
            base.OnLeave(owner, bShutdown);
        }
    }
    public sealed class LunaLobbyGame
    {
        private bool mbActive;
        private int mBackdropID;
        private int mMusicSerial;
        private LunaSession mSession;
        private readonly GameObject[] mRosterPrefabs = new GameObject[7];
        private readonly int[] mRosterIds = new int[7];
        private readonly int[] mRosterVersions = new int[7];
        private readonly string[] mRosterStates = new string[7];
        private bool mbInteractionEnabled;
        public LunaStageBackdropLogic Backdrop => LunaSpawn.FindOrNull<LunaStageBackdropLogic>(mBackdropID);
        public void Initialize()
        {
            mbActive = true;
            mSession = LunaSession.Current;
            GameFramework.Sound.PlaySoundParams music = GameFramework.Sound.PlaySoundParams.Create();
            music.IsLoop = true;
            music.SpatialBlend = 0f;
            mMusicSerial = GameEntry.GetComponentOrNull<SoundComponent>().PlaySound("Luna/Audio/Lobby", "LunaMusic", music);
            RefreshRoster();
            Transform camera = LunaBootstrap.GameplayCamera.transform;
            camera.position = new Vector3(0f, 1.865f, camera.position.z);
            GameObject prefab = Resources.Load<GameObject>("Prefabs/08StageBackground/Background_Lobby");
            LunaStageEntityData data = LunaEntityData.Create<LunaStageEntityData>();
            data.Position = new Vector3(-3f, -0.61f, 0f);
            mBackdropID = LunaSpawn.Show<LunaStageBackdropLogic>(prefab, data, actor =>
            {
                if (!mbActive || LunaScenes.CurrentScene != "Lobby")
                {
                    actor.SafeHide();
                    return;
                }
                LunaUI.Open(EUI_TYPE.LOBBY);
                LunaUI.Open(EUI_TYPE.GOODS);
                LunaUI.Open(EUI_TYPE.GAMEOPTION);
                LunaScenes.FadeOut(0.5f);
            }, error => { if (mbActive) { Debug.LogError("Lobby scenery could not load: " + error); } });
        }
        public void RefreshRoster()
        {
            if (!mbActive || mSession == null || !ReferenceEquals(mSession, LunaSession.Current))
            {
                return;
            }

            mSession.RefreshDeckPrefabs();
            LunaDataTable.Instance.playerData.SetCurPlayer();
            for (int i = 0; i < mRosterIds.Length; i++)
            {
                GameObject prefab = i == 6 ? LunaDataTable.Instance.playerData.CurPlayer() :
                    i < 4 ? mSession.HeroePrefabs[i] : mSession.SoldierPrefabs[i - 4];
                string state = rosterStateOrNull(prefab, i == 6);
                // Reopening presentation or saving the same selection must not replace native lives.
                if (mRosterPrefabs[i] == prefab && mRosterStates[i] == state)
                {
                    continue;
                }

                int index = i;
                int version = ++mRosterVersions[i];
                LunaSpawn.Cancel(mRosterIds[i]);
                mRosterIds[i] = 0;
                mRosterPrefabs[i] = prefab;
                mRosterStates[i] = state;
                if (i == 6 && mSession.LunaPlayer == mSession.lobbyUnits[i])
                {
                    mSession.LunaPlayer = null;
                }

                mSession.lobbyUnits[i] = null;
                if (prefab == null)
                {
                    continue;
                }

                var position = new Vector3(i == 6 ? 1.5f : i - 5f, 0.1f, 0f);
                UnitData data = UnitData.CreateFrom(prefab.GetComponent<UnitView>(), position);
                data.InitialMode = EUnitSpawnMode.Lobby;
                mRosterIds[i] = data.ID;
                LunaSpawn.Show<UnitLogic>(prefab, data, actor =>
                {
                    if (!mbActive || version != mRosterVersions[index] || !ReferenceEquals(mSession, LunaSession.Current) ||
                        LunaScenes.CurrentLobbyGame != this || LunaScenes.CurrentScene != "Lobby")
                    {
                        actor.SafeHide();
                        return;
                    }
                    mSession.lobbyUnits[index] = actor.gameObject;
                    if (index == 6)
                    {
                        mSession.LunaPlayer = actor.gameObject;
                    }

                    Collider2D collider;
                    if (actor.TryGetComponent<Collider2D>(out collider))
                    {
                        collider.enabled = LunaUI.AllowsLobbyInteraction();
                    }
                }, error =>
                {
                    if (!mbActive || version != mRosterVersions[index])
                    {
                        return;
                    }

                    mRosterIds[index] = 0;
                    mRosterPrefabs[index] = null;
                    mRosterStates[index] = null;
                    Debug.LogError("Lobby unit could not load: " + error);
                });
            }
        }
        private static string rosterStateOrNull(GameObject prefab, bool bPlayer)
        {
            if (prefab == null)
            {
                return null;
            }

            LunaDataTable table = LunaDataTable.Instance;
            PlayerData progress = table.playerData;
            var parts = new System.Collections.Generic.List<string>
            {
                JsonUtility.ToJson(prefab.GetComponent<UnitView>().Data),
                progress.UnitMoveSpeedLevel.ToString(System.Globalization.CultureInfo.InvariantCulture)
            };
            if (bPlayer)
            {
                parts.Add(string.Join(",", progress.LunaLevel, progress.LunaMoveSpeedLevel, progress.GoldSpeedLevel,
                    progress.TowerHPLevel, progress.AuroraLevel, progress.LunaReviveTimeLevel));
                foreach (string key in progress.equippedSkill)
                {
                    parts.Add(key);
                    parts.Add(JsonUtility.ToJson(table.skiiTable[key]));
                }
                EquipDesignItemData design = table.GetCurrentEquipDesignItemData();
                if (design != null)
                {
                    foreach (SkillData skill in design.equipSkills)
                    {
                        if (skill != null)
                        {
                            parts.Add(skill.name);
                            parts.Add(JsonUtility.ToJson(table.skiiTable[skill.name]));
                        }
                    }
                }
            }
            return string.Join("|", parts);
        }
        public void RefreshInteraction()
        {
            if (!mbActive || mSession == null)
            {
                return;
            }

            if (mSession.bShowPartyOnLobby && LunaSpawn.PendingCount == 0 &&
                GameEntry.GetComponentOrNull<UIComponent>().GetUIFormOrNull("Luna/UI/LOBBY")?.Logic is UILobby lobby && lobby.IsProfileReady)
            {
                mSession.bShowPartyOnLobby = false;
                LunaUI.Open(EUI_TYPE.CHARACTERLIST);
            }
            bool value = LunaUI.AllowsLobbyInteraction();
            if (value == mbInteractionEnabled)
            {
                return;
            }

            mbInteractionEnabled = value;
            // Returning from an upgrade screen snapshots changed stats/loadout even when its prefab stayed the same.
            if (value)
            {
                RefreshRoster();
            }

            foreach (GameObject unit in mSession.lobbyUnits)
            {
                Collider2D collider;
                if (unit != null && unit.TryGetComponent<Collider2D>(out collider))
                {
                    collider.enabled = value;
                }
            }
        }
        public void OpenDoor() => Backdrop?.OpenDoor();
        public void Shutdown()
        {
            mbActive = false;
            if (mMusicSerial != 0)
            {
                GameEntry.GetComponentOrNull<SoundComponent>()?.StopSound(mMusicSerial);
            }

            mMusicSerial = 0;
            LunaSpawn.Cancel(mBackdropID);
            LunaUI.CloseSceneForms();
            for (int i = 0; i < mRosterIds.Length; i++)
            {
                mRosterVersions[i]++;
                LunaSpawn.Cancel(mRosterIds[i]);
                mRosterIds[i] = 0;
                mRosterPrefabs[i] = null;
                mRosterStates[i] = null;
                if (mSession != null)
                {
                    if (i == 6 && mSession.LunaPlayer == mSession.lobbyUnits[i])
                    {
                        mSession.LunaPlayer = null;
                    }

                    mSession.lobbyUnits[i] = null;
                }
            }
            LunaSpawn.CancelRound(0);
            mSession = null;
        }
    }
    public sealed class LunaLobbyProcedure : LunaProcedure
    {
        public LunaLobbyGame Game
        {
            get; private set;
        }
        protected override void OnEnter(ProcedureOwner owner)
        {
            base.OnEnter(owner);
            Game = new LunaLobbyGame();
            Game.Initialize();
        }
        protected override void OnUpdate(ProcedureOwner owner, float elapsed, float realElapsed)
        {
            base.OnUpdate(owner, elapsed, realElapsed);
            Game?.RefreshInteraction();
            if (LunaScenes.RequestedScene != null)
            {
                ChangeState<LunaTransitionProcedure>(owner);
            }
        }
        protected override void OnLeave(ProcedureOwner owner, bool bShutdown)
        {
            Game?.Shutdown();
            Game = null;
            base.OnLeave(owner, bShutdown);
        }
    }
    public sealed class LunaBattleProcedure : LunaProcedure
    {
        public LunaGame Game
        {
            get; private set;
        }
        protected override void OnEnter(ProcedureOwner owner)
        {
            base.OnEnter(owner);
            LunaSession session = LunaSession.Current;
            GameObject prefab = LunaScenes.CurrentScene == "Game" ? session.SelectStagePrefab : session.selectDungeon;
            if (prefab == null)
            {
                throw new InvalidOperationException("No stage selected for " + LunaScenes.CurrentScene);
            }

            LunaStageDefinition source = prefab.GetComponent<LunaStageDefinition>();
            if (source == null)
            {
                throw new InvalidOperationException("Stage has no authored definition: " + prefab.name);
            }

            switch (source.Kind)
            {
                case ELunaStageKind.Basic:
                    Game = new BasicDungeon();
                    break;
                case ELunaStageKind.Boss:
                    Game = new BossDungeon();
                    break;
                case ELunaStageKind.Endless:
                    Game = new EndlessDungeon();
                    break;
                default:
                    throw new InvalidOperationException("Unsupported Luna stage kind.");
            }
            session.bDoNotSummonMode = source.Row.Key == "Dungeon04";
            Game.Initialize(source);
            LunaScenes.FadeOut(0.5f);
        }
        protected override void OnUpdate(ProcedureOwner owner, float elapsed, float realElapsed)
        {
            base.OnUpdate(owner, elapsed, realElapsed);
            if (LunaScenes.RequestedScene == null)
            {
                Game?.Update(elapsed, realElapsed);
            }

            if (Game != null && Game.FailureMessage != null && LunaScenes.RequestedScene == null)
            {
                LunaScenes.Load("Lobby");
            }

            if (LunaScenes.RequestedScene != null)
            {
                ChangeState<LunaTransitionProcedure>(owner);
            }
        }
        protected override void OnLeave(ProcedureOwner owner, bool bShutdown)
        {
            LunaUI.CloseSceneForms();
            Game?.Shutdown();
            Game = null;
            base.OnLeave(owner, bShutdown);
        }
    }
}
