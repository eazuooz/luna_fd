using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Alice : HeroUnitLogic
{
    public GameObject skillEffect1 => View.GetPrefabOrNull("skillEffect1");
    public GameObject skillEffect2 => View.GetPrefabOrNull("skillEffect2");

    private float skillDamage => status.stat.AttackDamage * 3f;
    private float mCoefSkill_1;
    private float mCoefSkill_2;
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

        base.OnUpdate(elapsed, realElapsed);
    }
    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = true;
        mCoefSkill_1 = 1.0f;
        mCoefSkill_2 = 3.0f;
        mbTriggerSkill_1 = false;
        mbTriggerSkill_2 = false;
    }

    public override void STAR3()
    {
        STAR1();

        mCoefSkill_1 = 1.05f;
    }

    public override void STAR5()
    {
        STAR3();

        mbTriggerSkill_1 = true;
    }

    public override void ULT1()
    {
        STAR5();

        mCoefSkill_2 = 9.0f;
    }

    public override void ULT2()
    {
        ULT1();

        mbTriggerSkill_2 = true;
    }

    public override void Skill()
    {
        Defined.EffectCreate(skillEffect1, status.AttackTarget, Defined.EEffectPosition.TARGET, true);

        StartCoroutine(delaySkill());
    }

    IEnumerator delaySkill()
    {
        yield return new WaitForSeconds(1.0f);

        if (mbTriggerSkill_1 == true && Defined.CanProbability(70))
        {
            StartCoroutine(repeatSkill(3));
        }
        else
        {
            StartCoroutine(repeatSkill(1));
        }
    }

    IEnumerator repeatSkill(int repeatTime)
    {
        for (int i = 0; i < repeatTime; i++)
        {
            selectSkill();

            yield return new WaitForSeconds(0.3f);
        }
    }

    void selectSkill()
    {
        if (mbTriggerSkill_2 == true && Defined.CanProbability(25))
        {
            ult2Skill();
        }
        else
        {
            normalSkill();
        }
    }

    void normalSkill()
    {
        if (IdentifyFunc.IsAlive(status.AttackTarget))
        {
            Defined.EffectCreate(skillEffect2, status.AttackTarget);

            UnitLogic.From(status.AttackTarget).AttackRecursive(gameObject, skillDamage * mCoefSkill_1 * mCoefSkill_2, true, true);
        }
    }

    void ult2Skill()
    {
        Vector3 attackPos;
        float splashRange;

        if (IdentifyFunc.IsAlive(status.AttackTarget))
        {
            Defined.EffectCreate(skillEffect2, status.AttackTarget);

            attackPos = status.AttackTarget.transform.position;
            splashRange = 3.0f;

            IdentifyFunc.PickingUnits((unit) =>
            {
                if (IdentifyFunc.IsInDistance(status.AttackTarget, unit, splashRange))
                {
                    UnitLogic.From(unit).AttackRecursive(gameObject, skillDamage * mCoefSkill_1 * mCoefSkill_2, Defined.CanProbability(status.stat.CriticalActuationProbability), true);
                }
            }, IdentifyFunc.IsEnemy, IdentifyFunc.IsNotTower);
        }
    }
}