using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luna.Gameplay;
using Spine.Unity;

public class Asmo : EnemySkillLogic
{

    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");

    // Start is called before the first frame update
    protected override void ConfigureUnitForSpawn()
    {
        status.unitState.bIsTargetingSkill = false;
    }

    // Update is called once per frame


    protected override void ExecuteSkill()
    {
        float Damage = 300.0f;



        IdentifyFunc.PickingUnits((unit) =>
        {
            Defined.EffectCreate(skillEffect, unit, Defined.EEffectPosition.UNDERFEET);

            UnitLogic.From(unit).AttackRecursive(gameObject, Damage, false, true);
            UnitLogic.From(unit).TakeStun(1.0f);
            UnitLogic.From(unit).TakeNuckbackMovement();

        }, IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower);
    }
}
