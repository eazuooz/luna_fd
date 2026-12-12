using System;
using System.Collections.Generic;
using System.Linq;
using Spine.Unity;
using UnityEngine;

namespace Luna.Gameplay
{
    /// <summary>Per-player gameplay abilities. The native player ticks and disposes this object; UI only submits requests.</summary>
    public sealed class PlayerAbilityController : IDisposable
    {
        private sealed class TimedSkill
        {
            public PlayerSkillSnapshot Skill; public float Remaining;
        }
        private sealed class ThunderHit
        {
            public int TargetID; public PlayerSkillSnapshot Skill; public float Remaining;
        }
        private sealed class AppliedGear
        {
            public int UnitID;
            public float AttackFactor = 1f;
            public float SpeedFactor = 1f;
            public float SkillFactor = 1f;
            public float ResistanceAdded;
            public float PreviousArmourPercent;
            public float PreviousAttackPercent;
            public bool bArmourChanged;
            public bool bAttackChanged;
        }
        private readonly PlayerLogic mOwner;
        private readonly Dictionary<string, float> mCooldowns = new Dictionary<string, float>();
        private readonly Dictionary<string, PlayerSkillSnapshot> mEquippedSkills = new Dictionary<string, PlayerSkillSnapshot>();
        public PlayerLoadoutSnapshot Loadout
        {
            get;
        }
        private readonly List<PlayerSkillSnapshot> mEquipment = new List<PlayerSkillSnapshot>();
        private readonly List<TimedSkill> mTimers = new List<TimedSkill>();
        private readonly List<ThunderHit> mThunderHits = new List<ThunderHit>();
        private readonly Dictionary<int, string> mSummons = new Dictionary<int, string>();
        private readonly HashSet<int> mPendingSummons = new HashSet<int>();
        private readonly Dictionary<int, AppliedGear> mGearRecipients = new Dictionary<int, AppliedGear>();
        private PlayerSkillSnapshot mDragonSword;
        private bool mbDisposed;
        public float IncomeMultiplier { get; private set; } = 1f;
        public float GoldBonus
        {
            get; private set;
        }
        private bool CanAct => !mbDisposed && mOwner != null && mOwner.Data != null && mOwner.IsAvailable && !mOwner.IsHiding && mOwner.stat.Hp > 0f && !mOwner.unitState.bIsDeath && !mOwner.unitState.bIsLobbyMove;

        public PlayerAbilityController(PlayerLogic owner)
        {
            this.mOwner = owner;
            Loadout = (((owner.Data.PlayerLoadout) is { } coalescedValue1) ? (PlayerLoadoutSnapshot)coalescedValue1 : throw new InvalidOperationException("Player request has no captured loadout."));
            foreach (PlayerSkillSnapshot skill in Loadout.Skills)
            {
                // The opening life gets a short preparation period. Later uses and
                // combat respawns retain the authored cooldown.
                mCooldowns[skill.name] = Mathf.Max(0f, owner.Data.InitialMode == EUnitSpawnMode.Staged
                    ? Mathf.Min(8f, skill.coolTime) : skill.coolTime);
                mEquippedSkills[skill.name] = skill;
            }
            mEquipment.AddRange(Loadout.Equipment);
            foreach (PlayerSkillSnapshot skill in mEquipment)
            {
                switch (skill.name)
                {
                    case "LunaEquipmentRichSword":
                        IncomeMultiplier *= 1.1f;
                        break;
                    case "LunaEquipmentRichShield":
                    case "LunaEquipmentRichRing":
                        IncomeMultiplier *= 1.15f;
                        break;
                    case "LunaEquipmentDragonSword":
                        mDragonSword = skill;
                        break;
                    case "LunaEquipmentWoodRing":
                    case "LunaEquipmentSkullShield":
                    case "LunaEquipmentSkullRing":
                    case "LunaEquipmentDragonRing":
                    case "LunaEquipmentLeneSword":
                    case "LunaEquipmentSlimeSword":
                        {
                            var timedSkill = new TimedSkill();
                            timedSkill.Skill = skill;
                            timedSkill.Remaining = Mathf.Max(0.1f, skill.coolTime);
                            mTimers.Add(timedSkill);
                            break;
                        }
                    case "LunaEquipmentSlimeRing":
                        {
                            var timedSkill = new TimedSkill();
                            timedSkill.Skill = skill;
                            timedSkill.Remaining = 0f;
                            mTimers.Add(timedSkill);
                            break;
                        }
                    default:
                        break;
                }
            }
            applyEquipmentToNewUnits();
        }

