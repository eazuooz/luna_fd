using Spine.Unity;

namespace Luna.Gameplay
{
    public sealed class TreeLogic : EntityLogicBase
    {
        private SkeletonAnimation mAnimation;
        private float mRemainingDelay;
        private bool mbStarted;
        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            mAnimation = GetComponentInChildren<SkeletonAnimation>(true);
        }
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            mRemainingDelay = (ID % 100) * 0.001f;
            mbStarted = false;
            if (mAnimation != null)
            {
                mAnimation.AnimationState.ClearTracks();
                mAnimation.Skeleton.SetToSetupPose();
            }
        }
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            if (IsHiding || mbStarted)
            {
                return;
            }

            if ((mRemainingDelay -= elapsed) > 0f)
            {
                return;
            }

            mbStarted = true;
            if (mAnimation != null)
            {
                mAnimation.AnimationState.SetAnimation(0, "Idle", true);
            }
        }
    }
}
