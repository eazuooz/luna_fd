using UnityEngine;
using Spine.Unity;

namespace Luna.Gameplay
{
    public class DropItemLogic : EntityLogicBase
    {
        private LootData mData;
        private float mWait;
        private float mSpeed;
        private bool mbCollected;
        private int mTargetID;
        private SkeletonAnimation mSkeleton;
        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            mSkeleton = GetComponentInChildren<SkeletonAnimation>(true);
        }
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            mData = (LootData)userData;
            mWait = 1.5f;
            mSpeed = 0.5f;
            mbCollected = false;
            mTargetID = 0;
            if (mSkeleton != null)
            {
                mSkeleton.Initialize(false);
                if (mSkeleton.Skeleton.Data.FindAnimation("ready") != null)
                {
                    mSkeleton.AnimationState.SetAnimation(0, "ready", false);
                    if (mSkeleton.Skeleton.Data.FindAnimation("idle") != null)
                    {
                        mSkeleton.AnimationState.AddAnimation(0, "idle", true, 0f);
                    }
                }
            }
        }
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            if (mbCollected)
            {
                return;
            }

            mWait -= elapsed;
            if (mWait > 0f)
            {
                return;
            }

            UnitLogic target = LunaSpawn.FindOrNull<UnitLogic>(mTargetID);
            if (target == null)
            {
                GameObject player = LunaSession.Current?.LunaPlayer;
                target = UnitLogic.From(player);
                if (target == null || !target.IsAvailable || target.IsHiding || target.SpawnData.RoundID != mData.RoundID)
                {
                    return;
                }

                mTargetID = target.ID;
            }
            Vector3 destination = target.ProjecttileArrivalLocation != null ? target.ProjecttileArrivalLocation.transform.position : target.CachedTransform.position;
            mSpeed = Mathf.Min(18f, mSpeed + elapsed * 12f);
            CachedTransform.position = Vector3.MoveTowards(CachedTransform.position, destination, mSpeed * elapsed);
            if ((destination - CachedTransform.position).sqrMagnitude > 0.01f)
            {
                return;
            }

            mbCollected = true;
            Grant(mData);
            GameObject effect = Resources.Load<GameObject>("Prefabs/06Effects/GetCoinEffect");
            LunaEffects.Show(effect, target.CachedTransform.position, mTargetID, true);
            SafeHide();
        }
        protected virtual void Grant(LootData loot)
        {
            if (GrantRoundLoot(loot))
            {
                return;
            }

            ItemData item;
            if (!LunaDataTable.Instance.itemTable.TryGetValue(loot.ItemID, out item))
            {
                throw new System.InvalidOperationException("Loot refers to unknown item " + loot.ItemID);
            }

            item.itemCount += loot.Count;
            System.Collections.Generic.Dictionary<int, int> rewards = LunaSession.Current.pickUpData;
            int count;
            rewards.TryGetValue(loot.ItemID, out count);
            rewards[loot.ItemID] = count + loot.Count;
        }
        protected bool GrantRoundLoot(LootData loot)
        {
            if (loot.RoundID <= 0)
            {
                return false; // Isolated entity fixtures have no live round.
            }

            LunaGame round = LunaScenes.CurrentGame;
            if (round != null && round.RoundID == loot.RoundID)
            {
                round.TryCollectLoot(ID);
            }

            return true;
        }
        protected override void OnHide(bool bShutdown, object userData)
        {
            mData = null;
            mTargetID = 0;
            base.OnHide(bShutdown, userData);
        }
    }
}
