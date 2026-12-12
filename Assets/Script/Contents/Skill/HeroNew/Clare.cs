using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Clare : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");

    private float skillDamage => status.stat.AttackDamage * 3f;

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


        if (mbTriggerSkill_2 == true)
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
        status.unitState.bIsTargetingSkill = true;

        mbTriggerSkill_1 = false;
        mbTriggerSkill_2 = false;

        mSkillCount = 13.0f;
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

        status.StartWarf(3.0f);
    }

    public override void ULT1()
    {
        STAR5();

        mbTriggerSkill_1 = true;
    }

    public override void ULT2()
    {
        ULT1();

        mbTriggerSkill_2 = true;
    }

    public override void Skill()
    {
        if (!Defined.CanProbability(60f))
        {
            return;
        }

        if (mbTriggerSkill_1 && Defined.CanProbability(70f))
        {
            IdentifyFunc.PickingUnits(unit => UnitLogic.From(unit).TakeBleeding(skillDamage, 5f),
                        IdentifyFunc.IsEnemy, IdentifyFunc.IsNotTower, unit => IdentifyFunc.IsInDistance(gameObject, unit, 4f));
        }
        else if (IdentifyFunc.IsAlive(status.AttackTarget) && IdentifyFunc.IsInDistance(gameObject, status.AttackTarget, 4f))
        {
            UnitLogic.From(status.AttackTarget).TakeBleeding(skillDamage, 5f);
        }
    }

    void newSkill()
    {
        Defined.EffectCreate(skillEffect, gameObject, Defined.EEffectPosition.TARGET, true);

        status.Stealth(3.5f);

        mSkillCount = 13.0f;
    }
}
