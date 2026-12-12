using System;
using UnityEngine;

namespace Luna.Gameplay
{
    /// <summary>Native projectile lifecycle. No caller patches fields after asynchronous Show.</summary>
    public class ProjectileLogic : EntityLogicBase
    {
        public ProjectileData Data
        {
            get; private set;
        }
        protected float FlightAge
        {
            get; private set;
        }
        private float mSpeed;
        private bool mbImpacted;
        private Transform mSprite;

        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            mSprite = transform.Find("Sprite");
        }

        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            Data = (((userData as ProjectileData) is { } coalescedValue1) ? (ProjectileData)coalescedValue1 : throw new ArgumentException("ProjectileLogic requires ProjectileData."));
            FlightAge = 0f;
            mSpeed = Data.Speed;
            mbImpacted = false;
        }

        protected override void OnUpdate(float elapsedSeconds, float realElapsedSeconds)
        {
            base.OnUpdate(elapsedSeconds, realElapsedSeconds);
            if (IsHiding || Data == null)
            {
                return;
            }

            FlightAge += elapsedSeconds;
            UnitLogic target = UnitLogic.FindOrNull(Data.TargetID);
            UnitLogic attacker = UnitLogic.FindOrNull(Data.AttackerID);
            // An ID names one entity life. A reused GameObject cannot become this shot's target or shooter.
            if (FlightAge >= Data.Lifetime || !living(target) || !living(attacker))
            {
                SafeHide();
                return;
            }
            UpdateFlight(target, elapsedSeconds);
        }

        protected virtual void UpdateFlight(UnitLogic target, float elapsedSeconds)
        {
            Vector3 destination = target.ProjecttileArrivalLocation != null ? target.ProjecttileArrivalLocation.transform.position : target.transform.position;
            Vector3 before = transform.position;
            if (Vector3.Distance(before, destination) <= 0.2f)
            {
                Impact(target);
                return;
            }
            mSpeed = Mathf.Max(1f, mSpeed - 2f * elapsedSeconds);
            Vector3 aim = destination;
            if (Data.Kind == EProjectileKind.Arrow)
            {
                aim.y += Mathf.Abs(destination.x - before.x);
            }

            Vector3 step = Vector3.MoveTowards(before, aim, mSpeed * elapsedSeconds);
            transform.position = step;
            Vector3 direction = step - before;
            if (direction.sqrMagnitude > 0.000001f)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                if (Data.Kind == EProjectileKind.Arrow)
                {
                    transform.rotation = Quaternion.Euler(0, 0, angle);
                }
                else if (mSprite != null)
                {
                    mSprite.rotation = Quaternion.Euler(0, 0, angle + 90f);
                }
            }
            if (Vector3.Distance(step, destination) <= 0.2f)
            {
                Impact(target);
            }
        }

        protected void Impact(UnitLogic target)
        {
            if (mbImpacted || IsHiding || Data == null)
            {
                return;
            }

            mbImpacted = true;
            UnitLogic attacker = UnitLogic.FindOrNull(Data.AttackerID);
            if (living(target) && living(attacker) && target.ID == Data.TargetID)
            {
                if (Data.StunSeconds > 0f)
                {
                    target.TakeStun(Data.StunSeconds);
                }

                target.AttackRecursive(attacker.gameObject, Data.Damage, Data.bCritical, Data.bSkill);
                if (Data.HitEffect != null)
                {
                    LunaSpawn.Show<EffectLogic>(Data.HitEffect, EffectData.Create(transform.position, 0, false, Data.RoundID));
                }
            }
            SafeHide();
        }

        private static bool living(UnitLogic unit) => unit != null && unit.IsAvailable && !unit.IsHiding && unit.stat.Hp > 0f && !unit.unitState.bIsDeath;

        protected override void OnHide(bool bShutdown, object userData)
        {
            mbImpacted = true;
            Data = null;
            FlightAge = mSpeed = 0f;
            base.OnHide(bShutdown, userData);
        }
    }
}
