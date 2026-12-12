using UnityEngine;

namespace Luna.Gameplay
{
    public class EffectData : LunaEntityData
    {
        public bool bFollowOwner;
        public Vector3 Offset;
        public string Animation = "normal";
        public float Lifetime = 15f;
        public bool bLoop;
        public float ScaleMultiplier = 1f;
        public static EffectData Create(Vector3 position, int ownerID = 0, bool bAttach = false, int roundID = 0)
        {
            EffectData data = Create<EffectData>();
            data.Position = position;
            data.OwnerID = ownerID;
            data.bFollowOwner = bAttach;
            data.RoundID = roundID;
            EntityLogicBase owner = LunaSpawn.FindOrNull<EntityLogicBase>(ownerID);
            if (owner != null)
            {
                data.Offset = position - owner.CachedTransform.position;
                if (roundID == 0)
                {
                    data.RoundID = owner.SpawnData.RoundID;
                }
            }
            return data;
        }
        public override void Clear()
        {
            base.Clear();
            bFollowOwner = bLoop = false;
            Offset = Vector3.zero;
            Animation = "normal";
            Lifetime = 15f;
            ScaleMultiplier = 1f;
        }
    }
    public sealed class HealthBarData : LunaEntityData
    {
        public static HealthBarData Create(int ownerID, Vector3 position)
        {
            HealthBarData data = Create<HealthBarData>();
            data.OwnerID = ownerID;
            data.Position = position;
            EntityLogicBase owner = LunaSpawn.FindOrNull<EntityLogicBase>(ownerID);
            if (owner != null)
            {
                data.RoundID = owner.SpawnData.RoundID;
            }

            return data;
        }
    }
    public sealed class DamageTextData : LunaEntityData
    {
        public float Value;
        public bool bCritical;
        public bool bRecovery;
        public override void Clear()
        {
            base.Clear();
            Value = 0f;
            bCritical = bRecovery = false;
        }
    }
}
