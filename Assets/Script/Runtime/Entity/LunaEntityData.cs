using System.Threading;
using GameFramework;
using UnityEngine;

namespace Luna.Gameplay
{
    public class LunaEntityData : IReference
    {
        private static int mSerial;
        public int ID;
        public int TypeID;
        public int RoundID;
        public int OwnerID;
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;
        public Transform Parent;
        internal bool bOwnedByEntity;

        public static T Create<T>() where T : LunaEntityData, new()
        {
            T data = ReferencePool.Acquire<T>();
            data.ID = Interlocked.Increment(ref mSerial);
            return data;
        }

        public virtual void Clear()
        {
            ID = TypeID = RoundID = OwnerID = 0;
            Position = Vector3.zero;
            Rotation = Quaternion.identity;
            Parent = null;
            bOwnedByEntity = false;
        }
    }
}
