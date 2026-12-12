using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Pring : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");
    public AudioClip skillSound => View.GetSoundOrNull("skillSound");

    private float mSkillDamage;
    private float mCoefSkill_1;
    private bool mbTriggerSkill_1;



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

        mSkillDamage = 1380f;
        base.OnUpdate(elapsed, realElapsed);
    }

    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = false;
        mSkillDamage = 1380f;
        mCoefSkill_1 = 1.0f;
        mbTriggerSkill_1 = false;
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

        mCoefSkill_1 = 4.0f;
    }

    public override void ULT1()
    {
        STAR5();

        status.stat.DebuffAvoidance += 70.0f;
    }

    public override void ULT2()
    {
        ULT1();

        mbTriggerSkill_1 = true;
    }

    public override void Skill()
    {
        status.PlayOneSound(skillSound);

        float healingRange = 7.0f;
        if (mbTriggerSkill_1 == true && Defined.CanProbability(20))
        {
            IdentifyFunc.PickingUnits((unit) =>
            {
                if (IdentifyFunc.IsInDistance(gameObject, unit, healingRange))
                {
                    Defined.EffectCreate(skillEffect, unit, Defined.EEffectPosition.TARGET, true);
                    UnitLogic.From(unit).Heal(mSkillDamage * mCoefSkill_1);
                }
            }, IdentifyFunc.IsAlly, IdentifyFunc.IsHero);
        }
        else
        {
            IdentifyFunc.PickingUnit((unit) =>
            {
                if (IdentifyFunc.IsInDistance(gameObject, unit, healingRange))
                {
                    Defined.EffectCreate(skillEffect, unit, Defined.EEffectPosition.TARGET, true);
                    UnitLogic.From(unit).Heal(mSkillDamage * mCoefSkill_1);
                }
            }, IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower, unit => IdentifyFunc.IsInDistance(gameObject, unit, healingRange) && UnitLogic.From(unit).stat.Hp < UnitLogic.From(unit).HealthBarHpPoint);
        }
    }
}
