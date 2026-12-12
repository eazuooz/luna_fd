#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Linq;
using GameFramework;
using Luna.Gameplay;
using UnityEngine;

public sealed partial class LunaNativeValidation
{
    // Explicit boundary oracles: these arrays do not call the production tier calculation.
    private static readonly int[] SNAPSHOT_LEVELS = { 4, 5, 9, 10, 14, 15, 19, 20 };
    private static readonly int[] SNAPSHOT_TIERS = { 0, 1, 1, 2, 2, 3, 3, 4 };
    private static readonly float[] SNAPSHOT_GROWTH = { 1f, 1.1f, 1.1f, 1.2f, 1.2f, 1.3f, 1.3f, 1.4f };
    private static readonly float[] SNAPSHOT_STUN_ADDED = { 0f, 0.5f, 0.5f, 1f, 1f, 1.5f, 1.5f, 2f };
    private static readonly float[] SNAPSHOT_DURATION_ADDED = { 0f, 5f, 5f, 10f, 10f, 15f, 15f, 20f };
    private static readonly float[] SNAPSHOT_ARMOUR = { 1f, 1.05f, 1.05f, 1.1f, 1.1f, 1.15f, 1.15f, 1.2f };
    private static readonly float[] SNAPSHOT_REDUCTION = { 0.5f, 0.6f, 0.6f, 0.7f, 0.7f, 0.8f, 0.8f, 0.9f };
    private static readonly float[] SNAPSHOT_BERSERK = { 0f, 0.1f, 0.1f, 0.2f, 0.2f, 0.3f, 0.3f, 0.4f };
    private static readonly float[] SNAPSHOT_AVOIDANCE = { 25f, 30f, 30f, 35f, 35f, 40f, 40f, 45f };
    private static readonly float[] SNAPSHOT_ATTACK = { 0.15f, 0.18f, 0.18f, 0.21f, 0.21f, 0.24f, 0.24f, 0.27f };
    private static readonly float[] SNAPSHOT_GOLD = { 6f, 7f, 7f, 8f, 8f, 9f, 9f, 10f };

