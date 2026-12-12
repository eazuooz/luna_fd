using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Mei : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");

    private float skillDamage => status.stat.AttackDamage * 5f * mSkillMultiplier;
    private float mSkillMultiplier;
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

        base.OnUpdate(elapsed, realElapsed);
    }

    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = true;
        mSkillMultiplier = 1f;

        mbTriggerSkill_1 = false;
    }

    public override void STAR3()
    {
        STAR1();

        mSkillMultiplier = 1.05f;
        status.StatusAfterReady();

    }

    public override void STAR5()
    {
        STAR3();

        mSkillMultiplier *= 4f;

    }

    public override void ULT1()
    {
        STAR5();

        status.stat.StunResistance += 20f;
    }

    public override void ULT2()
    {
        ULT1();

        mbTriggerSkill_1 = true;
    }

    public override void Skill()
    {
        float splashRange;

        if (IdentifyFunc.IsAlive(status.AttackTarget))
        {
            splashRange = 4.0f;

            Defined.EffectCreate(skillEffect, status.AttackTarget, Defined.EEffectPosition.UNDERFEET);

            IdentifyFunc.PickingUnits((unit) =>
            {
                if (IdentifyFunc.IsInDistance(status.AttackTarget, unit, splashRange))
                {
                    UnitLogic.From(unit).AttackRecursive(gameObject, skillDamage, true, true);

                    if (mbTriggerSkill_1 == true && Defined.CanProbability(40))
                    {
                        UnitLogic.From(unit).TakeStun(3.5f);
                    }
                }
            }, IdentifyFunc.IsEnemy, IdentifyFunc.IsNotTower);
        }
    }
}
