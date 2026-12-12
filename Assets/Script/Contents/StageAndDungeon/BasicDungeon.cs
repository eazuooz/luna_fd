using System;
using System.Collections.Generic;
using Luna.Gameplay;
using UnityEngine;

/// <summary>Main campaign round. Procedure.Update advances intro, waves, result and floor transition.</summary>
public sealed class BasicDungeon : LunaGame
{
    private enum EPhase
    {
        Loading, IntroWait, IntroSpawns, IntroRight, IntroHold, IntroLeft, Combat, NextLoading, NextWait, NextRise, NextWalk
    }
    private EPhase mPhase;
    private float mTimer;
    private int mEnemyTowerID;
    private int mAllyTowerID;
    private int mBackgroundID;
    private int mNextBackgroundID;
    private int mNextPlayerID;
    private int mWaveIndex;
    private bool mbSkipIntro;
    private List<LunaStageWaveRow> mTimedWaves;
    public GameObject gameEnemyTower => LunaSpawn.FindOrNull<UnitLogic>(mEnemyTowerID)?.gameObject;
    public GameObject gameAllyTower => LunaSpawn.FindOrNull<UnitLogic>(mAllyTowerID)?.gameObject;
    public GameObject gamePlayer => Player != null ? Player.gameObject : null;
    public float stageWidth => row.Width;
    public bool IsBossStage => row.bIsBossStage;
    public bool HasNextStage => row.ID < 30;
    public float SecondsUntilWave => mWaveIndex < mTimedWaves.Count ? Mathf.Max(0f, mTimedWaves[mWaveIndex].At - StageCount) : float.PositiveInfinity;
    public string PhaseName => mPhase.ToString();
    protected override UnitLogic Objective => LunaSpawn.FindOrNull<UnitLogic>(mEnemyTowerID);
    protected override EEndReason DeathDefeatReason => EEndReason.TowerDestroyed;
    public override string GuidanceText
    {
        get
        {
            if (row.ID > 3 || LunaDataTable.Instance.StageTable[StageKey].bCleared)
            {
                return base.GuidanceText;
            }

            switch (row.ID)
            {
                case 1:
                    return Roster.SummonsCompleted == 0
                        ? "첫 동료를 불러보세요 · 아래 병사 카드 또는 숫자 5·6"
                        : "동료 합류 완료!  ← → 또는 A·D로 움직이고 멈추면 자동 공격합니다.";
                case 2:
                    if (!HasRetreated)
                    {
                        return "왼쪽 화살표 또는 A를 눌러 후퇴해보세요 · 동료 뒤에서 전열을 정비하세요.";
                    }

                    return HasHealed ? "회복 완료! 동료와 함께 다시 전진하세요."
                        : "후퇴 완료! 회복 스킬이 있다면 체력이 줄었을 때 써보세요 · 스킬은 마나를 함께 사용합니다.";
                default:
                    return SkillsUsed == 0 ? "상황에 맞춰 장착한 스킬을 써보세요 · 번개는 버튼을 누른 뒤 지면을 선택합니다."
                        : "스킬 사용 완료! 다음 증원 전에 공격과 회복에 쓸 마나를 남겨두세요.";
            }
        }
    }
    public override void Initialize(LunaStageDefinition source)
    {
        base.Initialize(source);
        Defined.OriginPosition = Vector3.zero;
        Defined.AllyTowerPosition = new Vector3(-8f, 0f, 0f);
        Defined.EnemyTowerPosition = new Vector3(8f, 0f, 0f);
        Defined.LunaStartPosition = new Vector3(-5f, 0f, 0f);
        Defined.StayMonsterPosition = new Vector3(5f, 0f, 0f);
        mPhase = EPhase.Loading;
        mTimedWaves = LunaStageTables.GetWaves(row.ID, "Timed");
        mBackgroundID = SpawnBackdrop(definition.backgroundImage, Vector3.zero);
        mEnemyTowerID = SpawnUnit(LunaStageTables.RequireAsset<GameObject>(row.EnemyTower), Defined.EnemyTowerPosition,
            EUnitSpawnMode.Staged, healthMultiplier: row.ObjectiveHealth, attackMultiplier: row.ObjectiveAttack);
        mAllyTowerID = SpawnUnit(LunaStageTables.RequireAsset<GameObject>(row.AllyTower), Defined.AllyTowerPosition, EUnitSpawnMode.Staged,
            healthMultiplier: LunaEconomy.TowerHealthMultiplier(LunaDataTable.Instance.playerData.TowerHPLevel),
            shown: tower => SpawnPlayer(Defined.LunaStartPosition, tower.ID, true));
        Vector3 p = stageCamera.transform.position;
        p.x = -stageWidth + 0.01f;
        p.y = 1.865f;
        stageCamera.transform.position = p;
    }
    protected override void OnPlayerShown(UnitLogic actor)
    {
        if (bIntroComplete)
        {
            ShouldFollowCamera = true;
        }
    }
    protected override bool CanRespawnPlayer => Alive(LunaSpawn.FindOrNull<UnitLogic>(mAllyTowerID));
    protected override void OnFinished(bool bWon)
    {
        if (!bWon)
        {
            return;
        }

        PlayerData player = LunaDataTable.Instance.playerData;
        player.UnlockedFloor = Mathf.Max(player.UnlockedFloor, Mathf.Min(30, row.ID + 1));
        if (!HasNextStage)
        {
            player.bCampaignComplete = true;
        }

        player.SaveStageName = HasNextStage ? LunaSession.Current.NextStageString() : StageKey;
    }
    public bool PlayerSkillMPCheck()
    {
        if (Player == null || Player.stat.Mp < 100f)
        {
            return false;
        }

        Player.stat.Mp = 0f;
        return true;
    }
    protected override void TickRound(float elapsed, float realElapsed)
    {
        if (!bIntroComplete && Input.GetMouseButtonDown(0))
        {
            mbSkipIntro = true;
        }

        switch (mPhase)
        {
            case EPhase.Loading:
                if (PendingSpawnCount == 0 && Player != null && gameAllyTower != null && gameEnemyTower != null)
                {
                    mTimer = 0.8f;
                    mPhase = EPhase.IntroWait;
                }
                break;
            case EPhase.IntroWait:
                mTimer -= elapsed;
                if (mTimer > 0f)
                {
                    break;
                }

                foreach (LunaStageWaveRow wave in LunaStageTables.GetWaves(row.ID, "Start"))
                {
                    SpawnFormation(wave, Defined.StayMonsterPosition + Vector3.right * (wave.Order * 0.45f), EUnitSpawnMode.Staged,
                                        healthMultiplier: row.WaveHealth, attackMultiplier: row.WaveAttack);
                }

                mPhase = EPhase.IntroSpawns;
                break;
            case EPhase.IntroSpawns:
                if (PendingSpawnCount == 0)
                {
                    mPhase = EPhase.IntroRight;
                }

                break;
            case EPhase.IntroRight:
                if (mbSkipIntro || moveCameraX(stageWidth - 0.01f, 4f * elapsed))
                {
                    mTimer = 1f;
                    mPhase = EPhase.IntroHold;
                }
                break;
            case EPhase.IntroHold:
                mTimer -= elapsed;
                if (mbSkipIntro || mTimer <= 0f)
                {
                    mPhase = EPhase.IntroLeft;
                }

                break;
            case EPhase.IntroLeft:
                if (mbSkipIntro || moveCameraX(-stageWidth + 0.01f, 4f * elapsed))
                {
                    Vector3 p = stageCamera.transform.position;
                    p.x = -stageWidth + 0.01f;
                    stageCamera.transform.position = p;
                    StartCombat(true);
                    mPhase = EPhase.Combat;
                }
                break;
            case EPhase.Combat:
                if (IsStageStopped)
                {
                    break;
                }

                StageCount += elapsed;
                if (!Alive(LunaSpawn.FindOrNull<UnitLogic>(mAllyTowerID)))
                {
                    Finish(false, EEndReason.TowerDestroyed);
                    break;
                }
                if (!Alive(LunaSpawn.FindOrNull<UnitLogic>(mEnemyTowerID)))
                {
                    Finish(true);
                    break;
                }
                if (StageCount >= row.TimeLimit && !LunaDeveloperMode.IsTimeLimitDisabled)
                {
                    Finish(false, EEndReason.TimeExpired);
                    break;
                }
                while (mWaveIndex < mTimedWaves.Count && StageCount >= mTimedWaves[mWaveIndex].At)
                {
                    LunaStageWaveRow wave = mTimedWaves[mWaveIndex++];
                    SpawnFormation(wave, Defined.EnemyTowerPosition - Vector3.right * (wave.Order * 0.24f), EUnitSpawnMode.Battle,
                        healthMultiplier: row.WaveHealth, attackMultiplier: row.WaveAttack);
                }
                TickCamera(elapsed, stageWidth - 0.01f);
                break;
            case EPhase.NextLoading:
                if (PendingSpawnCount == 0)
                {
                    mTimer = 1.8f;
                    mPhase = EPhase.NextWait;
                }
                break;
            case EPhase.NextWait:
                mTimer -= elapsed;
                if (mTimer <= 0f)
                {
                    mPhase = EPhase.NextRise;
                }

                break;
            case EPhase.NextRise:
                LunaStageBackdropLogic next = LunaSpawn.FindOrNull<LunaStageBackdropLogic>(mNextBackgroundID);
                LunaStageBackdropLogic old = LunaSpawn.FindOrNull<LunaStageBackdropLogic>(mBackgroundID);
                if (next == null)
                {
                    throw new InvalidOperationException("Next floor scenery was hidden during its transition.");
                }

                float rise = Mathf.Min(elapsed * 3f, -next.transform.position.y);
                next.transform.position += Vector3.up * rise;
                if (old != null)
                {
                    old.transform.position += Vector3.up * rise;
                }

                foreach (UnitLogic unit in Units())
                {
                    unit.CachedTransform.position += Vector3.up * rise;
                }

                if (next.transform.position.y >= -0.001f)
                {
                    mPhase = EPhase.NextWalk;
                }

                break;
            case EPhase.NextWalk:
                UnitLogic preview = LunaSpawn.FindOrNull<UnitLogic>(mNextPlayerID);
                if (preview == null)
                {
                    throw new InvalidOperationException("Next floor player was hidden during its transition.");
                }

                float target = stageCamera.transform.position.x + stageWidth - 0.01f + Defined.LunaStartPosition.x;
                Vector3 position = preview.CachedTransform.position;
                position.x = Mathf.MoveTowards(position.x, target, elapsed * 5f);
                preview.CachedTransform.position = position;
                if (Mathf.Abs(position.x - target) < 0.001f)
                {
                    LunaScenes.Load("Game");
                }

                break;
            default:
                break;
        }
    }
    private bool moveCameraX(float target, float step)
    {
        Vector3 p = stageCamera.transform.position;
        p.x = Mathf.MoveTowards(p.x, target, step);
        stageCamera.transform.position = p;
        return Mathf.Abs(p.x - target) < 0.001f;
    }
    public void ToNextStage()
    {
        if (!IsActive || !IsStageWon || !HasNextStage || mPhase >= EPhase.NextLoading)
        {
            return;
        }

        LunaUI.Close(EUI_TYPE.RESULT);
        LeaveResultPresentation();
        IsStageStopped = true;
        string nextKey = LunaSession.Current.NextStageString();
        LunaSession.Current.CurrentStageName = nextKey;
        LunaSession.Current.SetStagePrefab(nextKey);
        LunaStageRow next = LunaStageTables.Get(nextKey);
        float offset = stageCamera.transform.position.x + stageWidth - 0.01f;
        mNextBackgroundID = SpawnBackdrop(LunaStageTables.RequireAsset<GameObject>(next.Background), new Vector3(offset, -15.265f, 0));
        SpawnUnit(LunaStageTables.RequireAsset<GameObject>(next.AllyTower), Defined.AllyTowerPosition + new Vector3(offset, -15.265f, 0), EUnitSpawnMode.Staged);
        mNextPlayerID = SpawnUnit(LunaDataTable.Instance.playerData.CurPlayer(), new Vector3(offset - 13f, -15.265f, 0), EUnitSpawnMode.Staged);
        mPhase = EPhase.NextLoading;
    }
}
