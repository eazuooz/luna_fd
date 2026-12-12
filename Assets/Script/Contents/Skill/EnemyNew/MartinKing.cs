using System.Collections;
using UnityEngine;
using Luna.Gameplay;

public class MartinKing : EnemySkillLogic
{
    public GameObject skillEffect_1 => View.GetPrefabOrNull("skillEffect_1");
    private bool mbIsCharge;
    public bool IsCharging => mbIsCharge;
    public override bool HasAutomaticSkill => !mbIsCharge && base.HasAutomaticSkill;
    protected override void ConfigureUnitForSpawn()
    {
        base.ConfigureUnitForSpawn();
        mbIsCharge = false;
        unitState.bIsTargetingSkill = false;
        transform.Find("Sprite").gameObject.SetActive(true);
    }
    protected override void ExecuteSkill()
    {
        if (mbIsCharge)
        {
            return;
        }

        mbIsCharge = true;
        if (UnitSide == EUnitSide.Enemy)
        {
            StartCoroutine(charge());
        }
    }
    private IEnumerator charge()
    {
        SetAnimation("skill", true);
        yield return new WaitForSeconds(40f);
        SetAnimation("boom ready", true);
        yield return new WaitForSeconds(20f);
        SetAnimation("boom");
    }
    protected override void OnAnimationComplete(Spine.TrackEntry track)
    {
        if (track.Animation.Name == "boom")
        {
            StartCoroutine(boom());
        }
        else
        {
            base.OnAnimationComplete(track);
        }
    }
    private IEnumerator boom()
    {
        transform.Find("Sprite").gameObject.SetActive(false);
        for (int i = 0; i < 50; i++)
        {
            LunaEffects.Show(skillEffect_1, transform.position + new Vector3(Random.Range(-20f, 0f), Random.Range(-0.5f, 2f), 0f), roundID: Data.RoundID);
            yield return new WaitForSeconds(0.1f);
        }
        foreach (UnitLogic unit in UnitLogic.ActiveUnits)
        {
            if (unit.Data != null && unit.Data.RoundID == Data.RoundID && unit.UnitSide == EUnitSide.Allied && unit.UnitType == EUnitType.Tower
                        && !LunaDeveloperMode.PreventsDamage(unit))
            {
                unit.stat.Hp = 0f;
            }
        }
    }
}
