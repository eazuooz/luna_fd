using UnityEngine;
using Spine.Unity;
using Luna.Gameplay;

public sealed class SkillBombData : LunaEntityData
{
    public float Damage;
    public float Range = 1.3f;
    public EUnitSide Side;
    public GameObject ImpactEffect;
    public float Lifetime = 10f;
    public static SkillBombData Create(UnitLogic owner, Vector3 position, float damage)
    {
        SkillBombData data = LunaEntityData.Create<SkillBombData>();
        data.OwnerID = owner.ID;
        data.RoundID = owner.Data.RoundID;
        data.Position = position;
        data.Damage = damage;
        data.Side = owner.UnitSide;
        GameObject prefab = owner.View.GetPrefabOrNull("skillEffect");
        UnitView view = prefab != null ? prefab.GetComponent<UnitView>() : null;
        data.ImpactEffect = view != null ? view.GetPrefabOrNull("effect") : null;
        return data;
    }
    public override void Clear()
    {
        base.Clear();
        Damage = 0f;
        Range = 1.3f;
        Side = default;
        ImpactEffect = null;
        Lifetime = 10f;
    }
}
public class SkillBomb : EntityLogicBase
{
    private SkeletonAnimation mAnimation;
    private SkillBombData mData;
    private float mElapsed;
    private bool mbActivated;
    protected override void OnInit(object userData)
    {
        base.OnInit(userData);
        mAnimation = GetComponentInChildren<SkeletonAnimation>(true);
        if (mAnimation == null)
        {
            throw new System.InvalidOperationException("SkillBomb requires its authored Spine animation.");
        }

        mAnimation.AnimationState.Event += onAnimationEvent;
        mAnimation.AnimationState.Complete += onComplete;
    }
    protected override void OnShow(object userData)
    {
        base.OnShow(userData);
        mData = (SkillBombData)userData;
        mElapsed = 0f;
        mbActivated = false;
        mAnimation.AnimationState.SetAnimation(0, "normal", false);
    }
    protected override void OnUpdate(float dt, float realDt)
    {
        base.OnUpdate(dt, realDt);
        if (mData == null || IsHiding)
        {
            return;
        }

        if ((mElapsed += dt) > mData.Lifetime || UnitLogic.FindOrNull(mData.OwnerID) == null)
        {
            SafeHide();
        }
    }
    private void onAnimationEvent(Spine.TrackEntry track, Spine.Event e)
    {
        if (mData == null || IsHiding || mbActivated || e.Data.Name != "skill")
        {
            return;
        }

        UnitLogic owner = UnitLogic.FindOrNull(mData.OwnerID);
        if (owner == null)
        {
            SafeHide();
            return;
        }
        mbActivated = true;
        if (mData.ImpactEffect != null)
        {
            LunaSpawn.Show<EffectLogic>(mData.ImpactEffect, EffectData.Create(transform.position, 0, false, mData.RoundID));
        }

        int ownerID = mData.OwnerID;
        IdentifyFunc.PickingUnits(unit =>
        {
            UnitLogic target = UnitLogic.From(unit);
            if (target == null || target.UnitSide == mData.Side || !IdentifyFunc.IsInDistance(transform.position, unit, mData.Range))
            {
                return;
            }

            UnitLogic currentOwner = UnitLogic.FindOrNull(ownerID);
            if (currentOwner != null)
            {
                target.AttackRecursive(currentOwner.gameObject, mData.Damage, true, true);
            }
        }, IdentifyFunc.IsNotTower);
    }
    private void onComplete(Spine.TrackEntry track)
    {
        if (mData != null && !IsHiding && track.Animation.Name == "normal")
        {
            SafeHide();
        }
    }
    protected override void OnHide(bool bShutdown, object userData)
    {
        mData = null;
        mbActivated = true;
        base.OnHide(bShutdown, userData);
    }
}
