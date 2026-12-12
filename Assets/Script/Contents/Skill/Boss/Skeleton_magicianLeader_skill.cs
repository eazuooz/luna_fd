using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Skeleton_magicianLeader_skill : EnemySkillLogic
{
    [UnityEngine.Serialization.FormerlySerializedAs("skillMatter")]
    [SerializeField] private string mSkillMatter = "�� ��ü ����";
    public string SkillDescription => mSkillMatter;
    public GameObject effect => View.GetPrefabOrNull("effect");
    public float skillDamage => View.GetFloat("skillDamage", 20.0f);

    protected override void ConfigureUnitForSpawn()
    {
        status.unitState.bIsTargetingSkill = false;
    }



    protected override void ExecuteSkill()
    {
        StartCoroutine(instantSkill());
    }

    IEnumerator instantSkill()
    {
        IdentifyFunc.PickingUnits((unit) =>
        {
            Defined.EffectCreate(effect, unit);

            UnitLogic.From(unit).AttackRecursive(gameObject, skillDamage, true, true);
        }, IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower, unit => UnitLogic.From(unit).Data.RoundID == Data.RoundID);

        yield return null;
    }
}
