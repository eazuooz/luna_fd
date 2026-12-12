using UnityEngine;
using Spine.Unity;

namespace Luna.Gameplay
{
    public sealed class EffectLogic : EntityLogicBase
    {
        private SkeletonAnimation mSkeleton;
        private ParticleSystem[] mParticles;
        private AudioSource mSound;
        private EffectData mData;
        private float mRemaining;
        protected override void OnInit(object userData)
        {
            base.OnInit(userData);
            mSkeleton = GetComponentInChildren<SkeletonAnimation>(true);
            mParticles = GetComponentsInChildren<ParticleSystem>(true);
            mSound = GetComponent<AudioSource>();
        }
        protected override void OnShow(object userData)
        {
            base.OnShow(userData);
            mData = (EffectData)userData;
            CachedTransform.localScale *= Mathf.Max(0.01f, mData.ScaleMultiplier);
            mRemaining = mData.Lifetime <= 0f && mData.OwnerID > 0 ? float.PositiveInfinity : Mathf.Max(0.1f, mData.Lifetime);
            if (mSkeleton != null)
            {
                mSkeleton.Initialize(false);
                mSkeleton.AnimationState.Complete += completed;
                Spine.Animation animation = mSkeleton.Skeleton.Data.FindAnimation(mData.Animation);
                if (animation != null)
                {
                    mSkeleton.AnimationState.SetAnimation(0, mData.Animation, mData.bLoop);
                }
            }
            foreach (ParticleSystem particle in mParticles)
            {
                particle.Clear(true);
                particle.Play(true);
            }
            if (mSound != null && mSound.isActiveAndEnabled && mSound.clip != null)
            {
                mSound.volume = Defined.EffectVolumeSize;
                mSound.Play();
                LunaSession.Current?.ObjectSounds.Add(mSound);
            }
        }
        protected override void OnUpdate(float elapsed, float realElapsed)
        {
            base.OnUpdate(elapsed, realElapsed);
            if (mData.OwnerID > 0)
            {
                EntityLogicBase owner = LunaSpawn.FindOrNull<EntityLogicBase>(mData.OwnerID);
                if (owner == null)
                {
                    SafeHide();
                    return;
                }
                if (mData.bFollowOwner)
                {
                    CachedTransform.position = owner.CachedTransform.position + mData.Offset;
                }
            }
            mRemaining -= elapsed;
            if (mRemaining <= 0f)
            {
                SafeHide();
                return;
            }
            if (mSkeleton == null && mParticles.Length > 0 && !mData.bLoop)
            {
                foreach (ParticleSystem particle in mParticles)
                {
                    if (particle.IsAlive(true))
                    {
                        return;
                    }
                }

                SafeHide();
            }
        }
        private void completed(Spine.TrackEntry entry)
        {
            if (mData != null && !mData.bLoop && mSkeleton != null &&
                ReferenceEquals(entry, mSkeleton.AnimationState.GetCurrent(0)) &&
                entry.Animation.Name == mData.Animation)
            {
                SafeHide();
            }
        }
        protected override void OnHide(bool bShutdown, object userData)
        {
            if (mSkeleton != null && mSkeleton.AnimationState != null)
            {
                mSkeleton.AnimationState.Complete -= completed;
            }

            foreach (ParticleSystem particle in mParticles)
            {
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (mSound != null)
            {
                mSound.Stop();
                LunaSession.Current?.ObjectSounds.Remove(mSound);
            }
            mData = null;
            base.OnHide(bShutdown, userData);
        }
    }
}
