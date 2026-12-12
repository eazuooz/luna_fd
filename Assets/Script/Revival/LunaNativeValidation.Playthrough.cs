#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;

public sealed partial class LunaNativeValidation
{
    [Serializable]
    private sealed class BalanceSample
    {
        public string stage;
        public string policy;
        public string outcome;
        public int seed;
        public int attempt;
        public int level;
        public int floors;
        public int deaths;
        public int summons;
        public int skills;
        public int peakEnemies;
        public int goldReward;
        public int wallet;
        public int phaseReinforcements;
        public int dodgeInputs;
        public float seconds;
        public float openingDelay;
        public float allyHealth;
        public float objectiveHealth;
        public float lowestPlayerHealth = 1f;
        public float firstContact = -1f;
        public float firstSkill = -1f;
    }

    private static readonly int[] TACTICAL_ORDER = { 1, 2, 0, 3, 4, 5 };
    private static readonly int[] CASUAL_ORDER = { 0, 1, 2, 3, 4, 5 };

    private IEnumerator balancePlaythrough()
    {
        PlayerData profile = LunaDataTable.Instance.playerData;
        string policy = (((Environment.GetEnvironmentVariable("LUNA_PLAY_POLICY")) is { } coalescedValue1) ? (string)coalescedValue1 : (string)("tactical"));
        require(policy == "tactical" || policy == "casual" || policy == "idle", "Unknown playthrough policy: " + policy);
        int specified;
        int seed = int.TryParse(Environment.GetEnvironmentVariable("LUNA_PLAY_SEED"), out specified) ? specified : 421;
        bool bNaturalTime = Environment.GetEnvironmentVariable("LUNA_PLAY_REALTIME") == "1";
        bool bProgression = Environment.GetEnvironmentVariable("LUNA_PLAY_PROGRESSION") == "1";
        UnityEngine.Random.State random = UnityEngine.Random.state;
        float oldScale = Time.timeScale;
        float oldCapture = Time.captureDeltaTime;
        try
        {
            // The accelerated probe still runs the real frame/FSM/physics path at small game-time steps.
            if (!bNaturalTime)
            {
                Time.captureDeltaTime = 1f / 60f;
            }

            if (bProgression)
            {
                require(LunaEconomy.TryDraw(true, out _), "Fresh profile could not collect its starter pack.");
            }

            LunaStageRow[] definitions = LunaStageTables.Stages.GetAllDataRows().OrderBy(row => row.ID).ToArray();
            foreach (LunaStageRow stage in definitions)
            {
                if (!includes("playthrough", stage.Key))
                {
                    continue;
                }

                yield return ensureFixtureLobby();
                UnityEngine.Random.InitState(seed + stage.ID);
                if (bProgression)
                {
                    require(LunaStageTables.IsUnlocked(stage, profile), "Earned progression has not unlocked " + stage.Key);
                }

                if (bProgression && stage.Kind == ELunaStageKind.Basic)
                {
                    while (profile.LunaLevel < stage.RecommendedLevel &&
                        profile.LunaLevelUp(LunaEconomy.UnitLevelCost(profile.LunaLevel)))
                    {
                    }
                    if (stage.ID == 21)
                    {
                        profile.UnitNamesInDeck[3] = "Roni";
                        LunaSession.Current.RefreshDeckPrefabs();
                    }
                    // Buy selective upgrades from earned gold. Repeated cards improve the units actually played.
                    Dictionary<string, ObjectData> units = LunaDataTable.Instance.UnitTable;
                    foreach (string key in new[] { "Alice", "Lene", "PorongSword" })
                    {
                        ObjectData unit = units[key];
                        int target = 1 + (stage.ID - 1) / 10;
                        if (unit.Level < target)
                        {
                            LunaEconomy.TryLevelUp(profile, unit);
                        }

                        LunaEconomy.TryRankUp(profile, unit);
                    }
                    if (stage.ID % 5 == 0 && profile.Gold >= LunaEconomy.BUNDLE_DRAW_GOLD + 1600)
                    {
                        require(LunaEconomy.TryDraw(true, out _), "Paid pack could not be purchased with earned gold.");
                    }
                }
                else if (!bProgression)
                {
                    profile.LunaLevel = stage.RecommendedLevel;
                }

                int attempts = bProgression && stage.Kind != ELunaStageKind.Endless ? 2 : 1;
                for (int attempt = 1; attempt <= attempts; attempt++)
                {
                    int roundSeed = seed + stage.ID + (attempt - 1) * 997;
                    if (attempt > 1)
                    {
                        // A retry may buy one more Luna level with the existing wallet.
                        profile.LunaLevelUp(LunaEconomy.UnitLevelCost(profile.LunaLevel));
                        UnityEngine.Random.InitState(roundSeed);
                    }
                    LunaDataTable.Instance.SetLunaDatasLevel(profile.LunaLevel);
                    beginCase("playthrough", attempt == 1 ? stage.Key : stage.Key + "/retry");
                    Time.timeScale = bNaturalTime ? 1.5f : 5f;
                    if (stage.Kind == ELunaStageKind.Basic)
                    {
                        yield return loadStage(stage.Key);
                    }
                    else
                    {
                        LunaSession.Current.selectDungeon = Resources.Load<GameObject>("Prefabs/11Dungeons/" + stage.Key);
                        LunaSession.Current.SelectDungeonString = stage.Key;
                        LunaScenes.Load("Dungeon");
                        yield return until(() => LunaScenes.CurrentGame?.StageKey == stage.Key &&
                            !LunaScenes.IsTransitioning && active<UIPlayer>() != null && active<UISkill>() != null, "Playable dungeon " + stage.Key);
                    }
                    LunaGame round = LunaScenes.CurrentGame;
                    BalanceSample initializedValue = new BalanceSample();
                    initializedValue.stage = round.StageKey;
                    initializedValue.policy = policy;
                    initializedValue.seed = roundSeed;
                    initializedValue.attempt = attempt;
                    initializedValue.level = profile.LunaLevel;
                    BalanceSample sample = initializedValue;
                    Time.timeScale = bNaturalTime ? 1.5f : 5f;
                    yield return observeBattle(round, sample, profile);
                    checkOwnership();
                    endCase("Played with normal movement, summon costs and skill cooldowns. Outcome and pressure sampled from native actors.");
                    if (!bProgression || stage.Kind == ELunaStageKind.Endless || sample.outcome == "win")
                    {
                        break;
                    }

                    require(attempt < attempts, "Earned progression could not clear after a paid retry: " + JsonUtility.ToJson(sample));
                }
            }
        }
        finally { Time.captureDeltaTime = oldCapture; Time.timeScale = oldScale; UnityEngine.Random.state = random; }
    }