        private PlayerSkillSnapshot equipped(string key)
        {
            PlayerSkillSnapshot skill;
            return key != null && mEquippedSkills.TryGetValue(key, out skill) ? skill : null;
        }
        public float Remaining(SkillData data) => Remaining(data != null ? equipped(data.name) : null);
        public bool Ready(SkillData data) => Ready(data != null ? equipped(data.name) : null);
        public bool TryUse(SkillData data, Vector3? targetPosition = null) => TryUse(data != null ? equipped(data.name) : null, targetPosition);
        public float Remaining(PlayerSkillSnapshot data)
        {
            float value;
            return data != null && mCooldowns.TryGetValue(data.name, out value) ? Mathf.Max(0f, value) : 0f;
        }
        public bool Ready(PlayerSkillSnapshot data)
        {
            PlayerSkillSnapshot captured = data != null ? equipped(data.name) : null;
            return CanAct && captured != null && captured.bAbleSkill && Remaining(captured) <= 0f;
        }

        public bool TryUse(PlayerSkillSnapshot data, Vector3? targetPosition = null)
        {
            data = data != null ? equipped(data.name) : null;
            if (!Ready(data) || (data.name == "Thunder" && !targetPosition.HasValue))
            {
                return false;
            }

            LunaGame round = LunaScenes.CurrentGame;
            if (round == null || !round.IsActive || round.IsStageStopped || round.RoundID != mOwner.Data.RoundID ||
                round.PlayerEntityID != mOwner.ID || round.Roster == null || data.mana < 0 || round.Roster.Mana < data.mana)
            {
                return false;
            }

            if (targetPosition.HasValue && (!float.IsFinite(targetPosition.Value.x) || !float.IsFinite(targetPosition.Value.y) || !float.IsFinite(targetPosition.Value.z)))
            {
                return false;
            }

            bool bUsed = execute(data, targetPosition);
            if (bUsed)
            {
                // Execute and this deduction are one synchronous request. Target selection and UI lifetime never own payment.
                round.Roster.Mana -= data.mana;
                mCooldowns[data.name] = Mathf.Max(0f, data.coolTime);
                round.RecordSkillUse(data.name);
            }
            return bUsed;
        }

        public void Tick(float elapsed)
        {
            if (!CanAct)
            {
                return;
            }

            foreach (string key in mCooldowns.Keys.ToArray())
            {
                mCooldowns[key] = Mathf.Max(0f, mCooldowns[key] - elapsed);
            }

            applyEquipmentToNewUnits();
            for (int i = mThunderHits.Count - 1; i >= 0; i--)
            {
                ThunderHit hit = mThunderHits[i];
                hit.Remaining -= elapsed;
                if (hit.Remaining > 0f)
                {
                    continue;
                }

                mThunderHits.RemoveAt(i);
                UnitLogic target = UnitLogic.FindOrNull(hit.TargetID);
                if (!living(target) || target.UnitSide == mOwner.UnitSide)
                {
                    continue;
                }

                effect(hit.Skill.effectPrefab, target);
                target.AttackRecursive(mOwner.gameObject, skillDamage(hit.Skill), false, true);
                target.TakeStun(hit.Skill.stunTime);
            }
            foreach (TimedSkill timer in mTimers.ToArray())
            {
                timer.Remaining -= elapsed;
                if (timer.Remaining > 0f)
                {
                    continue;
                }

                executePeriodic(timer.Skill);
                if (timer.Skill.name == "LunaEquipmentSlimeRing")
                {
                    mTimers.Remove(timer);
                }
                else
                {
                    timer.Remaining = Mathf.Max(0.1f, timer.Skill.coolTime);
                }
            }
            foreach (int id in mSummons.Keys.ToArray())
            {
                if (!mPendingSummons.Contains(id) && LunaSpawn.FindOrNull<UnitLogic>(id) == null)
                {
                    mSummons.Remove(id);
                }
            }

            foreach (int id in mGearRecipients.Keys.ToArray())
            {
                if (UnitLogic.FindOrNull(id) == null)
                {
                    mGearRecipients.Remove(id);
                }
            }
        }

