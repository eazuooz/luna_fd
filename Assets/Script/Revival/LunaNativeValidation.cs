#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;
using UnityGameFramework.Runtime;

/// <summary>Opt-in diagnostics for the native authoring rewrite. Never installs in a release player.</summary>
public sealed partial class LunaNativeValidation : MonoBehaviour
{
    [Serializable]
    public sealed class CaseResult
    {
        public string group;
        public string name;
        public string startedUtc;
        public string finishedUtc;
        public string detail;
        public bool success;
        public float seconds;
        public List<string> observations = new List<string>();
    }
    [Serializable]
    public sealed class RunReport
    {
        public string operation;
        public string startedUtc;
        public string finishedUtc;
        public string unityVersion;
        public string saveDirectory;
        public string section;
        public string filter;
        public bool success;
        public List<string> checks = new List<string>();
        public List<string> errors = new List<string>();
        public List<string> warnings = new List<string>();
        public List<string> expectedDiagnostics = new List<string>();
        public List<string> expectedWarnings = new List<string>();
        public List<CaseResult> cases = new List<CaseResult>();
    }
    public static bool IsRunning
    {
        get; private set;
    }
    public static bool IsCompleted
    {
        get; private set;
    }
    private RunReport mReport;
    private CaseResult mCurrent;
    private string mReportPath;
    private string mSection;
    private string mFilter;
    private float mCaseStarted;
    private int mCaseErrors;
    private string mExpectedErrorToken;
    private readonly List<string> mExpectedErrors = new List<string>();
    private readonly HashSet<int> mFixtureRounds = new HashSet<int>();
    private int mFixtureRound = -900000;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void resetState()
    {
        IsRunning = IsCompleted = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void install()
    {
        if (!Application.isEditor && !Debug.isDebugBuild)
        {
            return;
        }

        string mode = Environment.GetEnvironmentVariable("LUNA_VALIDATION_MODE");
        if (mode != "native-smoke" && mode != "native-matrix" && mode != "native-player")
        {
            return;
        }

        string save = Environment.GetEnvironmentVariable("LUNA_SAVE_DIRECTORY");
        string output = Environment.GetEnvironmentVariable("LUNA_VALIDATION_DIRECTORY");
        string path = Environment.GetEnvironmentVariable("LUNA_NATIVE_REPORT_PATH");
        if (string.IsNullOrWhiteSpace(save) || string.IsNullOrWhiteSpace(output) || string.IsNullOrWhiteSpace(path) ||
            !Path.IsPathRooted(save) || !Path.IsPathRooted(output) || !Path.IsPathRooted(path) ||
            !File.Exists(Path.Combine(save, ".luna-validation-isolated")))
        {
            throw new InvalidOperationException("Native validation requires absolute report/output/save paths and an isolated-save marker.");
        }

        string fullSave = Path.GetFullPath(save).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string realSaveRoot = Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        // Normal progress lives at persistentDataPath/Luna. Reject the whole persistent
        // tree, including that actual default, even if somebody placed a diagnostic marker there.
        if (string.Equals(fullSave, realSaveRoot, StringComparison.OrdinalIgnoreCase) ||
            fullSave.StartsWith(realSaveRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            fullSave.StartsWith(realSaveRoot + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Native validation refuses the persistent player-data tree, including its Luna save directory.");
        }

        var host = new GameObject("Luna native validation (opt-in)");
        DontDestroyOnLoad(host);
        host.AddComponent<LunaNativeValidation>().configure(mode, Path.GetFullPath(path), fullSave);
    }

    private void configure(string mode, string path, string save)
    {
        mReportPath = path;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        mSection = (((Environment.GetEnvironmentVariable("LUNA_MATRIX_SECTION")) is { } coalescedValue1) ? (string)coalescedValue1 : (string)("all"));
        mFilter = (((Environment.GetEnvironmentVariable("LUNA_MATRIX_FILTER")) is { } coalescedValue2) ? (string)coalescedValue2 : (string)(string.Empty));
        var report = new RunReport();
        report.operation = mode;
        report.startedUtc = DateTime.UtcNow.ToString("O");
        report.unityVersion = Application.unityVersion;
        report.saveDirectory = save;
        report.section = mSection;
        report.filter = mFilter;
        mReport = report;
        IsRunning = true;
        Application.logMessageReceived += captureLog;
        saveReport();
        if (mode == "native-player" && Environment.GetEnvironmentVariable("LUNA_PLAYER_MODE") == "early")
        {
            // Configure runs BeforeSceneLoad; this callback observes all Awake calls
            // while the native Procedure's Start coroutine has not run yet.
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += startEarlyPlayerShutdown;
            return;
        }
        StartCoroutine(guard(mode == "native-player" ? playerProbeWithShutdown((((Environment.GetEnvironmentVariable("LUNA_PLAYER_MODE")) is { } coalescedValue3) ? (string)coalescedValue3 : (string)("diagnostics"))) : mode == "native-smoke" ? smoke() : matrix()));
    }

    private IEnumerator guard(IEnumerator routine)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(routine);
        while (stack.Count > 0 && mReport.errors.Count == 0)
        {
            object yielded = null;
            try
            {
                IEnumerator next = stack.Peek();
                if (!next.MoveNext())
                {
                    stack.Pop();
                    (next as IDisposable)?.Dispose();
                    // A completed child is not a frame yield. Resume its parent
                    // now so Until(predicate) and the following assertion are atomic.
                    continue;
                }
                else
                {
                    yielded = next.Current;
                }
            }
            catch (Exception exception) { mReport.errors.Add(exception.ToString()); break; }
            if (yielded is IEnumerator nested)
            {
                stack.Push(nested);
            }
            else if (stack.Count > 0)
            {
                yield return yielded;
            }
        }
        while (stack.Count > 0)
        {
            try
            {
                (stack.Pop() as IDisposable)?.Dispose();
            }
            catch (Exception exception) { mReport.errors.Add("Fixture disposal: " + exception); }
        }
        foreach (int round in mFixtureRounds)
        {
            LunaSpawn.CancelRound(round);
        }

        if (mCurrent != null)
        {
            mCurrent.finishedUtc = DateTime.UtcNow.ToString("O");
            mCurrent.detail = "Interrupted; remaining cases were not executed.";
        }
        mReport.success = mReport.errors.Count == 0;
        mReport.finishedUtc = DateTime.UtcNow.ToString("O");
        IsRunning = false;
        IsCompleted = true;
        saveReport();
        if (!Application.isEditor)
        {
            LunaBootstrap.Quit(mReport.success ? 0 : 1);
            if (Environment.GetEnvironmentVariable("LUNA_PLAYER_MODE") == "early")
            {
                LunaBootstrap.Quit(mReport.success ? 0 : 1);
            }
        }
    }

    private void captureLog(string message, string stack, LogType type)
    {
        if (mReport == null)
        {
            return;
        }

        if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
        {
            if (!string.IsNullOrEmpty(mExpectedErrorToken) && message.Contains(mExpectedErrorToken))
            {
                mExpectedErrors.Add(message);
                return;
            }
            mReport.errors.Add((mCurrent != null ? mCurrent.group + "/" + mCurrent.name : "startup") + ": " + message + "\n" + stack);
            if (IsCompleted)
            {
                mReport.success = false;
                saveReport();
            }
        }
        else if (type == LogType.Warning)
        {
            mReport.warnings.Add(message);
            if (IsCompleted)
            {
                saveReport();
            }
        }
    }
    private void OnDestroy()
    {
        Application.logMessageReceived -= captureLog;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= startEarlyPlayerShutdown;
    }
    private void saveReport() => File.WriteAllText(mReportPath, JsonUtility.ToJson(mReport, true));
    private static void require(bool bCondition, string message)
    {
        if (!bCondition)
        {
            throw new InvalidOperationException(message);
        }
    }
    private static T active<T>() where T : UnityEngine.Object => FindAnyObjectByType<T>();
    private IEnumerator until(Func<bool> condition, string label)
    {
        return until(condition, label, 60f);
    }

    private IEnumerator until(Func<bool> condition, string label, float timeout)
    {
        float start = Time.realtimeSinceStartup;
        while (!condition())
        {
            if (Time.realtimeSinceStartup - start > timeout)
            {
                throw new TimeoutException(label + " after " + timeout + "s");
            }

            yield return null;
        }
    }
    private void beginCase(string group, string name)
    {
        var result = new CaseResult();
        result.group = group;
        result.name = name;
        result.startedUtc = DateTime.UtcNow.ToString("O");
        mCurrent = result;
        mReport.cases.Add(mCurrent);
        mCaseStarted = Time.realtimeSinceStartup;
        mCaseErrors = mReport.errors.Count;
        Debug.Log("[LunaNativeValidation] " + group + "/" + name);
        saveReport();
    }
    private void endCase(string detail)
    {
        mCurrent.success = mCaseErrors == mReport.errors.Count;
        mCurrent.finishedUtc = DateTime.UtcNow.ToString("O");
        mCurrent.seconds = Time.realtimeSinceStartup - mCaseStarted;
        mCurrent.detail = detail;
        if (mCurrent.success)
        {
            mReport.checks.Add(mCurrent.group + "/" + mCurrent.name + ": " + detail);
        }

        saveReport();
        mCurrent = null;
    }
    private bool includes(string group, string name) => (mSection == "all" || mSection == group || (mSection == "ranks" && group == "heroes")) &&
        (string.IsNullOrEmpty(mFilter) || name.IndexOf(mFilter, StringComparison.OrdinalIgnoreCase) >= 0);
    private int newFixtureRound()
    {
        int id = --mFixtureRound;
        mFixtureRounds.Add(id);
        return id;
    }
    private static EntityLogicBase[] entities() => GameEntry.GetComponentOrNull<EntityComponent>().GetAllLoadedEntities()
        .Select(entity => entity.Logic).OfType<EntityLogicBase>().ToArray();
    private static void checkOwnership()
    {
        var ids = new HashSet<int>();
        foreach (EntityLogicBase actor in entities())
        {
            require(actor != null && actor.IsAvailable && !actor.IsHiding && actor.SpawnData != null, "Native entity has no live data owner.");
            require(ids.Add(actor.ID) && actor.SpawnData.ID == actor.ID, "Duplicate/mismatched entity spawn identity.");
            require(actor.gameObject.activeSelf, "A loaded native entity root is inactive.");
        }
        UIForm[] forms = GameEntry.GetComponentOrNull<UIComponent>().GetAllLoadedUIForms();
        foreach (UILuna form in FindObjectsByType<UILuna>(FindObjectsInactive.Exclude))
        {
            require(forms.Any(native => native.Logic == form), "UI form exists outside native UI ownership: " + form.name);
        }

        require(GameEntry.GetComponentOrNull<ProcedureComponent>().CurrentProcedure is LunaProcedure, "Native Procedure manager does not own Luna flow.");
        if (LunaScenes.CurrentScene != "Loading")
        {
            require(GameEntry.GetComponentOrNull<SceneComponent>().GetLoadedSceneAssetNames().Contains("Assets/Scenes/" + LunaScenes.CurrentScene + ".unity"), "Gameplay scene bypassed the native Scene component.");
        }
    }
    private IEnumerator boot()
    {
        beginCase("boot", "loading-to-lobby");
        yield return until(() => LunaBootstrap.IsReady && LunaRuntimeData.IsInitialized, "Native bootstrap");
        yield return until(() =>
        {
            if (LunaScenes.CurrentScene == "Lobby" && active<UILobby>() != null && active<UILobby>().IsProfileReady)
            {
                return true;
            }

            active<UILoading>()?.ContinueToLobby();
            return false;
        }, "Normal loading form continuation");
        require(string.Equals(Path.GetFullPath(LunaRuntimeData.SaveDirectory).TrimEnd(Path.DirectorySeparatorChar), mReport.saveDirectory, StringComparison.OrdinalIgnoreCase), "Runtime save path escaped isolation.");
        require(LunaSession.Current.AllStagePrefab.Count == 30 && LunaSession.Current.SelectStagePrefab != null, "Cold bootstrap did not initialize campaign selection.");
        UILobby lobby = active<UILobby>();
        UnityEngine.UI.Text level = lobby.transform.Find("Luna/NameBackImage/LevelText").GetComponent<UnityEngine.UI.Text>();
        require(!string.IsNullOrEmpty(level.text) && level.text.Contains("LV"), "Lobby profile level was not initialized.");
        for (int slot = 0; slot < 3; slot++)
        {
            UnityEngine.UI.Image icon = lobby.transform.Find("Luna/LunaImage/Skill_0" + (slot + 1)).GetComponent<UnityEngine.UI.Image>();
            string key = LunaDataTable.Instance.playerData.equippedSkill[slot];
            require(icon.sprite != null && icon.sprite == LunaDataTable.Instance.skiiTable[key].skillImage, "Lobby profile skill icon was not initialized: " + key);
        }
        for (int slot = 0; slot < 4; slot++)
        {
            require(lobby.transform.Find("Luna/LunaImage/EquipDesign_0" + slot).GetComponent<UnityEngine.UI.Image>().sprite != null, "Lobby equipment profile was only partially initialized.");
        }

        checkOwnership();
        endCase("Native Procedure/Scene/UI bootstrap reached Lobby and used the marked isolated save directory.");
    }

    private IEnumerator smoke()
    {
        yield return boot();
        yield return spawnOwnership();
        yield return failureOwnership();
        checkPersistence();
        checkSaveReplacementLocks();
        beginCase("round", "stage-entry-and-input");
        yield return loadStage("Stage01-01");
        LunaGame round = LunaScenes.CurrentGame;
        var player = round.Player as PlayerLogic;
        require(player != null && player.Abilities != null, "Round player did not initialize its owned ability controller.");
        require(GameEntry.GetComponentOrNull<FsmComponent>().HasFsm<PlayerLogic>("LunaPlayer/" + player.ID), "Player has no native per-life FSM.");
        float startX = player.transform.position.x;
        player.Invincible(0f);
        player.SetMovement(-1);
        yield return new WaitForSeconds(0.35f);
        player.SetMovement(0);
        require(player.transform.position.x < startX - 0.01f, "Public player movement request did not move left through native FSM.");
        require(player.transform.position.x >= Mathf.Min(Defined.AllyTowerPosition.x, Defined.EnemyTowerPosition.x) - 0.01f, "Player movement escaped stage bounds.");
        checkOwnership();
        endCase("Campaign round initialized both towers, player FSM, owned abilities, active HUD, and bounded normal movement.");
        beginCase("round", "death-respawn-and-same-scene-reload");
        int oldPlayerID = player.ID;
        int oldRound = round.RoundID;
        player.stat.SpawnDelayTime = 0.2f;
        player.stat.Hp = 0f;
        yield return until(() => round.IsPlayerRespawnPending || (round.Player != null && round.Player.ID != oldPlayerID), "Procedure consumed player death", 15f);
        yield return until(() => round.Player != null && round.Player.ID != oldPlayerID && !round.IsPlayerRespawnPending, "Round-owned async player respawn", 20f);
        require(LunaSpawn.FindOrNull<PlayerLogic>(oldPlayerID) == null, "Dead spawn identity still resolves after respawn.");
        require(round.Player.Data.AllyTowerID != 0 && round.Player.Data.RoundID == oldRound, "Respawn lost tower or round ownership.");
        yield return loadStage("Stage01-01");
        require(LunaScenes.CurrentGame.RoundID != oldRound && !round.IsActive, "Same-scene reload retained its previous round.");
        yield return until(() => !entities().Any(entity => entity.SpawnData.RoundID == oldRound), "Previous round entities retired");
        checkOwnership();
        endCase("Normal death reached the Procedure respawn timer, fresh native identity, and same-scene reload retired the prior round.");
        beginCase("round", "leave-to-lobby");
        int lastRound = LunaScenes.CurrentGame.RoundID;
        LunaScenes.Load("Lobby");
        yield return until(() => LunaScenes.CurrentScene == "Lobby" && !LunaScenes.IsTransitioning && active<UILobby>() != null, "Battle exit to lobby");
        yield return until(() => !entities().Any(entity => entity.SpawnData.RoundID == lastRound), "Battle actor cleanup");
        require(LunaScenes.CurrentGame == null, "Leaving Procedure retained its battle round.");
        UnitLogic lobbyPlayer = UnitLogic.From(LunaSession.Current.LunaPlayer);
        require(LunaSession.Current.LunaPlayer == null || (lobbyPlayer != null && lobbyPlayer.Data != null && lobbyPlayer.Data.RoundID == 0 && lobbyPlayer.Data.InitialMode == EUnitSpawnMode.Lobby), "Lobby retained a stale battle player instead of its own native lobby actor.");
        checkOwnership();
        endCase("Battle exit closed its round and native actors without a late respawn.");
    }

    private IEnumerator loadStage(string key)
    {
        int previous = LunaScenes.CurrentGame != null ? LunaScenes.CurrentGame.RoundID : 0;
        LunaSession.Current.CurrentStageName = key;
        LunaSession.Current.SetStagePrefab(key);
        LunaScenes.Load("Game");
        yield return until(() => LunaScenes.CurrentScene == "Game" && !LunaScenes.IsTransitioning && LunaScenes.CurrentGame != null && LunaScenes.CurrentGame.RoundID != previous, "New native battle procedure: " + key);
        yield return until(() => LunaScenes.CurrentGame.FailureMessage != null || (LunaScenes.CurrentGame is BasicDungeon stage && stage.PhaseName == "Combat" && active<UIPlayer>() != null && active<UISkill>() != null), "Battle intro and HUD: " + key);
        var game = LunaScenes.CurrentGame as BasicDungeon;
        require(game != null && game.FailureMessage == null && game.StageKey == key, "Wrong or failed battle: " + LunaScenes.CurrentGame?.FailureMessage);
        require(game.gameAllyTower != null && game.gameEnemyTower != null && game.Player != null, "Campaign actor graph is incomplete.");
    }

    private IEnumerator spawnOwnership()
    {
        beginCase("entity", "typed-data-cancel-and-reuse");
        GameObject prefab = Resources.LoadAll<GameObject>("Prefabs/01Heroes").OrderBy(asset => asset.name).First();
        UnitView view = prefab.GetComponent<UnitView>();
        float sourceHp = view.Definition.Hp;
        int round = newFixtureRound();
        HeroData cancelled = HeroData.CreateFrom(view, new Vector3(0f, -50f));
        cancelled.RoundID = round;
        cancelled.InitialMode = EUnitSpawnMode.Preview;
        int cancelledID = cancelled.ID;
        int shownCount = 0;
        LunaSpawn.Show<HeroUnitLogic>(prefab, cancelled, shown => shownCount++);
        LunaSpawn.Cancel(cancelledID);
        yield return until(() => LunaSpawn.PendingCount == 0, "Cancelled asynchronous native show");
        yield return null;
        require(shownCount == 0 && LunaSpawn.FindOrNull<HeroUnitLogic>(cancelledID) == null, "Cancelled pending spawn reached its completion callback or stayed live.");
        HeroUnitLogic first = null;
        HeroData data = HeroData.CreateFrom(view, new Vector3(1f, -50f));
        data.RoundID = round;
        data.InitialMode = EUnitSpawnMode.Preview;
        data.Level = 3;
        data.Rank = EUltState.STAR5;
        int firstID = data.ID;
        LunaSpawn.Show<HeroUnitLogic>(prefab, data, actor => first = actor);
        yield return until(() => first != null, "Typed HeroData show");
        require(first.ID == firstID && first.Data.Level == 3 && first.ultState == EUltState.STAR5 && first.IsRankReady, "Pre-show level/rank/identity was not initialized before completion.");
        require(first.Data.Definition != view.Definition && view.Definition.Hp == sourceHp, "Spawn mutated the authored object definition.");
        Vector3 authoredScale = prefab.transform.localScale;
        first.transform.localScale = authoredScale * 1.5f;
        first.SafeHide();
        yield return null;
        HeroUnitLogic second = null;
        HeroData next = HeroData.CreateFrom(view, new Vector3(2f, -50f));
        next.RoundID = round;
        next.InitialMode = EUnitSpawnMode.Preview;
        next.Rank = EUltState.STAR1;
        int secondID = next.ID;
        LunaSpawn.Show<HeroUnitLogic>(prefab, next, actor => second = actor);
        yield return until(() => second != null, "Reused native hero show");
        require(secondID != firstID && LunaSpawn.FindOrNull<HeroUnitLogic>(firstID) == null, "A stale entity ID resolves after reuse.");
        require(second.ultState == EUltState.STAR1 && second.IsRankReady && Vector3.Distance(second.transform.localScale, authoredScale) < 0.001f, "Rank or authored scale leaked across native reuse.");
        LunaSpawn.CancelRound(round);
        yield return until(() => LunaSpawn.PendingCount == 0 && !entities().Any(entity => entity.SpawnData.RoundID == round), "Fixture round cancellation");
        endCase("Pending cancellation suppressed completion; typed rank/level preceded OnShow completion; fresh ID and scale/rank reset after hide/show; authored SO remained unchanged.");
    }

    private void checkPersistence()
    {
        beginCase("save", "native-roundtrip-and-backup");
        PlayerData player = LunaDataTable.Instance.playerData;
        int originalGold = player.Gold;
        player.Gold = 876543;
        require(LunaRuntimeData.SaveNow(), "Native save failed.");
        player.Gold = 1;
        require(LunaRuntimeData.Reload() && player.Gold == 876543, "Native settings roundtrip failed.");
        require(LunaRuntimeData.SaveNow(), "Backup seed failed.");
        byte[] validBackup = File.ReadAllBytes(Path.Combine(LunaRuntimeData.SaveDirectory, "LunaSave.dat.bak"));
        int warningStart = mReport.warnings.Count;
        File.WriteAllBytes(Path.Combine(LunaRuntimeData.SaveDirectory, "LunaSave.dat"), new byte[] { 255, 255, 255, 255, 15 });
        player.Gold = 2;
        require(LunaRuntimeData.Reload() && player.Gold == 876543, "Malformed primary was accepted instead of the valid atomic backup.");
        player.Gold = originalGold;
        require(LunaRuntimeData.SaveNow(), "Restoring isolated save failed.");
        require(File.ReadAllBytes(Path.Combine(LunaRuntimeData.SaveDirectory, "LunaSave.dat.bak")).SequenceEqual(validBackup),
            "Saving after corrupt-primary recovery overwrote the last valid backup with corrupt bytes.");
        string[] recoveryWarnings = mReport.warnings.Skip(warningStart).ToArray();
        require(recoveryWarnings.SequenceEqual(new[] { "Could not read Luna save: Setting count is outside the supported range.", "Recovered Luna progress from the backup save." }),
            "Malformed-primary recovery emitted unexpected or duplicate warnings.");
        mReport.expectedWarnings.AddRange(recoveryWarnings);
        endCase("Runtime gold roundtrip and malformed-primary backup recovery passed in the isolated directory.");
    }

    private IEnumerator matrix()
    {
        yield return boot();
        int initialCases = mReport.cases.Count;
        if (mSection == "playthrough")
        {
            yield return balancePlaythrough();
            require(mReport.cases.Count > initialCases, "No playthrough cases matched: " + mFilter);
            yield break;
        }
        if (mSection == "level-design")
        {
            yield return levelDesignContracts();
            yield break;
        }
        if (includes("ownership", "typed-data-cancel-and-reuse"))
        {
            yield return spawnOwnership();
        }

        if (includes("ownership", "callback-failure-disposal"))
        {
            yield return failureOwnership();
        }

        if (includes("ownership", "resource-failure-and-retry"))
        {
            yield return resourceFailureOwnership();
        }

        if (includes("ownership", "pending-player-loadout-snapshots"))
        {
            yield return playerLoadoutOwnership();
        }

        if (mSection == "all" || mSection == "heroes" || mSection == "ranks")
        {
            yield return heroContracts();
            yield return heroContracts(true);
            yield return heroScheduleContracts();
        }
        if (mSection == "all" || mSection == "motion")
        {
            yield return motionContracts();
        }

        if (mSection == "all" || mSection == "buffs")
        {
            yield return buffContracts();
            yield return crossRoundPartyContracts();
            yield return gearOrderContracts();
        }
        if (mSection == "all" || mSection == "skins")
        {
            yield return skinContracts();
        }

        if (mSection == "all" || mSection == "skills")
        {
            yield return playerSkillContracts();
        }

        if (mSection == "all" || mSection == "skill-levels")
        {
            yield return skillLevelContracts();
        }

        if (mSection == "all" || mSection == "actors")
        {
            yield return actorContracts();
        }

        if (mSection == "all" || mSection == "projectiles")
        {
            yield return projectileContracts();
        }

        if (mSection == "all" || mSection == "rewards")
        {
            yield return rewardContracts();
        }

        if (mSection == "all" || mSection == "combos")
        {
            yield return combinationContracts();
        }

        if (mSection == "all" || mSection == "dungeons")
        {
            yield return dungeonContracts();
        }

        if (mSection == "all" || mSection == "stages")
        {
            foreach (GameObject stage in LunaSession.Current.AllStagePrefab.OrderBy(asset => asset.name))
            {
                if (!includes("stages", stage.name))
                {
                    continue;
                }

                beginCase("stages", stage.name);
                yield return loadStage(stage.name);
                yield return new WaitForSeconds(1f);
                checkOwnership();
                endCase("Native Procedure created the selected campaign round, completed intro, and initialized both towers/player/HUD.");
            }
        }

        if (mSection == "all" || mSection == "ui")
        {
            yield return uiContracts();
        }

        if (mSection == "all" || mSection == "lifecycle")
        {
            yield return hudContracts();
        }

        if (mSection == "all")
        {
            yield return levelDesignContracts();
        }

        if (mSection != "all" && mSection != "stages" && mSection != "ownership" && mSection != "heroes" && mSection != "ranks" && mSection != "motion" && mSection != "buffs" && mSection != "skins" && mSection != "skills" && mSection != "skill-levels" && mSection != "actors" && mSection != "projectiles" && mSection != "rewards" && mSection != "combos" && mSection != "dungeons" && mSection != "ui" && mSection != "lifecycle")
        {
            throw new InvalidOperationException("Native matrix section has not been implemented yet: " + mSection);
        }

        require(mReport.cases.Count > initialCases, "No content cases matched section=" + mSection + ", filter=" + mFilter + "; an empty selection cannot pass.");
    }
}
#endif