    private static void checkSkillLevelSnapshot(PlayerSkillSnapshot value, SkillData source, LunaSkillBalanceRow row, int level, int boundary)
    {
        float getBaseValue(string field) => (float)row.GetValue(field);
        void equal(float actual, float expected, string field) => require(Mathf.Abs(actual - expected) < 0.0002f,
            source.name + " level " + level + " " + field + ": expected " + expected + ", actual " + actual);
        string name = source.name;
        require(value.name == name && value.level == level && value.UpgradeTier == SNAPSHOT_TIERS[boundary], "Captured skill level/tier differs from its boundary oracle: " + name);
        require(value.effectPrefab == source.effectPrefab && value.skillImage == source.skillImage, "Skill growth changed an art reference: " + name);
        require(value.mana == (int)row.GetValue("mana") && value.maxSummonCount == (int)row.GetValue("maxSummonCount") && value.bAbleSkill == (bool)row.GetValue("ableSkill"), "Skill growth changed base cost/availability/summon limit: " + name);
        equal(value.damage, getBaseValue("damage") * (name == "FireBall" || name == "Healing" ? SNAPSHOT_GROWTH[boundary] : 1f), "damage");
        equal(value.range, getBaseValue("range") * (name == "FireBall" || name == "Thunder" ? SNAPSHOT_GROWTH[boundary] : 1f), "range");
        equal(value.stunTime, name == "Blizzard" ? (getBaseValue("stunTime") > 0f ? getBaseValue("stunTime") : 2f) + SNAPSHOT_STUN_ADDED[boundary] : getBaseValue("stunTime"), "stunTime");
        equal(value.burfTime, name == "DemiGod" ? (getBaseValue("burfTime") > 0f ? getBaseValue("burfTime") : 5f) + SNAPSHOT_DURATION_ADDED[boundary] : getBaseValue("burfTime"), "burfTime");
        equal(value.coolTime, getBaseValue("coolTime"), "coolTime");
        equal(value.probablity, getBaseValue("probablity"), "probablity");
        equal(value.multipleSkillDamageBuff, getBaseValue("multipleSkillDamageBuff"), "multipleSkillDamageBuff");
        equal(value.multipleSkillResistanceBuff, getBaseValue("multipleSkillResistanceBuff"), "multipleSkillResistanceBuff");
        equal(value.coefficient, getBaseValue("coefficient"), "coefficient");
        equal(value.ArmourBonus, name == "LoneBleesing" ? SNAPSHOT_ARMOUR[boundary] : 1f, "ArmourBonus");
        equal(value.DamageReduction, name == "WaterDropBarrier" ? SNAPSHOT_REDUCTION[boundary] : 0.5f, "DamageReduction");
        equal(value.BerserkStatBonus, name == "AngerArmy" ? SNAPSHOT_BERSERK[boundary] : 0f, "BerserkStatBonus");
        equal(value.AvoidanceBonus, name == "SerenBlessing" ? SNAPSHOT_AVOIDANCE[boundary] : 25f, "AvoidanceBonus");
        equal(value.AttackBonus, name == "BeleifWave" ? SNAPSHOT_ATTACK[boundary] : 0.15f, "AttackBonus");
        bool bThreeStats = name == "KingSlime" || name == "SkeletonArcher";
        equal(value.SummonHealthMultiplier, bThreeStats || name == "Dwarf" ? SNAPSHOT_GROWTH[boundary] : 1f, "SummonHealthMultiplier");
        equal(value.SummonAttackMultiplier, bThreeStats ? SNAPSHOT_GROWTH[boundary] : 1f, "SummonAttackMultiplier");
        equal(value.SummonArmourMultiplier, bThreeStats ? SNAPSHOT_GROWTH[boundary] : 1f, "SummonArmourMultiplier");
        equal(value.GoldBonus, name == "GoldyBlessing" ? SNAPSHOT_GOLD[boundary] : 0f, "GoldBonus");
    }

