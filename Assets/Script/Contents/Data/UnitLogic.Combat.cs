using System;
using GameFramework.Fsm;
using Spine;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    public partial class UnitLogic
    {
        private IFsm<UnitLogic> mCombatFsm;
        private bool mbAttackCritical;
        private bool mbAttackInProgress;
        private bool mbSkillInProgress;
        private bool mbDeathStarted;
        private bool mbDeathNotificationSent;
        public bool IsAttackInProgress => mbAttackInProgress;

        private void clearPendingBasicStun()
        {
            bIsStunAttack = false;
            nextStunDuring = 0f;
        }
        public virtual bool HasAutomaticSkill => false;
        protected void FinishSkillExecution()
        {
            mbSkillInProgress = false;
        }

        protected virtual void CreateCombatFsm()
        {
            mCombatFsm = GameEntry.GetComponentOrNull<FsmComponent>().CreateFsm(ID.ToString(), this,
                new UnitIdleState(), new UnitMoveState(), new UnitAttackState(), new UnitSkillState(),
                new UnitHitState(), new UnitDeathState(), new UnitLobbyState());
            mCombatFsm.Start<UnitIdleState>();
        }
        protected virtual void DestroyCombatFsm()
        {
            if (mCombatFsm == null)
            {
                return;
            }

            IFsm<UnitLogic> retiring = mCombatFsm;
            mCombatFsm = null;
            FsmComponent component = GameEntry.GetComponentOrNull<FsmComponent>();
            if (component != null)
            {
                component.DestroyFsm(retiring);
            }
        }
        public void ResetAnimation()
        {
            mbAttackCritical = mbAttackInProgress = mbSkillInProgress = mbDeathStarted = false;
            clearPendingBasicStun();
            if (Animation == null)
            {
                return;
            }

            Animation.AnimationState.ClearTracks();
            Animation.timeScale = 1f;
            Animation.Skeleton.SetToSetupPose();
            SetAnimation("idle", true);
        }
        public void SetAnimation(string name, bool bLoop = false)
        {
            if (Animation == null || Animation.Skeleton.Data.FindAnimation(name) == null)
            {
                return;
            }

            if (Animation.AnimationName != name)
            {
                Animation.AnimationState.SetAnimation(0, name, bLoop);
            }
        }
        public void RefreshTarget()
        {
            if (Data == null || bIsStun || unitState.bIsLobbyMove)
            {
                return;
            }

            UnitLogic current = Target;
            float direction = UnitSide == EUnitSide.Enemy ? -1f : 1f;
            if (current != null && current.Data != null && current.Data.RoundID == Data.RoundID && current.UnitSide != UnitSide
                && current.IsAvailable && !current.IsHiding && current.stat.Hp > 0f)
            {
                // An explicit taunt can redirect an adjacent enemy behind its normal marching direction.
                float distance = Mathf.Abs(current.transform.position.x - transform.position.x);
                if (distance <= stat.AttackRange && !current.unitState.bIsLobbyMove)
                {
                    return;
                }
            }
            Data.TargetID = 0;
            UnitLogic nearest = null;
            UnitLogic tower = null;
            float best = stat.AttackRange;
            float towerDistance = stat.AttackRange;
            foreach (UnitLogic candidate in mActiveUnits)
            {
                if (candidate == null || candidate == this || candidate.Data == null || candidate.IsHiding
                    || candidate.Data.RoundID != Data.RoundID || candidate.UnitSide == UnitSide
                    || candidate.stat.Hp <= 0f || candidate.unitState.bIsLobbyMove)
                {
                    continue;
                }

                float offset = candidate.transform.position.x - transform.position.x;
                float distance = this is PlayerLogic ? Mathf.Abs(offset) : offset * direction;
                if (distance < 0f)
                {
                    continue;
                }

                if (candidate.hitPriority == EHitPriority.TOWER)
                {
                    if (distance <= towerDistance)
                    {
                        tower = candidate;
                        towerDistance = distance;
                    }
                }
                else if (distance <= best)
                {
                    nearest = candidate;
                    best = distance;
                }
            }
            Data.TargetID = nearest != null ? nearest.ID : tower != null ? tower.ID : 0;
        }
        internal Type SelectCombatState()
        {
            if (stat.Hp <= 0f || unitState.bIsDeath)
            {
                return typeof(UnitDeathState);
            }

            if (unitState.bIsDamaged && !unitState.bIsSuperArmour)
            {
                return typeof(UnitHitState);
            }

            if (unitState.bIsLobbyMove)
            {
                return typeof(UnitLobbyState);
            }

            if (bIsStun)
            {
                return typeof(UnitIdleState);
            }

            RefreshTarget();
            if (mbAttackInProgress || mbSkillInProgress || unitState.bIsActionDelay)
            {
                return typeof(UnitIdleState);
            }

            if (HasAutomaticSkill && stat.Mp >= 100f && (!unitState.bIsTargetingSkill || Target != null))
            {
                return typeof(UnitSkillState);
            }

            if (Target != null && stat.AttackRange > 0f)
            {
                return typeof(UnitAttackState);
            }

            return stat.MoveSpeed != 0f ? typeof(UnitMoveState) : typeof(UnitIdleState);
        }
        public virtual void MoveCombat(float direction, float elapsed)
        {
            if (!LunaCombat.IsInCombat(this) || bIsStun)
            {
                return;
            }

            LunaCombat.Move(this, Vector3.right * (Mathf.Abs(stat.MoveSpeed) + mPlayerAuraMoveBonus) * direction * elapsed);
            SetAnimation(Animation != null && Animation.Skeleton.Data.FindAnimation("move") != null ? "move" : "idle", true);
        }
        public virtual void BeginAttack()
        {
            if (Data == null || Target == null || mbAttackInProgress || bIsStun)
            {
                return;
            }

            mbAttackInProgress = true;
            clearPendingBasicStun();
            mbAttackCritical = Defined.CanProbability(stat.CriticalActuationProbability);
            unitState.bIsActionDelay = true;
            stat.AttackDelayTime = -Mathf.Max(0.01f, stat.AttackSpeed);
            if (bIsWarf && Target != null)
            {
                float direction = UnitSide == EUnitSide.Enemy ? -1f : 1f;
                float distance = (Target.transform.position.x - transform.position.x) * direction;
                if (distance > warfRange)
                {
                    LunaCombat.Move(this, Vector3.right * direction * (distance - warfRange));
                }
            }
            if (Animation == null || Animation.Skeleton.Data.FindAnimation("attack") == null)
            {
                OnAttackAnimationEvent();
                mbAttackInProgress = false;
                return;
            }
            Animation.timeScale = stat.AttackSpeed < 1f ? 1f / Mathf.Max(0.01f, stat.AttackSpeed) : 1f;
            SetAnimation(mbAttackCritical && Animation.Skeleton.Data.FindAnimation("attack02") != null ? "attack02" : "attack");
        }
        public virtual void BeginSkill()
        {
            if (Data == null || mbSkillInProgress || bIsStun)
            {
                return;
            }

            mbSkillInProgress = true;
            if (Animation != null && Animation.Skeleton.Data.FindAnimation("skill") != null)
            {
                SetAnimation("skill");
            }
            else
            {
                OnSkillAnimationEvent();
                mbSkillInProgress = false;
            }
        }
        public void BeginDamaged()
        {
            mbAttackInProgress = mbSkillInProgress = false;
            clearPendingBasicStun();
            if (Animation != null && Animation.Skeleton.Data.FindAnimation("damage") != null)
            {
                SetAnimation("damage");
            }
            else
            {
                unitState.bIsDamaged = false;
            }
        }
        public virtual void BeginDeath()
        {
            if (mbDeathStarted)
            {
                return;
            }

            mbDeathStarted = true;
            mbAttackInProgress = mbSkillInProgress = false;
            clearPendingBasicStun();
            StopAllCoroutines();
            OnUnitDying();
            if (Animation != null && Animation.Skeleton.Data.FindAnimation("death") != null)
            {
                SetAnimation("death");
            }
            else
            {
                CompleteDeath();
            }
        }
        protected virtual void OnUnitDying()
        {
        }
        protected virtual void CompleteDeath()
        {
            if (Data == null || IsHiding || mbDeathNotificationSent)
            {
                return;
            }

            mbDeathNotificationSent = true;
            unitState.bIsDeath = true;
            if (Data.InitialMode == EUnitSpawnMode.Battle && !unitState.bIsLobbyMove)
            {
                GameEntry.GetComponentOrNull<EventComponent>().Fire(this,
                                UnitDiedEventArgs.Create(ID, Data.RoundID, UnitSide, hitPriority, transform.position));
            }

            DeathRelease();
            SafeHide();
        }
        private void handleAnimationEvent(TrackEntry track, Spine.Event e)
        {
            if (Data == null || IsHiding || stat.Hp <= 0f || unitState.bIsLobbyMove)
            {
                return;
            }

            if (bIsStun)
            {
                return;
            }
            // Mixing-out tracks can still emit callbacks after a new action has taken ownership.
            if (Animation == null || !ReferenceEquals(track, Animation.AnimationState.GetCurrent(0)))
            {
                return;
            }

            if (e.Data.Name == "attack")
            {
                OnAttackAnimationEvent();
            }
            else if (e.Data.Name == "skill")
            {
                OnSkillAnimationEvent();
            }
        }
        protected virtual void OnAttackAnimationEvent()
        {
            // A proc belongs to this swing, even if its marker finds no valid receiver.
            float stunSeconds = bIsStunAttack ? nextStunDuring : 0f;
            clearPendingBasicStun();
            UnitLogic target = Target;
            if (target == null || target.Data == null || target.stat.Hp <= 0f || target.IsHiding)
            {
                return;
            }

            float damage = stat.AttackDamage * (mbAttackCritical ? stat.CriticalMultiples : 1f);
            if (View.Projectile != null)
            {
                foreach (GameObject point in ProjecttileCreateLocations)
                {
                    ProjectileData data = ProjectileData.Create(View.Projectile, ID, target.ID, point.transform.position, damage,
                        mbAttackCritical, false, stunSeconds, Data.RoundID);
                    LunaSpawn.Show<ProjectileLogic>(View.Projectile, data);
                }
            }
            else
            {
                target.AttackRecursive(gameObject, damage, mbAttackCritical);
                if (stunSeconds > 0f)
                {
                    target.TakeStun(stunSeconds);
                }
            }
            GetAttackSound();
            PlayOneSound(AttackSoundClip != null ? AttackSoundClip : GetLunaAssetBundle().sound_hit);
        }
        protected virtual void OnSkillAnimationEvent()
        {
            stat.Mp = 0f;
            unitState.bIsSkillActivaion = true;
            unitState.bIsActionDelay = true;
            stat.AttackDelayTime = -Mathf.Max(0.01f, stat.AttackSpeed);
        }
        private void handleAnimationComplete(TrackEntry track)
        {
            if (Data == null || IsHiding)
            {
                return;
            }
            // In particular, an old attack completion must not replace the current death with idle.
            if (Animation == null || !ReferenceEquals(track, Animation.AnimationState.GetCurrent(0)))
            {
                return;
            }

            OnAnimationComplete(track);
        }
        protected virtual void OnAnimationComplete(TrackEntry track)
        {
            string name = track.Animation.Name;
            if (name == "death")
            {
                CompleteDeath();
                return;
            }
            if (name == "damage")
            {
                unitState.bIsDamaged = false;
            }

            if (name == "attack" || name == "attack02" || name == "attack2")
            {
                mbAttackInProgress = false;
                clearPendingBasicStun();
            }
            if (name == "skill")
            {
                mbSkillInProgress = false;
            }

            if (name != "idle" && name != "move" && name != "skill_loop" && name != "defense" && name != "defense_ready")
            {
                SetAnimation("idle", true);
            }
        }
    }

    public abstract class UnitCombatState : FsmState<UnitLogic>
    {
        protected override void OnUpdate(IFsm<UnitLogic> fsm, float elapsed, float realElapsed)
        {
            UnitLogic owner = fsm.Owner;
            if (!owner.IsAvailable || owner.IsHiding || owner.Data == null)
            {
                return;
            }

            Type next = owner.SelectCombatState();
            if (next != GetType())
            {
                ChangeState(fsm, next);
                return;
            }
            Execute(owner, elapsed);
        }
        protected virtual void Execute(UnitLogic actor, float elapsed)
        {
        }
    }
    public sealed class UnitIdleState : UnitCombatState
    {
    }
    public sealed class UnitMoveState : UnitCombatState
    {
        protected override void Execute(UnitLogic actor, float elapsed) => actor.MoveCombat(actor.UnitSide == EUnitSide.Enemy ? -1f : 1f, elapsed);
    }
    public sealed class UnitAttackState : UnitCombatState
    {
        protected override void OnEnter(IFsm<UnitLogic> fsm)
        {
            fsm.Owner.BeginAttack();
        }
    }
    public sealed class UnitSkillState : UnitCombatState
    {
        protected override void OnEnter(IFsm<UnitLogic> fsm)
        {
            fsm.Owner.BeginSkill();
        }
    }
    public sealed class UnitHitState : UnitCombatState
    {
        protected override void OnEnter(IFsm<UnitLogic> fsm)
        {
            fsm.Owner.BeginDamaged();
        }
    }
    public sealed class UnitDeathState : UnitCombatState
    {
        protected override void OnEnter(IFsm<UnitLogic> fsm)
        {
            fsm.Owner.BeginDeath();
        }
    }
    public sealed class UnitLobbyState : UnitCombatState
    {
        protected override void Execute(UnitLogic actor, float elapsed)
        {
            if (actor.unitState.bIsLobbyStartMove)
            {
                actor.transform.position += Vector3.right * 5f * elapsed;
            }
            else if (actor.unitState.bIsLobbyBackMove)
            {
                actor.transform.position += Vector3.left * 5f * elapsed;
            }
        }
    }
}
