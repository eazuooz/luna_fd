using UnityEngine;
using UnityEngine.UI;

namespace Luna.Gameplay
{
    public sealed class HealthBarLogic : EntityLogicBase
    {
        private Slider mSlider;
        private Image[] mImages;
        private int mOwnerID;
        private float mHitTime;
        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            mSlider = GetComponentInChildren<Slider>(true);
            mImages = GetComponentsInChildren<Image>(true);
        }
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            mOwnerID = ((HealthBarData)userData).OwnerID;
            mHitTime = 0f;
        }
        public void Hit()
        {
            mHitTime = 0.3f;
        }
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            UnitLogic owner = LunaSpawn.FindOrNull<UnitLogic>(mOwnerID);
            if (owner == null || owner.stat.Hp <= 0f)
            {
                SafeHide();
                return;
            }
            var bounds = owner.CachedTransform.Find("Canvas") as RectTransform;
            CachedTransform.position = bounds != null ? bounds.position + Vector3.up * bounds.rect.height * 0.5f : owner.CachedTransform.position + Vector3.up;
            if (mSlider != null)
            {
                mSlider.value = Mathf.Clamp01(owner.stat.Hp / Mathf.Max(1f, owner.HealthBarHpPoint));
            }

            mHitTime = Mathf.Max(0f, mHitTime - elapsed);
            float alpha = owner.unitState.bIsLobbyMove ? 0f : mHitTime > 0f ? 1f : 0.4f;
            foreach (Image image in mImages)
            {
                Color color = image.color;
                color.a = alpha;
                image.color = color;
            }
        }
    }
}
