using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luna.Gameplay;

public class Elena : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");
    public AudioClip skillSound => View.GetSoundOrNull("skillSound");
    public GameObject minion => View.GetPrefabOrNull("minion");

    private bool mbTriggerSkill_1;
    private bool mbTriggerSkill_2;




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


        if (bSkill_In_Action == true && (CountSummons(minion) == 0))
        {
            status.unitState.bIsSkillActivaion = false;
            bSkill_In_Action = false;
        }
        base.OnUpdate(elapsed, realElapsed);
    }
    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = false;
        mbTriggerSkill_1 = mbTriggerSkill_2 = false;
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

        mbTriggerSkill_2 = true;
    }

    public override void Skill()
    {
        if (CountSummons(minion) > 0)
        {
            return;
        }

        PlayOneSound(skillSound);
        SpawnSummon(minion, transform.position + Vector3.left * 0.5f, data =>
        {
            data.TauntRadius = mbTriggerSkill_1 ? 1.5f : 0f;
            data.InvincibleSeconds = mbTriggerSkill_2 && Defined.CanProbability(80f) ? 5f : 0f;
        }, skillEffect);
        bSkill_In_Action = true;
    }


}