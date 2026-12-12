using System;
using UnityEngine;

namespace Luna.Gameplay
{
    public enum EProjectileKind
    {
        Magic, Arrow, Crest
    }

    /// <summary>Complete launch snapshot, owned by the native projectile from OnShow to OnHide.</summary>
    public sealed class ProjectileData : LunaEntityData
    {
        public int AttackerID;
        public int TargetID;
        public float Damage;
        public bool bCritical;
        public bool bSkill;
        public float StunSeconds;
        public float Speed;
        public EProjectileKind Kind;
        public GameObject HitEffect;
        public float Lifetime;
        public Vector3 EndPosition;
        public float ArcHeight;
        public float TravelSeconds;

        public static ProjectileData Create(GameObject prefab, int attackerID, int targetID, Vector3 position,
            float damage, bool bCritical = false, bool bSkill = false, float stunSeconds = 0f, int roundID = 0)
        {
            if (prefab == null)
            {
                throw new ArgumentNullException(nameof(prefab));
            }

            UnitView view = prefab.GetComponent<UnitView>();
            if (view == null)
            {
                throw new ArgumentException("Projectile needs its authored UnitView bindings.", nameof(prefab));
            }

            if (!float.IsFinite(damage) || !float.IsFinite(stunSeconds) || !float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z))
            {
                throw new ArgumentException("Projectile launch values must be finite.");
            }

            ProjectileData data = LunaEntityData.Create<ProjectileData>();
            data.Position = position;
            data.Rotation = prefab.transform.rotation;
            data.AttackerID = data.OwnerID = attackerID;
            data.TargetID = targetID;
            data.Damage = Mathf.Max(0f, damage);
            data.bCritical = bCritical;
            data.bSkill = bSkill;
            data.StunSeconds = Mathf.Max(0f, stunSeconds);
            data.Speed = Mathf.Max(1f, view.GetFloat("projectileSpeed", 8f));
            data.Kind = (EProjectileKind)Mathf.Clamp((int)view.GetFloat("bulletType"), 0, 2);
            data.HitEffect = view.GetPrefabOrNull("hitEffect");
            data.Lifetime = Mathf.Max(0.1f, view.GetFloat("destroyTime", 10f));
            data.ArcHeight = Mathf.Max(0f, view.GetFloat("height", 2f));
            data.TravelSeconds = Mathf.Max(0.05f, view.GetFloat("moveTime", 2f));
            UnitLogic attacker = UnitLogic.FindOrNull(attackerID);
            UnitLogic target = UnitLogic.FindOrNull(targetID);
            data.RoundID = roundID != 0 ? roundID : attacker != null ? attacker.SpawnData.RoundID : 0;
            data.EndPosition = target != null ? target.transform.position : position;
            return data;
        }

        public override void Clear()
        {
            base.Clear();
            AttackerID = TargetID = 0;
            Damage = StunSeconds = Speed = Lifetime = ArcHeight = TravelSeconds = 0f;
            bCritical = bSkill = false;
            Kind = default;
            HitEffect = null;
            EndPosition = Vector3.zero;
        }
    }
}
