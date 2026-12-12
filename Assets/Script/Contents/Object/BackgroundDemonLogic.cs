using Spine.Unity;
using UnityEngine;

namespace Luna.Gameplay
{
    public sealed class BackgroundDemonLogic : EntityLogicBase
    {
        private SkeletonAnimation mAnimation;
        private Vector3 mOrigin;
        private float mAge;
        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            mAnimation = GetComponentInChildren<SkeletonAnimation>(true);
        }
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            mOrigin = transform.position;
            mAge = 0f;
            if (mAnimation != null)
            {
                mAnimation.AnimationState.SetAnimation(0, "idle", true);
            }
        }
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            if (IsHiding)
            {
                return;
            }

            mAge = Mathf.Repeat(mAge + elapsed, 12f);
            float offset = mAge < 4f ? mAge * 0.5f : mAge < 6f ? 2f : mAge < 10f ? (10f - mAge) * 0.5f : 0f;
            transform.position = mOrigin + Vector3.right * offset;
            if (mAnimation != null)
            {
                mAnimation.Skeleton.ScaleX = mAge >= 6f && mAge < 10f ? -1f : 1f;
            }
        }
    }
}
