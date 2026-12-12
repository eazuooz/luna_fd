using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Spine.Unity;
using Luna.Gameplay;
using GameFramework.Fsm;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    public partial class UnitLogic : EntityLogicBase
    {
        public enum EAttackSoundType
        {
            DEFAULT = -1,
            SWORD = 0,
            MACE = 1,
            ARROW = 10,
            MAGIC = 11,
            THROW = 12,
        }

        private GameObject mLunaAssetBundle;
        public GameObject LunaAssetBundle
        {
            set
            {
                mLunaAssetBundle = value;
            }
        }
        public LunaAssetBundle GetLunaAssetBundle()
        {
            return mLunaAssetBundle.GetComponent<LunaAssetBundle>();
        }

        public UnitData Data
        {
            get; private set;
        }
        public UnitView View
        {
            get; private set;
        }
        public SkeletonAnimation Animation
        {
            get; private set;
        }
        public bool IsStatusDataLoadComplete => Data != null && IsAvailable && !IsHiding;
        public ObjectData objectData => Data != null ? Data.Definition : View != null ? View.Definition : null;
        public AudioSource AudioSource;
        public AudioClip AttackSoundClip;
        public GameObject AttackEffectPrefab;
        private int mHealthBarID;
        private int mPlayerAuraEffectID;
        private float mPlayerAuraMoveBonus;
        public EAttackSoundType AttackSoundType = EAttackSoundType.DEFAULT;
        public string UnitName => objectData.UnitName;
        public int Level => Data.Level;
        public EHitPriority hitPriority => objectData.hitPriority;
        public EUltState ultState
        {
            get => Data.Rank; set => Data.Rank = value;
        }
        public EUnitSide UnitSide => Data.Side;
        public EUnitType UnitType => objectData.UnitType;
        public bool IsBossCategory => UnitType == EUnitType.Boss || UnitType == EUnitType.TowerAndBoss;
        public EUnitAttackType UnitAttackType => objectData.UnitAttackType;
        public Coefficient coefficient => Data.Coefficients;
        public Stat stat => Data.Stats;
        public UnitState unitState => Data.State;
        [HideInInspector] public List<GameObject> ProjecttileCreateLocations;
        [HideInInspector] public GameObject ProjecttileArrivalLocation;
        public GameObject AttackTarget
        {
            get
            {
                UnitLogic target = Data != null ? LunaSpawn.FindOrNull<UnitLogic>(Data.TargetID) : null;
                return target != null && !target.IsHiding ? target.gameObject : null;
            }
            set
            {
                if (Data != null)
                {
                    Data.TargetID = value != null && From(value) != null ? From(value).ID : 0;
                }
            }
        }
        public UnitLogic Target => Data != null ? LunaSpawn.FindOrNull<UnitLogic>(Data.TargetID) : null;
        public static UnitLogic From(GameObject instance) => instance != null ? instance.GetComponent<Entity>()?.Logic as UnitLogic : null;
        public static UnitLogic FindOrNull(int entityID) => LunaSpawn.FindOrNull<UnitLogic>(entityID);
        private static readonly HashSet<UnitLogic> mActiveUnits = new HashSet<UnitLogic>();
        public static IEnumerable<UnitLogic> ActiveUnits => mActiveUnits;
        [HideInInspector] public float LobbyDistance;
        [HideInInspector] public float HealthBarHpPoint;




        public float warfRange;
        [UnityEngine.Serialization.FormerlySerializedAs("isWarf")]
        public bool bIsWarf; // 순간이동 - 로엔, 클레어
        [UnityEngine.Serialization.FormerlySerializedAs("isStun")]
        public bool bIsStun;// 스턴, 경직
        [UnityEngine.Serialization.FormerlySerializedAs("isStunAttack")]
        public bool bIsStunAttack;
        public float nextStunDuring;

        private bool mbSkillTrigger_Roni = false;
        private bool mbSkillTrigger_Rose = false;
        private bool mbSkillTrigger_Roen1 = false;
        private bool mbSkillTrigger_Roen2 = false;
        private bool mbSkillTrigger_Roen3 = false;
        private bool mbSkillTrigger_Elena = false;

        private bool mbCurGrowUp; // 거대화 - 티라
        private bool mbCurGrowDown; // 축소 - 티라
        private bool mbIsPochiBarrier;
        private bool mbIsPochiBarrier_ForPlayer;
        private bool mbIsBleeding; // 출혈
        private bool mbIsPoisoning; // 중독
        private bool mbIsBerserk; // 광폭화
        private bool mbISBeleifWave;
        private bool mbIsSerenBlessing;
        private bool mbIsLoneBlessing;
        private bool mbCurRoenSkill;// Roen Skill and Ult
        private bool mbCurInvincible;
        private bool mbCurStealth;
        private bool mbCurKnockback;
        private bool mbCurStun;
        private bool mbSkillSuperArmour;
        private float mBarrierReflect;
        private float mPlayerBarrierReduction;
        private float mCurseSeverity;
        private float mGrowUpRemaining;
        private float mGrowDownRemaining;
        private Vector3 mNormalScale;
        public float CurseSeverity => mCurseSeverity;
        public bool HasPochiBarrier => mbIsPochiBarrier;
        public bool IsBerserk => mbIsBerserk;
        public bool IsBleeding => mbIsBleeding;
        public bool IsPoisoning => mbIsPoisoning;
        public bool IsInvincible => mbCurInvincible;
        public bool IsStealthed => mbCurStealth;



        private readonly BuffImp mBuffImp = new BuffImp();
        public BuffImp BuffImp
        {
            get
            {
                return mBuffImp;
            }
        }






        public void ReleaseData()
        {
            resetEquipmentModifiers();
            BuffImp.BuffIconOff();
            LunaSpawn.Cancel(mHealthBarID);
            mHealthBarID = 0;
            LunaSpawn.Cancel(mPlayerAuraEffectID);
            mPlayerAuraEffectID = 0;
            mPlayerAuraMoveBonus = 0f;
            if (AudioSource != null)
            {
                AudioSource.Stop();
                LunaSession.Current?.ObjectSounds.Remove(AudioSource);
            }
        }
        private void initializeSpawnState()
        {
            resetEquipmentModifiers();
            mCurseSeverity = 0f;
            initializeCoefficentValues();
            loadObjectData();
            connectHealthBar();
            setPosition_Attack_Target();
            setAudioSource();
            initializeStatusCondition();
            BuffImp.UnitGameObject = gameObject;
            BuffImp.BuffIconInit();



        }
        void loadObjectData() // 스크립터블오브젝트 내부 스테이터스 로드
        {
            if (objectData != null)
            {
                initalizeLunaAssetBundle();
                initializeUnitStats();

            }
        }
        private void initalizeLunaAssetBundle()
        {
            mLunaAssetBundle = Resources.Load<GameObject>("LunaAssetBundle");
        }


        void initializeCoefficentValues() // 스테이터스 계수 초기화
        {
            coefficient.HP = Data.HealthMultiplier;
            coefficient.MP = 1.0f;
            coefficient.Stamina = 1.0f;
            coefficient.AttackDamage = Data.AttackMultiplier;
            coefficient.SkillPoint = 1.0f;
            coefficient.Armour = Data.ArmourMultiplier;
            coefficient.AttackSpeed = 1.0f;
            coefficient.MoveSpeed = 1.0f;

            stat.AttackAvoidance = 0.0f;
            stat.SkillAvoidance = 0.0f;
            stat.DebuffAvoidance = 0.0f;
            stat.StunResistance = 0f;
            stat.SkillResistance = 0f;
        }
        void initializeUnitStats()
        {
            stat.Hp = (objectData.Hp + (Level - 1) * objectData.LevelUpHpPoint) * coefficient.HP;
            stat.Mp = objectData.GetCurrentLevelMP_Value(coefficient.MP);
            stat.Stamina = Mathf.Max(0f, objectData.Stamina * coefficient.Stamina);
            stat.AttackSpeed = objectData.GetAttackOnceBySecond_Value(coefficient.AttackSpeed * mEquipmentSpeedMultiplier);
            stat.MoveSpeed = moveSpeedFromSpawnData();
            stat.Armour = (objectData.Armour + (Level - 1) * objectData.LevelUpArmourPoint) * coefficient.Armour;
            stat.AttackDamage = ((((Data.BaseAttackDamageOverride) is { } coalescedValue1) ? (float)coalescedValue1 : (float)((objectData.AttackDamage + (Level - 1) * objectData.LevelUpAttPoint)))) * coefficient.AttackDamage * mEquipmentAttackMultiplier;
            stat.AttackRange = objectData.GetAttackRange_Value();

            stat.SkillResistance = Mathf.Clamp01(objectData.SkillResistance);
            stat.CriticalActuationProbability = objectData.CriticalProbability;
            stat.CriticalMultiples = objectData.CriticalMultiples;

            stat.SpawnDelayTime = objectData.SpawnDelayTime;
            stat.AttackDelayTime = 0.0f;

            LobbyDistance = 0.0f;
            HealthBarHpPoint = 0.0f;

            stat.ReflectPercentForBoss = 0.0f;
            stat.ReflectPowerForBoss = 0.0f;
            stat.ArmourPercentForBoss = 0.0f;
            stat.AttackPercentForBoss = 0.0f;

            unitState.InitializedUnitState(objectData);
        }

        void initializeStatusCondition()
        {
            mbDeathNotificationSent = false;
            AttackTarget = null;
            unitState.bIsSkillActivaion = false;
            unitState.bIsActionDelay = false;
            unitState.bIsDamaged = false;
            unitState.bIsDeath = false;
            unitState.bIsSummonState = true;
            stat.AttackDelayTime = 0.0f;
            mbIsPochiBarrier = false;
            mbIsPochiBarrier_ForPlayer = false;
            mbIsBleeding = false;
            mbIsPoisoning = false;
            mbCurGrowUp = false;
            mbCurGrowDown = false;
            mbCurStealth = false;
            mbCurInvincible = false;
            mbCurRoenSkill = false;
            bIsWarf = false;
            warfRange = 0.0f;
            bIsStun = false;
            bIsStunAttack = false;
            mbIsBerserk = false;
            mbISBeleifWave = false;
            mbIsSerenBlessing = false;
            mbIsLoneBlessing = false;
            nextStunDuring = 0.0f;
            mbCurStun = false;
            mbCurKnockback = false;
            mbSkillSuperArmour = false;
            mBarrierReflect = 0f;
            mPlayerBarrierReduction = 0f;
            mGrowUpRemaining = mGrowDownRemaining = 0f;
            mNormalScale = transform.localScale;


            mbSkillTrigger_Roni = false;
            mbSkillTrigger_Rose = false;
            mbSkillTrigger_Roen1 = false;
            mbSkillTrigger_Roen2 = false;
            mbSkillTrigger_Roen3 = false;
            mbSkillTrigger_Elena = false;

            skeletonAnimationInitialize();
        }

        private void skeletonAnimationInitialize()
        {
            SkeletonAnimation skeletonAnimation
                = transform.Find("Sprite").GetComponent<SkeletonAnimation>();
            if (skeletonAnimation != null)
            {
                skeletonAnimation.skeleton.SetColor(Color.white);
            }
        }


        void connectHealthBar()
        {
            HealthBarHpPoint = stat.Hp;
            if (Data.InitialMode == EUnitSpawnMode.Preview)
            {
                return;
            }

            GameObject prefab = UnitSide == EUnitSide.Enemy ? GetLunaAssetBundle().HealthBarEnemy : GetLunaAssetBundle().HealthBarAlly;
            mHealthBarID = LunaEffects.ShowHealthBar(prefab, ID, transform.position);
        }

        void setPosition_Attack_Target()
        {
            initializeProjecttileCreateLocation();
            initializeProjecttileArrivalLocation();
        }

        private void initializeProjecttileCreateLocation()
        {
            ProjecttileCreateLocations = new List<GameObject>();
            string[] attackPoses = { "AttackPos", "AttackPos2", "AttackPos3" };

            foreach (string attackPos in attackPoses)
            {
                Transform attackPosTr = transform.Find(attackPos);
                if (attackPosTr == null)
                {
                    continue;
                }

                ProjecttileCreateLocations.Add(attackPosTr.gameObject);
            }

            if (ProjecttileCreateLocations.Count == 0)
            {
                ProjecttileCreateLocations.Add(gameObject);
            }
        }
        private void initializeProjecttileArrivalLocation()
        {
            ProjecttileArrivalLocation = null;

            Transform attackPosTr = transform.Find("TargetPos");
            if (attackPosTr)
            {
                ProjecttileArrivalLocation = transform.Find("TargetPos").gameObject;
            }
            else
            {
                ProjecttileArrivalLocation = transform.Find("Sprite").gameObject;
            }
        }

        void setAudioSource()
        {
            if (AudioSource == null)
            {
                AudioSource = gameObject.AddComponent<AudioSource>();
            }

            AudioSource.volume = Defined.EffectVolumeSize;

            if (!LunaSession.Current.ObjectSounds.Contains(AudioSource))
            {
                LunaSession.Current.ObjectSounds.Add(AudioSource);
            }
        }

        public void PlayOneSound(AudioClip _clip)
        {
            if (AudioSource == null || _clip == null)
            {
                return;
            }

            AudioSource.PlayOneShot(_clip);
        }

        public void GetAttackSound()
        {
            if (AttackSoundType == EAttackSoundType.DEFAULT)
            {
                return;
            }
            else
            {
                switch (AttackSoundType)
                {
                    case EAttackSoundType.SWORD:
                        AttackSoundClip = GetLunaAssetBundle().RandomSwordSoundOrNull();
                        break;
                    case EAttackSoundType.MACE:
                        break;
                    case EAttackSoundType.ARROW:
                        AttackSoundClip = GetLunaAssetBundle().RandomArrowSoundOrNull();
                        break;
                    case EAttackSoundType.MAGIC:
                        break;
                    case EAttackSoundType.THROW:
                        AttackSoundClip = GetLunaAssetBundle().RandomThrowSoundOrNull();
                        break;
                    default:
                        break;
                }
            }
        }



        #region StatusChange
        public void Heal(float healing) // ��
        {
            if (healing >= 0)
            {
                stat.Hp += healing;

                if (stat.Hp > HealthBarHpPoint)
                {
                    stat.Hp = HealthBarHpPoint;
                }
            }
        }

        public enum EDamageType
        {
            NORMAL = 0,
            BLEED = 1,
            POISON = 2,
            REFLECT = 3,
        }

        public void AttackRecursive(GameObject striker, float damage, bool bCritical = false, bool bSkill = false, EDamageType damageType = EDamageType.NORMAL)
        {
            if (Data == null || IsHiding || stat.Hp <= 0f || damage <= 0f || float.IsNaN(damage) || float.IsInfinity(damage))
            {
                return;
            }

            if (LunaDeveloperMode.PreventsDamage(this))
            {
                return;
            }

            UnitLogic attacker = From(striker);
            if (attacker != null && (attacker.Data == null || attacker.Data.RoundID != Data.RoundID))
            {
                return;
            }

            if (striker == gameObject && !bSkill)
            {
                return;
            }

            if (damageType == EDamageType.NORMAL)
            {
                damage = getDamage(damage);
            }

            if (UnitSide == EUnitSide.Allied)
            {
                damage *= 1f - HeroPartyEffects.DamageReductionForRound(Data.RoundID);
            }

            if (bSkill && damageType == EDamageType.NORMAL)
            {
                damage *= 1f - Mathf.Clamp01(stat.SkillResistance);
            }

            if (mbIsPochiBarrier)
            {
                if (damageType != EDamageType.REFLECT && attacker != null && attacker != this && mBarrierReflect > 0f)
                {
                    attacker.AttackRecursive(gameObject, damage * mBarrierReflect, false, false, EDamageType.REFLECT);
                }

                return;
            }
            if (mbIsPochiBarrier_ForPlayer)
            {
                damage *= 1f - mPlayerBarrierReduction;
            }

            bossDamageSetting(striker, ref damage, damageType != EDamageType.REFLECT);
            if (damageType == EDamageType.NORMAL && Defined.CanProbability(bSkill ? stat.SkillAvoidance : stat.AttackAvoidance))
            {
                return;
            }

            if (damage <= 0f)
            {
                return;
            }

            if (!unitState.bIsSuperArmour && bCritical)
            {
                unitState.bIsDamaged = true;
            }

            stat.Hp = Mathf.Max(0f, stat.Hp - damage);
            LunaEffects.ShowDamageText(GetLunaAssetBundle().DamageText.gameObject, ID, damage, bCritical);
            GameObject hit = damageType == EDamageType.BLEED ? GetLunaAssetBundle().BleedEffect
                : attacker != null && attacker.AttackEffectPrefab != null && !bSkill ? attacker.AttackEffectPrefab : GetLunaAssetBundle().NormalHit;
            LunaEffects.Show(hit, ProjecttileArrivalLocation.transform.position, ID, true);
        }

        private void bossDamageSetting(GameObject striker, ref float damage, bool bAllowReflection)
        {
            UnitLogic attacker = From(striker);
            if (attacker == null)
            {
                return;
            }

            if (bAllowReflection && attacker != this && Defined.CanProbability(stat.ReflectPercentForBoss))
            {
                attacker.AttackRecursive(gameObject, damage * stat.ReflectPowerForBoss, false, false, EDamageType.REFLECT);
            }

            if (attacker.IsBossCategory)
            {
                damage *= 1f - Mathf.Clamp01(stat.ArmourPercentForBoss * 0.01f);
            }

            if (IsBossCategory)
            {
                damage *= 1f + Mathf.Max(0f, attacker.stat.AttackPercentForBoss * 0.01f);
            }
        }

        private float getDamage(float damage)
        {
            return Mathf.Max(1f, damage - Mathf.Max(0f, stat.Armour));
        }


        public void DeathRelease()
        {
            LunaEffects.Show(UnitType == EUnitType.Tower ? GetLunaAssetBundle().TowerDeath : GetLunaAssetBundle().NormalDeath, transform.position, roundID: Data.RoundID);
        }


        #endregion

        #region Skill


        public void GrowUp(float duration)
        {
            mGrowUpRemaining = Mathf.Max(mGrowUpRemaining, duration);
            mbCurGrowUp = true;
        }
        public void GrowDownSkill(float duration)
        {
            if (!Debuff())
            {
                return;
            }

            mGrowDownRemaining = Mathf.Max(mGrowDownRemaining, duration);
            mbCurGrowDown = true;
        }
        private void updateGrowth(float elapsed)
        {
            if (!mbCurGrowUp && !mbCurGrowDown)
            {
                return;
            }

            mGrowUpRemaining = Mathf.Max(0f, mGrowUpRemaining - elapsed);
            mGrowDownRemaining = Mathf.Max(0f, mGrowDownRemaining - elapsed);
            float scale = (mGrowUpRemaining > 0f ? 1.5f : 1f) * (mGrowDownRemaining > 0f ? 0.65f : 1f);
            transform.localScale = Vector3.MoveTowards(transform.localScale, mNormalScale * scale, elapsed * mNormalScale.magnitude);
            if (mGrowUpRemaining == 0f && mGrowDownRemaining == 0f && transform.localScale == mNormalScale)
            {
                mbCurGrowUp = mbCurGrowDown = false;
            }
        }

        public void StartWarf(float range)
        {
            bIsWarf = true;
            warfRange = objectData.AttackRange * 1.5f;

            if (stat.AttackRange < range)
            {
                stat.AttackRange = range;
            }
        }

        public void EndWarf()
        {
            bIsWarf = false;
            warfRange = 0.0f;
            stat.AttackRange = objectData.AttackRange;
            if (this is Clare && ultState >= EUltState.STAR5)
            {
                StartWarf(3f);
            }
        }


        public void TakePochiBarrier(float duration, float reflectFraction = 0f)
        {
            mBarrierReflect = Mathf.Max(mBarrierReflect, Mathf.Clamp01(reflectFraction));
            if (mbIsPochiBarrier)
            {
                return;
            }

            mbIsPochiBarrier = true;
            StartCoroutine(barrier(duration, false));
        }
        public void TakePochiBarrier_ForPlayer(float duration, float reduction = 0.5f)
        {
            if (mbIsPochiBarrier_ForPlayer)
            {
                return;
            }

            mbIsPochiBarrier_ForPlayer = true;
            mPlayerBarrierReduction = Mathf.Clamp01(reduction);
            StartCoroutine(barrier(duration, true));
        }
        private IEnumerator barrier(float duration, bool bPartial)
        {
            EffectData data = EffectData.Create(ProjecttileArrivalLocation.transform.position, ID, true, Data.RoundID);
            data.Animation = "normal";
            data.bLoop = true;
            data.Lifetime = duration;
            int effectID = LunaSpawn.Show<EffectLogic>(GetLunaAssetBundle().pochiBarrierEffect, data);
            yield return new WaitForSeconds(duration);
            LunaSpawn.Cancel(effectID);
            if (bPartial)
            {
                mbIsPochiBarrier_ForPlayer = false;
                mPlayerBarrierReduction = 0f;
            }
            else
            {
                mbIsPochiBarrier = false;
                mBarrierReflect = 0f;
            }
        }

        public void TakeBleeding(float tickDamage, float duration)
        {
            if (!mbIsBleeding && Debuff())
            {
                mbIsBleeding = true;
                StartCoroutine(bleeding_Proceed(tickDamage, (int)duration));
            }
        }

        IEnumerator bleeding_Proceed(float tickDamage, int tick)
        {
            for (int i = 0; i < tick; i++)
            {
                yield return new WaitForSeconds(1.0f);
                AttackRecursive(gameObject, tickDamage, false, true, EDamageType.BLEED);
            }

            mbIsBleeding = false;
        }


        public void TakePoisoning(float tickDamage, float duration)
        {
            if (!mbIsPoisoning && Debuff())
            {
                mbIsPoisoning = true;
                StartCoroutine(poisoning_Proceed(tickDamage, (int)duration));
            }
        }

        IEnumerator poisoning_Proceed(float tickDamage, int tick)
        {
            for (int i = 0; i < tick; i++)
            {
                yield return new WaitForSeconds(1.0f);
                AttackRecursive(gameObject, tickDamage, false, true, EDamageType.POISON);
            }

            mbIsPoisoning = false;
        }


        public void TakeBerserkMode(float duration, float extraStatBonus = 0f)
        {
            if (hitPriority == EHitPriority.TOWER)
            {
                return;
            }

            if (mbIsBerserk == false)
            {
                mbIsBerserk = true;
                BuffImp.AddBuff(EBuffType.ATKSPEED, duration);
                BuffImp.AddBuff(EBuffType.MOVESPEED, duration);
                float extra = Mathf.Max(0f, extraStatBonus);
                StartCoroutine(berserk_Proceed(duration, 0.5f + extra, 1f + extra));
            }
        }

        IEnumerator berserk_Proceed(float duration, float attackSpeedBonus, float moveSpeedBonus)
        {
            int effect = LunaEffects.Show(GetLunaAssetBundle().BerserkEffect, transform.position, ID, true);
            coefficient.AttackSpeed += attackSpeedBonus;
            coefficient.MoveSpeed += moveSpeedBonus;
            refreshSuperArmour();
            refreshTint();
            StatusAfterReady();
            yield return new WaitForSeconds(duration);
            coefficient.AttackSpeed -= attackSpeedBonus;
            coefficient.MoveSpeed -= moveSpeedBonus;
            mbIsBerserk = false;
            refreshSuperArmour();
            refreshTint();
            StatusAfterReady();
            LunaSpawn.Cancel(effect);
        }

        public void SetSkillSuperArmour(bool value)
        {
            mbSkillSuperArmour = value;
            refreshSuperArmour();
        }
        private void refreshSuperArmour()
        {
            unitState.bIsSuperArmour = objectData.TypeSuperArmour || mbIsBerserk || mbSkillSuperArmour;
        }
        private void refreshTint()
        {
            Transform sprite = transform.Find("Sprite");
            SkeletonAnimation ani = sprite != null ? sprite.GetComponent<SkeletonAnimation>() : null;
            if (ani == null || ani.Skeleton == null)
            {
                return;
            }

            Color color = mbIsBerserk ? Color.black : (mbISBeleifWave || mbIsSerenBlessing || mbIsLoneBlessing ? Color.gray : Color.white);
            if (mbCurStealth)
            {
                color.a = 0.5f;
            }

            ani.Skeleton.SetColor(color);
        }



        public void TakeBeleifWaveMode(float duration, float attackBonus = 0.15f)
        {
            if (hitPriority == EHitPriority.TOWER)
            {
                return;
            }

            if (mbISBeleifWave == false)
            {
                mbISBeleifWave = true;
                BuffImp.AddBuff(EBuffType.ATTACK, duration);
                StartCoroutine(beleifWave_Proceed(duration, Mathf.Max(0f, attackBonus)));
            }
        }
        IEnumerator beleifWave_Proceed(float duration, float attackBonus)
        {
            int tmpEffect = LunaEffects.Show(GetLunaAssetBundle().beleifWaveEffect, transform.position, ID, true);

            refreshTint();
            coefficient.AttackDamage += attackBonus;

            StatusAfterReady();


            yield return new WaitForSeconds(duration);
            {
                mbISBeleifWave = false;
                coefficient.AttackDamage -= attackBonus;
                refreshTint();

                StatusAfterReady();
            }

            LunaSpawn.Cancel(tmpEffect);
            mbISBeleifWave = false;
        }


        public void TakeSerenBlessingMode(float duration, float avoidanceBonus = 25f)
        {
            if (hitPriority == EHitPriority.TOWER)
            {
                return;
            }

            if (mbIsSerenBlessing == false)
            {
                mbIsSerenBlessing = true;
                StartCoroutine(serenBlessing_Proceed(duration, Mathf.Max(0f, avoidanceBonus)));
            }
        }
        IEnumerator serenBlessing_Proceed(float duration, float avoidanceBonus)
        {
            int tmpEffect = LunaEffects.Show(GetLunaAssetBundle().serenBlessing, transform.position, ID, true);

            refreshTint();

            stat.AttackAvoidance += avoidanceBonus;
            stat.SkillAvoidance += avoidanceBonus;
            stat.DebuffAvoidance += avoidanceBonus;
            StatusAfterReady();


            yield return new WaitForSeconds(duration);
            {
                mbIsSerenBlessing = false;
                refreshTint();
                stat.AttackAvoidance -= avoidanceBonus;
                stat.SkillAvoidance -= avoidanceBonus;
                stat.DebuffAvoidance -= avoidanceBonus;

                StatusAfterReady();
            }

            LunaSpawn.Cancel(tmpEffect);
            mbIsSerenBlessing = false;
        }



        public void TakeLoneBlessingMode(float duration, float armourBonus = 1f)
        {
            if (hitPriority == EHitPriority.TOWER)
            {
                return;
            }

            if (mbIsLoneBlessing == false)
            {
                mbIsLoneBlessing = true;
                BuffImp.AddBuff(EBuffType.DEFENSE, duration);
                StartCoroutine(loneBlessing_Proceed(duration, Mathf.Max(0f, armourBonus)));
            }
        }
        IEnumerator loneBlessing_Proceed(float duration, float armourBonus)
        {
            int tmpEffect = LunaEffects.Show(GetLunaAssetBundle().loneBlessing, transform.position, ID, true);

            refreshTint();

            coefficient.Armour += armourBonus;
            StatusAfterReady();


            yield return new WaitForSeconds(duration);
            {
                mbIsLoneBlessing = false;
                refreshTint();
                coefficient.Armour -= armourBonus;
                StatusAfterReady();
            }

            LunaSpawn.Cancel(tmpEffect);
            mbIsLoneBlessing = false;
        }





        public void TakeStun(float duration)
        {
            if (unitState.bIsDeath == true)
            {
                return;
            }

            if (hitPriority == EHitPriority.TOWER)
            {
                return;
            }

            if (!mbCurStun && Debuff() && !Defined.CanProbability(stat.StunResistance))
            {
                mbCurStun = true;
                StartCoroutine(stun_Proceed(duration));
            }
        }

        IEnumerator stun_Proceed(float duration)
        {
            int tmpEffect = LunaEffects.Show(GetLunaAssetBundle().StunEffect, transform.position, ID, true);

            float tmpSpeed = stat.MoveSpeed;
            {
                bIsStun = true;
            }

            yield return new WaitForSeconds(duration);
            {
                bIsStun = false;
            }

            LunaSpawn.Cancel(tmpEffect);
            mbCurStun = false;
        }

        //// stun, KnockBack


        public void TakeNuckbackMovement()
        {
            if (hitPriority == EHitPriority.TOWER)
            {
                return;
            }

            if (mbCurKnockback == false)
            {
                mbCurKnockback = true;
                StartCoroutine(knuckback_Proceed());
            }
        }

        IEnumerator knuckback_Proceed()
        {
            float groundY = transform.position.y;
            float horizontal = UnitSide == EUnitSide.Enemy ? 0.3f : -0.3f;
            float velocity = 3f;
            do
            {
                velocity -= 4.5f * Time.deltaTime;
                LunaCombat.Move(this, new Vector3(horizontal, velocity, 0f) * Time.deltaTime);
                yield return null;
            } while (transform.position.y > groundY && !unitState.bIsDeath);
            transform.position = LunaCombat.ClampPosition(this, new Vector3(transform.position.x, groundY, transform.position.z));
            mbCurKnockback = false;
        }

        /////////////////////////// Stealth , invincible


        public void Stealth(float duration)
        {
            if (mbCurStealth == false)
            {
                mbCurStealth = true;
                StartCoroutine(stealth_Proceed(duration));
            }
        }

        IEnumerator stealth_Proceed(float duration)
        {
            stat.AttackAvoidance += 100f;
            stat.SkillAvoidance += 100f;
            stat.DebuffAvoidance += 100f;
            refreshTint();
            yield return new WaitForSeconds(duration);
            stat.AttackAvoidance -= 100f;
            stat.SkillAvoidance -= 100f;
            stat.DebuffAvoidance -= 100f;
            mbCurStealth = false;
            refreshTint();
        }


        public void Invincible(float duration)
        {
            if (mbCurInvincible == false)
            {
                mbCurInvincible = true;
                StartCoroutine(invincible_Proceed(duration));
            }
        }

        IEnumerator invincible_Proceed(float duration)
        {
            stat.AttackAvoidance += 100f;
            stat.SkillAvoidance += 100f;
            stat.DebuffAvoidance += 100f;
            if (duration <= 0f)
            {
                yield break; // Permanent for this spawn; reset by Ready on reuse.
            }

            yield return new WaitForSeconds(duration);
            stat.AttackAvoidance -= 100f;
            stat.SkillAvoidance -= 100f;
            stat.DebuffAvoidance -= 100f;
            mbCurInvincible = false;
        }



        public void RoenSkill(float duration)
        {
            if (mbCurRoenSkill == false)
            {
                mbCurRoenSkill = true;
                BuffImp.AddBuff(EBuffType.ATKSPEED, duration);
                StartCoroutine(roenSkill_Proceed(duration));
            }
        }

        IEnumerator roenSkill_Proceed(float duration)
        {
            {
                coefficient.AttackSpeed += 0.4f;
                StatusAfterReady();
            }
            yield return new WaitForSeconds(duration);
            {
                coefficient.AttackSpeed -= 0.4f;
                StatusAfterReady();
            }

            mbCurRoenSkill = false;
        }
        /////////////////////////// trigger <-리팩토링필수



        /////////////////////////// Debuff



        public void Curse()
        {
            if (!Debuff())
            {
                return;
            }

            mCurseSeverity = Mathf.Min(80f, mCurseSeverity + 20f);
            StatusAfterReady();
        }
        public void CleanseCurse(float percentagePoints)
        {
            mCurseSeverity = Mathf.Max(0f, mCurseSeverity - Mathf.Max(0f, percentagePoints));
            StatusAfterReady();
        }


        public bool Debuff()
        {
            return gameObject.activeInHierarchy && !unitState.bIsDeath && stat.Hp > 0f && !Defined.CanProbability(stat.DebuffAvoidance);
        }


        ///////////////////////////

        public void MultipleAttackDamage(float multiple)
        {
            stat.AttackDamage *= multiple;
        }
        //public void MultipleSkillDamage(float multiple)
        //{
        //    stat.SkillDamage *= multiple;
        //}

        public void MultipleArmour(float multiple)
        {
            stat.Armour *= multiple;
        }
        public void MultipleAttackSpeed(float multiple)
        {
            stat.AttackSpeed *= multiple;
        }

        #endregion

        public void ConfirmSkillTriger()
        {
            bool bActive = LunaCombat.IsInCombat(this);
            bool bRoni = bActive && HeroPartyEffects.Has<Roni>(EUltState.ULT2, Data.RoundID);
            bool bRose = bActive && HeroPartyEffects.Has<Rose>(EUltState.ULT2, Data.RoundID);
            bool bRoen1 = bActive && HeroPartyEffects.Has<Roen>(EUltState.STAR5, Data.RoundID);
            bool bRoen2 = bActive && HeroPartyEffects.Has<Roen>(EUltState.ULT1, Data.RoundID);
            bool bRoen3 = bActive && HeroPartyEffects.Has<Roen>(EUltState.ULT2, Data.RoundID);
            bool bElena = bActive && HeroPartyEffects.Has<Elena>(EUltState.ULT1, Data.RoundID);
            if (mbSkillTrigger_Roni == false && bRoni == true)
            {
                mbSkillTrigger_Roni = true;

                if (UnitSide == EUnitSide.Allied && UnitAttackType == EUnitAttackType.Closed)
                {
                    coefficient.HP += 0.1f;
                    HpAfterReady();
                }
            }
            else if (mbSkillTrigger_Roni == true && bRoni == false)
            {
                mbSkillTrigger_Roni = false;

                if (UnitSide == EUnitSide.Allied && UnitAttackType == EUnitAttackType.Closed)
                {
                    coefficient.HP -= 0.1f;
                    HpAfterReady();
                }
            }

            if (mbSkillTrigger_Rose == false && bRose == true)
            {
                mbSkillTrigger_Rose = true;

                if (UnitSide == EUnitSide.Enemy && objectData.IsAirborne)
                {
                    coefficient.AttackDamage -= 0.1f;
                    StatusAfterReady();
                }
            }
            else if (mbSkillTrigger_Rose == true && bRose == false)
            {
                mbSkillTrigger_Rose = false;

                if (UnitSide == EUnitSide.Enemy && objectData.IsAirborne)
                {
                    coefficient.AttackDamage += 0.1f;
                    StatusAfterReady();
                }
            }

            if (mbSkillTrigger_Roen1 == false && bRoen1 == true)
            {
                mbSkillTrigger_Roen1 = true;

                if (UnitSide == EUnitSide.Allied && UnitType == EUnitType.Hero && objectData.IsOffensiveHero)
                {
                    coefficient.AttackSpeed += 0.15f;
                    StatusAfterReady();
                }
            }
            else if (mbSkillTrigger_Roen1 == true && bRoen1 == false)
            {
                mbSkillTrigger_Roen1 = false;

                if (UnitSide == EUnitSide.Allied && UnitType == EUnitType.Hero && objectData.IsOffensiveHero)
                {
                    coefficient.AttackSpeed -= 0.15f;
                    StatusAfterReady();
                }
            }

            if (mbSkillTrigger_Roen2 == false && bRoen2 == true)
            {
                mbSkillTrigger_Roen2 = true;

                if (UnitSide == EUnitSide.Allied && UnitAttackType == EUnitAttackType.Closed)
                {
                    stat.AttackAvoidance += 5.0f; //무슨회피율?
                }
            }
            else if (mbSkillTrigger_Roen2 == true && bRoen2 == false)
            {
                mbSkillTrigger_Roen2 = false;

                if (UnitSide == EUnitSide.Allied && UnitAttackType == EUnitAttackType.Closed)
                {
                    stat.AttackAvoidance -= 5.0f; //무슨회피율?
                }
            }

            if (mbSkillTrigger_Roen3 == false && bRoen3 == true)
            {
                mbSkillTrigger_Roen3 = true;

                if (UnitSide == EUnitSide.Allied && UnitAttackType == EUnitAttackType.Closed && hitPriority != EHitPriority.TOWER)
                {
                    StartWarf(4.0f);
                }
            }
            else if (mbSkillTrigger_Roen3 == true && bRoen3 == false)
            {
                mbSkillTrigger_Roen3 = false;

                if (UnitSide == EUnitSide.Allied && UnitAttackType == EUnitAttackType.Closed && hitPriority != EHitPriority.TOWER)
                {
                    EndWarf();
                }
            }

            if (mbSkillTrigger_Elena == false && bElena == true)
            {
                mbSkillTrigger_Elena = true;

                if (UnitSide == EUnitSide.Allied)
                {
                    coefficient.Armour += 0.08f;
                    StatusAfterReady();
                }
            }
            else if (mbSkillTrigger_Elena == true && bElena == false)
            {
                mbSkillTrigger_Elena = false;

                if (UnitSide == EUnitSide.Allied)
                {
                    coefficient.Armour -= 0.08f;
                    StatusAfterReady();
                }
            }
        }

        public void HpAfterReady()
        {
            float tmpHp = HealthBarHpPoint > 0f ? Mathf.Clamp01(stat.Hp / HealthBarHpPoint) : 1f;

            HealthBarHpPoint = Mathf.Max(1f, (objectData.Hp + (Level - 1) * objectData.LevelUpHpPoint) * coefficient.HP);
            stat.Hp = tmpHp * HealthBarHpPoint;
        }

        private float moveSpeedFromSpawnData()
        {
            float multiplier = coefficient.MoveSpeed;
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier))
            {
                multiplier = 1f;
            }

            return Data.BaseMoveSpeed * Mathf.Max(0f, multiplier) * (UnitSide == EUnitSide.Enemy ? -1f : 1f);
        }

        public void StatusAfterReady()
        {
            // status afterupdate
            stat.Stamina = Mathf.Max(0f, objectData.Stamina * coefficient.Stamina);
            stat.AttackSpeed = objectData.GetAttackOnceBySecond_Value(coefficient.AttackSpeed * mEquipmentSpeedMultiplier);
            stat.MoveSpeed = moveSpeedFromSpawnData() * (1f - mCurseSeverity / 100f);
            stat.Armour = (objectData.Armour + (Level - 1) * objectData.LevelUpArmourPoint) * coefficient.Armour * (1f - mCurseSeverity / 100f);
            stat.AttackDamage = ((((Data.BaseAttackDamageOverride) is { } coalescedValue2) ? (float)coalescedValue2 : (float)((objectData.AttackDamage + (Level - 1) * objectData.LevelUpAttPoint)))) * coefficient.AttackDamage * mEquipmentAttackMultiplier;
        }

        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            View = GetComponent<UnitView>();
            if (View == null)
            {
                throw new System.InvalidOperationException("Unit entity has no authored UnitView.");
            }

            Animation = GetComponentInChildren<SkeletonAnimation>(true);
            if (Animation != null)
            {
                Animation.AnimationState.Event += handleAnimationEvent;
                Animation.AnimationState.Complete += handleAnimationComplete;
            }
        }
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            Data = userData as UnitData;
            if (Data == null || Data.Definition == null)
            {
                throw new System.InvalidOperationException("UnitLogic requires UnitData.");
            }

            AttackEffectPrefab = View.AttackEffectPrefab;
            AttackSoundClip = View.AttackSoundClip;
            AttackSoundType = (EAttackSoundType)View.AttackSoundType;
            int requestedTargetID = Data.TargetID;
            initializeSpawnState();
            Data.TargetID = requestedTargetID;
            unitState.bIsLobbyMove = Data.InitialMode != EUnitSpawnMode.Battle;
            mRemainingLifetime = Data.Lifetime;
            ResetAnimation();
            ConfigureUnitForSpawn();
            if (Data.InvincibleSeconds != 0f)
            {
                Invincible(Mathf.Max(0f, Data.InvincibleSeconds));
            }

            if (Data.BerserkSeconds > 0f)
            {
                TakeBerserkMode(Data.BerserkSeconds);
            }

            mActiveUnits.Add(this);
            if (Data.InitialMode != EUnitSpawnMode.Preview)
            {
                CreateCombatFsm();
            }
        }
        protected virtual void ConfigureUnitForSpawn()
        {
        }
        protected virtual void OnUnitHidden()
        {
        }
        private float mRemainingLifetime;
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            if (Data == null || IsHiding)
            {
                return;
            }

            if (mRemainingLifetime > 0f && (mRemainingLifetime -= elapsed) <= 0f)
            {
                SafeHide();
                return;
            }
            ConfirmSkillTriger();
            updateGrowth(elapsed);
            BuffImp.Tick(elapsed);
            updatePlayerAura();
            if (!unitState.bIsLobbyMove && stat.Hp > 0f)
            {
                if (!unitState.bIsSkillActivaion && stat.Stamina > 0f)
                {
                    stat.Mp = Mathf.Min(100f, stat.Mp + elapsed * 100f / stat.Stamina);
                }

                if (unitState.bIsActionDelay && !bIsStun)
                {
                    stat.AttackDelayTime += elapsed;
                    if (stat.AttackDelayTime >= 0f)
                    {
                        unitState.bIsActionDelay = false;
                    }
                }
                if (UnitSide == EUnitSide.Enemy && Target != null)
                {
                    float distance = transform.position.x - Target.transform.position.x;
                    if (distance > 0f && distance < 0.5f)
                    {
                        LunaCombat.Move(this, Vector3.right * elapsed);
                    }
                }
            }
        }
        private void updatePlayerAura()
        {
            mPlayerAuraMoveBonus = 0f;
            GameObject playerObject = LunaSession.Current.LunaPlayer;
            UnitLogic player = From(playerObject);
            bool bEligible = UnitSide == EUnitSide.Allied && (UnitType == EUnitType.Hero || UnitType == EUnitType.Soldier)
                && LunaCombat.IsInCombat(this) && LunaCombat.IsAlive(playerObject)
                && player.Data.RoundID == Data.RoundID;
            int auraLevel = bEligible ? player.Data.AuraLevel : 0;
            float range = 2f + Defined.ADD_AURORA_RANGE_VALUE * auraLevel;
            if (bEligible && Vector3.Distance(transform.position, playerObject.transform.position) < range)
            {
                mPlayerAuraMoveBonus = Mathf.Max(0, auraLevel - 1) * 0.15f;
                if (mPlayerAuraEffectID == 0 && GetLunaAssetBundle().MiniPlayerEffectForUnit != null)
                {
                    GameObject prefab = GetLunaAssetBundle().MiniPlayerEffectForUnit;
                    EffectData effect = EffectData.Create(transform.position, ID, true, Data.RoundID);
                    effect.bLoop = true;
                    effect.Lifetime = 0f;
                    mPlayerAuraEffectID = LunaSpawn.Show<EffectLogic>(prefab, effect);
                }
            }
            else if (mPlayerAuraEffectID != 0)
            {
                LunaSpawn.Cancel(mPlayerAuraEffectID);
                mPlayerAuraEffectID = 0;
            }
        }
        protected override void OnHide(bool bShutdown, object userData)
        {
            try
            {
                DestroyCombatFsm();
                StopAllCoroutines();
                OnUnitHidden();
            }
            finally
            {
                mActiveUnits.Remove(this);
                try
                {
                    ReleaseData();
                }
                finally { Data = null; base.OnHide(bShutdown, userData); }
            }
        }
        protected override void OnRecycle()
        {
            try
            {
                DestroyCombatFsm();
            }
            finally
            {
                StopAllCoroutines();
                mActiveUnits.Remove(this);
                try
                {
                    ReleaseData();
                }
                finally { Data = null; base.OnRecycle(); }
            }
        }
    }
}
