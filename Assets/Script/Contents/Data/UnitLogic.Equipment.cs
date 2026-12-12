using System;
using System.Collections.Generic;

namespace Luna.Gameplay
{
    public partial class UnitLogic
    {
        private struct SEquipmentModifiers
        {
            public float Attack;
            public float Speed;
        }

        private readonly Dictionary<int, SEquipmentModifiers> mEquipmentModifiers = new Dictionary<int, SEquipmentModifiers>();
        private float mEquipmentAttackMultiplier = 1f;
        private float mEquipmentSpeedMultiplier = 1f;

        /// <summary>Equipment belongs to the source player's current native identity, independently of timed additive buffs.</summary>
        public void SetEquipmentModifiers(int sourceOwnerID, float attackFactor, float speedFactor)
        {
            if (sourceOwnerID == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sourceOwnerID));
            }

            if (!float.IsFinite(attackFactor) || attackFactor < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(attackFactor));
            }

            if (!float.IsFinite(speedFactor) || speedFactor < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(speedFactor));
            }

            if (Data == null || IsHiding)
            {
                return;
            }

            var modifiers = new SEquipmentModifiers();
            modifiers.Attack = attackFactor;
            modifiers.Speed = speedFactor;
            mEquipmentModifiers[sourceOwnerID] = modifiers;
            recalculateEquipmentModifiers();
        }

        public void RemoveEquipmentModifiers(int sourceOwnerID)
        {
            if (mEquipmentModifiers.Remove(sourceOwnerID))
            {
                recalculateEquipmentModifiers();
            }
        }

        private void recalculateEquipmentModifiers()
        {
            mEquipmentAttackMultiplier = mEquipmentSpeedMultiplier = 1f;
            foreach (SEquipmentModifiers modifiers in mEquipmentModifiers.Values)
            {
                mEquipmentAttackMultiplier *= modifiers.Attack;
                mEquipmentSpeedMultiplier *= modifiers.Speed;
            }
            if (Data != null && !IsHiding)
            {
                StatusAfterReady();
            }
        }

        private void resetEquipmentModifiers()
        {
            mEquipmentModifiers.Clear();
            mEquipmentAttackMultiplier = mEquipmentSpeedMultiplier = 1f;
        }
    }
}
