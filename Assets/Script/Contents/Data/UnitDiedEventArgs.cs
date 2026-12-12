using GameFramework;
using GameFramework.Event;
using UnityEngine;

namespace Luna.Gameplay
{
    /// <summary>Immutable snapshot of a completed combat life, never a pooled-object reference.</summary>
    public sealed class UnitDiedEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(UnitDiedEventArgs).GetHashCode();
        public override int ID => EVENT_ID;
        public int EntityID
        {
            get; private set;
        }
        public int RoundID
        {
            get; private set;
        }
        public EUnitSide Side
        {
            get; private set;
        }
        public EHitPriority Priority
        {
            get; private set;
        }
        public Vector3 Position
        {
            get; private set;
        }
        public static UnitDiedEventArgs Create(int entityID, int roundID, EUnitSide side, EHitPriority priority, Vector3 position)
        {
            UnitDiedEventArgs data = ReferencePool.Acquire<UnitDiedEventArgs>();
            data.EntityID = entityID;
            data.RoundID = roundID;
            data.Side = side;
            data.Priority = priority;
            data.Position = position;
            return data;
        }
        public override void Clear()
        {
            EntityID = RoundID = 0;
            Side = default;
            Priority = default;
            Position = Vector3.zero;
        }
    }
}
