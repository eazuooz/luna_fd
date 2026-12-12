using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Spine.Unity;
using Luna.Gameplay;

public class Lennon : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");
    public AudioClip skillSound => View.GetSoundOrNull("skillSound");
    public GameObject minion1 => View.GetPrefabOrNull("minion1");

    private int mCoefSkill_1;

    private bool mbTriggerSkill_1;
    private bool mbTriggerSkill_2;

    private SkeletonAnimation mAni;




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
        base.OnUpdate(elapsed, realElapsed);
    }



    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = false;

        mCoefSkill_1 = 3;

        mbTriggerSkill_1 = false;
        mbTriggerSkill_2 = false;

        mAni = transform.Find("Sprite").gameObject.GetComponent<SkeletonAnimation>();
    }

    public override void STAR3()
    {
        STAR1();

        status.coefficient.AttackDamage += 0.05f;
        status.StatusAfterReady();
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
        /*
        ani.state.Event += delegate (Spine.TrackEntry trackEntry, Spine.Event e)
        {
            if (e.Data.Name == "attack")
            {
                if (status.target != null)
                {
                    // �ӵ� 30����?
                }
            }
        };
        */
    }

    public override void Skill()
    {
        if (mbTriggerSkill_2 == true)
        {
            mCoefSkill_1 = Defined.CanProbability(75) ? 4 : 3;
        }
        else
        {
            mCoefSkill_1 = 3;
        }

        if (bSkill_In_Action)
        {
            return;
        }

        bSkill_In_Action = true;
        StartCoroutine(normalSkill());
    }

    IEnumerator normalSkill()
    {
        int count = mCoefSkill_1;
        for (int i = 0; i < count; i++)
        {
            PlayOneSound(skillSound);
            SpawnSummon(minion1, transform.position + Vector3.left, data =>
            {
                if (mbTriggerSkill_1)
                {
                    data.AttackMultiplier = data.ArmourMultiplier = data.HealthMultiplier = 1.1f;
                }
            }, skillEffect);
            yield return new WaitForSeconds(0.2f);
        }
        bSkill_In_Action = false;
    }
}