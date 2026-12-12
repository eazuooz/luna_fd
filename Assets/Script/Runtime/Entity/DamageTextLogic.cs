using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Luna.Gameplay
{
    public sealed class DamageTextLogic : EntityLogicBase
    {
        private Text mLabel;
        private float mRemaining;
        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            mLabel = GetComponentInChildren<Text>(true);
        }
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            var data = (DamageTextData)userData;
            mRemaining = 0.3f;
            if (mLabel != null)
            {
                mLabel.text = Mathf.CeilToInt(Mathf.Abs(data.Value)).ToString(CultureInfo.InvariantCulture);
                mLabel.color = data.bRecovery ? Color.green : data.bCritical ? Color.yellow : Color.white;
            }
        }
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            CachedTransform.position += Vector3.up * (1.5f * elapsed);
            mRemaining -= elapsed;
            if (mRemaining <= 0f)
            {
                SafeHide();
            }
        }
    }
}
