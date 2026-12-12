using System.Collections;
using UnityEngine;
using Spine.Unity;
using Luna.Gameplay;

public class Raccon : HeroUnitLogic
{
    public AudioClip skillSound => View.GetSoundOrNull("skillSound");
    private bool mbAirborneBonusApplied;
    private float mSkillMultiplier;
    private SkeletonAnimation mAni;
    public bool IsSpinning => bSkill_In_Action;

    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        if (Data == null || IsHiding)
        {
            return;
        }

        if (!LunaCombat.IsInCombat(this))
        {
            base.OnUpdate(elapsed, realElapsed);
            return;
        }
        if (!LunaCombat.IsInCombat(status))
        {
            return;
        }

        bool bBonus = status.ultState >= EUltState.STAR5 && IdentifyFunc.IsAlive(status.AttackTarget)
            && IdentifyFunc.IsAirborne(status.AttackTarget);
        if (bBonus != mbAirborneBonusApplied)
        {
            status.coefficient.AttackDamage += bBonus ? 0.2f : -0.2f;
            mbAirborneBonusApplied = bBonus;
            status.StatusAfterReady();
        }
        base.OnUpdate(elapsed, realElapsed);
    }
    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = true;
        mbAirborneBonusApplied = false;
        mSkillMultiplier = 1f;
        mAni = transform.Find("Sprite").GetComponent<SkeletonAnimation>();
    }
    public override void STAR3()
    {
        STAR1();
        status.coefficient.AttackDamage += 0.05f;
        status.StatusAfterReady();
    }
    public override void STAR5()
    {
        STAR3();
    }
    public override void ULT1()
    {
        STAR5();
        mSkillMultiplier = 1.15f;
    }
    public override void ULT2()
    {
        ULT1();
        status.coefficient.Stamina *= 0.9f;
        status.StatusAfterReady();
    }
    public override void Skill()
    {
        if (bSkill_In_Action || !LunaCombat.IsInCombat(status))
        {
            return;
        }

        bSkill_In_Action = bSkill_In_Move = true;
        StartCoroutine(duringSkill());
    }
    public override void SkillMove()
    {
        float speed = Mathf.Abs(status.stat.MoveSpeed) * (IdentifyFunc.IsAlive(status.AttackTarget) ? 1f : 3f);
        float stop = Mathf.Max(Defined.AllyTowerPosition.x, Defined.EnemyTowerPosition.x - status.stat.AttackRange);
        Vector3 desired = transform.position + Vector3.right * speed * Time.deltaTime;
        desired.x = Mathf.Min(desired.x, stop);
        transform.position = LunaCombat.ClampPosition(status, desired);
    }
    private IEnumerator duringSkill()
    {
        status.SetSkillSuperArmour(true);
        status.unitState.bIsActionDelay = true;
        status.stat.AttackDelayTime = -100f;
        mAni.AnimationState.SetAnimation(0, "skill_loop", true);
        for (int i = 0; i < 10; i++)
        {
            if (!LunaCombat.IsInCombat(status))
            {
                break;
            }

            status.PlayOneSound(skillSound);
            IdentifyFunc.PickingUnits(unit => UnitLogic.From(unit).AttackRecursive(gameObject,
                status.stat.AttackDamage * mSkillMultiplier, Defined.CanProbability(status.stat.CriticalActuationProbability), true),
                IdentifyFunc.IsEnemy, IdentifyFunc.IsNotTower,
                unit => IdentifyFunc.IsInDistance(gameObject, unit, 2.3f));
            yield return new WaitForSeconds(0.25f);
        }
        endSpin();
        if (mAni != null && gameObject.activeInHierarchy)
        {
            mAni.AnimationState.SetAnimation(0, "idle", true);
        }
    }
    private void endSpin()
    {
        FinishSkillExecution();
        status.SetSkillSuperArmour(false);
        status.unitState.bIsActionDelay = false;
        status.unitState.bIsSkillActivaion = false;
        status.stat.AttackDelayTime = -status.stat.AttackSpeed;
        bSkill_In_Action = bSkill_In_Move = false;
    }
    public override void AfterDeath()
    {
        endSpin();
    }
}
