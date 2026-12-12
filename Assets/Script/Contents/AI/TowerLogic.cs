using System.Linq;
using UnityEngine;

namespace Luna.Gameplay
{
    /// <summary>Tower combat, including its authored turret, belongs to one native unit/FSM.</summary>
    public sealed class TowerLogic : UnitLogic
    {
        private TowerData mTowerData;
        private Transform mTurretMuzzle;
        public override bool HasAutomaticSkill => false;

        protected override void ConfigureUnitForSpawn()
        {
            base.ConfigureUnitForSpawn();
            mTowerData = (((Data as TowerData) is { } coalescedValue1) ? (TowerData)coalescedValue1 : throw new System.ArgumentException("TowerLogic requires TowerData."));
            mTurretMuzzle = GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "AttackPos");
            if (mTowerData.Turret != ETurretKind.None)
            {
                stat.AttackRange = mTowerData.TurretRange;
                stat.AttackSpeed = mTowerData.TurretInterval;
            }
        }

        public override void BeginAttack()
        {
            if (mTowerData != null && mTowerData.Turret != ETurretKind.None)
            {
                stat.AttackSpeed = mTowerData.TurretInterval;
            }

            base.BeginAttack();
        }

        protected override void OnAttackAnimationEvent()
        {
            if (mTowerData == null || mTowerData.Turret == ETurretKind.None)
            {
                base.OnAttackAnimationEvent();
                return;
            }
            UnitLogic target = Target;
            if (target == null || target.IsHiding || target.stat.Hp <= 0f)
            {
                return;
            }

            Vector3 position = mTurretMuzzle != null ? mTurretMuzzle.position : transform.position;
            ProjectileData shot = ProjectileData.Create(mTowerData.TurretProjectile, ID, target.ID, position,
                mTowerData.TurretDamage, false, false, mTowerData.TurretStun, Data.RoundID);
            LunaSpawn.Show<ProjectileLogic>(mTowerData.TurretProjectile, shot);
            PlayOneSound(mTowerData.TurretSound);
        }

        protected override void OnUnitHidden()
        {
            mTowerData = null;
            mTurretMuzzle = null;
            base.OnUnitHidden();
        }
    }
}
