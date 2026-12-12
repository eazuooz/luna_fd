using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Matilda : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");
    public AudioClip skillSound => View.GetSoundOrNull("skillSound");
    public GameObject minion1 => View.GetPrefabOrNull("minion1");
    public GameObject minion2 => View.GetPrefabOrNull("minion2");
    public GameObject minion3 => View.GetPrefabOrNull("minion3");

    private bool mbTriggerSkill_1;
    private bool mbTriggerSkill_3;

    private float mCounter1;
    private float mCounter2;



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

        mCounter1 += Time.deltaTime;
        mCounter2 += Time.deltaTime;

        if (mbTriggerSkill_1 == true && mCounter1 > 13.0f)
        {
            mCounter1 = 0.0f;
            StartCoroutine(star5Skill());
        }

        if (mbTriggerSkill_3 == true && mCounter2 > 30.0f)
        {
            mCounter2 = 0.0f;
            ult2Skill();
        }
        base.OnUpdate(elapsed, realElapsed);
    }
    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = false;

        mbTriggerSkill_1 = false;
        mbTriggerSkill_3 = false;
        mCounter1 = mCounter2 = 0f;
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

    }

    public override void ULT2()
    {
        ULT1();

        mbTriggerSkill_3 = true;
    }

    public override void Skill()
    {
        if (bSkill_In_Action)
        {
            return;
        }

        bSkill_In_Action = true;
        StartCoroutine(normalSkill());
    }

    IEnumerator normalSkill()
    {
        for (int i = 0; i < 4; i++)
        {
            PlayOneSound(skillSound);
            SpawnSummon(minion1, transform.position + Vector3.left, data =>
            {
                data.Lifetime = 30f;
                data.InvincibleSeconds = ultState >= EUltState.ULT1 ? -1f : 0f;
            }, skillEffect);
            yield return new WaitForSeconds(0.2f);
        }
        bSkill_In_Action = false;
    }

    IEnumerator star5Skill()
    {
        for (int i = 0; i < 2; i++)
        {
            PlayOneSound(skillSound);
            SpawnSummon(minion2, transform.position + Vector3.left, data =>
            {
                data.Lifetime = 30f;
                data.InvincibleSeconds = ultState >= EUltState.ULT1 ? -1f : 0f;
            }, skillEffect);
            yield return new WaitForSeconds(0.2f);
        }
    }

    void ult2Skill()
    {
        PlayOneSound(skillSound);
        SpawnSummon(minion3, transform.position + Vector3.left, data => data.Lifetime = 16f, skillEffect);
    }
}