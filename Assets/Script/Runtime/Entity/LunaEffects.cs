using UnityEngine;

namespace Luna.Gameplay
{
    public static class LunaEffects
    {
        public static int Show(GameObject prefab, Vector3 position, int ownerID = 0, bool bAttach = false, int roundID = 0)
        {
            if (prefab == null)
            {
                return 0;
            }

            EffectData data = EffectData.Create(position, ownerID, bAttach, roundID);
            data.Rotation = prefab.transform.rotation;
            return LunaSpawn.Show<EffectLogic>(prefab, data);
        }
        public static int ShowHealthBar(GameObject prefab, int ownerID, Vector3 position)
        {
            if (prefab == null)
            {
                return 0;
            }

            return LunaSpawn.Show<HealthBarLogic>(prefab, HealthBarData.Create(ownerID, position));
        }
        public static int ShowDamageText(GameObject prefab, int ownerID, float value, bool bCritical = false, bool bRecovery = false)
        {
            EntityLogicBase owner = LunaSpawn.FindOrNull<EntityLogicBase>(ownerID);
            if (prefab == null || owner == null)
            {
                return 0;
            }

            DamageTextData data = LunaEntityData.Create<DamageTextData>();
            data.OwnerID = ownerID;
            data.RoundID = owner.SpawnData.RoundID;
            data.Position = owner.CachedTransform.position + Vector3.up;
            data.Value = value;
            data.bCritical = bCritical;
            data.bRecovery = bRecovery;
            return LunaSpawn.Show<DamageTextLogic>(prefab, data);
        }
    }
}
