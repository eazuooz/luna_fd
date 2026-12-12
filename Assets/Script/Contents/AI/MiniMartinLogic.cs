using System;
using GameFramework.Fsm;
using Spine;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    /// <summary>Damageable summoned bomb. Native FSM owns travel, fuse animation and one impact.</summary>
    public class MiniMartinLogic : UnitLogic
    {
        private IFsm<MiniMartinLogic> mSummonFsm;
        private bool mbExploding;
        private bool mbDetonated;
        private float mFuseAge;
        private int mExplosionTargetID;
        private float mMoveSpeed;
        private float mTriggerRange;
        private float mDamage;
        private GameObject mExplosionEffect;
        protected virtual bool IsFlying => false;
        protected virtual string ExplosionAnimation => "death";

        protected override void ConfigureUnitForSpawn()
        {
            base.ConfigureUnitForSpawn();
            mbExploding = mbDetonated = false;
            mFuseAge = 0f;
            mExplosionTargetID = 0;
            mMoveSpeed = Mathf.Max(0f, Data.SummonMoveSpeed);
            mTriggerRange = Mathf.Max(0.1f, Data.SummonRange);
            mDamage = Mathf.Max(0f, Data.SummonDamage);
            mExplosionEffect = Data.ImpactEffect;
        }

        protected override void CreateCombatFsm()
        {
            DestroyCombatFsm();
            mSummonFsm = GameEntry.GetComponentOrNull<FsmComponent>().CreateFsm("LunaSummonBomb/" + ID, this,
                new SummonTravelState(), new SummonFuseState(), new SummonDeadState());
            mSummonFsm.Start<SummonTravelState>();
        }

        protected override void DestroyCombatFsm()
        {
            if (mSummonFsm == null)
            {
                return;
            }

            FsmComponent component = GameEntry.GetComponentOrNull<FsmComponent>();
            if (component != null && !mSummonFsm.IsDestroyed)
            {
                component.DestroyFsm(mSummonFsm);
            }

            mSummonFsm = null;
        }

        internal Type SelectSummonState()
        {
            if (stat.Hp <= 0f || unitState.bIsDeath)
            {
                return typeof(SummonDeadState);
            }

            return mbExploding ? typeof(SummonFuseState) : typeof(SummonTravelState);
        }

        internal void Travel(float elapsed)
        {
            if (Data.OwnerID != 0 && FindOrNull(Data.OwnerID) == null)
            {
                SafeHide();
                return;
            }
            if (unitState.bIsLobbyMove || bIsStun)
            {
                SetAnimation("idle", true);
                return;
            }
            UnitLogic closest = null;
            float distance = float.PositiveInfinity;
            foreach (UnitLogic candidate in ActiveUnits)
            {
                if (candidate == this || !LunaCombat.IsInCombat(candidate) || candidate.Data.RoundID != Data.RoundID || candidate.UnitSide == UnitSide)
                {
                    continue;
                }

                float candidateDistance = Mathf.Abs(candidate.transform.position.x - transform.position.x);
                if (candidateDistance <= mTriggerRange && candidateDistance < distance)
                {
                    closest = candidate;
                    distance = candidateDistance;
                }
            }
            if (closest != null)
            {
                mExplosionTargetID = closest.ID;
                mbExploding = true;
                return;
            }
            SetAnimation(IsFlying ? "idle" : "run", true);
            int direction = UnitSide == EUnitSide.Enemy ? -1 : 1;
            Vector3 desired = transform.position + Vector3.right * direction * mMoveSpeed * elapsed;
            if (IsFlying)
            {
                bool bAboveAlly = false;
                foreach (UnitLogic candidate in ActiveUnits)
                {
                    if (candidate != this && LunaCombat.IsInCombat(candidate) && candidate.Data.RoundID == Data.RoundID && candidate.UnitSide == UnitSide && Mathf.Abs(candidate.transform.position.x - transform.position.x) < 2f)
                    {
                        bAboveAlly = true;
                        break;
                    }
                }

                desired.y = Mathf.MoveTowards(desired.y, bAboveAlly ? 0f : 3f, mMoveSpeed * 1.5f * elapsed);
            }
            transform.position = LunaCombat.ClampPosition(this, desired);
        }

        internal void StartFuse()
        {
            mFuseAge = 0f;
            SetAnimation(ExplosionAnimation, false);
        }
        internal void TickFuse(float elapsed)
        {
            // Missing/broken animation cannot leave an armed bomb alive forever.
            mFuseAge += elapsed;
            if (mFuseAge >= 5f)
            {
                detonate();
            }
        }

        protected override void OnAnimationComplete(TrackEntry entry)
        {
            if (mbExploding && entry.Animation.Name == ExplosionAnimation)
            {
                detonate();
                return;
            }
            base.OnAnimationComplete(entry);
        }

        private void detonate()
        {
            if (mbDetonated || IsHiding || Data == null)
            {
                return;
            }

            mbDetonated = true;
            UnitLogic target = FindOrNull(mExplosionTargetID);
            if (LunaCombat.IsInCombat(target) && target.Data.RoundID == Data.RoundID && target.UnitSide != UnitSide)
            {
                target.AttackRecursive(gameObject, mDamage, true, true);
            }

            if (mExplosionEffect != null)
            {
                Transform anchor = transform.Find("AttackPos");
                LunaSpawn.Show<EffectLogic>(mExplosionEffect, EffectData.Create(anchor != null ? anchor.position : transform.position, 0, false, Data.RoundID));
            }
            SafeHide();
        }

        protected override void OnUnitHidden()
        {
            mbExploding = false;
            mbDetonated = true;
            mExplosionTargetID = 0;
            mExplosionEffect = null;
            base.OnUnitHidden();
        }
    }

    public sealed class MartinLogic : MiniMartinLogic
    {
        protected override bool IsFlying => true;
        protected override string ExplosionAnimation => "attack";
    }

    internal abstract class SummonBombState : FsmState<MiniMartinLogic>
    {
        protected override void OnUpdate(IFsm<MiniMartinLogic> fsm, float elapsed, float realElapsed)
        {
            if (fsm.Owner.IsHiding || fsm.Owner.Data == null)
            {
                return;
            }

            Type next = fsm.Owner.SelectSummonState();
            if (next != GetType())
            {
                ChangeState(fsm, next);
                return;
            }
            Tick(fsm.Owner, elapsed);
        }
        protected virtual void Tick(MiniMartinLogic owner, float elapsed)
        {
        }
    }
    internal sealed class SummonTravelState : SummonBombState
    {
        protected override void Tick(MiniMartinLogic owner, float elapsed) => owner.Travel(elapsed);
    }
    internal sealed class SummonFuseState : SummonBombState
    {
        protected override void OnEnter(IFsm<MiniMartinLogic> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner.StartFuse();
        }
        protected override void Tick(MiniMartinLogic owner, float elapsed) => owner.TickFuse(elapsed);
    }
    internal sealed class SummonDeadState : SummonBombState
    {
        protected override void OnEnter(IFsm<MiniMartinLogic> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner.BeginDeath();
        }
    }
}
