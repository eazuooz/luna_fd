using UnityEngine;
using Luna.Gameplay;
public class Skeleton_ax_skill : UnitLogic
{
    protected override void OnAttackAnimationEvent()
    {
        base.OnAttackAnimationEvent();
        if (Target == null)
        {
            return;
        }

        Vector3 point = transform.position - Vector3.right * stat.AttackRange;
        GameObject effect = View.GetPrefabOrNull("effect");
        if (effect != null)
        {
            LunaEffects.Show(effect, point, roundID: Data.RoundID);
        }

        IdentifyFunc.PickingUnits(unit => UnitLogic.From(unit).AttackRecursive(gameObject, View.GetFloat("attackDamage", 40f), true, true),
            IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower, unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID,
            unit => IdentifyFunc.IsInDistance(point, unit, View.GetFloat("splashRange", 2f)));
    }
}
