using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Lene : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");
    public AudioClip skillSound => View.GetSoundOrNull("skillSound");

    private float skillDamage => status.stat.AttackDamage * 3f;
    private const float ALLY_PROC_CHANCE = 40.0f;
    private float mSelfProcChance;
    private float mCoefSkill_2;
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
        status.unitState.bIsTargetingSkill = false;

        mSelfProcChance = ALLY_PROC_CHANCE;
        mCoefSkill_2 = 5.0f;
        mbTriggerSkill_2 = false;

        mSkillCount = 3.0f;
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
        mSelfProcChance += 40.0f;
    }

    public override void ULT1()
    {
        STAR5();

        mSelfProcChance += 20.0f;
    }

    public override void ULT2()
    {
        ULT1();

        mbTriggerSkill_2 = true;
    }

    public override void Skill()
    {
        IdentifyFunc.PickingUnits(unit =>
        {
            float chance = unit == gameObject ? mSelfProcChance : ALLY_PROC_CHANCE;
            if (Defined.CanProbability(chance))
            {
                UnitLogic.From(unit).TakeBerserkMode(mCoefSkill_2);
            }
        }, IdentifyFunc.IsAlly, IdentifyFunc.IsHero, unit => IdentifyFunc.IsInDistance(gameObject, unit, 10f));
    }

    void newSkill()
    {
        IdentifyFunc.PickingUnit(target =>
        {
            status.PlayOneSound(skillSound);
            Defined.EffectCreate(skillEffect, target, Defined.EEffectPosition.UNDERFEET);
            StartCoroutine(delaySkill(UnitLogic.From(target).ID));
            mSkillCount = 3f;
        }, IdentifyFunc.IsEnemy, IdentifyFunc.IsNotTower, unit => IdentifyFunc.IsInDistance(gameObject, unit, 3.4f));
    }

    IEnumerator delaySkill(int targetID)
    {
        yield return new WaitForSeconds(0.36f);

        UnitLogic target = UnitLogic.FindOrNull(targetID);
        if (target != null && target.stat.Hp > 0f)
        {
            target.AttackRecursive(gameObject, skillDamage * 2, true, true);
        }
    }
}
