using System;
using System.Collections.Generic;
using System.IO;
using Luna.Gameplay;
using UnityGameFramework.Runtime;
using GameFramework;
using GameFramework.Setting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns mutable runtime data. Resource assets remain authoring templates.</summary>
public static class LunaRuntimeData
{
    private const string SAVE_KEY = "Luna.Progress.v1";
    private const string TUTORIAL_KEY = "Luna.Tutorial.Index";
    private static readonly Dictionary<UnityEngine.Object, UnityEngine.Object> mClones = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
    private static readonly HashSet<UnityEngine.Object> mRuntimeObjects = new HashSet<UnityEngine.Object>();
    private static ISettingManager mSettings;
    private static int mTutorialIndex;
    private static bool mbAllowSave;
    private static string mDeveloperSnapshot;
    private static int mDeveloperTutorialIndex;
    public static bool IsDeveloperSessionActive => mDeveloperSnapshot != null;
    private static GameObject mProgressHost;
    public static bool IsInitialized
    {
        get; private set;
    }
    public static string SaveDirectory
    {
        get; private set;
    }
    public static int RuntimeAssetCount => mRuntimeObjects.Count;
    public static UnityEngine.Object[] GetRuntimeAssets()
    {
        var result = new UnityEngine.Object[mRuntimeObjects.Count];
        mRuntimeObjects.CopyTo(result);
        return result;
    }
    internal static void TrackRuntimeAsset(ScriptableObject instance)
    {
        if (instance != null)
        {
            mRuntimeObjects.Add(instance);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        IsInitialized = false;
        mSettings = null;
        mTutorialIndex = 0;
        mbAllowSave = false;
        mDeveloperSnapshot = null;
        ReleaseRuntimeAssets();
        mProgressHost = null;
    }

    internal static void ReleaseRuntimeAssets(bool bImmediate = false)
    {
        // DontSave clones are not authoring assets and need an explicit owner on teardown,
        // including play sessions with domain reload disabled. During play, defer native
        // destruction until the frame ends so Procedure shutdown can settle and save loot.
        foreach (UnityEngine.Object instance in mRuntimeObjects)
        {
            if (instance == null)
            {
                continue;
            }

            if (bImmediate || !Application.isPlaying)
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
            else
            {
                UnityEngine.Object.Destroy(instance);
            }
        }
        mRuntimeObjects.Clear();
        mClones.Clear();
    }

    // Called only after the round has settled/saved and native consumers have stopped.
    internal static void Shutdown(bool bImmediate = false)
    {
        mDeveloperSnapshot = null;
        IsInitialized = false;
        mbAllowSave = false;
        mSettings = null;
        if (mProgressHost != null)
        {
            LunaProgressAutosave autosave = mProgressHost.GetComponent<LunaProgressAutosave>();
            if (autosave != null)
            {
                autosave.enabled = false;
            }

            if (bImmediate)
            {
                UnityEngine.Object.DestroyImmediate(mProgressHost);
            }
            else
            {
                UnityEngine.Object.Destroy(mProgressHost);
            }

            mProgressHost = null;
        }
        ReleaseRuntimeAssets(bImmediate);
        LunaDataTable.ReleaseRuntimeTable();
        LunaUnitBalance.ReleaseRuntimeTable();
        LunaSkillBalance.ReleaseRuntimeTable();
        LunaEquipmentEnhancements.ReleaseRuntimeTable();
        LunaStageTables.ReleaseRuntimeTables();
        LunaEntityParameters.ReleaseRuntimeTable();
    }

    public static T CloneAsset<T>(T source) where T : ScriptableObject
    {
        if (source == null || !Application.isPlaying || mRuntimeObjects.Contains(source))
        {
            return source;
        }

        UnityEngine.Object clone;
        if (mClones.TryGetValue(source, out clone))
        {
            return (T)clone;
        }

        T instance = UnityEngine.Object.Instantiate(source);
        instance.name = source.name;
        instance.hideFlags = HideFlags.DontSave;
        if (source is ObjectData sourceUnit && instance is ObjectData runtimeUnit)
        {
            LunaUnitBalance.Apply(sourceUnit, runtimeUnit);
        }

        if (source is SkillData sourceSkill && instance is SkillData runtimeSkill)
        {
            LunaSkillBalance.Apply(sourceSkill, runtimeSkill);
        }

        mClones.Add(source, instance);
        mRuntimeObjects.Add(instance);
        return instance;
    }

    public static ObjectData ResolveObjectData(ObjectData source) => CloneAsset(source);

    public static void Initialize()
    {
        if (IsInitialized)
        {
            return;
        }

        LunaUnitBalance.Initialize();
        LunaSkillBalance.Initialize();
        LunaDataTable table = LunaDataTable.Instance;
        PlayerData template = Resources.Load<PlayerData>("ScriptableObjects/PlayerData");
        if (template == null)
        {
            throw new InvalidOperationException("PlayerData resource is missing.");
        }

        table.playerData = CloneAsset(template);
        table.UnitTable.Clear();
        table.lunaTable.Clear();
        table.itemTable.Clear();
        table.skiiTable.Clear();
        table.StageTable.Clear();
        table.InitializeUnitNames();
        table.InitializeLunaDatas();
        table.InitializeObjectDatas();
        table.InitializeItemDatas();
        table.InitializeSKillDatas();
        LunaEquipmentEnhancements.Initialize(table);
        table.InitializeStageDatas();
        SaveDirectory = Environment.GetEnvironmentVariable("LUNA_SAVE_DIRECTORY");
        if (string.IsNullOrWhiteSpace(SaveDirectory))
        {
            SaveDirectory = Path.Combine(Application.persistentDataPath, "Luna");
        }

        SaveDirectory = Path.GetFullPath(SaveDirectory);
        var host = new GameObject("Luna Progress");
        mProgressHost = host;
        UnityEngine.Object.DontDestroyOnLoad(host);
        LunaSaveSettingsHelper helper = host.AddComponent<LunaSaveSettingsHelper>();
        helper.Configure(SaveDirectory);
        mSettings = GameFrameworkEntry.GetModule<ISettingManager>();
        mSettings.SetSettingHelper(helper);
        mbAllowSave = mSettings.Load();
        IsInitialized = true;
        if (mbAllowSave)
        {
            restoreSnapshot();
        }

        mTutorialIndex = Math.Max(0, mSettings.GetInt("Luna.Tutorial.Index", mTutorialIndex));
        AudioListener.volume = mSettings.GetBool("Luna.Sound.Enabled", true) ? 1f : 0f;
        table.playerData.ValidateDefaults();
        table.SetLunaDatasLevel(table.playerData.LunaLevel);
        foreach (KeyValuePair<string, ObjectData> pair in table.lunaTable)
        {
            pair.Value.moveSpeedLevel = table.playerData.LunaMoveSpeedLevel;
        }

        LunaSession.Current.RefreshDeckPrefabs();
        host.AddComponent<LunaProgressAutosave>();
    }

    public static bool SaveNow()
    {
        // Editor teardown may outlive play mode. At that point table access resolves
        // authoring assets, which must never overwrite the captured runtime progress.
        if (!Application.isPlaying || !IsInitialized || !mbAllowSave || mSettings == null)
        {
            return false;
        }

        mSettings.SetString(SAVE_KEY, (((mDeveloperSnapshot) is { } coalescedValue1) ? (string)coalescedValue1 : (string)(JsonUtility.ToJson(capture()))));
        mSettings.SetInt(TUTORIAL_KEY, IsDeveloperSessionActive ? mDeveloperTutorialIndex : mTutorialIndex);
        return mSettings.Save();
    }

    internal static bool SaveEquipmentEnhancement()
    {
        if (!Application.isPlaying || !IsInitialized || !mbAllowSave || mSettings == null || IsDeveloperSessionActive)
        {
            return false;
        }

        bool bHadProgress = mSettings.HasSetting(SAVE_KEY);
        bool bHadTutorial = mSettings.HasSetting(TUTORIAL_KEY);
        string oldProgress = mSettings.GetString(SAVE_KEY, "");
        int oldTutorial = mSettings.GetInt(TUTORIAL_KEY, 0);
        bool bSaved = false;
        try
        {
            bSaved = SaveNow();
            return bSaved;
        }
        finally
        {
            if (!bSaved)
            {
                if (bHadProgress)
                {
                    mSettings.SetString(SAVE_KEY, oldProgress);
                }
                else
                {
                    mSettings.RemoveSetting(SAVE_KEY);
                }

                if (bHadTutorial)
                {
                    mSettings.SetInt(TUTORIAL_KEY, oldTutorial);
                }
                else
                {
                    mSettings.RemoveSetting(TUTORIAL_KEY);
                }
            }
        }
    }

    internal static bool BeginDeveloperSession()
    {
        if (IsDeveloperSessionActive)
        {
            return true;
        }

        if (!LunaDeveloperMode.IsAvailable || !SaveNow())
        {
            return false;
        }

        mDeveloperSnapshot = JsonUtility.ToJson(capture());
        mDeveloperTutorialIndex = mTutorialIndex;
        return true;
    }

    internal static void EndDeveloperSession()
    {
        if (!IsDeveloperSessionActive)
        {
            return;
        }

        mSettings.SetString(SAVE_KEY, mDeveloperSnapshot);
        if (!restoreSnapshot())
        {
            throw new InvalidOperationException("Developer baseline could not be restored.");
        }

        mTutorialIndex = mDeveloperTutorialIndex;
        mDeveloperSnapshot = null;
        LunaDataTable table = LunaDataTable.Instance;
        table.SetLunaDatasLevel(table.playerData.LunaLevel);
        table.playerData.SetCurPlayer();
        foreach (KeyValuePair<string, ObjectData> pair in table.lunaTable)
        {
            pair.Value.moveSpeedLevel = table.playerData.LunaMoveSpeedLevel;
        }

        LunaSession.Current.RefreshDeckPrefabs();
        SaveNow();
    }

    public static bool Reload()
    {
        if (!IsInitialized || mSettings == null || !mSettings.Load())
        {
            return false;
        }

        if (!restoreSnapshot())
        {
            return false;
        }

        mbAllowSave = true;
        mTutorialIndex = Math.Max(0, mSettings.GetInt("Luna.Tutorial.Index", mTutorialIndex));
        AudioListener.volume = mSettings.GetBool("Luna.Sound.Enabled", true) ? 1f : 0f;
        LunaDataTable table = LunaDataTable.Instance;
        table.SetLunaDatasLevel(table.playerData.LunaLevel);
        foreach (KeyValuePair<string, ObjectData> pair in table.lunaTable)
        {
            pair.Value.moveSpeedLevel = table.playerData.LunaMoveSpeedLevel;
        }

        table.playerData.SetCurPlayer();
        LunaSession.Current.RefreshDeckPrefabs();
        return true;
    }

    private static bool restoreSnapshot()
    {
        if (!mSettings.HasSetting(SAVE_KEY))
        {
            return true;
        }

        try
        {
            Snapshot snapshot = JsonUtility.FromJson<Snapshot>(mSettings.GetString(SAVE_KEY));
            if (snapshot == null || (snapshot.version != 1 && snapshot.version != 2) || snapshot.player == null)
            {
                throw new InvalidDataException("Unsupported Luna save version or missing player state.");
            }

            validateSnapshot(snapshot);
            LunaDataTable table = LunaDataTable.Instance;
            snapshot.player.Apply(table.playerData);
            applyObjects(snapshot.units, table.UnitTable);
            applyObjects(snapshot.luna, table.lunaTable);
            foreach (ItemData item in table.itemTable.Values)
            {
                if (item is EquipDesignItemData design)
                {
                    design.EnhancementRank = 0;
                }
            }

            if (snapshot.items != null)
            {
                foreach (ItemState item in snapshot.items)
                {
                    ItemData data;
                    if (!table.itemTable.TryGetValue(item.id, out data))
                    {
                        continue;
                    }

                    data.itemCount = Math.Max(0, item.count);
                    data.level = Math.Max(0, item.level);
                    data.bActive = item.active;
                    if (data is EquipDesignItemData design)
                    {
                        design.EnhancementRank = LunaEquipmentEnhancements.RestoreRank(item.id, item.equipmentRank);
                    }
                }
            }

            if (snapshot.skills != null)
            {
                foreach (SkillState skill in snapshot.skills)
                {
                    SkillData data;
                    if (table.skiiTable.TryGetValue(skill.name, out data))
                    {
                        data.level = Math.Max(1, skill.level);
                    }
                }
            }

            if (snapshot.stages != null)
            {
                foreach (StageState stage in snapshot.stages)
                {
                    StageData data;
                    if (table.StageTable.TryGetValue(stage.name, out data))
                    {
                        data.bCleared = stage.clear;
                    }
                }
            }

            if (snapshot.version == 1)
            {
                migratePrototypeProgress(table);
            }

            table.playerData.ValidateDefaults();
            return true;
        }
        catch (Exception exception)
        {
            mbAllowSave = false;
            Debug.LogWarning("Luna progress cannot be restored; automatic saves are disabled to preserve it. " + exception.Message);
            return false;
        }
    }

    private static void migratePrototypeProgress(LunaDataTable table)
    {
        PlayerData player = table.playerData;
        player.UnlockedFloor = LunaSession.CampaignFloor(player.SaveStageName);
        foreach (KeyValuePair<string, StageData> pair in table.StageTable)
        {
            if (!pair.Value.bCleared)
            {
                continue;
            }

            int floor = LunaSession.CampaignFloor(pair.Key);
            player.UnlockedFloor = Math.Max(player.UnlockedFloor, Math.Min(30, floor + 1));
            if (floor == 30)
            {
                player.bCampaignComplete = true;
            }
        }

        const int PROTOTYPE_STONES = 1234567;
        if (player.StarStone < PROTOTYPE_STONES || (player.StarStone - PROTOTYPE_STONES) % 2000 != 0)
        {
            return;
        }
        // The old template and free shop both granted only this recognizable balance.
        // Keep earned gold above the shipped grant and leave other v1 wallets alone.
        int prototypeGold = player.Gold == 1234567 ? 1234567 : 1186567;
        player.Gold = LunaEconomy.STARTING_GOLD + Math.Max(0, player.Gold - prototypeGold);
        player.StarStone = 0;
        foreach (KeyValuePair<string, ObjectData> pair in table.UnitTable)
        {
            ObjectData unit = pair.Value;
            unit.cardCount = Math.Max(0, unit.cardCount - (pair.Key == "Goldy" ? 59 : 99));
            if (unit.UnitType == EUnitType.Hero && unit.ultState == EUltState.ULT2)
            {
                unit.ultState = EUltState.STAR1;
            }
        }
    }

    private static void validateSnapshot(Snapshot snapshot)
    {
        // Validate the complete shape before applying it, so malformed JSON cannot half-restore a session.
        if (snapshot.player.deck == null || snapshot.player.skills == null || snapshot.units == null ||
            snapshot.luna == null || snapshot.items == null || snapshot.skills == null || snapshot.stages == null)
        {
            throw new InvalidDataException("Luna save collections are missing.");
        }

        foreach (ObjectState state in snapshot.units)
        {
            if (state == null || string.IsNullOrEmpty(state.name))
            {
                throw new InvalidDataException("Invalid unit save entry.");
            }
        }

        foreach (ObjectState state in snapshot.luna)
        {
            if (state == null || string.IsNullOrEmpty(state.name))
            {
                throw new InvalidDataException("Invalid player character save entry.");
            }
        }

        foreach (ItemState state in snapshot.items)
        {
            if (state == null)
            {
                throw new InvalidDataException("Invalid item save entry.");
            }
        }

        foreach (SkillState state in snapshot.skills)
        {
            if (state == null || string.IsNullOrEmpty(state.name))
            {
                throw new InvalidDataException("Invalid skill save entry.");
            }
        }

        foreach (StageState state in snapshot.stages)
        {
            if (state == null || string.IsNullOrEmpty(state.name))
            {
                throw new InvalidDataException("Invalid stage save entry.");
            }
        }
    }

    private static void applyObjects(List<ObjectState> states, Dictionary<string, ObjectData> table)
    {
        if (states == null)
        {
            return;
        }

        foreach (ObjectState state in states)
        {
            ObjectData data;
            if (table.TryGetValue(state.name, out data))
            {
                data.Level = Math.Max(1, state.level);
                data.moveSpeedLevel = Math.Max(1, state.moveSpeedLevel);
                data.cardCount = Math.Max(0, state.cards);
                data.ultState = (EUltState)Mathf.Clamp(state.rank, 1, 7);
            }
        }
    }

    private static Snapshot capture()
    {
        LunaDataTable table = LunaDataTable.Instance;
        Snapshot initializedValue = new Snapshot();
        initializedValue.player = PlayerState.Capture(table.playerData);
        Snapshot snapshot = initializedValue;
        foreach (KeyValuePair<string, ObjectData> pair in table.UnitTable)
        {
            snapshot.units.Add(ObjectState.Capture(pair.Key, pair.Value));
        }

        foreach (KeyValuePair<string, ObjectData> pair in table.lunaTable)
        {
            snapshot.luna.Add(ObjectState.Capture(pair.Key, pair.Value));
        }

        foreach (KeyValuePair<int, ItemData> pair in table.itemTable)
        {
            var item = new ItemState();
            item.id = pair.Key;
            item.count = pair.Value.itemCount;
            item.level = pair.Value.level;
            item.active = pair.Value.bActive;
            EquipDesignItemData equipment = pair.Value as EquipDesignItemData;
            item.equipmentRank = equipment is null ? 0 : equipment.EnhancementRank;
            snapshot.items.Add(item);
        }

        foreach (KeyValuePair<string, SkillData> pair in table.skiiTable)
        {
            var skill = new SkillState();
            skill.name = pair.Key;
            skill.level = pair.Value.level;
            snapshot.skills.Add(skill);
        }

        foreach (KeyValuePair<string, StageData> pair in table.StageTable)
        {
            var stage = new StageState();
            stage.name = pair.Key;
            stage.clear = pair.Value.bCleared;
            snapshot.stages.Add(stage);
        }

        return snapshot;
    }

    [Serializable]
    private sealed class Snapshot
    {
        public int version = 2;
        public PlayerState player;
        public List<ObjectState> units = new List<ObjectState>();
        public List<ObjectState> luna = new List<ObjectState>();
        public List<ItemState> items = new List<ItemState>();
        public List<SkillState> skills = new List<SkillState>();
        public List<StageState> stages = new List<StageState>();
    }

    [Serializable]
    private sealed class ObjectState
    {
        public string name;
        public int level;
        public int moveSpeedLevel;
        public int cards;
        public int rank;
        public static ObjectState Capture(string name, ObjectData data)
        {
            ObjectState initializedValue1 = new ObjectState();
            initializedValue1.name = name;
            initializedValue1.level = data.Level;
            initializedValue1.moveSpeedLevel = data.moveSpeedLevel;
            initializedValue1.cards = data.cardCount;
            initializedValue1.rank = (int)data.ultState;
            return initializedValue1;
        }
    }
    [Serializable]
    private sealed class ItemState
    {
        public int id;
        public int count;
        public int level;
        public int equipmentRank; public bool active;
    }
    [Serializable]
    private sealed class SkillState
    {
        public string name; public int level;
    }
    [Serializable]
    private sealed class StageState
    {
        public string name; public bool clear;
    }
    [Serializable]
    private sealed class PlayerState
    {
        public string stage;
        public List<string> deck;
        public List<string> skills;
        public bool beginning;
        public int gold;
        public int starStone;
        public int lunaLevel;
        public int lunaMove;
        public int goldSpeed;
        public int towerHp;
        public int aurora;
        public int unitMove;
        public int revive;
        public int skin;
        public int unlockedFloor;
        public bool campaignComplete;
        public List<string> clearedDungeons;
        public List<PlayerData.EndlessRecord> endlessRecords;
        public static PlayerState Capture(PlayerData data)
        {
            PlayerState initializedValue2 = new PlayerState();
            initializedValue2.stage = data.SaveStageName;
            initializedValue2.deck = new List<string>(data.UnitNamesInDeck);
            initializedValue2.skills = new List<string>(data.equippedSkill);
            initializedValue2.beginning = data.bBeginning;
            initializedValue2.gold = data.Gold;
            initializedValue2.starStone = data.StarStone;
            initializedValue2.lunaLevel = data.LunaLevel;
            initializedValue2.lunaMove = data.LunaMoveSpeedLevel;
            initializedValue2.goldSpeed = data.GoldSpeedLevel;
            initializedValue2.towerHp = data.TowerHPLevel;
            initializedValue2.aurora = data.AuroraLevel;
            initializedValue2.unitMove = data.UnitMoveSpeedLevel;
            initializedValue2.revive = data.LunaReviveTimeLevel;
            initializedValue2.skin = (int)data.SkinType;
            initializedValue2.unlockedFloor = data.UnlockedFloor;
            initializedValue2.campaignComplete = data.bCampaignComplete;
            initializedValue2.clearedDungeons = data.ClearedDungeons;
            initializedValue2.endlessRecords = data.EndlessRecords;
            return initializedValue2;
        }
        public void Apply(PlayerData data)
        {
            data.SaveStageName = stage;
            data.UnitNamesInDeck = deck;
            data.equippedSkill = skills;
            data.bBeginning = beginning;
            data.Gold = Math.Max(0, gold);
            data.StarStone = Math.Max(0, starStone);
            data.LunaLevel = lunaLevel;
            data.LunaMoveSpeedLevel = lunaMove;
            data.GoldSpeedLevel = goldSpeed;
            data.TowerHPLevel = towerHp;
            data.AuroraLevel = aurora;
            data.UnitMoveSpeedLevel = unitMove;
            data.LunaReviveTimeLevel = revive;
            data.SkinType = (PlayerData.ELunaSkin)skin;
            data.UnlockedFloor = unlockedFloor;
            data.bCampaignComplete = campaignComplete;
            data.ClearedDungeons = (((clearedDungeons) is { } coalescedValue3) ? (List<string>)coalescedValue3 : (List<string>)(new List<string>()));
            data.EndlessRecords = (((endlessRecords) is { } coalescedValue4) ? (List<PlayerData.EndlessRecord>)coalescedValue4 : (List<PlayerData.EndlessRecord>)(new List<PlayerData.EndlessRecord>()));
        }
    }
}

public sealed class LunaProgressAutosave : GameFrameworkComponent
{
    private float mNextSave;
    private void OnEnable()
    {
        SceneManager.activeSceneChanged += onSceneChanged;
        mNextSave = Time.unscaledTime + 15f;
    }
    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= onSceneChanged;
    }
    private void onSceneChanged(Scene before, Scene after)
    {
        LunaRuntimeData.SaveNow();
    }
    private void Update()
    {
        if (Time.unscaledTime < mNextSave)
        {
            return;
        }

        mNextSave = Time.unscaledTime + 15f;
        LunaRuntimeData.SaveNow();
    }
    private void OnApplicationPause(bool bPaused)
    {
        if (bPaused)
        {
            LunaRuntimeData.SaveNow();
        }
    }
    private void OnApplicationQuit()
    {
        LunaRuntimeData.SaveNow();
    }
    // The bootstrap owns teardown order; this host must not destroy data while a
    // Procedure is still settling rewards or saving its final progress.
}
