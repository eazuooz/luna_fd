using UnityEngine;

namespace Luna.Gameplay
{
    public sealed class BackPlateLogic : EntityLogicBase
    {
        private Vector3 mOrigin;
        private float mOffset;
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            mOrigin = transform.position;
            mOffset = 0f;
        }
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            if (IsHiding)
            {
                return;
            }

            mOffset = Mathf.Repeat(mOffset + 0.1f * elapsed, 13.6f);
            transform.position = mOrigin + Vector3.left * mOffset;
        }
    }
}
