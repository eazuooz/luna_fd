using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Luna.Gameplay;
using UnityEngine.SceneManagement;

public class RedDragonAlt : EnemySkillLogic
{
    private int mSkillControlCounter;

    public GameObject skillEffect_1 => View.GetPrefabOrNull("skillEffect_1");
    public GameObject skillEffect_2 => View.GetPrefabOrNull("skillEffect_2");

    // Start is called before the first frame update
    protected override void ConfigureUnitForSpawn()
    {
        status.unitState.bIsTargetingSkill = false;
        mSkillControlCounter = 0;
    }

    // Update is called once per frame


    protected override void ExecuteSkill()
    {
        mSkillControlCounter++;

        if (mSkillControlCounter % 4 == 0)
        {
            skill_2();
        }
        else
        {
            skill_1();
        }
    }

    void skill_1()
    {
        float skillDamage = 400.0f;

        IdentifyFunc.PickingUnit((unit) =>
        {
            Defined.EffectCreate(skillEffect_1, unit, Defined.EEffectPosition.UNDERFEET);

            IdentifyFunc.PickingUnits((unit2) =>
            {
                if (IdentifyFunc.IsInDistance(unit, unit2, 2.0f))
                {
                    UnitLogic.From(unit2).AttackRecursive(gameObject, skillDamage, false, true);
                }
            }, IdentifyFunc.IsAlly);

        }, IdentifyFunc.IsAlly);
    }

    void skill_2()
    {
        StartCoroutine(duringSkill());
    }

    IEnumerator duringSkill()
    {
        float skillDamage = 100.0f;

        for (int i = 0; i < 20; i++)
        {
            yield return new WaitForSeconds(0.2f);

            IdentifyFunc.PickingUnit((unit) =>
            {
                Defined.EffectCreate(skillEffect_2, unit, Defined.EEffectPosition.TARGET);

                UnitLogic.From(unit).AttackRecursive(gameObject, skillDamage, false, true);

            }, IdentifyFunc.IsAlly);
        }
    }
}
