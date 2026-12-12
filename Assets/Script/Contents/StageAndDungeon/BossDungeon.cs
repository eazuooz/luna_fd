using Luna.Gameplay;
using UnityEngine;
using System.Collections.Generic;

public sealed class BossDungeon : LunaGame
{
    private int mBossID;
    private float mIntroTimer = 1f;
    private List<LunaStageWaveRow> mPhases;
    private int mPhaseIndex;
    public UnitLogic Boss => LunaSpawn.FindOrNull<UnitLogic>(mBossID);
    protected override UnitLogic Objective => Boss;
    public float BossHealth => Boss != null ? Mathf.Clamp01(Boss.stat.Hp / Mathf.Max(1f, Boss.HealthBarHpPoint)) : 0f;
    public GameObject GamePlayer => Player != null ? Player.gameObject : null;
    public string DungeonName => row.DisplayName;
    public float dungeonCount
    {
        get; private set;
    }
    public override void Initialize(LunaStageDefinition source)
    {
        base.Initialize(source);
        Defined.OriginPosition = Vector3.zero;
        Defined.LunaStartPosition = new Vector3(-5f, 0f, 0f);
        Defined.EnemyTowerPosition = new Vector3(5f, 0f, 0f);
        Defined.AllyTowerPosition = new Vector3(-7f, 0f, 0f);
        dungeonCount = row.TimeLimit;
        mPhases = LunaStageTables.GetWaves(row.ID, "BossPhase");
        SpawnBackdrop(definition.backgroundImage, Vector3.zero);
        mBossID = SpawnUnit(definition.bossMonster, Defined.EnemyTowerPosition, EUnitSpawnMode.Staged,
            healthMultiplier: row.ObjectiveHealth, attackMultiplier: row.ObjectiveAttack);
        SpawnPlayer(Defined.LunaStartPosition, 0, true);
        Vector3 p = stageCamera.transform.position;
        p.x = 0f;
        p.y = 1.865f;
        stageCamera.transform.position = p;
    }
    protected override float ResultHoldDuration => 1f;
    protected override void TickRound(float elapsed, float realElapsed)
    {
        if (!bIntroComplete)
        {
            if (PendingSpawnCount != 0 || Player == null || Boss == null)
            {
                return;
            }

            mIntroTimer -= elapsed;
            if (mIntroTimer <= 0f)
            {
                StartCombat(false);
            }

            return;
        }
        if (IsStageStopped)
        {
            return;
        }

        dungeonCount = Mathf.Max(0f, dungeonCount - elapsed);
        StageCount += elapsed;
        if (!Alive(Boss))
        {
            Finish(true);
            return;
        }
        if (dungeonCount <= 0f && !LunaDeveloperMode.IsTimeLimitDisabled)
        {
            Finish(false, EEndReason.TimeExpired);
            return;
        }
        if (Player == null && !IsPlayerRespawnPending && PendingSpawnCount == 0)
        {
            Finish(false, EEndReason.PlayerDefeated);
            return;
        }
        while (mPhaseIndex < mPhases.Count && BossHealth <= mPhases[mPhaseIndex].At)
        {
            LunaStageWaveRow wave = mPhases[mPhaseIndex++];
            SpawnFormation(wave, Defined.EnemyTowerPosition - Vector3.right * (wave.Order * 0.35f), EUnitSpawnMode.Battle,
                healthMultiplier: row.WaveHealth, attackMultiplier: row.WaveAttack);
        }
    }
}
