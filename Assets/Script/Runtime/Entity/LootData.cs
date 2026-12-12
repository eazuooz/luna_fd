using UnityEngine;

namespace Luna.Gameplay
{
    public sealed class LootData : LunaEntityData
    {
        public int ItemID;
        public int Count = 1;
        public int CoinValue = 100;
        public bool bBoss;
        public static LootData Create(int itemID, int count, Vector3 position, bool bBoss = false, int roundID = 0)
        {
            LootData data = Create<LootData>();
            data.ItemID = itemID;
            data.Count = Mathf.Max(1, count);
            data.Position = position;
            data.bBoss = bBoss;
            data.RoundID = roundID;
            return data;
        }
        public override void Clear()
        {
            base.Clear();
            ItemID = 0;
            Count = 1;
            CoinValue = 100;
            bBoss = false;
        }
    }
}
