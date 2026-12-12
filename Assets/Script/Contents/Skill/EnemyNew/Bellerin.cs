using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Luna.Gameplay;
using UnityEngine.SceneManagement;

public class Bellerin : EnemySkillLogic
{

    public GameObject skillEffect_1 => View.GetPrefabOrNull("skillEffect_1");

    // Start is called before the first frame update
    protected override void ConfigureUnitForSpawn()
    {
        status.unitState.bIsTargetingSkill = false;


    }

    // Update is called once per frame


    protected override void ExecuteSkill()
    {
        if (status.UnitSide == EUnitSide.Enemy)
        {
            StartCoroutine(skill_1());
        }
        else
        {
            StartCoroutine(skill_2());
        }
    }

    IEnumerator skill_1()
    {
        return wave(-1f, stat.AttackDamage, true);
    }

    IEnumerator skill_2()
    {
        return wave(1f, 100f, false);
    }
    private IEnumerator wave(float direction, float damage, bool bTargetsAllies)
    {
        // Leave the rear of the lane open so the party can retreat from the wave.
        for (int i = 0; i < 6; i++)
        {
            Vector3 point = transform.position + Vector3.right * direction * (i * 2f + 2f);
            float delay = i == 0 ? 0.8f : 0.45f;
            MarkAttack(point, 2f, delay, "출혈 파동");
            yield return new WaitForSeconds(delay);
            ClearAttackWarning();
            if (!LunaCombat.IsInCombat(this))
            {
                yield break;
            }

            LunaEffects.Show(skillEffect_1, point, roundID: Data.RoundID);
            IdentifyFunc.PickingUnits(unit => UnitLogic.From(unit).TakeBleeding(damage, 5f),
                bTargetsAllies ? IdentifyFunc.IsAlly : IdentifyFunc.IsEnemy, IdentifyFunc.IsNotTower,
                unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID,
                unit => IdentifyFunc.IsInDistance(point, unit, 2f));
        }
        RecoverAfterSkill();
    }
}
