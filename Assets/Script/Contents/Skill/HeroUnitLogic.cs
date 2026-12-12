using System;
using System.Collections.Generic;
using UnityEngine;

namespace Luna.Gameplay
{
    /// <summary>A hero is the actual native unit entity, not a second component driven by an adapter.</summary>
    public class HeroUnitLogic : UnitLogic
    {
        protected UnitLogic status => this;
        protected bool bSkill_In_Action;
        protected bool bSkill_In_Move;
        public bool IsRankReady
        {
            get; private set;
        }
        public override bool HasAutomaticSkill => !bSkill_In_Action && stat.Stamina > 0f;
        private sealed class Summon
        {
            public int ID; public GameObject Prefab; public bool bShown;
        }
        private readonly List<Summon> mSummons = new List<Summon>();

        protected override void ConfigureUnitForSpawn()
        {
            base.ConfigureUnitForSpawn();
            IsRankReady = false;
            bSkill_In_Action = bSkill_In_Move = false;
            switch (ultState)
            {
                case EUltState.ULT2:
                    ULT2();
                    break;
                case EUltState.ULT1:
                    ULT1();
                    break;
                case EUltState.STAR5:
                    STAR5();
                    break;
                case EUltState.STAR4:
                case EUltState.STAR3:
                    STAR3();
                    break;
                default:
                    STAR1();
                    break;
            }
            IsRankReady = true;
            HeroPartyEffects.Register(this);
        }
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            if (!IsRankReady || !LunaCombat.IsInCombat(this))
            {
                return;
            }

            if (!bSkill_In_Action && unitState.bIsSkillActivaion)
            {
                unitState.bIsSkillActivaion = false;
                Skill();
            }
            if (bSkill_In_Move)
            {
                SkillMove();
            }
        }
        protected override void OnUnitHidden()
        {
            stopHeroEffects();
            base.OnUnitHidden();
        }
        protected override void OnUnitDying()
        {
            stopHeroEffects();
            base.OnUnitDying();
        }
        private void stopHeroEffects()
        {
            IsRankReady = false;
            try
            {
                AfterDeath();
            }
            finally
            {
                HeroPartyEffects.Unregister(this);
                foreach (Summon summon in mSummons)
                {
                    LunaSpawn.Cancel(summon.ID);
                }

                mSummons.Clear();
                bSkill_In_Action = bSkill_In_Move = false;
            }
        }
        protected int CountSummons(GameObject prefab)
        {
            mSummons.RemoveAll(item => item.bShown && LunaSpawn.FindOrNull<UnitLogic>(item.ID) == null);
            int count = 0;
            foreach (Summon summon in mSummons)
            {
                if (summon.Prefab == prefab)
                {
                    count++;
                }
            }

            return count;
        }
        protected int SpawnSummon(GameObject prefab, Vector3 position, Action<UnitData> configure = null, GameObject effect = null)
        {
            if (prefab == null)
            {
                throw new InvalidOperationException("Hero summon binding is missing: " + GetType().Name);
            }

            UnitData data = UnitData.CreateFrom(prefab.GetComponent<UnitView>(), LunaCombat.ClampPosition(this, position));
            data.OwnerID = ID;
            data.RoundID = Data.RoundID;
            data.Side = UnitSide;
            configure?.Invoke(data);
            Summon initializedValue = new Summon();
            initializedValue.ID = data.ID;
            initializedValue.Prefab = prefab;
            Summon summon = initializedValue;
            mSummons.Add(summon); // Also count pending asynchronous requests against the live cap.
            int ownerID = ID;
            return LunaSpawn.Show<UnitLogic>(prefab, data, actor =>
            {
                summon.bShown = true;
                if (ID != ownerID || Data == null || IsHiding)
                {
                    actor.SafeHide();
                    return;
                }
                if (effect != null)
                {
                    LunaEffects.Show(effect, actor.transform.position, actor.ID, true);
                }
            }, error => { mSummons.Remove(summon); Debug.LogError(error); });
        }
        public virtual void Skill()
        {
        }
        public virtual void SkillMove()
        {
        }
        public virtual void STAR1()
        {
        }
        public virtual void STAR3()
        {
            STAR1();
        }
        public virtual void STAR5()
        {
            STAR3();
        }
        public virtual void ULT1()
        {
            STAR5();
        }
        public virtual void ULT2()
        {
            ULT1();
        }
        public virtual void AfterDeath()
        {
        }
    }
}
