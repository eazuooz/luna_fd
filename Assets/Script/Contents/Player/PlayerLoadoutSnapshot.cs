using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Luna.Gameplay
{
    /// <summary>Immutable ability values captured before the asynchronous player show request.</summary>
    public sealed class PlayerSkillSnapshot
    {
        public readonly string name;
        public readonly GameObject effectPrefab;
        public readonly Sprite skillImage;
        public readonly int level;
        public readonly int mana;
        public readonly int maxSummonCount;
        public readonly float damage;
        public readonly float range;
        public readonly float coolTime;
        public readonly float stunTime;
        public readonly float burfTime;
        public readonly float probablity;
        public readonly float multipleSkillDamageBuff;
        public readonly float multipleSkillResistanceBuff;
        public readonly float coefficient;
        public readonly bool bAbleSkill;
        public readonly int UpgradeTier;
        public readonly float ArmourBonus;
        public readonly float DamageReduction;
        public readonly float BerserkStatBonus;
        public readonly float AvoidanceBonus;
        public readonly float AttackBonus;
        public readonly float SummonHealthMultiplier;
        public readonly float SummonAttackMultiplier;
        public readonly float SummonArmourMultiplier;
        public readonly float GoldBonus;

        internal PlayerSkillSnapshot(SkillData source, int equipmentAttackBonusPoints = 0)
        {
            name = source.name;
            effectPrefab = source.effectPrefab;
            skillImage = source.skillImage;
            level = source.level;
            mana = source.mana;
            maxSummonCount = source.maxSummonCount;
            damage = source.damage;
            range = source.range;
            coolTime = source.coolTime;
            stunTime = source.stunTime;
            burfTime = source.burfTime;
            probablity = source.probablity;
            multipleSkillDamageBuff = source.multipleSkillDamageBuff;
            multipleSkillResistanceBuff = source.multipleSkillResistanceBuff;
            coefficient = source.coefficient + equipmentAttackBonusPoints;
            bAbleSkill = source.ableSkill;
            // Only the four authored milestones grant growth. CSV rows remain the
            // immutable base; the player's request captures the effective values.
            UpgradeTier = Mathf.Clamp(level / 5, 0, 4);
            ArmourBonus = 1f;
            DamageReduction = 0.5f;
            AvoidanceBonus = 25f;
            AttackBonus = 0.15f;
            SummonHealthMultiplier = SummonAttackMultiplier = SummonArmourMultiplier = 1f;
            switch (name)
            {
                case "FireBall":
                    damage *= 1f + UpgradeTier * 0.1f;
                    range *= 1f + UpgradeTier * 0.1f;
                    break;
                case "Blizzard":
                    stunTime = (stunTime > 0f ? stunTime : 2f) + UpgradeTier * 0.5f;
                    break;
                case "Healing":
                    damage *= 1f + UpgradeTier * 0.1f;
                    break;
                case "Thunder":
                    range *= 1f + UpgradeTier * 0.1f;
                    break;
                // Roster gold upgrades are worth three percentage points each.
                // Retain the previous eighteen-point base and grant three per tier.
                case "GoldyBlessing":
                    GoldBonus = 6f + UpgradeTier;
                    break;
                case "LoneBleesing":
                    ArmourBonus += UpgradeTier * 0.05f;
                    break;
                case "WaterDropBarrier":
                    DamageReduction += UpgradeTier * 0.1f;
                    break;
                case "Dwarf":
                    SummonHealthMultiplier += UpgradeTier * 0.1f;
                    break;
                case "AngerArmy":
                    BerserkStatBonus = UpgradeTier * 0.1f;
                    break;
                case "DemiGod":
                    burfTime = (burfTime > 0f ? burfTime : 5f) + UpgradeTier * 5f;
                    break;
                case "SerenBlessing":
                    AvoidanceBonus += UpgradeTier * 5f;
                    break;
                case "BeleifWave":
                    AttackBonus += UpgradeTier * 0.03f;
                    break;
                case "KingSlime":
                case "SkeletonArcher":
                    SummonHealthMultiplier = SummonAttackMultiplier = SummonArmourMultiplier = 1f + UpgradeTier * 0.1f;
                    break;
                default:
                    break;
            }
        }
    }

    public sealed class PlayerLoadoutSnapshot
    {
        public IReadOnlyList<PlayerSkillSnapshot> Skills
        {
            get;
        }
        public IReadOnlyList<PlayerSkillSnapshot> Equipment
        {
            get;
        }

        private PlayerLoadoutSnapshot(PlayerSkillSnapshot[] skills, PlayerSkillSnapshot[] equipment)
        {
            Skills = Array.AsReadOnly(skills);
            Equipment = Array.AsReadOnly(equipment);
        }

        public static PlayerLoadoutSnapshot Capture()
        {
            LunaDataTable table = LunaDataTable.Instance;
            PlayerSkillSnapshot[] skills = table.playerData.equippedSkill.Select(key =>
            {
                SkillData skill;
                if (!table.skiiTable.TryGetValue(key, out skill) || skill == null)
                {
                    throw new InvalidOperationException("Player loadout skill is missing: " + key);
                }

                return new PlayerSkillSnapshot(skill);
            }).ToArray();
            EquipDesignItemData design = table.GetCurrentEquipDesignItemData();
            LunaEquipmentEnhancementRow enhancement = design == null ? null : LunaEquipmentEnhancements.Find(design.itemNumber);
            PlayerSkillSnapshot[] equipment = design == null ? Array.Empty<PlayerSkillSnapshot>() :
                design.equipSkills.Where(source => source != null).Select(source =>
                {
                    SkillData skill;
                    if (!table.skiiTable.TryGetValue(source.name, out skill) || skill == null)
                    {
                        throw new InvalidOperationException("Player equipment skill is missing: " + source.name);
                    }

                    int attackBonus = enhancement != null && design.EnhancementRank >= enhancement.Rank && skill.name == enhancement.EquipmentSkill
                        ? enhancement.PartyAttackBonusPoints : 0;
                    return new PlayerSkillSnapshot(skill, attackBonus);
                }).ToArray();
            return new PlayerLoadoutSnapshot(skills, equipment);
        }
    }
}