    private IEnumerator skillLevelSnapshotContracts()
    {
        yield return ensureFixtureLobby();
        LunaDataTable table = LunaDataTable.Instance;
        System.Collections.Generic.Dictionary<string, SkillData> sources = Resources.LoadAll<SkillData>("ScriptableObjects/LunaSkills").ToDictionary(source => source.name);
        System.Collections.Generic.Dictionary<string, LunaSkillBalanceRow> rows = sources.ToDictionary(pair => pair.Key, pair => LunaSkillBalance.GetRow(pair.Value));
        System.Collections.Generic.Dictionary<string, int> originalLevels = table.skiiTable.ToDictionary(pair => pair.Key, pair => pair.Value.level);
        System.Collections.Generic.Dictionary<string, string> runtimeJson = table.skiiTable.ToDictionary(pair => pair.Key, pair => JsonUtility.ToJson(pair.Value));
        System.Collections.Generic.Dictionary<string, string> sourceJson = sources.ToDictionary(pair => pair.Key, pair => JsonUtility.ToJson(pair.Value));
        System.Collections.Generic.List<string> oldSkills = table.playerData.equippedSkill.ToList();
        PlayerData.ELunaSkin oldSkin = table.playerData.SkinType;
        string csv = Resources.Load<TextAsset>(LunaSkillBalance.RESOURCE_NAME).text;
        UnitView view = LunaSession.Current.Players[(int)PlayerData.ELunaSkin.Basic].GetComponent<UnitView>();
        try
        {
            table.playerData.SkinType = PlayerData.ELunaSkin.Basic;
            for (int boundary = 0; boundary < SNAPSHOT_LEVELS.Length; boundary++)
            {
                int level = SNAPSHOT_LEVELS[boundary];
                if (!includes("skill-levels", "snapshot-boundary/level" + level))
                {
                    continue;
                }

                beginCase("skill-levels", "snapshot-boundary/level" + level);
                require(PLAYER_SKILL_NAMES.Length == 14 && sources.Count == 32, "Skill boundary fixture coverage changed.");
                foreach (System.Collections.Generic.KeyValuePair<string, SkillData> pair in table.skiiTable)
                {
                    pair.Value.level = level;
                    string before = JsonUtility.ToJson(pair.Value);
                    checkSkillLevelSnapshot(new PlayerSkillSnapshot(pair.Value), sources[pair.Key], rows[pair.Key], level, boundary);
                    require(JsonUtility.ToJson(pair.Value) == before, "Snapshot construction modified its runtime source: " + pair.Key);
                    foreach (string field in LunaSkillBalanceRow.BALANCE_FIELDS)
                    {
                        require(Equals(typeof(SkillData).GetField(field).GetValue(pair.Value), rows[pair.Key].GetValue(field)), "Skill growth modified a CSV base field: " + pair.Key + "." + field);
                    }
                }
                // Use the real typed request factory, in legal three-slot loadout batches.
                for (int start = 0; start < PLAYER_SKILL_NAMES.Length; start += 3)
                {
                    string[] names = PLAYER_SKILL_NAMES.Skip(start).Take(3).ToArray();
                    table.playerData.equippedSkill = names.ToList();
                    foreach (string name in names)
                    {
                        table.skiiTable[name].level = level;
                    }

                    UnitData request = UnitData.CreateFrom(view, Vector3.zero);
                    try
                    {
                        require(request.PlayerLoadout != null && request.PlayerLoadout.Skills.Count == names.Length, "Typed player request did not capture its complete loadout.");
                        foreach (string name in names)
                        {
                            table.skiiTable[name].level = 25;
                        }

                        foreach (PlayerSkillSnapshot snapshot in request.PlayerLoadout.Skills)
                        {
                            checkSkillLevelSnapshot(snapshot, sources[snapshot.name], rows[snapshot.name], level, boundary);
                        }
                    }
                    finally
                    {
                        ReferencePool.Release(request);
                        foreach (string name in names)
                        {
                            table.skiiTable[name].level = level;
                        }
                    }
                }
                if (level == 20)
                {
                    foreach (int cappedLevel in new[] { 24, 25 })
                    {
                        foreach (string name in PLAYER_SKILL_NAMES)
                        {
                            table.skiiTable[name].level = cappedLevel;
                            checkSkillLevelSnapshot(new PlayerSkillSnapshot(table.skiiTable[name]), sources[name], rows[name], cappedLevel, boundary);
                        }
                    }
                }

                foreach (System.Collections.Generic.KeyValuePair<string, int> pair in originalLevels)
                {
                    table.skiiTable[pair.Key].level = pair.Value;
                }

                require(Resources.Load<TextAsset>(LunaSkillBalance.RESOURCE_NAME).text == csv &&
                    sources.All(pair => JsonUtility.ToJson(pair.Value) == sourceJson[pair.Key]) &&
                    table.skiiTable.All(pair => JsonUtility.ToJson(pair.Value) == runtimeJson[pair.Key]), "Boundary capture changed base CSV, art SO, or restored runtime data.");
                mCurrent.observations.Add("14 skill +18 equipment snapshots; expected milestone tier=" + SNAPSHOT_TIERS[boundary] + "; five pre-Show request batches retained their captured level after global level25 changes." +
                    (level == 20 ? " Levels24/25 also retained exactly the level20 effective cap." : ""));
                endCase("Explicit boundary scalar/policy oracles matched all skills; gear base values, art references and CSV stayed unchanged; typed request snapshots survived later progression changes.");
            }
        }
        finally
        {
            foreach (System.Collections.Generic.KeyValuePair<string, int> pair in originalLevels)
            {
                table.skiiTable[pair.Key].level = pair.Value;
            }

            table.playerData.equippedSkill = oldSkills;
            table.playerData.SkinType = oldSkin;
        }
    }
}
#endif
