using System;
using System.Collections.Generic;
using Luna.Gameplay;
using UnityEngine;

/// <summary>One native scenery actor owns its explicit plate, demon and ambient emitter presentation.</summary>
public sealed class LunaStageBackdropLogic : EntityLogicBase
{
    private LunaStageBackdropView mView;
    private Vector3[] mPlateOrigins;
    private Vector3[] mDemonOrigins;
    private float[] mEmitterTimers;
    private float mAge;
    private Vector3 mDoorOrigin;
    private bool mbOpeningDoor;
    private Vector3 mSparkleOrigin;
    private bool mbSparklesInitiallyActive;
    private float mSparkleAge;
    public bool IsDoorOpen => mView != null && mView.Door != null && mView.Door.localPosition.y >= 2.5f;
    private readonly HashSet<int> mPendingEffects = new HashSet<int>();

    protected override void OnInit(object userData)
    {
        base.OnInit(userData);
        mView = GetComponent<LunaStageBackdropView>();
        if (mView == null)
        {
            throw new InvalidOperationException("Backdrop has no authored scenery bindings: " + name);
        }

        mPlateOrigins = new Vector3[mView.ScrollingPlates.Length];
        mDemonOrigins = new Vector3[mView.WanderingDemons.Length];
        mEmitterTimers = new float[mView.Emitters.Length];
        mDoorOrigin = mView.Door != null ? mView.Door.localPosition : Vector3.zero;
        if (mView.LobbySparkles != null)
        {
            mSparkleOrigin = mView.LobbySparkles.localPosition;
            mbSparklesInitiallyActive = mView.LobbySparkles.gameObject.activeSelf;
        }
        for (int i = 0; i < mPlateOrigins.Length; i++)
        {
            mPlateOrigins[i] = mView.ScrollingPlates[i].localPosition;
        }

        for (int i = 0; i < mDemonOrigins.Length; i++)
        {
            mDemonOrigins[i] = mView.WanderingDemons[i].Root.localPosition;
        }
    }
    protected override void OnShow(object userData)
    {
        base.OnShow(userData);
        mAge = 0f;
        mPendingEffects.Clear();
        mbOpeningDoor = false;
        mSparkleAge = 0f;
        if (mView.LobbySparkles != null)
        {
            mView.LobbySparkles.localPosition = mSparkleOrigin;
            mView.LobbySparkles.gameObject.SetActive(mbSparklesInitiallyActive);
        }
        if (mView.Door != null)
        {
            mView.Door.localPosition = mDoorOrigin;
        }

        if (mView.DoorSound != null)
        {
            mView.DoorSound.Stop();
        }

        for (int i = 0; i < mPlateOrigins.Length; i++)
        {
            mView.ScrollingPlates[i].localPosition = mPlateOrigins[i];
        }

        for (int i = 0; i < mDemonOrigins.Length; i++)
        {
            SWanderingDemonBinding binding = mView.WanderingDemons[i];
            binding.Root.localPosition = mDemonOrigins[i];
            binding.Animation.Skeleton.ScaleX = 1f;
            if (binding.Animation.Skeleton.Data.FindAnimation("idle") != null)
            {
                binding.Animation.AnimationState.SetAnimation(0, "idle", true);
            }
        }
        for (int i = 0; i < mEmitterTimers.Length; i++)
        {
            mEmitterTimers[i] = 0f;
        }
    }
    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
        if (mView.LobbySparkles != null && mView.LobbySparkles.gameObject.activeInHierarchy)
        {
            mSparkleAge += elapsed;
            Vector3 position = mSparkleOrigin;
            // The authored motion was 0.2 units/frame at 60 FPS, between -1.5 and 6.
            position.x = -1.5f + Mathf.PingPong(mSparkleOrigin.x + 1.5f - mSparkleAge * 12f, 7.5f);
            mView.LobbySparkles.localPosition = position;
        }
        if (mbOpeningDoor && mView.Door != null)
        {
            Vector3 position = mView.Door.localPosition;
            // Original movement was +0.02 per frame. Preserve its 60 FPS speed without frame-rate dependence.
            position.y = Mathf.MoveTowards(position.y, 2.5f, 1.2f * elapsed);
            mView.Door.localPosition = position;
            if (position.y >= 2.5f)
            {
                mbOpeningDoor = false;
            }
        }
        mAge += elapsed;
        float scroll = Mathf.Repeat(mAge * 0.1f, 13.6f);
        for (int i = 0; i < mPlateOrigins.Length; i++)
        {
            mView.ScrollingPlates[i].localPosition = mPlateOrigins[i] + Vector3.left * scroll;
        }

        float demonAge = Mathf.Repeat(mAge, 12f);
        float demonOffset = demonAge < 4f ? demonAge * 0.5f : demonAge < 6f ? 2f : demonAge < 10f ? (10f - demonAge) * 0.5f : 0f;
        for (int i = 0; i < mDemonOrigins.Length; i++)
        {
            SWanderingDemonBinding binding = mView.WanderingDemons[i];
            binding.Root.localPosition = mDemonOrigins[i] + Vector3.right * demonOffset;
            binding.Animation.Skeleton.ScaleX = demonAge < 6f ? 1f : -1f;
        }
        for (int i = 0; i < mView.Emitters.Length; i++)
        {
            UnitView emitter = mView.Emitters[i];
            if (!emitter.gameObject.activeInHierarchy)
            {
                continue;
            }

            GameObject prefab = emitter.GetPrefabOrNull("effect");
            if (prefab == null)
            {
                continue;
            }

            mEmitterTimers[i] -= elapsed;
            if (mEmitterTimers[i] > 0f)
            {
                continue;
            }

            mEmitterTimers[i] = Mathf.Max(0.1f, emitter.GetFloat("delayTime", 1f));
            EffectData data = EffectData.Create(emitter.transform.position, ID, false, SpawnData.RoundID);
            data.Parent = emitter.transform;
            data.Rotation = emitter.transform.rotation;
            int id = data.ID;
            mPendingEffects.Add(id);
            LunaSpawn.Show<EffectLogic>(prefab, data, _ => mPendingEffects.Remove(id), _ => mPendingEffects.Remove(id));
        }
    }
    public void OpenDoor()
    {
        if (IsHiding || !IsAvailable || mView.Door == null || mbOpeningDoor || IsDoorOpen)
        {
            return;
        }

        mbOpeningDoor = true;
        if (mView.DoorSound != null)
        {
            mView.DoorSound.Play();
        }
    }
    protected override void OnHide(bool bShutdown, object userData)
    {
        try
        {
            mbOpeningDoor = false;
            if (mView != null && mView.DoorSound != null)
            {
                mView.DoorSound.Stop();
            }

            foreach (int id in mPendingEffects)
            {
                LunaSpawn.Cancel(id);
            }

            mPendingEffects.Clear();
            UnityGameFramework.Runtime.EntityComponent entities = UnityGameFramework.Runtime.GameEntry.GetComponentOrNull<UnityGameFramework.Runtime.EntityComponent>();
            if (entities != null)
            {
                foreach (UnityGameFramework.Runtime.Entity entity in entities.GetAllLoadedEntities())
                {
                    if (entity.Logic is EntityLogicBase child && child.SpawnData != null && child.SpawnData.OwnerID == ID)
                    {
                        child.SafeHide();
                    }
                }
            }
        }
        finally { base.OnHide(bShutdown, userData); }
    }
}
public sealed class LunaStageEntityData : LunaEntityData
{
}
