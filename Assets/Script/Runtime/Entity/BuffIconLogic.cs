using UnityEngine;

namespace Luna.Gameplay
{
    public sealed class BuffIconData : LunaEntityData
    {
        public EBuffType BuffType;
        public static BuffIconData Create(int ownerID, EBuffType type, int roundID)
        {
            BuffIconData data = Create<BuffIconData>();
            data.OwnerID = ownerID;
            data.BuffType = type;
            data.RoundID = roundID;
            return data;
        }
        public override void Clear()
        {
            base.Clear();
            BuffType = default;
        }
    }
    public sealed class BuffIconLogic : EntityLogicBase
    {
        private SpriteRenderer mSprite;
        private BuffIconData mData;
        private float mBlink;
        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            mSprite = GetComponentInChildren<SpriteRenderer>(true);
        }
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            mData = (BuffIconData)userData;
            mBlink = 0f;
        }
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            UnitLogic owner = LunaSpawn.FindOrNull<UnitLogic>(mData.OwnerID);
            if (owner == null || owner.stat.Hp <= 0f)
            {
                SafeHide();
                return;
            }
            System.Collections.Generic.List<Buff> buffs = owner.BuffImp.Buffs;
            int index = buffs.FindIndex(buff => buff.BuffType == mData.BuffType);
            if (index < 0)
            {
                SafeHide();
                return;
            }
            CachedTransform.position = owner.CachedTransform.position + new Vector3((index - (buffs.Count - 1) * 0.5f) * 0.28f, owner.BuffImp.IconHeight + 0.28f, 0f);
            mBlink += elapsed;
            if (mSprite != null)
            {
                Color color = mSprite.color;
                color.a = buffs[index].BuffLeftTime <= 3f ? 0.5f + 0.4f * Mathf.Sin(mBlink * 6f) : 1f;
                mSprite.color = color;
            }
        }
        protected override void OnHide(bool bShutdown, object userData)
        {
            mData = null;
            base.OnHide(bShutdown, userData);
        }
    }
}