        private float skillDamage(PlayerSkillSnapshot data) => Mathf.Max(0f, data.damage * mOwner.coefficient.SkillPoint);
        private static bool living(UnitLogic unit) => unit != null && unit.Data != null && unit.IsAvailable && !unit.IsHiding && unit.stat.Hp > 0f && !unit.unitState.bIsDeath;
        private UnitLogic[] allies(bool bTowers = false) => UnitLogic.ActiveUnits.Where(unit => living(unit) && unit.Data.RoundID == mOwner.Data.RoundID &&
            (unit == mOwner || LunaCombat.IsInCombat(unit)) && unit.UnitSide == mOwner.UnitSide && (bTowers || unit.hitPriority != EHitPriority.TOWER)).ToArray();
        private UnitLogic[] enemies(bool bTowers = false) => UnitLogic.ActiveUnits.Where(unit => LunaCombat.IsInCombat(unit) && unit.Data.RoundID == mOwner.Data.RoundID &&
            unit.UnitSide != mOwner.UnitSide && (bTowers || unit.hitPriority != EHitPriority.TOWER)).ToArray();
        private void effect(GameObject prefab, UnitLogic target)
        {
            if (prefab != null)
            {
                LunaSpawn.Show<EffectLogic>(prefab, EffectData.Create(target.transform.position, target.ID, true, mOwner.Data.RoundID));
            }
        }

        private bool execute(PlayerSkillSnapshot data, Vector3? targetPosition)
        {
            switch (data.name)
            {
                case "FireBall":
                    FireBall(data);
                    return true;
                case "Blizzard":
                    effect(data.effectPrefab, mOwner);
                    foreach (UnitLogic target in enemies().Where(unit => unit.transform.position.x >= mOwner.transform.position.x && Vector3.Distance(unit.transform.position, mOwner.transform.position) <= data.range))
                    {
                        target.AttackRecursive(mOwner.gameObject, skillDamage(data), false, true);
                        target.TakeStun(data.stunTime > 0f ? data.stunTime : 2f);
                    }
                    return true;
                case "Healing":
                    foreach (UnitLogic target in allies().Where(unit => Vector3.Distance(unit.transform.position, mOwner.transform.position) <= data.range))
                    {
                        effect(data.effectPrefab, target);
                        target.Heal(data.damage);
                    }
                    return true;
                case "Thunder":
                    int index = 0;
                    foreach (UnitLogic target in enemies(true).Where(unit => Vector3.Distance(unit.transform.position, targetPosition.Value) <= data.range))
                    {
                        var thunderHit = new ThunderHit();
                        thunderHit.TargetID = target.ID;
                        thunderHit.Skill = data;
                        thunderHit.Remaining = 0.45f * index++;
                        mThunderHits.Add(thunderHit);
                    }

                    return true;
                case "GoldyBlessing":
                    GoldBonus = data.GoldBonus;
                    return true;
                case "LoneBleesing":
                    foreach (UnitLogic target in allies(true))
                    {
                        target.TakeLoneBlessingMode(duration(data, 10f), data.ArmourBonus);
                    }
                    return true;
                case "WaterDropBarrier":
                    mOwner.TakePochiBarrier_ForPlayer(duration(data, 5f), data.DamageReduction);
                    return true;
                case "Dwarf":
                    return summon(data, 1);
                case "AngerArmy":
                    foreach (UnitLogic target in allies().Where(unit => unit.hitPriority == EHitPriority.NORMAL))
                    {
                        target.TakeBerserkMode(duration(data, 3f), data.BerserkStatBonus);
                    }
                    return true;
                case "DemiGod":
                    return summon(data, 2, duration(data, 5f), true);
                case "SerenBlessing":
                    foreach (UnitLogic target in allies(true))
                    {
                        target.TakeSerenBlessingMode(duration(data, 10f), data.AvoidanceBonus);
                    }
                    return true;
                case "BeleifWave":
                    foreach (UnitLogic target in allies())
                    {
                        target.TakeBeleifWaveMode(duration(data, 5f), data.AttackBonus);
                    }
                    return true;
                case "KingSlime":
                case "SkeletonArcher":
                    return summon(data, 1, 0f, false, Mathf.Max(1, data.maxSummonCount));
                default:
                    return false;
            }
        }

        private static float duration(PlayerSkillSnapshot data, float fallback) => data.burfTime > 0f ? data.burfTime : fallback;

