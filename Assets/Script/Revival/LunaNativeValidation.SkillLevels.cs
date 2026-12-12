#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;

public sealed partial class LunaNativeValidation
{
    private static readonly int[] SKILL_GAMEPLAY_LEVELS = { 20 };

    private IEnumerator skillLevelContracts()
    {
        yield return skillLevelSnapshotContracts();
        LunaDataTable table = LunaDataTable.Instance;
        PlayerData progression = table.playerData;
        List<string> oldSkills = progression.equippedSkill.ToList();
        PlayerData.ELunaSkin oldSkin = progression.SkinType;
        Dictionary<string, int> originalLevels = PLAYER_SKILL_NAMES.ToDictionary(name => name, name => table.skiiTable[name].level);
        string csv = Resources.Load<TextAsset>("DataTables/SkillBalance").text;
        float originalScale = Time.timeScale;
        try
        {
            progression.SkinType = PlayerData.ELunaSkin.Basic;
            foreach (int level in SKILL_GAMEPLAY_LEVELS)
            {
                foreach (string name in PLAYER_SKILL_NAMES)
                {
                    table.skiiTable[name].level = level;
                }

                for (int batch = 0; batch < PLAYER_SKILL_NAMES.Length; batch += 3)
                {
                    string[] names = PLAYER_SKILL_NAMES.Skip(batch).Take(3).ToArray();
                    if (!names.Any(name => includes("skill-levels", name + "/level" + level)))
                    {
                        continue;
                    }

                    progression.SkinType = names.Contains("DemiGod") ? PlayerData.ELunaSkin.SkullAx : PlayerData.ELunaSkin.Basic;
                    progression.equippedSkill = names.ToList();
                    yield return loadStage("Stage01-01");
                    Time.timeScale = 8f;
                    LunaGame round = LunaScenes.CurrentGame;
                    var player = (PlayerLogic)round.Player;
                    round.IsStageStopped = true;
                    foreach (UnitLogic unit in UnitLogic.ActiveUnits.Where(unit => unit.Data.RoundID == round.RoundID).ToArray())
                    {
                        if (unit.hitPriority == EHitPriority.TOWER)
                        {
                            // Stopping round waves does not stop a tower's native FSM.
                            // Demi's target moves beside the ally tower; its authored
                            // 300-damage turret must not contaminate the clone's hit.
                            unit.Invincible(0f);
                            holdAutomaticActions(unit);
                            unit.ResetAnimation();
                        }
                        else if (unit != player)
                        {
                            unit.SafeHide();
                        }
                        else
                        {
                            holdAutomaticActions(unit);
                            unit.ResetAnimation();
                        }
                    }
                    // Wait the real player-owned cooldowns; never alter timers or balance rows.
                    yield return until(() => names.All(name => player.Abilities.Ready(table.skiiTable[name])), "Natural boundary ability cooldowns", 45f);
                    yield return until(() => LunaSpawn.PendingCount == 0 && !entities().OfType<ProjectileLogic>().Any(shot =>
                        shot.Data != null && shot.Data.RoundID == round.RoundID && UnitLogic.FindOrNull(shot.Data.AttackerID) is TowerLogic),
                        "Pre-fixture tower projectiles retired after their old targets were hidden");
                    foreach (string name in names)
                    {
                        if (!includes("skill-levels", name + "/level" + level))
                        {
                            continue;
                        }

                        yield return exerciseSkillLevel(name, level, round, player);
                    }
                }
            }
            require(Resources.Load<TextAsset>("DataTables/SkillBalance").text == csv, "Skill level exercise changed the native base CSV.");
        }
        finally
        {
            progression.equippedSkill = oldSkills;
            progression.SkinType = oldSkin;
            foreach (KeyValuePair<string, int> pair in originalLevels)
            {
                table.skiiTable[pair.Key].level = pair.Value;
            }

            Time.timeScale = originalScale;
        }
    }

