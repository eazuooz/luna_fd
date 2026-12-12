using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Luna.Gameplay;
using UnityEngine.SceneManagement;

public class Wolf_skill_tmp : EnemySkillLogic
{
    [UnityEngine.Serialization.FormerlySerializedAs("skillMatter")]
    [SerializeField] private string mSkillMatter = "����ü ����";
    public string SkillDescription => mSkillMatter;
    public GameObject effect => View.GetPrefabOrNull("effect");
    public float skillDamage => View.GetFloat("skillDamage");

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
        IdentifyFunc.PickingUnits(unit =>
        {
            UnitLogic target = UnitLogic.From(unit);
            ProjectileData data = ProjectileData.Create(effect, ID, target.ID,
                target.ProjecttileArrivalLocation.transform.position + Vector3.up * 3f, skillDamage, true, true, 0f, Data.RoundID);
            LunaSpawn.Show<ProjectileLogic>(effect, data);
        }, IdentifyFunc.IsAlly, IdentifyFunc.IsNotTower);
        yield return null;
    }
}