        public void FireBall(PlayerSkillSnapshot data)
        {
            if (!CanAct || data.effectPrefab == null)
            {
                return;
            }

            foreach (UnitLogic target in enemies().Where(unit => Vector3.Distance(unit.transform.position, mOwner.transform.position) <= data.range))
            {
                Vector3 point = target.ProjecttileArrivalLocation != null ? target.ProjecttileArrivalLocation.transform.position : target.transform.position;
                point += Vector3.up * (2.5f + UnityEngine.Random.Range(0f, 2f));
                LunaSpawn.Show<ProjectileLogic>(data.effectPrefab, ProjectileData.Create(data.effectPrefab, mOwner.ID, target.ID, point, skillDamage(data), true, true, 0f, mOwner.Data.RoundID));
            }
        }

        private bool summon(PlayerSkillSnapshot skill, int count, float lifetime = 0f, bool bClone = false)
        {
            return summon(skill, count, lifetime, bClone, int.MaxValue);
        }

        private bool summon(PlayerSkillSnapshot skill, int count, float lifetime, bool bClone, int cap)
        {
            if (skill.effectPrefab == null)
            {
                return false;
            }

            int existing = mSummons.Count(pair => pair.Value == skill.effectPrefab.name && (mPendingSummons.Contains(pair.Key) || LunaSpawn.FindOrNull<UnitLogic>(pair.Key) != null));
            if (existing + count > cap)
            {
                return false;
            }

            for (int i = 0; i < count; i++)
            {
                UnitView view = skill.effectPrefab.GetComponent<UnitView>();
                UnitData data = UnitData.CreateFrom(view, Defined.AllyTowerPosition + Vector3.right * (0.5f + i * 0.3f));
                data.OwnerID = mOwner.ID;
                data.RoundID = mOwner.Data.RoundID;
                data.Side = mOwner.UnitSide;
                data.Lifetime = lifetime;
                data.HealthMultiplier = skill.SummonHealthMultiplier;
                data.AttackMultiplier = skill.SummonAttackMultiplier;
                data.ArmourMultiplier = skill.SummonArmourMultiplier;
                if (skill.name == "Dwarf")
                {
                    data.TauntRadius = 2f;
                }

                if (bClone)
                {
                    // The clone receives ordinary party equipment on its own life.
                    // Remove this controller's owner gear factor from the copied
                    // attack so the same sword is not counted a second time.
                    AppliedGear applied;
                    float ownerGear = mGearRecipients.TryGetValue(mOwner.ID, out applied) ? applied.AttackFactor : 1f;
                    data.BaseAttackDamageOverride = mOwner.stat.AttackDamage / Mathf.Max(0.0001f, ownerGear);
                    data.AttackMultiplier = 1.5f;
                    data.ArmourMultiplier = 1.5f;
                    data.BerserkSeconds = lifetime;
                }
                int id = data.ID;
                mSummons[id] = skill.effectPrefab.name;
                mPendingSummons.Add(id);
                LunaSpawn.Show<UnitLogic>(skill.effectPrefab, data, shown =>
                {
                    mPendingSummons.Remove(id);
                    if (mbDisposed || mOwner.Data == null || mOwner.IsHiding)
                    {
                        shown.SafeHide();
                        return;
                    }
                    if (bClone && shown.Animation != null)
                    {
                        shown.Animation.Skeleton.SetColor(new Color(0.3f, 0.3f, 0.3f, 1f));
                    }

                    GameObject visual = Resources.Load<GameObject>("Prefabs/06Effects/Hero/SummonEffectYellow");
                    effect(visual, shown);
                }, error => { mPendingSummons.Remove(id); mSummons.Remove(id); Debug.LogError("Player summon failed: " + error); });
            }
            return true;
        }

        private void executePeriodic(PlayerSkillSnapshot data)
        {
            switch (data.name)
            {
                case "LunaEquipmentWoodRing":
                    foreach (UnitLogic target in allies())
                    {
                        target.Heal(target.HealthBarHpPoint * 0.2f);
                    }
                    break;
                case "LunaEquipmentSkullShield":
                    foreach (UnitLogic target in enemies())
                    {
                        target.TakeBleeding(target.HealthBarHpPoint * 0.1f, duration(data, 5f));
                    }
                    break;
                case "LunaEquipmentSkullRing":
                    mOwner.TakeBerserkMode(duration(data, 5f));
                    break;
                case "LunaEquipmentDragonRing":
                    FireBall(data);
                    break;
                case "LunaEquipmentLeneSword":
                    mOwner.Heal(mOwner.HealthBarHpPoint * data.coefficient * 0.01f);
                    break;
                case "LunaEquipmentSlimeSword":
                    summon(data, 1, 0f, false, Mathf.Max(1, data.maxSummonCount));
                    break;
                case "LunaEquipmentSlimeRing":
                    summon(data, 2);
                    break;
                default:
                    break;
            }
        }

