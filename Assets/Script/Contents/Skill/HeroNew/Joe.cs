using Luna.Gameplay;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Spine.Unity;

public class Joe : HeroUnitLogic
{
    public GameObject skillEffect => View.GetPrefabOrNull("skillEffect");

    private float skillDamage => status.stat.AttackDamage * 3f;
    private bool mbTriggerSkill_1;
    private bool mbTriggerSkill_2;

    private SkeletonAnimation mAni;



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

        if (status.unitState.bIsLobbyMove == true)
        {
            return;
        }


        if (mbTriggerSkill_1 == true)
        {
            if (mbTriggerSkill_2 == false)
            {
                if (IdentifyFunc.IsAlive(status.AttackTarget) && IdentifyFunc.IsAirborne(status.AttackTarget))
                {
                    mbTriggerSkill_2 = true;

                    status.coefficient.AttackDamage += 0.3f;
                    status.StatusAfterReady();
                }
            }
            else
            {
                if (!IdentifyFunc.IsAlive(status.AttackTarget) || !IdentifyFunc.IsAirborne(status.AttackTarget))
                {
                    mbTriggerSkill_2 = false;

                    status.coefficient.AttackDamage -= 0.3f;
                    status.StatusAfterReady();
                }
            }
        }
        base.OnUpdate(elapsed, realElapsed);
    }

    public override void STAR1()
    {
        status.unitState.bIsTargetingSkill = true;

        mbTriggerSkill_1 = false;
        mbTriggerSkill_2 = false;

        if (mAni != null)
        {
            mAni.AnimationState.Start -= onAttackAnimationStart;
        }

        mAni = transform.Find("Sprite").gameObject.GetComponent<SkeletonAnimation>();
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

        mbTriggerSkill_1 = true;
    }

    public override void ULT1()
    {
        STAR5();

        mAni.AnimationState.Start -= onAttackAnimationStart;
        mAni.AnimationState.Start += onAttackAnimationStart;
    }

    private void onAttackAnimationStart(Spine.TrackEntry trackEntry)
    {
        if (trackEntry.Animation.Name == "attack" && status.AttackTarget != null && Defined.CanProbability(15))
        {
            status.bIsStunAttack = true;
            status.nextStunDuring = 2.0f;
        }
    }

    public override void AfterDeath()
    {
        if (mAni != null)
        {
            mAni.AnimationState.Start -= onAttackAnimationStart;
        }
    }

    public override void ULT2()
    {
        ULT1();

        StartCoroutine(alterSkill());
    }

    public override void Skill()
    {
        if (IdentifyFunc.IsAlive(status.AttackTarget))
        {
            SkillBombData data = SkillBombData.Create(this, status.AttackTarget.transform.position, skillDamage);
            LunaSpawn.Show<SkillBomb>(skillEffect, data);
        }
    }

    IEnumerator alterSkill()
    {
        while (true)
        {
            //InfiniteLoopDetector.Run();
            yield return new WaitForSeconds(20.0f);

            status.TakeBerserkMode(4.0f);
        }
    }
}
