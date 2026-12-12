using System.Collections;
using UnityEngine;
using Luna.Gameplay;

public class Deus_skill : EnemySkillLogic
{
    public string SkillDescription => View.GetText("skillMatter");
    public GameObject effect => View.GetPrefabOrNull("effect");
    public float skillDamage => View.GetFloat("skillDamage", 200f);
    public float splashRange => View.GetFloat("splashRange", 4f);

    protected override void ConfigureUnitForSpawn()
    {
        unitState.bIsTargetingSkill = true;
    }
    protected override void ExecuteSkill()
    {
        StartCoroutine(instantSkill());
    }
    private IEnumerator instantSkill()
    {
        Vector3 center = transform.position + Vector3.right * stat.AttackRange * (UnitSide == EUnitSide.Enemy ? -1f : 1f);
        for (int i = 0; i < 3; i++)
        {
            if (effect != null)
            {
                Defined.EffectCreate(effect, center, Data.RoundID);
            }

            IdentifyFunc.PickingUnits(unit => UnitLogic.From(unit).AttackRecursive(gameObject, skillDamage, true, true),
                unit => UnitLogic.From(unit).UnitSide != UnitSide,
                unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID,
                unit => Mathf.Abs(unit.transform.position.x - center.x) <= splashRange);
            yield return new WaitForSeconds(0.25f);
        }
    }
}
