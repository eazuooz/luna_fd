using System;
using GameFramework.Fsm;
using Spine;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    /// <summary>Native player entity. One per-life FSM owns movement, combat and death decisions.</summary>
    public class PlayerLogic : UnitLogic
    {
        private IFsm<PlayerLogic> mPlayerFsm;
        private int mAuraID;
        private bool mbDeathNotified;
        private float mAttackDeadline;
        public int Moving
        {
            get; private set;
        }
        public virtual float IncomeMultiplier => 1f;
        public PlayerAbilityController Abilities
        {
            get; private set;
        }
        public string CurrentStateName
        {
            get; internal set;
        }
        public UnitLogic AllyTower => Data != null ? FindOrNull(Data.AllyTowerID) : null;

        protected override void ConfigureUnitForSpawn()
        {
            base.ConfigureUnitForSpawn();
            Moving = 0;
            mbDeathNotified = false;
            mAttackDeadline = 0f;
            CurrentStateName = "ready";
            GameObject aura = View.GetPrefabOrNull("buffPrefab");
            if (aura != null)
            {
                EffectData data = EffectData.Create(transform.position + Vector3.down * 0.1f, ID, true, Data.RoundID);
                data.Rotation = Quaternion.Euler(-90f, 0f, 0f);
                data.Lifetime = 0f;
                data.bLoop = true;
                mAuraID = data.ID;
                LunaSpawn.Show<EffectLogic>(aura, data);
            }
        }

        protected override void CreateCombatFsm()
        {
            DestroyCombatFsm();
            Abilities?.Dispose();
            Abilities = new PlayerAbilityController(this);
            mPlayerFsm = GameEntry.GetComponentOrNull<FsmComponent>().CreateFsm("LunaPlayer/" + ID, this,
                new PlayerIdleState(), new PlayerMoveState(), new PlayerAttackState(), new PlayerHitState(), new PlayerSkillState(), new PlayerDeathState());
            mPlayerFsm.Start<PlayerIdleState>();
        }

        protected override void DestroyCombatFsm()
        {
            if (mPlayerFsm == null)
            {
                return;
            }

            FsmComponent manager = GameEntry.GetComponentOrNull<FsmComponent>();
            if (manager != null && !mPlayerFsm.IsDestroyed)
            {
                manager.DestroyFsm(mPlayerFsm);
            }

            mPlayerFsm = null;
        }

        public void SetMovement(int direction)
        {
            int next = Math.Sign(direction);
            if (Moving != next && next != 0)
            {
                ResetAnimation();
            }

            Moving = next;
        }
        public void LMove() => SetMovement(-1);
        public void RMove() => SetMovement(1);
        public void NMove() => SetMovement(0);

        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            if (Data != null && !IsHiding)
            {
                Abilities?.Tick(elapsed);
            }
        }

        protected override void OnAttackAnimationEvent()
        {
            base.OnAttackAnimationEvent();
            Abilities?.OnAttack();
        }

        internal Type SelectPlayerState()
        {
            if (stat.Hp <= 0f || unitState.bIsDeath)
            {
                return typeof(PlayerDeathState);
            }

            if (bIsStun || (unitState.bIsDamaged && !unitState.bIsSuperArmour))
            {
                return typeof(PlayerHitState);
            }

            if (unitState.bIsLobbyMove || unitState.bIsLobbyStartMove || unitState.bIsLobbyBackMove)
            {
                return typeof(PlayerIdleState);
            }

            if (Moving != 0)
            {
                return typeof(PlayerMoveState);
            }

            if (unitState.bIsSkillActivaion)
            {
                return typeof(PlayerSkillState);
            }

            if (IsAttackInProgress && Time.time < mAttackDeadline)
            {
                return typeof(PlayerAttackState);
            }

            if (IsAttackInProgress)
            {
                ResetAnimation();
            }

            RefreshTarget();
            if (Target != null && !unitState.bIsActionDelay && Mathf.Abs(Target.transform.position.x - transform.position.x) <= stat.AttackRange)
            {
                return typeof(PlayerAttackState);
            }

            return typeof(PlayerIdleState);
        }

        internal void EnterPlayerAttack()
        {
            if (Animation != null && Target != null)
            {
                float offset = Target.transform.position.x - transform.position.x;
                if (Mathf.Abs(offset) > 0.001f)
                {
                    Animation.Skeleton.ScaleX = Mathf.Sign(offset) * Mathf.Abs(Animation.Skeleton.ScaleX);
                }
            }
            mAttackDeadline = Time.time + Mathf.Max(1f, stat.AttackSpeed * 3f);
            BeginAttack();
        }

        internal void TickPlayerMovement(float elapsed)
        {
            if (unitState.bIsLobbyStartMove || unitState.bIsLobbyBackMove)
            {
                int direction = unitState.bIsLobbyBackMove ? -1 : 1;
                if (Animation != null)
                {
                    Animation.Skeleton.ScaleX = direction;
                }

                transform.position += Vector3.right * direction * 5f * elapsed;
                return;
            }
            if (unitState.bIsLobbyMove || Moving == 0 || bIsStun)
            {
                return;
            }

            if (Animation != null)
            {
                Animation.Skeleton.ScaleX = Moving;
            }

            if (Target != null)
            {
                float distanceAhead = (Target.transform.position.x - transform.position.x) * Moving;
                if (distanceAhead >= 0f && distanceAhead <= 1f)
                {
                    return;
                }
            }
            float previousX = transform.position.x;
            MoveCombat(Moving, elapsed);
            LunaGame round = LunaScenes.CurrentGame;
            if (Moving < 0 && transform.position.x < previousX - 0.001f && round?.PlayerEntityID == ID)
            {
                round.RecordRetreat();
            }
        }

        protected override void OnAnimationComplete(TrackEntry entry)
        {
            if (entry.Animation.Name == "skill")
            {
                unitState.bIsSkillActivaion = false;
            }

            if (entry.Animation.Name == "death")
            {
                notifyDeath();
            }

            base.OnAnimationComplete(entry);
        }

        private void notifyDeath()
        {
            if (mbDeathNotified || Data == null || Data.InitialMode == EUnitSpawnMode.Preview || stat.Hp > 0f)
            {
                return;
            }

            mbDeathNotified = true;
            EventComponent events = GameEntry.GetComponentOrNull<EventComponent>();
            if (events != null)
            {
                events.Fire(this, PlayerDiedEventArgs.Create(ID, Data.RoundID, Data.AllyTowerID, Mathf.Max(0f, stat.SpawnDelayTime)));
            }
        }

        protected override void OnUnitDying()
        {
            Moving = 0;
            Abilities?.Dispose();
            Abilities = null;
            LunaSpawn.Cancel(mAuraID);
            mAuraID = 0;
            base.OnUnitDying();
        }

        protected override void OnUnitHidden()
        {
            notifyDeath();
            Moving = 0;
            Abilities?.Dispose();
            Abilities = null;
            LunaSpawn.Cancel(mAuraID);
            mAuraID = 0;
            base.OnUnitHidden();
        }
    }

    internal abstract class PlayerState : FsmState<PlayerLogic>
    {
        protected override void OnEnter(IFsm<PlayerLogic> fsm)
        {
            base.OnEnter(fsm);
            fsm.Owner.CurrentStateName = GetType().Name;
            Enter(fsm.Owner);
        }
        protected override void OnUpdate(IFsm<PlayerLogic> fsm, float elapsed, float realElapsed)
        {
            PlayerLogic player = fsm.Owner;
            if (player.IsHiding || !player.IsAvailable || player.Data == null)
            {
                return;
            }

            Type next = player.SelectPlayerState();
            if (next != GetType())
            {
                ChangeState(fsm, next);
                return;
            }
            Tick(player, elapsed);
        }
        protected virtual void Enter(PlayerLogic player)
        {
        }
        protected virtual void Tick(PlayerLogic player, float elapsed)
        {
        }
    }

    internal sealed class PlayerIdleState : PlayerState
    {
        protected override void Enter(PlayerLogic player) => player.SetAnimation("idle", true);
        protected override void Tick(PlayerLogic player, float elapsed) => player.TickPlayerMovement(elapsed);
    }
    internal sealed class PlayerMoveState : PlayerState
    {
        protected override void Enter(PlayerLogic player) => player.SetAnimation("idle", true);
        protected override void Tick(PlayerLogic player, float elapsed) => player.TickPlayerMovement(elapsed);
    }
    internal sealed class PlayerAttackState : PlayerState
    {
        protected override void Enter(PlayerLogic player) => player.EnterPlayerAttack();
    }
    internal sealed class PlayerHitState : PlayerState
    {
        protected override void Enter(PlayerLogic player) => player.BeginDamaged();
    }
    internal sealed class PlayerSkillState : PlayerState
    {
        protected override void Enter(PlayerLogic player) => player.BeginSkill();
    }
    internal sealed class PlayerDeathState : PlayerState
    {
        protected override void Enter(PlayerLogic player) => player.BeginDeath();
    }
}