        public void OnAttack()
        {
            if (!CanAct || mDragonSword == null || !living(mOwner.Target) || !Defined.CanProbability(mDragonSword.probablity))
            {
                return;
            }

            effect(mDragonSword.effectPrefab, mOwner.Target);
            mOwner.Target.AttackRecursive(mOwner.gameObject, mOwner.stat.AttackDamage * 2f * mDragonSword.coefficient, false, true);
        }

        private void applyEquipmentToNewUnits()
        {
            foreach (UnitLogic unit in allies())
            {
                if (mGearRecipients.ContainsKey(unit.ID))
                {
                    continue;
                }

                AppliedGear initializedValue = new AppliedGear();
                initializedValue.UnitID = unit.ID;
                initializedValue.PreviousArmourPercent = unit.stat.ArmourPercentForBoss;
                initializedValue.PreviousAttackPercent = unit.stat.AttackPercentForBoss;
                AppliedGear applied = initializedValue;
                foreach (PlayerSkillSnapshot skill in mEquipment)
                {
                    float multiplier = 1f + skill.coefficient * 0.01f;
                    switch (skill.name)
                    {
                        case "LunaEquipmentSkullSword":
                            applied.AttackFactor *= multiplier;
                            break;
                        case "LunaEquipmentDragonShield":
                            if (unit is DragonPetLogic && unit.Data.OwnerID == mOwner.ID)
                            {
                                applied.AttackFactor *= multiplier;
                            }

                            break;
                        case "LunaEquipmentSlimeShield":
                            applied.SpeedFactor *= multiplier;
                            break;
                        case "LunaEquipmentLeneShield":
                            unit.stat.ArmourPercentForBoss = skill.coefficient;
                            applied.bArmourChanged = true;
                            break;
                        case "LunaEquipmentLeneRing":
                            unit.stat.AttackPercentForBoss = skill.coefficient;
                            applied.bAttackChanged = true;
                            break;
                        case "LunaEquipmentWoodSword":
                            if (unit == mOwner)
                            {
                                applied.SkillFactor *= skill.multipleSkillDamageBuff;
                            }
                            break;
                        case "LunaEquipmentWoodShield":
                            if (unit == mOwner)
                            {
                                applied.ResistanceAdded += Mathf.Max(0f, skill.multipleSkillResistanceBuff - 1f);
                            }
                            break;
                        default:
                            break;
                    }
                }
                unit.SetEquipmentModifiers(mOwner.ID, applied.AttackFactor, applied.SpeedFactor);
                unit.coefficient.SkillPoint *= applied.SkillFactor;
                unit.stat.SkillResistance += applied.ResistanceAdded;
                unit.StatusAfterReady();
                mGearRecipients.Add(unit.ID, applied);
            }
        }

        public void Dispose()
        {
            if (mbDisposed)
            {
                return;
            }

            mbDisposed = true;
            foreach (int id in mSummons.Keys.ToArray())
            {
                LunaSpawn.Cancel(id);
            }

            mSummons.Clear();
            mPendingSummons.Clear();
            mTimers.Clear();
            mThunderHits.Clear();
            foreach (AppliedGear applied in mGearRecipients.Values)
            {
                UnitLogic unit = UnitLogic.FindOrNull(applied.UnitID);
                if (unit == null || unit.Data == null)
                {
                    continue;
                }

                unit.RemoveEquipmentModifiers(mOwner.ID);
                unit.coefficient.SkillPoint /= Mathf.Max(0.0001f, applied.SkillFactor);
                unit.stat.SkillResistance -= applied.ResistanceAdded;
                if (applied.bArmourChanged)
                {
                    unit.stat.ArmourPercentForBoss = applied.PreviousArmourPercent;
                }

                if (applied.bAttackChanged)
                {
                    unit.stat.AttackPercentForBoss = applied.PreviousAttackPercent;
                }

                unit.StatusAfterReady();
            }
            mGearRecipients.Clear();
            mDragonSword = null;
        }
    }
}
