using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Luna.Gameplay;
using UnityEngine.SceneManagement;

public class Wolf : EnemySkillLogic
{
    private int mSkillControlCounter;

    public GameObject skillEffect_1 => View.GetPrefabOrNull("skillEffect_1");
    public GameObject skillEffect_2 => View.GetPrefabOrNull("skillEffect_2");
    public GameObject skillEffect_3 => View.GetPrefabOrNull("skillEffect_3");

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

        if (mSkillControlCounter % 9 == 0)
        {
            skill_3();
        }
        else if (mSkillControlCounter % 3 == 0)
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
        float skillDamage = 350.0f;

        Vector3 targetPos = gameObject.transform.position + new Vector3(-3.0f, 0.0f, 0.0f);

        Defined.EffectCreate(skillEffect_1, targetPos, Data.RoundID);

        IdentifyFunc.PickingUnits((unit) =>
        {
            if ((IdentifyFunc.IsInDistanceLeft(gameObject, unit, 8.0f)) && !(IdentifyFunc.IsInDistanceLeft(gameObject, unit, 3.0f)))
            {
                UnitLogic.From(unit).AttackRecursive(gameObject, skillDamage, false, true);
            }
        }, IdentifyFunc.IsAlly, unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID);
    }

    void skill_2()
    {
        Vector3 targetPos = gameObject.transform.position + new Vector3(-2.0f, 1.5f, 0.0f);

        Defined.EffectCreate(skillEffect_2, targetPos, Data.RoundID);

        IdentifyFunc.PickingUnits((unit) =>
        {
            if (IdentifyFunc.IsInDistanceLeft(gameObject, unit, 3.0f))
            {
                UnitLogic.From(unit).TakeStun(4.0f);
            }
        }, IdentifyFunc.IsAlly, unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID);
    }

    void skill_3()
    {
        StartCoroutine(duringSkill());
    }

    IEnumerator duringSkill()
    {
        float skillDamage = 150.0f;

        Vector3 targetPos = gameObject.transform.position + new Vector3(-2.5f, 0.0f, 0.0f);

        int tmpEffect = Defined.EffectCreate(skillEffect_3, targetPos, Data.RoundID);

        for (int i = 0; i < 5; i++)
        {
            yield return new WaitForSeconds(1.0f);

            IdentifyFunc.PickingUnits((unit) =>
            {
                if (IdentifyFunc.IsInDistanceLeft(gameObject, unit, 5.0f))
                {
                    UnitLogic.From(unit).AttackRecursive(gameObject, skillDamage, false, true);
                }
            }, IdentifyFunc.IsAlly, unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID);
        }

        yield return new WaitForSeconds(0.2f);

        LunaSpawn.Cancel(tmpEffect);
    }
}
