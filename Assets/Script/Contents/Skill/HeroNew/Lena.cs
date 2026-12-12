using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Spine.Unity;
using Luna.Gameplay;

public class Lena : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");
    public AudioClip skillSound => View.GetSoundOrNull("skillSound");
    public GameObject NormalMinion => View.GetPrefabOrNull("NormalMinion");
    public GameObject SkillMinion => View.GetPrefabOrNull("SkillMinion");
    public GameObject UltMinion => View.GetPrefabOrNull("UltMinion");

    private bool mbTriggerSkill_1;
    private bool mbTriggerSkill_2;
    private bool mbUltUnlocked;

    private SkeletonAnimation mAni;
    private float mCounter;
    private float mNormalCounter;

    private bool mbTriggerSkill_In_Action;



    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        if (Data == null || IsHiding)
        {
            return;
        }

        if (!LunaCombat.IsInCombat(this))
        {
            base.OnUpdate(elapsed, realElapsed);
            return;
        }

        if (status.unitState.bIsLobbyMove == true)
        {
            return;
        }

        mNormalCounter += elapsed;
        if (mNormalCounter >= 4f)
        {
            mNormalCounter -= 4f;
            normalSkill();
        }

        if (mbTriggerSkill_In_Action == false)
        {
            mCounter += Time.deltaTime;

            if (mbUltUnlocked && mCounter > 12.0f)
            {
                mCounter = 0.0f;
                ultSkill();
            }
        }
        else
        {
            if (CountSummons(UltMinion) == 0)
            {
                mbTriggerSkill_In_Action = false;
            }
        }
        base.OnUpdate(elapsed, realElapsed);
    }



    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = false;

        mbTriggerSkill_1 = false;
        mbTriggerSkill_2 = false;
        mbUltUnlocked = false;
        mCounter = 0.0f;
        mNormalCounter = 0f;
        mbTriggerSkill_In_Action = false;

        if (mAni != null)
        {
            mAni.AnimationState.Event -= onAttackAnimationEvent;
        }

        mAni = transform.Find("Sprite").gameObject.GetComponent<SkeletonAnimation>();
        mAni.AnimationState.Event += onAttackAnimationEvent;
    }

    private void onAttackAnimationEvent(Spine.TrackEntry trackEntry, Spine.Event e)
    {
        if (e.Data.Name == "attack" && IsRankReady && Luna.Gameplay.LunaCombat.IsInCombat(status) && mNormalCounter >= 4f)
        {
            mNormalCounter = 0f;
            normalSkill();
        }
    }

    public override void AfterDeath()
    {
        if (mAni != null)
        {
            mAni.AnimationState.Event -= onAttackAnimationEvent;
        }

        mbTriggerSkill_In_Action = false;
    }

    public override void STAR3()
    {
        STAR1();

        status.coefficient.HP += 0.05f;
        status.HpAfterReady();
    }

    public override void STAR5()
    {
        STAR3();

        mbTriggerSkill_1 = true;
    }

    public override void ULT1()
    {
        STAR5();

        mbTriggerSkill_2 = true;
    }

    public override void ULT2()
    {
        ULT1();
        mbUltUnlocked = true;
    }

    public override void Skill()
    {
        PlayOneSound(skillSound);
        for (int i = 0; i < 2; i++)
        {
            SpawnSummon(SkillMinion, transform.position + Vector3.left * 0.5f, data =>
        {
            data.AttackMultiplier = mbTriggerSkill_1 ? 1.1f : 1f;
            data.BerserkSeconds = mbTriggerSkill_2 && Defined.CanProbability(65f) ? 5f : 0f;
        }, skillEffect);
        }
    }

    void normalSkill()
    {
        int count = Mathf.Max(0, 2 - CountSummons(NormalMinion));
        for (int i = 0; i < count; i++)
        {
            SpawnSummon(NormalMinion, transform.position + Vector3.left * 0.5f,
            data => data.AttackMultiplier = mbTriggerSkill_1 ? 1.1f : 1f, skillEffect);
        }

        if (count > 0)
        {
            PlayOneSound(skillSound);
        }
    }


    void ultSkill()
    {
        if (CountSummons(UltMinion) > 0)
        {
            return;
        }

        PlayOneSound(skillSound);
        SpawnSummon(UltMinion, transform.position + Vector3.left * 0.5f,
            data => data.AttackMultiplier = mbTriggerSkill_1 ? 1.1f : 1f, skillEffect);
        mbTriggerSkill_In_Action = true;
    }
}