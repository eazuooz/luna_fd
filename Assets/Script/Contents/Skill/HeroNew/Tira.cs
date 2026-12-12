using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Tira : HeroUnitLogic
{
    // public AudioClip skillSound => View.GetSound("skillSound");

    private float mDurationEnemy;

    private bool mbTriggerSkill_1;
    private bool mbTriggerSkill_2;

    private float mSkillCount;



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

        if (mbTriggerSkill_1 == true)
        {
            mSkillCount -= Time.deltaTime;

            if (mSkillCount < 0.0f)
            {
                newSkill();
            }
        }
        base.OnUpdate(elapsed, realElapsed);
    }

    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = false;
        mDurationEnemy = 4.0f;
        mbTriggerSkill_1 = false;
        mbTriggerSkill_2 = false;

        mSkillCount = 20.0f;
    }

    public override void STAR3()
    {
        STAR1();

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


    }

    public override void Skill()
    {
        //status.PlayOneSound(skillSound);

        if (mbTriggerSkill_2 == true)
        {
            IdentifyFunc.PickingUnits((unit) =>
            {
                UnitLogic.From(unit).GrowUp(5.0f);
            }, IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower, IdentifyFunc.IsMelee);
        }
        else
        {
            IdentifyFunc.PickingUnits((unit) =>
            {
                UnitLogic.From(unit).GrowUp(5.0f);
            }, IdentifyFunc.IsAlly, IdentifyFunc.IsPlayer);
        }
    }

    void newSkill()
    {
        if (status.AttackTarget != null)
        {
            //   status.PlayOneSound(skillSound);
            UnitLogic.From(status.AttackTarget).GrowDownSkill(mDurationEnemy);

            mSkillCount = 20.0f;
        }
    }
}