    private IEnumerator exerciseSkillLevel(string name, int level, LunaGame round, PlayerLogic player)
    {
        beginCase("skill-levels", name + "/level" + level);
        int tier = level < 5 ? 0 : level < 10 ? 1 : level < 15 ? 2 : level < 20 ? 3 : 4;
        SkillData source = LunaDataTable.Instance.skiiTable[name];
        PlayerSkillSnapshot captured = player.Abilities.Loadout.Skills.Single(skill => skill.name == name);
        GameObject prefab = Resources.Load<GameObject>("Prefabs/02Soldiers/PorongSword");
        var fixtures = new List<int>();
        int[] owned = Array.Empty<int>();
        UnitLogic ally = null;
        UnitLogic enemy = null;
        UnitLogic outside = null;
        float oldPlayerAttack = player.stat.AttackDamage;
        Vector3 oldPlayerPosition = player.transform.position;
        try
        {
            float radius = name == "FireBall" || name == "Thunder" ? source.range * (1f + tier * 0.1f) : source.range;
            foreach (int role in new[] { 0, 1, 2 })
            {
                float offset = role == 0 ? -0.5f : role == 1 ? (name == "FireBall" || name == "Thunder" ? radius - 0.05f : 1f) : (name == "FireBall" || name == "Thunder" ? radius + 0.05f : 10f);
                UnitData data = UnitData.CreateFrom(prefab.GetComponent<UnitView>(), player.transform.position + Vector3.right * offset);
                data.RoundID = round.RoundID;
                data.Side = role == 0 ? EUnitSide.Allied : EUnitSide.Enemy;
                data.InitialMode = EUnitSpawnMode.Staged;
                data.HealthMultiplier = 10000f;
                fixtures.Add(data.ID);
                yield return showFixture<UnitLogic>(prefab, data, unit => { if (role == 0) { ally = unit; } else if (role == 1) { enemy = unit; } else { outside = unit; } });
            }
            foreach (UnitLogic unit in new[] { ally, enemy, outside })
            {
                holdAutomaticActions(unit);
                unit.stat.AttackDamage = 0f;
                unit.stat.Armour = unit.stat.SkillResistance = unit.stat.AttackAvoidance = unit.stat.SkillAvoidance = unit.stat.DebuffAvoidance = unit.stat.StunResistance = 0f;
            }
            ally.stat.Hp = ally.HealthBarHpPoint / 2f;
            float enemyHp = enemy.stat.Hp;
            float outsideHp = outside.stat.Hp;
            float allyHp = ally.stat.Hp;
            float armour = ally.coefficient.Armour;
            float attack = ally.coefficient.AttackDamage;
            float attackSpeed = ally.coefficient.AttackSpeed;
            float movement = ally.coefficient.MoveSpeed;
            if (name == "DemiGod")
            {
                player.stat.AttackDamage = 321f;
                enemy.stat.DebuffAvoidance = 100f;
            }
            int cost = source.mana;
            round.Roster.Mana = 100;
            round.IsStageStopped = false;
            float castTime = Time.time;
            require(player.Abilities.TryUse(source, name == "Thunder" ? player.transform.position : (Vector3?)null), "Boundary ability rejected a ready, equipped, funded request.");
            require(round.Roster.Mana == 100 - cost && player.Abilities.Remaining(source) > 0f, "Boundary ability did not pay/start cooldown once.");
            round.IsStageStopped = true;
            require(captured.level == level, "Boundary request consumed another life/level snapshot.");
            switch (name)
            {
                case "FireBall":
                case "Thunder":
                    yield return until(() => enemy.stat.Hp < enemyHp, "Effective boundary radius produced an actual hit");
                    float expectedDamage = source.damage * (name == "FireBall" ? 1f + tier * 0.1f : 1f) * player.coefficient.SkillPoint;
                    require(Mathf.Abs(enemyHp - enemy.stat.Hp - expectedDamage) < 1f, "Boundary damage mismatch: expected " + expectedDamage + ", actual " + (enemyHp - enemy.stat.Hp));
                    require(outside.stat.Hp == outsideHp, "Ability damaged a target outside its effective radius.");
                    mCurrent.observations.Add("Target distance=" + (radius - 0.05f) + "; base/effective radius=" + source.range + "/" + radius + "; actual damage=" + (enemyHp - enemy.stat.Hp));
                    break;
                case "Blizzard":
                    float expectedStun = (source.stunTime > 0f ? source.stunTime : 2f) + tier * 0.5f;
                    require(enemy.bIsStun && Mathf.Abs(enemyHp - enemy.stat.Hp - source.damage * player.coefficient.SkillPoint) < 1f, "Blizzard did not immediately apply its actual damage/stun.");
                    yield return new WaitForSeconds(Mathf.Max(0.1f, expectedStun - 0.6f));
                    require(enemy.bIsStun, "Blizzard stun ended before the authored level duration.");
                    yield return until(() => !enemy.bIsStun, "Natural upgraded Blizzard stun expiry");
                    require(Time.time - castTime <= expectedStun + 0.8f, "Blizzard stun exceeded its authored duration.");
                    mCurrent.observations.Add("Measured stun=" + (Time.time - castTime) + "; expected=" + expectedStun);
                    break;
                case "Healing":
                    require(Mathf.Abs(ally.stat.Hp - allyHp - source.damage * (1f + tier * 0.1f)) < 1f, "Actual healing omitted the authored level multiplier.");
                    break;
                case "GoldyBlessing":
                    round.Roster.Gold = 0;
                    round.IsStageStopped = false;
                    float incomeStart = Time.time;
                    yield return new WaitForSeconds(10f);
                    float elapsed = Time.time - incomeStart;
                    float rate = 2f * (1f + Defined.ADD_GOLD_SPEED_VALUE * LunaDataTable.Instance.playerData.GoldSpeedLevel + (18f + tier * 3f) / 100f);
                    require(Mathf.Abs(round.Roster.Gold - rate * elapsed) <= 1.5f, "Actual gold income did not preserve the18% base plus3 percentage points per milestone.");
                    round.IsStageStopped = true;
                    mCurrent.observations.Add("Actual gold=" + round.Roster.Gold + "; elapsed=" + elapsed + "; expected rate=" + rate);
                    break;
                case "LoneBleesing":
                    require(Mathf.Abs(ally.coefficient.Armour - armour - (1f + tier * 0.05f)) < 0.0001f, "Lone armour milestone was not applied exactly once.");
                    yield return new WaitForSeconds(10.3f);
                    require(Mathf.Abs(ally.coefficient.Armour - armour) < 0.0001f, "Lone upgraded armour did not restore after natural expiry.");
                    break;
                case "WaterDropBarrier":
                    player.stat.Armour = player.stat.AttackAvoidance = player.stat.SkillAvoidance = 0f;
                    float hp = player.stat.Hp;
                    player.AttackRecursive(enemy.gameObject, 100f);
                    require(Mathf.Abs(hp - player.stat.Hp - (50f - tier * 10f)) < 0.05f, "Water barrier did not reduce actual incoming damage at this level.");
                    yield return new WaitForSeconds(5.3f);
                    hp = player.stat.Hp;
                    player.AttackRecursive(enemy.gameObject, 100f);
                    require(Mathf.Abs(hp - player.stat.Hp - 100f) < 0.05f, "Water barrier retained upgraded mitigation after expiry.");
                    break;
                case "AngerArmy":
                    require(ally.IsBerserk && Mathf.Abs(ally.coefficient.AttackSpeed - attackSpeed - (0.5f + tier * 0.1f)) < 0.0001f &&
                        Mathf.Abs(ally.coefficient.MoveSpeed - movement - (1f + tier * 0.1f)) < 0.0001f, "Anger Army omitted the authored additions to its existing berserk stats.");
                    yield return new WaitForSeconds(3.3f);
                    require(!ally.IsBerserk && Mathf.Abs(ally.coefficient.AttackSpeed - attackSpeed) < 0.0001f && Mathf.Abs(ally.coefficient.MoveSpeed - movement) < 0.0001f, "Upgraded berserk left coefficient residue.");
                    break;
                case "SerenBlessing":
                    require(Mathf.Abs(ally.stat.AttackAvoidance - (25f + tier * 5f)) < 0.0001f && Mathf.Abs(ally.stat.SkillAvoidance - (25f + tier * 5f)) < 0.0001f && Mathf.Abs(ally.stat.DebuffAvoidance - (25f + tier * 5f)) < 0.0001f, "Seren omitted an authored resistance milestone/channel.");
                    yield return new WaitForSeconds(10.3f);
                    require(Mathf.Abs(ally.stat.AttackAvoidance) < 0.0001f && Mathf.Abs(ally.stat.SkillAvoidance) < 0.0001f && Mathf.Abs(ally.stat.DebuffAvoidance) < 0.0001f, "Seren level resistance did not restore after natural expiry.");
                    break;
                case "BeleifWave":
                    require(Mathf.Abs(ally.coefficient.AttackDamage - attack - (0.15f + tier * 0.03f)) < 0.0001f, "Belief omitted its authored attack milestone.");
                    yield return new WaitForSeconds(5.3f);
                    require(Mathf.Abs(ally.coefficient.AttackDamage - attack) < 0.0001f, "Belief upgraded attack did not restore after expiry.");
                    break;
                case "Dwarf":
                case "KingSlime":
                case "SkeletonArcher":
                case "DemiGod":
                    int expectedCount = name == "DemiGod" ? 2 : 1;
                    yield return until(() => UnitLogic.ActiveUnits.Count(unit => unit.Data.OwnerID == player.ID && unit.Data.RoundID == round.RoundID) == expectedCount, "Actual owned boundary summons");
                    UnitLogic[] children = UnitLogic.ActiveUnits.Where(unit => unit.Data.OwnerID == player.ID && unit.Data.RoundID == round.RoundID).ToArray();
                    owned = children.Select(unit => unit.ID).ToArray();
                    foreach (UnitLogic child in children)
                    {
                        holdAutomaticActions(child);
                        float multiplier = name == "DemiGod" ? 1f : 1f + tier * 0.1f;
                        require(Mathf.Abs(child.HealthBarHpPoint - (child.objectData.Hp + (child.Level - 1) * child.objectData.LevelUpHpPoint) * multiplier) < 0.5f, "Summoned actual HP did not consume its pre-show level multiplier.");
                        if (name == "KingSlime" || name == "SkeletonArcher")
                        {
                            require(Mathf.Abs(child.stat.AttackDamage - (child.objectData.AttackDamage + (child.Level - 1) * child.objectData.LevelUpAttPoint) * multiplier) < 0.05f &&
                                Mathf.Abs(child.stat.Armour - (child.objectData.Armour + (child.Level - 1) * child.objectData.LevelUpArmourPoint) * multiplier) < 0.05f, "Summoned actual attack/armour omitted the level multiplier.");
                            require(Mathf.Abs(child.Data.AttackMultiplier - multiplier) < 0.0001f && Mathf.Abs(child.Data.ArmourMultiplier - multiplier) < 0.0001f, "Zero-valued authored stats lost their typed level multiplier.");
                        }
                    }
                    if (name == "Dwarf")
                    {
                        UnitLogic dwarf = children.Single();
                        require(Mathf.Approximately(dwarf.Data.TauntRadius, 2f), "Dwarf focus was not configured before native Show.");
                        enemy.transform.position = dwarf.transform.position + Vector3.right * 0.8f;
                        player.transform.position = enemy.transform.position - Vector3.right * 0.1f;
                        enemy.AttackTarget = player.gameObject;
                        yield return until(() => enemy.AttackTarget == dwarf.gameObject, "Dwarf actual focus overrides the closer current player target");
                    }
                    if (name == "DemiGod")
                    {
                        float lifetime = 5f + tier * 5f;
                        foreach (UnitLogic child in children)
                        {
                            float swordFactor = player.Abilities.Loadout.Equipment.Where(gear => gear.name == "LunaEquipmentSkullSword").Aggregate(1f, (value, gear) => value * (1f + gear.coefficient / 100f));
                            require(swordFactor > 1f && Mathf.Abs(child.Data.BaseAttackDamageOverride.Value - 321f / swordFactor) < 0.05f && Mathf.Approximately(child.Data.Lifetime, lifetime), "Demi clone failed to snapshot owner attack without double-counting SkullSword, or omitted its authored lifetime.");
                        }
                        yield return until(() => children.All(child => Mathf.Abs(child.stat.AttackDamage - 481.5f) < 0.05f), "Demi clones receive SkullSword once through ordinary party equipment");
                        UnitLogic clone = children[0];
                        mCurrent.observations.Add("Tower FSMs held before cooldown; no old tower projectile remained. Native turret powers: " +
                            string.Join(", ", UnitLogic.ActiveUnits.Where(unit => unit.Data != null && unit.Data.RoundID == round.RoundID)
                                .OfType<TowerLogic>().Select(tower => ((TowerData)tower.Data).Turret + "=" + ((TowerData)tower.Data).TurretDamage)));
                        enemy.transform.position = clone.transform.position + Vector3.right * 0.5f;
                        clone.AttackTarget = enemy.gameObject;
                        float ghostTargetHp = enemy.stat.Hp;
                        clone.BeginAttack();
                        yield return until(() => enemy.stat.Hp < ghostTargetHp, "Demi clone actual native attack event");
                        require(Mathf.Abs(ghostTargetHp - enemy.stat.Hp - 481.5f) < 1f, "Demi clone actual attack double-counted SkullSword or remained a zero-damage visual: " + (ghostTargetHp - enemy.stat.Hp));
                        yield return until(() => owned.All(id => LunaSpawn.FindOrNull<UnitLogic>(id) == null), "Demi upgraded natural lifetime", lifetime / 8f + 5f);
                        require(Time.time - castTime >= lifetime - 0.8f && Time.time - castTime <= lifetime + 2f, "Demi clone expired outside its authored level lifetime: " + (Time.time - castTime));
                        mCurrent.observations.Add("Both clones had the exact attack stat; one dealt native damage, and both retired after " + (Time.time - castTime) + " game seconds; expected lifetime=" + lifetime);
                    }
                    break;
                default:
                    break;
            }
            mCurrent.observations.Add("Captured level=" + level + "; authored milestone tier=" + tier + "; actual mana paid=" + cost);
            endCase("Real native ability activation at an authored level boundary produced its quantitative outcome and, where temporary, restored/retired naturally.");
        }
        finally
        {
            round.IsStageStopped = true;
            foreach (int id in fixtures.Concat(owned))
            {
                LunaSpawn.Cancel(id);
            }
            // Gold income intentionally runs the real round for ten seconds.
            // Retire any resulting enemy wave before the next independent skill.
            foreach (UnitLogic unit in UnitLogic.ActiveUnits.Where(unit => unit.Data != null && unit.Data.RoundID == round.RoundID && unit.UnitSide == EUnitSide.Enemy && unit.hitPriority != EHitPriority.TOWER).ToArray())
            {
                unit.SafeHide();
            }

            if (player.Data != null)
            {
                player.stat.AttackDamage = oldPlayerAttack;
                player.transform.position = oldPlayerPosition;
            }
        }
        yield return until(() => LunaSpawn.PendingCount == 0, "Boundary fixture native requests settled");
        assertEntityDataOwnershipBalance("Skill boundary cleanup");
    }
}
#endif
