using System.Collections;
using UnityEngine;
using Luna.Gameplay;

public class RedDragon : EnemySkillLogic
{
    private int mSkillControlCounter;
    private bool mbCasting;
    public override bool HasAutomaticSkill => base.HasAutomaticSkill && !mbCasting;
    public GameObject skillEffect_1 => View.GetPrefabOrNull("skillEffect_1");
    public GameObject skillEffect_2 => View.GetPrefabOrNull("skillEffect_2");

    protected override void ConfigureUnitForSpawn()
    {
        status.unitState.bIsTargetingSkill = false;
        mSkillControlCounter = 0;
        mbCasting = false;
    }

    protected override void ExecuteSkill()
    {
        if (mbCasting)
        {
            return;
        }

        mSkillControlCounter++;
        StartCoroutine(flame(mSkillControlCounter % 4 == 0));
    }

    private IEnumerator flame(bool bBarrage)
    {
        mbCasting = true;
        int pulses = bBarrage ? 6 : 3;
        float damage = bBarrage ? 100f : 40f;
        GameObject effect = bBarrage ? skillEffect_2 : skillEffect_1;
        for (int i = 0; i < pulses; i++)
        {
            GameObject target = null;
            IdentifyFunc.PickingUnit(unit => target = unit, IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower,
                unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID);
            if (target == null)
            {
                break;
            }

            Vector3 point = target.transform.position;
            MarkAttack(point, 1f, 1.1f, bBarrage ? "화염 폭격" : "용의 불꽃");
            yield return new WaitForSeconds(1.1f);
            ClearAttackWarning();
            if (!LunaCombat.IsInCombat(this))
            {
                break;
            }

            LunaEffects.Show(effect, point, roundID: Data.RoundID);
            IdentifyFunc.PickingUnits(unit => UnitLogic.From(unit).AttackRecursive(gameObject, damage, false, true),
                IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower,
                unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID,
                unit => IdentifyFunc.IsInDistance(point, unit, 1f));
            yield return new WaitForSeconds(0.2f);
        }
        ClearAttackWarning();
        mbCasting = false;
        RecoverAfterSkill();
    }
}
