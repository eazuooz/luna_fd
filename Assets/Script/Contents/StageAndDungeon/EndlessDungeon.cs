using System.Collections.Generic;
using Luna.Gameplay;
using UnityEngine;

public sealed class EndlessDungeon : LunaGame
{
    private enum EPhase
    {
        InitialLoading, InitialWait, Combat, NextLoading, NextWait, Shift
    }
    private EPhase mPhase;
    private int mBackgroundID;
    private int mNextBackgroundID;
    private float mTimer = 1f;
    private float mFloorStartedAt;
    private bool mbSettled;
    private List<LunaStageWaveRow> mWaves;
    public GameObject gamePlayer => Player != null ? Player.gameObject : null;
    public int dungeonLevel
    {
        get; private set;
    }
    public float FloorTimeRemaining => Mathf.Max(0f, row.TimeLimit - (StageCount - mFloorStartedAt));
    public bool ShouldRandomizeYDistance => row.bRandomY;
    public string PhaseName => mPhase.ToString();
    public override void Initialize(LunaStageDefinition source)
    {
        base.Initialize(source);
        Defined.OriginPosition = Vector3.zero;
        Defined.LunaStartPosition = new Vector3(-5f, 0f, 0f);
        Defined.EnemyTowerPosition = new Vector3(5f, 0f, 0f);
        Defined.AllyTowerPosition = new Vector3(-7.5f, 0f, 0f);
        mWaves = LunaStageTables.GetWaves(row.ID, "Endless");
        mBackgroundID = SpawnBackdrop(definition.backgroundImage, Vector3.zero);
        SpawnPlayer(Defined.LunaStartPosition, 0, true);
        spawnWave(false);
        Vector3 p = stageCamera.transform.position;
        p.x = 0f;
        p.y = 1.865f;
        stageCamera.transform.position = p;
    }
    protected override float ResultHoldDuration => 1f;
    private void spawnWave(bool bNext)
    {
        int floor = dungeonLevel + 1;
        int pattern = (floor - 1) % 5;
        int strength = Mathf.Min(floor - 1, 100);
        float health = row.WaveHealth * (1f + 0.09f * strength);
        float attack = row.WaveAttack * (1f + 0.045f * strength);
        Vector3 anchor = Defined.EnemyTowerPosition + Vector3.right * (bNext ? 17.07f : 0f);
        int offset = 0;
        foreach (LunaStageWaveRow wave in mWaves)
        {
            if (wave.Order != pattern)
            {
                continue;
            }

            SpawnFormation(wave, anchor - Vector3.right * (offset * 0.36f), EUnitSpawnMode.Staged,
                Mathf.Min(20, strength / 3), health, attack, ShouldRandomizeYDistance);
            offset += wave.Count;
        }
    }
    protected override void TickRound(float elapsed, float realElapsed)
    {
        switch (mPhase)
        {
            case EPhase.InitialLoading:
                if (PendingSpawnCount == 0 && Player != null)
                {
                    mPhase = EPhase.InitialWait;
                }

                break;
            case EPhase.InitialWait:
                mTimer -= elapsed;
                if (mTimer <= 0f)
                {
                    StartCombat(false);
                    mPhase = EPhase.Combat;
                }
                break;
            case EPhase.Combat:
                if (IsStageStopped)
                {
                    return;
                }

                StageCount += elapsed;
                if (Player == null && !IsPlayerRespawnPending && PendingSpawnCount == 0)
                {
                    Finish(false);
                    break;
                }
                int enemies = 0;
                foreach (UnitLogic unit in Units())
                {
                    if (unit.UnitSide == EUnitSide.Enemy && Alive(unit))
                    {
                        enemies++;
                    }
                }

                if (enemies == 0 && PendingSpawnCount == 0 && Alive(Player))
                {
                    dungeonLevel++;
                    float recovery = dungeonLevel % 5 == 0 ? 0.28f : 0.12f;
                    foreach (UnitLogic unit in Units())
                    {
                        if (unit.UnitSide == EUnitSide.Allied && Alive(unit))
                        {
                            unit.Heal(unit.HealthBarHpPoint * recovery);
                        }
                    }

                    if (row.StartGold > 0)
                    {
                        Roster.Gold += row.StartGold / 3;
                        Roster.Mana += row.StartMana;
                    }
                    StageUnits(true);
                    IsStageStopped = true;
                    mNextBackgroundID = SpawnBackdrop(definition.backgroundImage, new Vector3(17.07f, 0f, 0f));
                    spawnWave(true);
                    mPhase = EPhase.NextLoading;
                }
                else if (FloorTimeRemaining <= 0f && !LunaDeveloperMode.IsTimeLimitDisabled)
                {
                    Finish(false, EEndReason.TimeExpired);
                }

                break;
            case EPhase.NextLoading:
                if (PendingSpawnCount == 0)
                {
                    mTimer = 0.5f;
                    mPhase = EPhase.NextWait;
                }
                break;
            case EPhase.NextWait:
                mTimer -= elapsed;
                if (mTimer > 0f)
                {
                    return;
                }

                foreach (UnitLogic unit in Units())
                {
                    if (unit.UnitSide == EUnitSide.Allied)
                    {
                        unit.LobbyDistance = Mathf.Min(0f, Defined.LunaStartPosition.x - unit.transform.position.x + Random.Range(-0.5f, 0.5f));
                    }
                }

                mPhase = EPhase.Shift;
                break;
            case EPhase.Shift:
                LunaStageBackdropLogic next = LunaSpawn.FindOrNull<LunaStageBackdropLogic>(mNextBackgroundID);
                if (next == null)
                {
                    return;
                }

                float distance = Mathf.Min(next.transform.position.x, 5f * elapsed);
                next.transform.position -= Vector3.right * distance;
                LunaStageBackdropLogic old = LunaSpawn.FindOrNull<LunaStageBackdropLogic>(mBackgroundID);
                if (old != null)
                {
                    old.transform.position += new Vector3(-distance, 0f, elapsed);
                }

                foreach (UnitLogic unit in Units())
                {
                    if (unit.UnitSide == EUnitSide.Enemy)
                    {
                        unit.CachedTransform.position -= Vector3.right * distance;
                    }
                    else
                    {
                        unit.CachedTransform.position += Vector3.right * elapsed * unit.LobbyDistance * 0.25f;
                    }
                }

                if (next.transform.position.x > 0.001f)
                {
                    return;
                }

                next.transform.position = Vector3.zero;
                LunaSpawn.Cancel(mBackgroundID);
                mBackgroundID = mNextBackgroundID;
                mFloorStartedAt = StageCount;
                StageUnits(false);
                IsStageStopped = false;
                mPhase = EPhase.Combat;
                break;
            default:
                break;
        }
    }
    public override void DropItem()
    {
        if (mbSettled || dungeonLevel == 0)
        {
            return;
        }

        mbSettled = true;
        PlayerData profile = LunaDataTable.Instance.playerData;
        int oldBest = profile.RecordEndlessFloor(StageKey, dungeonLevel);
        int milestones = dungeonLevel / 5;
        long gold = (long)row.Gold * dungeonLevel;
        if (oldBest < 5 && milestones > 0)
        {
            gold += row.FirstClearGold;
        }

        AwardGold((int)System.Math.Min(int.MaxValue, gold));
        if (milestones > oldBest / 5)
        {
            AwardStones((int)System.Math.Min(int.MaxValue, (long)(milestones - oldBest / 5) * row.FirstClearStones));
        }

        if (milestones > 0)
        {
            foreach (LunaStageRewardRow reward in LunaStageTables.GetRewards(row.ID, "EndlessBoss"))
            {
                if (Defined.CanProbability(reward.Probability * 100f))
                {
                    SpawnReward(reward, Defined.EnemyTowerPosition, count: milestones);
                }
            }
        }
    }
    protected override void OnFinished(bool bWon)
    {
        base.OnFinished(bWon);
        if (!bWon && dungeonLevel > 0)
        {
            DropItem();
        }
    }
    public override void Shutdown()
    {
        if (IsActive && LunaRuntimeData.IsInitialized)
        {
            DropItem();
        }

        base.Shutdown();
    }
}