    private IEnumerator observeBattle(LunaGame round, BalanceSample sample, PlayerData profile)
    {
        string policy = sample.policy;
        int before = profile.Gold;
        int previousLife = round.PlayerEntityID;
        var deadLives = new HashSet<int>();
        float delay;
        sample.openingDelay = float.TryParse(Environment.GetEnvironmentVariable("LUNA_PLAY_DECISION_DELAY"),
            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out delay)
            ? Mathf.Clamp(delay, 0f, 60f) : 0f;
        float nextDecision = sample.openingDelay;
        float deadline = Time.time + 250f;
        var basic = round as BasicDungeon;
        var endless = round as EndlessDungeon;
        var boss = round as BossDungeon;
        var reinforcementIds = new HashSet<int>();
        UIPlayer hud = active<UIPlayer>();
        UISkill skillHud = active<UISkill>();
        float decisionInterval = policy == "casual" ? 1.1f : 0.2f;
        while (active<UIResult>() == null && Time.time < deadline && round.StageCount < 180f &&
            (endless == null || endless.dungeonLevel < 12))
        {
            require(round.IsActive && round.FailureMessage == null, "Round stopped unexpectedly: " + round.FailureMessage);
            var player = round.Player as PlayerLogic;
            if (player != null && player.stat.Hp <= 0f)
            {
                deadLives.Add(player.ID);
            }

            if (round.PlayerEntityID != previousLife)
            {
                deadLives.Add(previousLife);
                previousLife = round.PlayerEntityID;
            }
            if (!round.IsStageStopped && round.StageCount >= nextDecision)
            {
                nextDecision = round.StageCount + decisionInterval;
                UnitLogic[] enemies = UnitLogic.ActiveUnits.Where(unit => unit.Data != null && unit.Data.RoundID == round.RoundID &&
                    unit.UnitSide == EUnitSide.Enemy && LunaCombat.IsInCombat(unit)).ToArray();
                if (boss != null)
                {
                    foreach (UnitLogic enemy in enemies)
                    {
                        if (enemy != boss.Boss)
                        {
                            reinforcementIds.Add(enemy.ID);
                        }
                    }
                }

                sample.peakEnemies = Mathf.Max(sample.peakEnemies, enemies.Count(unit => unit.hitPriority != EHitPriority.TOWER));
                if (player != null && player.stat.Hp > 0f)
                {
                    float health = healthFraction(player);
                    sample.lowestPlayerHealth = Mathf.Min(sample.lowestPlayerHealth, health);
                    if (health < 0.99f && sample.firstContact < 0f)
                    {
                        sample.firstContact = round.StageCount;
                    }

                    if (policy != "idle")
                    {
                        driveBattle(round, player, hud, skillHud, enemies, policy == "tactical", sample);
                    }
                }
                sample.allyHealth = healthFraction(basic != null ? UnitLogic.From(basic.gameAllyTower) : player);
                UnitLogic objective = basic != null ? UnitLogic.From(basic.gameEnemyTower) :
                    boss?.Boss;
                sample.objectiveHealth = healthFraction(objective);
            }
            yield return null;
        }
        if (round.Player is PlayerLogic currentPlayer)
        {
            currentPlayer.NMove();
        }

        sample.deaths = deadLives.Count;
        sample.seconds = round.StageCount;
        sample.firstSkill = round.FirstSkillTime;
        sample.floors = (((endless?.dungeonLevel) is { } coalescedValue2) ? (int)coalescedValue2 : (int)(0));
        sample.outcome = active<UIResult>() != null ? (round.IsStageWon ? "win" : "loss") : sample.floors >= 12 ? "floor-cap" : "time-cap";
        yield return ensureFixtureLobby();
        sample.goldReward = profile.Gold - before;
        sample.wallet = profile.Gold;
        sample.phaseReinforcements = reinforcementIds.Count;
        mCurrent.observations.Add(JsonUtility.ToJson(sample));
        require(sample.seconds > 0f && float.IsFinite(sample.seconds), "Invalid playthrough duration.");
        if (endless != null)
        {
            require(sample.goldReward >= sample.floors * round.Definition.Row.Gold, "Completed Endless floors did not pay at result or exit.");
        }
    }

