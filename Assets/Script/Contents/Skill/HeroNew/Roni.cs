using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Spine.Unity;

public class Roni : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");
    public AudioClip skillSound => View.GetSoundOrNull("skillSound");

    private float healPoint => status.stat.AttackDamage * 2f;
    private float mCoefSkill_1;

    private readonly SkeletonAnimation mSkeletonAnimation;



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

        mCoefSkill_1 = 1.0f;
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

        status.coefficient.Armour += 0.12f;
        status.StatusAfterReady();
    }

    public override void ULT1()
    {
        STAR5();

        mCoefSkill_1 = 2.5f;
    }

    public override void ULT2()
    {
        ULT1();

    }

    public override void Skill()
    {
        status.PlayOneSound(skillSound);

        float healingRange = 3.5f;

        IdentifyFunc.PickingUnits((unit) =>
        {
            if (IdentifyFunc.IsInDistance(gameObject, unit, healingRange))
            {
                Defined.EffectCreate(skillEffect, unit, Defined.EEffectPosition.TARGET, true);

                UnitLogic.From(unit).Heal(healPoint * mCoefSkill_1);
            }
        }, IdentifyFunc.IsAlly, IdentifyFunc.IsHero);
    }


}
