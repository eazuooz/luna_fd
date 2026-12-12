using System.Collections;
using UnityEngine;
using Luna.Gameplay;

public class Rugani : EnemySkillLogic
{
    private int mSkillControlCounter;
    private bool mbStormRunning;
    public Vector3? StrikeMarker => WarningPosition;

    public GameObject skillEffect_1 => View.GetPrefabOrNull("skillEffect_1");
    public GameObject skillEffect_2 => View.GetPrefabOrNull("skillEffect_2");
    public GameObject skillEffect_3 => View.GetPrefabOrNull("skillEffect_3");

    protected override void ConfigureUnitForSpawn()
    {
        status.unitState.bIsTargetingSkill = false;
        mSkillControlCounter = 0;
        mbStormRunning = false;
    }

    protected override void ExecuteSkill()
    {
        mSkillControlCounter++;
        if (!mbStormRunning)
        {
            StartCoroutine(storm());
        }

        if (mSkillControlCounter % 6 == 0)
        {
            skill_3();
        }
        else if (mSkillControlCounter % 2 == 0)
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
        const float SKILL_DAMAGE = 80f;

        Defined.EffectCreate(skillEffect_1, gameObject, Defined.EEffectPosition.UNDERFEET);

        IdentifyFunc.PickingUnits((unit) =>
        {
            if ((IdentifyFunc.IsInDistanceLeft(gameObject, unit, 5.0f)))
            {
                UnitLogic.From(unit).TakePoisoning(SKILL_DAMAGE, 4.0f);
            }
        }, IdentifyFunc.IsAlly, unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID);
    }

    void skill_2()
    {
        const float SKILL_DAMAGE = 80f;

        IdentifyFunc.PickingUnit((unit) =>
        {
            Defined.EffectCreate(skillEffect_2, unit, Defined.EEffectPosition.TARGET);

            IdentifyFunc.PickingUnits((unit2) =>
            {
                if (IdentifyFunc.IsInDistance(unit, unit2, 2.5f))
                {
                    UnitLogic.From(unit2).TakePoisoning(SKILL_DAMAGE, 4.0f);
                }
            }, IdentifyFunc.IsAlly, unit2 => UnitLogic.From(unit2).Data.RoundID == Data.RoundID);

        }, IdentifyFunc.IsAlly, unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID);
    }

    void skill_3()
    {
        const float SKILL_DAMAGE = 120f;

        IdentifyFunc.PickingUnits((unit) =>
        {
            Defined.EffectCreate(skillEffect_3, unit, Defined.EEffectPosition.TARGET);

            UnitLogic.From(unit).TakePoisoning(SKILL_DAMAGE, 5.0f);

        }, IdentifyFunc.IsAlly, unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID);
    }
    private IEnumerator storm()
    {
        mbStormRunning = true;
        GameObject cloud = View.GetPrefabOrNull("Rugani1.skillEffect_2");
        GameObject bolt = View.GetPrefabOrNull("Rugani1.skillEffect_2_1");
        if (cloud != null)
        {
            LunaEffects.Show(cloud, new Vector3(0f, 3f, 0f), roundID: Data.RoundID);
        }
        // Mark one position per pulse. The party can move out before the strike,
        // and the storm ends before the next charged cast.
        for (int i = 0; i < 4; i++)
        {
            yield return new WaitForSeconds(1.1f);
            GameObject target = null;
            IdentifyFunc.PickingUnit(unit => target = unit, IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower,
                unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID);
            if (target == null)
            {
                continue;
            }

            Vector3 strike = target.transform.position;
            MarkAttack(strike, 0.85f, 0.8f, "낙뢰");
            yield return new WaitForSeconds(0.8f);
            if (!LunaCombat.IsInCombat(this))
            {
                yield break;
            }

            if (bolt != null)
            {
                LunaEffects.Show(bolt, strike, roundID: Data.RoundID);
            }

            IdentifyFunc.PickingUnits(unit => UnitLogic.From(unit).TakeStun(1.1f),
                IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower,
                unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID,
                unit => IdentifyFunc.IsInDistance(strike, unit, 0.85f));
            ClearAttackWarning();
        }
        mbStormRunning = false;
    }
}
