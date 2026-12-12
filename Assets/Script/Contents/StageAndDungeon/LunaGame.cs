using System;
using System.Collections.Generic;
using System.Threading;
using GameFramework.Event;
using Luna.Gameplay;
using UnityEngine;
using UnityGameFramework.Runtime;

/// <summary>A single round owned and updated by LunaBattleProcedure. No Unity message or coroutine drives round rules.</summary>
public abstract class LunaGame
{
    public enum EEndReason
    {
        None, Victory, TimeExpired, TowerDestroyed, PlayerDefeated
    }
    public EEndReason ResultReason
    {
        get; private set;
    }
    public float RemainingObjectiveHealth
    {
        get; private set;
    }
    public int SkillsUsed
    {
        get; private set;
    }
    public bool HasHealed
    {
        get; private set;
    }
    public float FirstSkillTime { get; private set; } = -1f;
    public bool HasRetreated
    {
        get; private set;
    }
    protected virtual UnitLogic Objective => null;
    protected virtual EEndReason DeathDefeatReason => EEndReason.PlayerDefeated;
    public virtual string GuidanceText => row.Tip;

    internal void RecordSkillUse(string skill)
    {
        SkillsUsed++;
        if (skill == "Healing")
        {
            HasHealed = true;
        }

        if (FirstSkillTime < 0f)
        {
            FirstSkillTime = StageCount;
        }
    }
    internal void RecordRetreat() => HasRetreated = true;
    private static int mRoundSerial;
    private readonly HashSet<int> mPending = new HashSet<int>();
    private struct SEarnedLoot
    {
        public int ItemID;
        public int Count;
        public int CoinValue; public bool bIsCoin;
    }
    private readonly Dictionary<int, SEarnedLoot> mEarnedLoot = new Dictionary<int, SEarnedLoot>();
    private EventComponent mEvents;
    private int mPlayerID;
    private int mPlayerTowerID;
    private bool mbRespawnPending;
    private float mRespawnTimer;
    private int mGraveID;
    private int mResurrectionID;
    private float mResultAge;
    private bool mbResultStarted;
    private bool mbResultOpened;
    private float mShakeTime;
    private bool mbCameraDrag;
    private Vector3 mDragPosition;
    private int mMusicSerial;
    protected LunaStageDefinition definition;
    protected LunaStageRow row;
    protected Camera stageCamera;
    protected bool bIntroComplete;
    public int RoundID
    {
        get; private set;
    }
    public bool IsActive
    {
        get; private set;
    }
    public int PendingSpawnCount => mPending.Count + ((((Roster?.PendingCount) is { } coalescedValue1) ? (int)coalescedValue1 : (int)(0)));
    public int PendingLootCount => mEarnedLoot.Count;
    public LunaBattleRoster Roster
    {
        get; private set;
    }
    public int PlayerEntityID => mPlayerID;
    public bool IsPlayerRespawnPending => mbRespawnPending;
    public string FailureMessage
    {
        get; private set;
    }
    public string stageName => row.DisplayName;
    public string StageKey => row.Key;
    public float TimeLimit => row.TimeLimit;
    public LunaStageDefinition Definition => definition;
    public bool IsStageStopped
    {
        get; set;
    }
    public bool IsStageWon
    {
        get; set;
    }
    public float StageCount
    {
        get; protected set;
    }
    public bool IsCameraAttached
    {
        get; set;
    }
    public bool ShouldFollowCamera
    {
        get; set;
    }
    public bool IsCameraShaking => mShakeTime > 0f;
    public UnitLogic Player => LunaSpawn.FindOrNull<UnitLogic>(mPlayerID);
    protected bool IsFinishing => mbResultStarted;
    private bool mbFirstClear;
    public bool IsFirstClear => mbFirstClear;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void resetSerial() => mRoundSerial = 0;
    public virtual void Initialize(LunaStageDefinition source)
    {
        definition = (((source) is { } coalescedValue2) ? (LunaStageDefinition)coalescedValue2 : throw new ArgumentNullException(nameof(source)));
        row = definition.Row;
        RoundID = Interlocked.Increment(ref mRoundSerial);
        IsActive = true;
        IsStageStopped = true;
        IsStageWon = false;
        StageCount = 0f;
        bIntroComplete = false;
        stageCamera = LunaBootstrap.GameplayCamera;
        if (stageCamera == null)
        {
            throw new InvalidOperationException("Battle camera is missing.");
        }

        LunaSession.Current.LunaPlayer = null;
        LunaSession.Current.pickUpData.Clear();
        LunaDataTable.Instance.playerData.RewardGold = 0;
        mEvents = GameEntry.GetComponentOrNull<EventComponent>();
        mEvents.Subscribe(PlayerDiedEventArgs.EVENT_ID, onPlayerDied);
        mEvents.Subscribe(UnitDiedEventArgs.EVENT_ID, onUnitDied);
        Roster = new LunaBattleRoster(this);
        GameFramework.Sound.PlaySoundParams options = GameFramework.Sound.PlaySoundParams.Create();
        options.IsLoop = true;
        options.SpatialBlend = 0f;
        mMusicSerial = GameEntry.GetComponentOrNull<SoundComponent>().PlaySound("Luna/Audio/Battle", "LunaMusic", options);
    }
    public void Update(float elapsed, float realElapsed)
    {
        if (!IsActive || FailureMessage != null)
        {
            return;
        }

        Roster.Tick(elapsed);
        tickRespawn(elapsed);
        if (mbResultStarted)
        {
            tickResult(elapsed);
        }
        else
        {
            TickRound(elapsed, realElapsed);
        }

        if (mShakeTime > 0f)
        {
            mShakeTime = Mathf.Max(0f, mShakeTime - elapsed);
            Vector3 p = stageCamera.transform.position;
            p.x += Mathf.Sin(mShakeTime * 220f) * 0.1f;
            stageCamera.transform.position = p;
        }
    }
    protected abstract void TickRound(float elapsed, float realElapsed);
    public virtual void Shutdown()
    {
        if (!IsActive)
        {
            return;
        }

        SettleLoot();
        if (LunaRuntimeData.IsInitialized)
        {
            LunaRuntimeData.SaveNow();
        }

        IsActive = false; // Hide can fire a final death event; this round must already reject it.
        if (mEvents != null)
        {
            mEvents.Unsubscribe(PlayerDiedEventArgs.EVENT_ID, onPlayerDied);
            mEvents.Unsubscribe(UnitDiedEventArgs.EVENT_ID, onUnitDied);
        }
        Roster?.Shutdown();
        LunaSpawn.CancelRound(RoundID);
        mPending.Clear();
        mbRespawnPending = false;
        if (mMusicSerial != 0)
        {
            SoundComponent sound = GameEntry.GetComponentOrNull<SoundComponent>();
            if (sound != null)
            {
                sound.StopSound(mMusicSerial);
            }
        }
        // Subsystem registration order is unspecified when domain reload is disabled.
        // The prior native Procedure may shut down after the session static was reset.
        if (LunaSession.Current != null)
        {
            LunaSession.Current.LunaPlayer = null;
            LunaSession.Current.bDoNotSummonMode = false;
        }
        setResultAlpha(0f);
    }
    protected int Show<T>(GameObject prefab, LunaEntityData data, Action<T> shown = null) where T : EntityLogicBase
    {
        data.RoundID = RoundID;
        int id = data.ID;
        if (data is LootData loot)
        {
            var earnedLoot = new SEarnedLoot();
            earnedLoot.ItemID = loot.ItemID;
            earnedLoot.Count = loot.Count;
            earnedLoot.CoinValue = loot.CoinValue;
            earnedLoot.bIsCoin = typeof(DropCoinLogic).IsAssignableFrom(typeof(T));
            mEarnedLoot.Add(id, earnedLoot);
        }

        mPending.Add(id); // Cached native loads may complete inside Show.
        LunaSpawn.Show<T>(prefab, data, actor =>
        {
            mPending.Remove(id);
            if (!IsActive || actor.SpawnData == null || actor.SpawnData.RoundID != RoundID)
            {
                actor.SafeHide();
                return;
            }
            if (IsStageStopped && actor is UnitLogic unit)
            {
                unit.unitState.bIsLobbyMove = true;
                unit.Data.InitialMode = EUnitSpawnMode.Staged;
            }
            shown?.Invoke(actor);
        }, error =>
        {
            mPending.Remove(id);
            if (!IsActive)
            {
                return;
            }

            FailureMessage = "Stage " + StageKey + " could not spawn " + (prefab != null ? prefab.name : "null") + ": " + error;
            Debug.LogError(FailureMessage);
        });
        return id;
    }
    public int SpawnUnit(GameObject prefab, Vector3 position, EUnitSpawnMode mode = EUnitSpawnMode.Battle, int level = 0,
        int allyTowerID = 0, float healthMultiplier = 1f, Action<UnitLogic> shown = null, float attackMultiplier = 1f)
    {
        UnitView view = prefab.GetComponent<UnitView>();
        UnitData data = view != null && view.Definition != null && view.Definition.UnitType == EUnitType.Tower
            ? (UnitData)TowerData.CreateFrom(view, position) : UnitData.CreateFrom(view, position);
        data.Rotation = Quaternion.identity;
        data.InitialMode = mode;
        data.AllyTowerID = allyTowerID;
        data.HealthMultiplier = healthMultiplier;
        data.AttackMultiplier = attackMultiplier;
        if (level > 0)
        {
            data.Level = level;
        }

        return Show(prefab, data, shown);
    }
    protected void SpawnFormation(LunaStageWaveRow wave, Vector3 anchor, EUnitSpawnMode mode, int levelBonus = 0,
        float healthMultiplier = 1f, float attackMultiplier = 1f, bool bRandomY = false)
    {
        GameObject prefab = LunaStageTables.RequireAsset<GameObject>(wave.Prefab);
        for (int i = 0; i < wave.Count; i++)
        {
            float y = bRandomY ? UnityEngine.Random.Range(-0.2f, 0.45f) : 0f;
            Vector3 position = anchor + new Vector3(-i * 0.36f, y, y + (wave.ID % 1000) * 0.0001f);
            SpawnUnit(prefab, position, mode, wave.Level + levelBonus, healthMultiplier: healthMultiplier, attackMultiplier: attackMultiplier);
        }
    }
    protected int SpawnPlayer(Vector3 position, int towerID, bool bStaged)
    {
        mPlayerTowerID = towerID;
        return SpawnUnit(LunaDataTable.Instance.playerData.CurPlayer(), position,
            bStaged ? EUnitSpawnMode.Staged : EUnitSpawnMode.Battle, allyTowerID: towerID, shown: actor =>
            {
                if (mbResultStarted)
                {
                    actor.SafeHide();
                    return;
                }
                mPlayerID = actor.ID;
                LunaSession.Current.LunaPlayer = actor.gameObject;
                mbRespawnPending = false;
                OnPlayerShown(actor);
            });
    }
    protected virtual void OnPlayerShown(UnitLogic actor)
    {
    }
    protected int SpawnBackdrop(GameObject prefab, Vector3 position, Action<LunaStageBackdropLogic> shown = null)
    {
        LunaStageEntityData data = LunaEntityData.Create<LunaStageEntityData>();
        data.Position = position;
        data.Rotation = prefab.transform.rotation;
        return Show(prefab, data, shown);
    }
    protected int SpawnEffect(string resource, Vector3 position, float lifetime, string animation = "normal", bool bLoop = false)
    {
        GameObject prefab = LunaStageTables.RequireAsset<GameObject>(resource);
        EffectData data = EffectData.Create(position, roundID: RoundID);
        data.Rotation = prefab.transform.rotation;
        data.Lifetime = lifetime;
        data.Animation = animation;
        data.bLoop = bLoop;
        return Show<EffectLogic>(prefab, data);
    }
    protected List<UnitLogic> Units()
    {
        var result = new List<UnitLogic>();
        EntityComponent entities = GameEntry.GetComponentOrNull<EntityComponent>();
        if (entities == null)
        {
            return result;
        }

        foreach (Entity entity in entities.GetAllLoadedEntities())
        {
            if (entity.Logic is UnitLogic unit && unit.IsAvailable && !unit.IsHiding && unit.SpawnData != null && unit.SpawnData.RoundID == RoundID)
            {
                result.Add(unit);
            }
        }

        return result;
    }
    protected static bool Alive(UnitLogic unit) => unit != null && unit.IsAvailable && !unit.IsHiding && unit.stat.Hp > 0f;
    protected void StageUnits(bool bStaged)
    {
        foreach (UnitLogic unit in Units())
        {
            unit.unitState.bIsLobbyMove = bStaged;
            unit.Data.InitialMode = bStaged ? EUnitSpawnMode.Staged : EUnitSpawnMode.Battle;
        }
    }
    protected void StartCombat(bool bMinimap)
    {
        StageUnits(false);
        bIntroComplete = true;
        IsStageStopped = false;
        ShouldFollowCamera = true;
        Time.timeScale = 1.5f;
        Roster.StartCombat();
        LunaUI.Open(EUI_TYPE.GAMEOPTION);
        LunaUI.Open(EUI_TYPE.PLAYER);
        LunaUI.Open(EUI_TYPE.SKILL);
        if (bMinimap)
        {
            LunaUI.Open(EUI_TYPE.PROGRESSBAR);
        }
    }
    protected void Finish(bool bWon, EEndReason reason = EEndReason.PlayerDefeated)
    {
        if (mbResultStarted)
        {
            return;
        }

        ResultReason = bWon ? EEndReason.Victory : reason;
        RemainingObjectiveHealth = Objective != null
            ? Mathf.Clamp01(Objective.stat.Hp / Mathf.Max(1f, Objective.HealthBarHpPoint)) : 0f;
        mbResultStarted = true;
        IsStageStopped = true;
        IsStageWon = bWon;
        mResultAge = 0f;
        mbRespawnPending = false;
        LunaSpawn.Cancel(mGraveID);
        LunaSpawn.Cancel(mResurrectionID);
        if (Player is PlayerLogic player)
        {
            player.NMove();
        }

        StageUnits(true);
        if (bWon)
        {
            LunaDataTable progress = LunaDataTable.Instance;
            StageData campaign;
            if (progress.StageTable.TryGetValue(StageKey, out campaign))
            {
                mbFirstClear = !campaign.bCleared;
                campaign.bCleared = true;
            }
            else if (this is BossDungeon)
            {
                mbFirstClear = !progress.playerData.ClearedDungeons.Contains(StageKey);
                if (mbFirstClear)
                {
                    progress.playerData.ClearedDungeons.Add(StageKey);
                }
            }
        }
        OnFinished(bWon);
        if (bWon)
        {
            DropItem();
        }
    }
    protected virtual void OnFinished(bool bWon)
    {
    }

