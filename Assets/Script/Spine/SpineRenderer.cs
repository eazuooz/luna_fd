using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Spine.Unity;
using Spine;


public class SpineRenderer
{
    public class SpineInfo
    {
        public SkeletonAnimation skeletonAnimation = null;
        public Transform animationTransform = null;
        public Spine.AnimationState animationState = null;
        public Skeleton skeleton = null;
        public SkeletonData skeletonData = null;
        public TrackEntry trackEntry = null;
    }

    public delegate void DelegateEvent(string eventName, int value);
    public event DelegateEvent eventMain;

    public delegate void DelegateComplete(string animationName);
    public event DelegateComplete eventComplete;

    private readonly SpineInfo mSpineInfo = new SpineInfo();

    public bool Init(GameObject gameObject)
    {
        if (gameObject == null)
        {
            return false;
        }

        mSpineInfo.skeletonAnimation = gameObject.GetComponent<SkeletonAnimation>();
        if (mSpineInfo.skeletonAnimation == null)
        {
            return false;
        }

        mSpineInfo.animationTransform = mSpineInfo.skeletonAnimation.transform;
        if (mSpineInfo.animationTransform == null)
        {
            return false;
        }

        mSpineInfo.animationState = mSpineInfo.skeletonAnimation.state;
        if (mSpineInfo.animationState == null)
        {
            return false;
        }

        mSpineInfo.skeleton = mSpineInfo.skeletonAnimation.skeleton;
        if (mSpineInfo.skeleton == null)
        {
            return false;
        }

        mSpineInfo.skeletonData = mSpineInfo.skeleton.Data;
        if (mSpineInfo.skeletonData == null)
        {
            return false;
        }

        mSpineInfo.animationState.Event += onEvent;
        //spineInfo.animationState.Start += OnStart;
        mSpineInfo.animationState.Complete += onComplete;

        return true;
    }


    private void onEvent(TrackEntry trackEntry, Spine.Event spineEvent)
    {
        if (eventMain == null)
        {
            return;
        }

        if (null == spineEvent)
        {
            return;
        }

        if (trackEntry != mSpineInfo.trackEntry)
        {
            return;
        }

        EventData eventData = spineEvent.Data;
        if (null == eventData)
        {
            return;
        }

        eventMain(eventData.Name, spineEvent.Int);
    }

    private void onComplete(TrackEntry trackEntry)
    {
        if (null == eventComplete)
        {
            return;
        }

        if (null == trackEntry)
        {
            return;
        }

        if (trackEntry != mSpineInfo.trackEntry)
        {
            return;
        }

        Spine.Animation animation = trackEntry.Animation;
        if (null == animation)
        {
            return;
        }

        eventComplete(animation.Name);
        mSpineInfo.trackEntry = null;
    }
}