    private static float healthFraction(UnitLogic actor) =>
        actor != null ? Mathf.Clamp01(actor.stat.Hp / Mathf.Max(1f, actor.HealthBarHpPoint)) : 0f;

    private static void driveBattle(LunaGame round, PlayerLogic player, UIPlayer hud, UISkill skillHud,
        UnitLogic[] enemies, bool bTactical, BalanceSample sample)
    {
        float x = player.transform.position.x;
        UnitLogic target = enemies.OrderBy(unit => Mathf.Abs(unit.transform.position.x - x)).FirstOrDefault();
        float attackRange = Mathf.Max(0.2f, player.stat.AttackRange * 0.92f);
        bool bCover = bTactical && healthFraction(player) < 0.38f &&
            UnitLogic.ActiveUnits.Any(unit => unit != player && unit.Data != null && unit.Data.RoundID == round.RoundID &&
                unit.UnitSide == EUnitSide.Allied && unit.hitPriority != EHitPriority.TOWER && LunaCombat.IsInCombat(unit) &&
                unit.transform.position.x > x + 0.15f);
        int escape = 0;
        EnemySkillLogic warning = bTactical ? enemies.OfType<EnemySkillLogic>()
            .FirstOrDefault(enemy => enemy.WarningPosition is Vector3 point && Mathf.Abs(point.x - x) < enemy.WarningRadius + 0.2f) : null;
        if (warning != null && warning.WarningPosition is Vector3 mark)
        {
            escape = x > mark.x + 0.1f && x < Defined.EnemyTowerPosition.x - 1f ? 1 : -1;
            sample.dodgeInputs++;
        }
        if (escape != 0)
        {
            player.SetMovement(escape);
        }
        else if (target == null)
        {
            player.NMove();
        }
        else
        {
            float distance = target.transform.position.x - x;
            if (bCover)
            {
                player.SetMovement(Mathf.Abs(distance) < attackRange ? -1 : 0);
            }
            else
            {
                player.SetMovement(Mathf.Abs(distance) <= attackRange ? 0 : Math.Sign(distance));
            }
        }

        if (hud != null)
        {
            int[] order = bTactical ? TACTICAL_ORDER : CASUAL_ORDER;
            foreach (int slot in order)
            {
                if (bTactical && sample.summons == 0 && round.StageCount < 3f && slot != 4)
                {
                    continue;
                }

                if (slot >= 4 && sample.summons > 0 && round.Roster.GetSlot(bTactical ? 1 : 0).LiveUnit == null &&
                    round.Roster.GetSlot(bTactical ? 1 : 0).Prefab != null)
                {
                    continue;
                }

                if (!round.Roster.CanSummon(slot))
                {
                    continue;
                }

                int old = round.Roster.GetSlot(slot).EntityID;
                hud.OnClickSummon(slot);
                if (round.Roster.GetSlot(slot).EntityID != old)
                {
                    sample.summons++;
                }

                break;
            }
        }
        if (skillHud == null || player.Abilities == null)
        {
            return;
        }

        IReadOnlyList<PlayerSkillSnapshot> skills = player.Abilities.Loadout.Skills;
        foreach (PlayerSkillSnapshot skill in skills.OrderBy(skill => skill.name == "Healing" ? 0 : 1))
        {
            if (!player.Abilities.Ready(skill) || round.Roster.Mana < skill.mana)
            {
                continue;
            }

            bool bHealing = skill.name == "Healing";
            if (bHealing ? healthFraction(player) > (bTactical ? 0.66f : 0.4f) : target == null ||
                Mathf.Abs(target.transform.position.x - x) > (bTactical ? 5f : 3f))
            {
                continue;
            }

            if (!bTactical && skill.name == "Thunder")
            {
                continue;
            }

            if (player.Abilities.TryUse(skill, skill.name == "Thunder" ? target.transform.position : (Vector3?)null))
            {
                sample.skills++;
                break;
            }
        }
    }
}
#endif