    // A reward belongs to the round when it drops. Its visual load/pickup may finish
    // later; scene exit and result presentation must not discard or duplicate it.
    public bool TryCollectLoot(int entityID)
    {
        SEarnedLoot loot;
        if (!mEarnedLoot.TryGetValue(entityID, out loot))
        {
            return false;
        }

        mEarnedLoot.Remove(entityID);
        if (loot.bIsCoin)
        {
            PlayerData player = LunaDataTable.Instance.playerData;
            LunaEconomy.GrantGold(player, loot.Count, loot.CoinValue);
        }
        else
        {
            ItemData item;
            if (!LunaDataTable.Instance.itemTable.TryGetValue(loot.ItemID, out item))
            {
                throw new InvalidOperationException("Round reward has no item definition: " + loot.ItemID);
            }

            item.itemCount += loot.Count;
            Dictionary<int, int> picked = LunaSession.Current.pickUpData;
            int count;
            picked.TryGetValue(loot.ItemID, out count);
            picked[loot.ItemID] = count + loot.Count;
        }
        return true;
    }
    public void SettleLoot()
    {
        if (!LunaRuntimeData.IsInitialized || LunaSession.Current == null)
        {
            mEarnedLoot.Clear();
            return;
        }
        foreach (int id in new List<int>(mEarnedLoot.Keys))
        {
            TryCollectLoot(id);
        }
    }
    protected void LeaveResultPresentation()
    {
        mbResultStarted = mbResultOpened = false;
        setResultAlpha(0f);
    }
    protected virtual float ResultHoldDuration => 0.5f;
    private void tickResult(float elapsed)
    {
        mResultAge += elapsed;
        if (mResultAge < 1f)
        {
            return;
        }

        float alpha = 1f - Mathf.Clamp01(mResultAge - 1f - ResultHoldDuration);
        setResultAlpha(alpha);
        if (alpha > 0f || mbResultOpened)
        {
            return;
        }

        mbResultOpened = true;
        SettleLoot();
        LunaRuntimeData.SaveNow();
        LunaUI.Close(EUI_TYPE.PROGRESSBAR);
        LunaUI.Close(EUI_TYPE.SKILL);
        LunaUI.Close(EUI_TYPE.PLAYER);
        LunaUI.Close(EUI_TYPE.GAMEOPTION);
        LunaUI.Open(EUI_TYPE.RESULT);
    }
    private void setResultAlpha(float alpha)
    {
        if (stageCamera == null)
        {
            return;
        }

        Transform label = stageCamera.transform.Find("WinLoseText");
        if (label == null)
        {
            return;
        }

        SpriteRenderer renderer = label.GetComponent<SpriteRenderer>();
        WinLoseText sprites = label.GetComponent<WinLoseText>();
        if (renderer == null)
        {
            return;
        }

        if (sprites != null)
        {
            renderer.sprite = IsStageWon ? sprites.winText : sprites.loseText;
        }

        Color color = renderer.color;
        color.a = alpha;
        renderer.color = color;
    }
    private void onPlayerDied(object sender, GameEventArgs args)
    {
        var death = (PlayerDiedEventArgs)args;
        if (!IsActive || mbResultStarted || death.RoundID != RoundID || death.EntityID != mPlayerID || mbRespawnPending)
        {
            return;
        }

        if (!CanRespawnPlayer)
        {
            LunaSession.Current.LunaPlayer = null;
            Finish(false, DeathDefeatReason);
            return;
        }
        mbRespawnPending = true;
        mPlayerTowerID = death.AllyTowerID;
        float reduction = Defined.LUNA_REVIVE_TIME_VALUE * LunaDataTable.Instance.playerData.LunaReviveTimeLevel;
        mRespawnTimer = Mathf.Max(0f, death.RespawnDelay * (1f - reduction));
        LunaSession.Current.LunaPlayer = null;
        mGraveID = SpawnEffect("Prefabs/06Effects/Grave_tmp", Defined.LunaStartPosition, mRespawnTimer + 1f, bLoop: true);
        mResurrectionID = SpawnEffect("Prefabs/06Effects/Skill/ResurrectPlayer", new Vector3(-8f, 0.6f), mRespawnTimer + 1f, bLoop: true);
    }
    protected virtual bool CanRespawnPlayer => false;
    private void onUnitDied(object sender, GameEventArgs args)
    {
        var death = (UnitDiedEventArgs)args;
        if (this is BasicDungeon && IsActive && !IsFinishing && death.RoundID == RoundID &&
            death.Side == EUnitSide.Enemy && death.Priority != EHitPriority.TOWER)
        {
            DropItemMonster(death.Position);
        }
    }
    private void tickRespawn(float elapsed)
    {
        if (!mbRespawnPending || mbResultStarted)
        {
            return;
        }

        mRespawnTimer -= elapsed;
        if (mRespawnTimer > 0f)
        {
            return;
        }

        mRespawnTimer = float.PositiveInfinity; // Only one asynchronous request per death.
        LunaSpawn.Cancel(mGraveID);
        LunaSpawn.Cancel(mResurrectionID);
        SpawnEffect("Prefabs/06Effects/RebirthStoneEffect", new Vector3(-8f, 0.6f), 2f, "rebirth");
        SpawnPlayer(Defined.AllyTowerPosition, mPlayerTowerID, !bIntroComplete);
    }
    public void ShakeCameraOn(int duration)
    {
        if (mShakeTime > 0f)
        {
            return;
        }

        mShakeTime = Mathf.Max(0f, duration * 0.03f);
    }
    protected void TickCamera(float elapsed, float width)
    {
        if (stageCamera == null || Player == null)
        {
            return;
        }

        Vector3 p = stageCamera.transform.position;
        if (ShouldFollowCamera)
        {
            p.x = Mathf.MoveTowards(p.x, Player.CachedTransform.position.x + 0.5f, (Mathf.Abs(Player.CachedTransform.position.x + 0.5f - p.x) * 2.5f + 1f) * elapsed);
            if (Mathf.Abs(p.x - Player.CachedTransform.position.x - 0.5f) < 0.1f)
            {
                ShouldFollowCamera = false;
                IsCameraAttached = true;
            }
        }
        else if (IsCameraAttached)
        {
            p.x = Player.CachedTransform.position.x + 0.5f;
        }

        if (Input.GetMouseButtonDown(0))
        {
            mbCameraDrag = UnityEngine.EventSystems.EventSystem.current != null &&
                !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject() &&
                Input.mousePosition.y > Screen.height * 0.2f && Input.mousePosition.y < Screen.height * 0.9f;
            mDragPosition = Input.mousePosition;
        }
        if (mbCameraDrag && Input.GetMouseButton(0))
        {
            Vector3 delta = Input.mousePosition - mDragPosition;
            if (delta.sqrMagnitude > 1f)
            {
                IsCameraAttached = ShouldFollowCamera = false;
                p.x -= delta.x / Mathf.Max(1, Screen.width) * stageCamera.orthographicSize * 2f * stageCamera.aspect;
            }
            mDragPosition = Input.mousePosition;
        }
        if (mbCameraDrag && Input.GetMouseButtonUp(0))
        {
            mbCameraDrag = false;
            ShouldFollowCamera = true;
        }
        p.x = Mathf.Clamp(p.x, -width, width);
        stageCamera.transform.position = p;
    }
    public virtual void DropItem()
    {
        PlayerData player = LunaDataTable.Instance.playerData;
        int gold = row.Gold;
        if (player.SkinType == PlayerData.ELunaSkin.Rich && Defined.CanProbability(50))
        {
            gold *= 2;
        }

        AwardGold(gold + (mbFirstClear ? row.FirstClearGold : 0));
        List<LunaStageRewardRow> rewards = LunaStageTables.GetRewards(row.ID, "Victory");
        foreach (LunaStageRewardRow reward in rewards)
        {
            if (Defined.CanProbability(reward.Probability * 100f))
            {
                SpawnReward(reward, Defined.EnemyTowerPosition);
            }
        }

        if (mbFirstClear)
        {
            AwardStones(row.FirstClearStones);
            foreach (LunaStageRewardRow reward in LunaStageTables.GetRewards(row.ID, "FirstClear"))
            {
                if (Defined.CanProbability(reward.Probability * 100f))
                {
                    SpawnReward(reward, Defined.EnemyTowerPosition);
                }
            }
        }
    }
    protected void AwardGold(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        LunaAssetBundle common = LunaStageTables.RequireAsset<GameObject>("LunaAssetBundle").GetComponent<LunaAssetBundle>();
        LootData data = LootData.Create(0, 1, Defined.EnemyTowerPosition, roundID: RoundID);
        data.CoinValue = amount;
        data.Rotation = common.Coin.transform.rotation;
        Show<DropCoinLogic>(common.Coin, data);
    }
    public int RewardStones
    {
        get; private set;
    }
    protected void AwardStones(int amount)
    {
        PlayerData player = LunaDataTable.Instance.playerData;
        int credit = Mathf.Clamp(amount, 0, int.MaxValue - player.StarStone);
        player.StarStone += credit;
        RewardStones += credit;
    }
    public virtual void DropItemMonster(Vector3 position)
    {
        List<LunaStageRewardRow> rewards = LunaStageTables.GetRewards(row.ID, "Monster");
        if (rewards.Count != 1)
        {
            return; // Preserve the authored single-roll monster rule.
        }

        if (Defined.CanProbability(rewards[0].Probability * 100f))
        {
            SpawnReward(rewards[0], position, false);
        }
    }
    protected void SpawnReward(LunaStageRewardRow reward, Vector3 position, bool bScatter = true, int count = 1)
    {
        ItemData item = LunaStageTables.RequireAsset<ItemData>(reward.Item);
        if (bScatter)
        {
            position += Vector3.right * UnityEngine.Random.Range(-2f, 2f);
        }

        LootData data = LootData.Create(item.itemNumber, count, position, roundID: RoundID);
        data.Rotation = item.cunnectPrefab.transform.rotation;
        Show<DropItemLogic>(item.cunnectPrefab, data);
    }
}
