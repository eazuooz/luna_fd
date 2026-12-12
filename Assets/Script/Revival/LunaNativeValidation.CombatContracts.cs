#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;

public sealed partial class LunaNativeValidation
{
    private IEnumerator crossRoundPartyContracts()
    {
        if (!includes("buffs", "party-effects-round-ownership"))
        {
            yield break;
        }

        yield return ensureFixtureLobby();
        beginCase("buffs", "party-effects-round-ownership");
        HeroFixture guarded = null;
        HeroFixture separate = null;
        try
        {
            yield return createHeroFixture("Dren", EUltState.ULT1, value => guarded = value);
            yield return createHeroFixture("Goldy", EUltState.ULT2, value => separate = value);
            require(guarded.Round != separate.Round, "Party isolation fixture reused its round identity.");
            HeroPartyEffects.Refresh();
            require(Mathf.Abs(HeroPartyEffects.GoldBonusForRound(guarded.Round)) < 0.001f &&
                Mathf.Abs(HeroPartyEffects.GoldBonusForRound(separate.Round) - 10f) < 0.001f,
                "Goldy's ultimate income bonus escaped its owning round.");
            foreach (HeroFixture fixture in new[] { guarded, separate })
            {
                UnitLogic recipient = fixture.Soldier;
                recipient.stat.Armour = recipient.stat.AttackAvoidance = recipient.stat.SkillAvoidance = recipient.stat.SkillResistance = 0f;
                float before = recipient.stat.Hp;
                recipient.AttackRecursive(fixture.Enemy.gameObject, 100f);
                float expected = fixture == guarded ? 90f : 100f;
                require(Mathf.Abs(before - recipient.stat.Hp - expected) <= 0.1f,
                    "Dren's party mitigation was missing or leaked to another round: expected " + expected + ", actual " + (before - recipient.stat.Hp));
            }
            guarded.Hero.stat.Hp = 0f;
            guarded.Hero.BeginDeath();
            float unguardedHp = guarded.Soldier.stat.Hp;
            guarded.Soldier.AttackRecursive(guarded.Enemy.gameObject, 100f);
            require(Mathf.Abs(unguardedHp - guarded.Soldier.stat.Hp - 100f) <= 0.1f,
                "Dead Dren kept mitigating its old round's damage.");
            mCurrent.observations.Add("Coincident actors in different rounds: Dren ally took90/100, other round100/100; Goldy10% stayed only in its own round; death-start removed mitigation.");
        }
        finally
        {
            if (guarded != null)
            {
                LunaSpawn.CancelRound(guarded.Round);
            }

            if (separate != null)
            {
                LunaSpawn.CancelRound(separate.Round);
            }
        }
        if (guarded != null)
        {
            yield return retireFixture(guarded.Round);
        }

        if (separate != null)
        {
            yield return retireFixture(separate.Round);
        }

        endCase("Live party effects used their actual owning round; a simultaneous unrelated round was unchanged, and death-start retired mitigation.");
    }

    private IEnumerator motionContracts()
    {
        if (!includes("motion", "whirlwind-boundaries-death-reuse"))
        {
            yield break;
        }

        yield return ensureFixtureLobby();
        beginCase("motion", "whirlwind-boundaries-death-reuse");
        Vector3 oldLeft = Defined.AllyTowerPosition;
        Vector3 oldRight = Defined.EnemyTowerPosition;
        float oldScale = Time.timeScale;
        HeroFixture fixture = null;
        try
        {
            Time.timeScale = 4f;
            Defined.AllyTowerPosition = new Vector3(-8f, 0f);
            Defined.EnemyTowerPosition = new Vector3(8f, 0f);
            yield return createHeroFixture("Raccon", EUltState.ULT2, value => fixture = value);
            var raccon = (Raccon)fixture.Hero;
            raccon.transform.position = new Vector3(7.3f, 0f);
            fixture.Enemy.transform.position = new Vector3(7.95f, 0f);
            float hp = fixture.Enemy.stat.Hp;
            float started = Time.time;
            raccon.Skill();
            raccon.Skill();
            require(raccon.IsSpinning, "Raccon did not begin its real whirlwind.");
            while (raccon.IsSpinning && Time.time - started < 4f)
            {
                foreach (UnitLogic actor in UnitLogic.ActiveUnits.Where(actor => actor.Data.RoundID == fixture.Round))
                {
                    require(actor.transform.position.x >= -8.001f && actor.transform.position.x <= 8.001f, "Whirlwind/crowd movement escaped the configured battle lane: " + actor.name + " at " + actor.transform.position);
                }

                yield return null;
            }
            float duration = Time.time - started;
            require(!raccon.IsSpinning && duration >= 2.35f && duration < 3.5f, "Whirlwind duration/duplicate activation was not bounded to one 2.5s cast: " + duration);
            require(fixture.Enemy.stat.Hp < hp, "Boundary whirlwind produced no actual damage.");
            fixture.Enemy.TakeNuckbackMovement();
            float knockbackStart = Time.time;
            while (Time.time - knockbackStart < 1.7f)
            {
                require(fixture.Enemy.transform.position.x <= 8.001f, "Knockback pushed its target beyond the stage boundary.");
                yield return null;
            }
            require(Mathf.Abs(fixture.Enemy.transform.position.y) < 0.01f, "Knockback did not restore its original ground height.");
            raccon.transform.position = new Vector3(7.3f, 0f);
            raccon.Data.TargetID = fixture.Enemy.ID;
            raccon.Skill();
            yield return null;
            require(raccon.IsSpinning, "Second independent cast did not start.");
            raccon.stat.Hp = 0f;
            raccon.BeginDeath();
            require(!raccon.IsSpinning, "Death-start did not cancel an active spin.");
            float afterDeathHp = fixture.Enemy.stat.Hp;
            yield return new WaitForSeconds(0.8f);
            require(Mathf.Abs(fixture.Enemy.stat.Hp - afterDeathHp) < 0.01f, "Cancelled spin continued damaging after its caster died.");
            int oldID = raccon.ID;
            raccon.SafeHide();
            yield return null;
            GameObject prefab = Resources.Load<GameObject>("Prefabs/01Heroes/Raccon");
            HeroData data = HeroData.CreateFrom(prefab.GetComponent<UnitView>(), Vector3.zero);
            data.RoundID = fixture.Round;
            data.Rank = EUltState.STAR1;
            data.InitialMode = EUnitSpawnMode.Staged;
            Raccon reused = null;
            yield return showFixture<Raccon>(prefab, data, actor => reused = actor);
            require(reused.ID != oldID && LunaSpawn.FindOrNull<Raccon>(oldID) == null && !reused.IsSpinning && !reused.unitState.bIsDeath, "Fresh native identity retained interrupted spin/death state.");
            mCurrent.observations.Add("Single-cast duration=" + duration + "s; damaged target remained within [-8,8]; death cancelled ticks; new ID=" + reused.ID);
        }
        finally
        {
            if (fixture != null)
            {
                LunaSpawn.CancelRound(fixture.Round);
            }

            Defined.AllyTowerPosition = oldLeft;
            Defined.EnemyTowerPosition = oldRight;
            Time.timeScale = oldScale;
        }
        if (fixture != null)
        {
            yield return retireFixture(fixture.Round);
        }

        endCase("Actual whirlwind, duplicate cast guard, target knockback, death cancellation and native reuse remained bounded.");
    }

    private IEnumerator joeBasicProcOwnership()
    {
        if (!includes("buffs", "joe-basic-proc-marker-ownership"))
        {
            yield break;
        }

        yield return ensureFixtureLobby();
        beginCase("buffs", "joe-basic-proc-marker-ownership");
        UnityEngine.Random.State previousRandom = UnityEngine.Random.state;
        HeroFixture fixture = null;
        try
        {
            yield return createHeroFixture("Joe", EUltState.ULT1, value => fixture = value);
            var joe = (Joe)fixture.Hero;
            Spine.Unity.SkeletonAnimation animation = joe.Animation;
            Spine.Animation attack = animation.Skeleton.Data.FindAnimation("attack");
            Spine.Event marker = attack.Timelines.OfType<Spine.EventTimeline>()
                .SelectMany(timeline => timeline.Events)
                .Single(authored => authored.Data.Name == "attack");
            joe.stat.Mp = 35f;
            require(marker.Time > 0f && marker.Time < attack.Duration && joe.View.Projectile != null,
                "Joe must use the original authored basic attack marker and projectile.");

            int procSeed = findJoeProcSeed(true);
            int ordinarySeed = findJoeProcSeed(false);
            beginJoeSwing(joe, procSeed, bArmed: true);
            int pendingBefore = LunaSpawn.PendingCount;
            joe.BeginDamaged();
            require(!joe.IsAttackInProgress && !joe.bIsStunAttack && joe.nextStunDuring == 0f && joe.stat.Mp == 35f,
                "Hit interruption did not clear the old basic stun reservation or changed mana.");
            animation.Update(1f);
            require(LunaSpawn.PendingCount == pendingBefore && !findJoeShots(joe.ID).Any(),
                "An interrupted authored attack track still released a projectile.");

            beginJoeSwing(joe, procSeed, bArmed: true);
            int lostID = fixture.Enemy.ID;
            // Deliberately remove the original target before its real marker is dispatched.
            fixture.Enemy.SafeHide();
            joe.Data.TargetID = 0;
            animation.Update(marker.Time + .001f);
            require(!joe.bIsStunAttack && joe.nextStunDuring == 0f && joe.stat.Mp == 35f &&
                !findJoeShots(joe.ID).Any(), "A lost target left a pending stun or emitted a basic shot.");
            animation.Update(attack.Duration + .001f);

            GameObject prefab = Resources.Load<GameObject>("Prefabs/02Soldiers/PorongSword");
            UnitData data = UnitData.CreateFrom(prefab.GetComponent<UnitView>(), new Vector3(2.5f, 0f));
            data.RoundID = fixture.Round;
            data.Level = 1;
            data.Side = EUnitSide.Enemy;
            data.InitialMode = EUnitSpawnMode.Staged;
            data.HealthMultiplier = 10000f;
            UnitLogic replacement = null;
            yield return showFixture<UnitLogic>(prefab, data, shown => replacement = shown);
            holdAutomaticActions(replacement);
            replacement.stat.AttackDamage = replacement.stat.Armour = replacement.stat.AttackAvoidance = 0f;
            replacement.stat.DebuffAvoidance = replacement.stat.StunResistance = 0f;
            require(replacement.ID != lostID && replacement.Data.RoundID == fixture.Round && UnitLogic.FindOrNull(lostID) == null,
                "The controlled replacement must have a distinct native ID in the same combat round.");
            joe.Data.TargetID = replacement.ID;
            float mana = joe.stat.Mp;
            float full = replacement.stat.Hp;
            beginJoeSwing(joe, ordinarySeed, bArmed: false);
            animation.Update(marker.Time + .001f);
            require(joe.stat.Mp == mana && !joe.bIsStunAttack && joe.nextStunDuring == 0f,
                "A new non-proc basic inherited state or spent skill mana.");
            yield return until(() => replacement.stat.Hp < full, "Native non-proc projectile damages the replacement", 5f);
            require(!replacement.bIsStun, "The replacement inherited the cancelled stun on a later non-proc basic.");
            yield return until(() => !findJoeShots(joe.ID).Any() && !joe.IsAttackInProgress,
                "Previous ordinary projectile and attack retire", 5f);

            joe.Data.TargetID = replacement.ID;
            mana = joe.stat.Mp;
            float ordinaryHp = replacement.stat.Hp;
            beginJoeSwing(joe, procSeed, bArmed: true);
            animation.Update(marker.Time + .001f);
            require(joe.stat.Mp == mana && !joe.bIsStunAttack && joe.nextStunDuring == 0f,
                "A valid proc was not consumed at its authored marker or changed mana.");
            yield return until(() => replacement.stat.Hp < ordinaryHp && replacement.bIsStun, "Original Joe stun and actual hit", 5f);
            mCurrent.observations.Add("Interrupted and lost-target attacks retired. A new same-round ID took an ordinary hit without stun. A positive 15-percent roll produced an actual two-second stun request and hit.");

            static IEnumerable<ProjectileLogic> findJoeShots(int source) =>
                entities().OfType<ProjectileLogic>().Where(shot => shot.Data?.AttackerID == source);
        }
        finally
        {
            UnityEngine.Random.state = previousRandom;
            if (fixture != null)
            {
                LunaSpawn.CancelRound(fixture.Round);
            }
        }
        if (fixture != null)
        {
            yield return retireFixture(fixture.Round);
        }

        endCase("Joe's native attack marker owns one stun proc; interruption and target loss cannot transfer a proc to a new swing.");
    }

    private static int findJoeProcSeed(bool bAccepted)
    {
        for (int seed = 1; seed <= 1000; seed++)
        {
            UnityEngine.Random.InitState(seed);
            if (Defined.CanProbability(15f) == bAccepted)
            {
                return seed;
            }
        }
        throw new InvalidOperationException("Failed to find the isolated deterministic Joe chance fixture.");
    }

    private void beginJoeSwing(Joe joe, int seed, bool bArmed)
    {
        joe.stat.CriticalActuationProbability = 0;
        UnityEngine.Random.InitState(seed);
        joe.BeginAttack();
        require(joe.IsAttackInProgress && joe.Animation.AnimationState.GetCurrent(0)?.Animation.Name == "attack" &&
            joe.bIsStunAttack == bArmed && (bArmed ? joe.nextStunDuring == 2f : joe.nextStunDuring == 0f),
            "Joe did not arm the original 15-percent two-second proc exclusively for the tested native swing.");
    }

    private IEnumerator stunBlocksPendingAnimationMarker()
    {
        const string LABEL = "stun-blocks-pending-animation-marker";
        if (!includes("buffs", LABEL))
        {
            yield break;
        }

        yield return ensureFixtureLobby();
        beginCase("buffs", LABEL);
        HeroFixture fixture = null;
        float timeScale = Time.timeScale;
        try
        {
            Time.timeScale = 1f;
            yield return createHeroFixture("Dren", EUltState.STAR1, value => fixture = value);
            UnitLogic sword = fixture.Soldier;
            HeroUnitLogic caster = fixture.Hero;
            UnitLogic target = fixture.Enemy;
            sword.transform.position = target.transform.position - Vector3.right * .75f;
            sword.Data.TargetID = target.ID;
            sword.stat.AttackDamage = 120f;
            sword.stat.AttackSpeed = 1f;
            caster.stat.Stamina = 0f;
            caster.stat.Mp = 100f;
            foreach (UnitLogic attacker in new[] { sword, caster })
            {
                attacker.stat.DebuffAvoidance = attacker.stat.StunResistance = 0f;
                require(attacker.Data.RoundID == target.Data.RoundID && !attacker.IsHiding,
                    "Use the current native attacker and target in one combat round.");
            }
            require(sword.View.Projectile == null && caster is Dren,
                "The original Porong Sword melee and Dren automatic skill are the test subjects.");

            // Drive actual Spine events in an isolated fixture. Neither test writes damage or stun flags.
            const float STUN_SECONDS = 1.1f;
            float before = target.stat.Hp;
            crossMarker(sword, "attack", .4333f, sword.BeginAttack, bStunned: true);
            crossMarker(caster, "skill", .4f, caster.BeginSkill, bStunned: true);
            require(target.stat.Hp == before && caster.stat.Mp == 100f && !caster.unitState.bIsSkillActivaion,
                "A live Spine marker committed melee damage or a skill while its ordinary actor was stunned.");
            sword.stat.AttackDelayTime = -1000f;

            yield return until(() => !sword.bIsStun && !caster.bIsStun, "Natural expiration of both accepted stuns", 5f);
            require(target.stat.Hp == before && caster.stat.Mp == 100f && !caster.unitState.bIsSkillActivaion,
                "Blocked markers replayed their attack or committed delayed skill damage.");
            require(ReferenceEquals(sword.Target, target) &&
                Mathf.Abs(sword.transform.position.x - target.transform.position.x) <= sword.stat.AttackRange,
                "Recovered Porong Sword must keep the live target within its original attack range.");
            crossMarker(sword, "attack", .4333f, sword.BeginAttack, bStunned: false);
            require(target.stat.Hp < before, "A new Porong Sword basic attack could not damage the real target after recovery.");
            sword.stat.AttackDelayTime = -1000f;
            float afterSword = target.stat.Hp;
            crossMarker(caster, "skill", .4f, caster.BeginSkill, bStunned: false);
            require(caster.stat.Mp == 0f && caster.unitState.bIsSkillActivaion,
                "The new Dren skill marker did not perform its normal mana and activation transition.");
            yield return until(() => target.stat.Hp < afterSword, "Recovered Dren skill actual damage", 3f);

            int swordID = sword.ID;
            sword.TakeStun(STUN_SECONDS);
            require(sword.bIsStun, "The death fixture must start while actually stunned.");
            sword.stat.Hp = 0f;
            sword.BeginDeath();
            require(sword.Animation.AnimationState.GetCurrent(0)?.Animation.Name == "death",
                "The original death track should still take ownership during stun.");
            yield return until(() => UnitLogic.FindOrNull(swordID) == null, "Stunned Porong Sword death and native retirement", 5f);
            mCurrent.observations.Add("Actual current-track Spine events: Porong Sword attack at 0.4333 s and Dren skill at 0.4 s. Both blocked damage/skill activation during timed stun; new tracks after recovery dealt real damage. Stunned death retired normally.");

            void crossMarker(UnitLogic actor, string clip, float authoredTime, Action begin, bool bStunned)
            {
                Spine.Unity.SkeletonAnimation animation = actor.Animation;
                Spine.Animation authored = animation.Skeleton.Data.FindAnimation(clip);
                Spine.Event marker = authored.Timelines.OfType<Spine.EventTimeline>().SelectMany(timeline => timeline.Events)
                    .Single(entry => entry.Data.Name == clip);
                require(Mathf.Abs(marker.Time - authoredTime) < .001f && marker.Time < authored.Duration,
                    "The original Spine marker must precede the end of " + clip + ".");
                actor.ResetAnimation();
                begin();
                Spine.TrackEntry track = animation.AnimationState.GetCurrent(0);
                require(track?.Animation == authored && track.TrackTime < marker.Time,
                    $"The original current track must start before {clip} (stunned={bStunned}, target={actor.Target?.ID}, " +
                    $"track={track?.Animation.Name}, time={track?.TrackTime}, marker={marker.Time}).");
                if (bStunned)
                {
                    actor.TakeStun(STUN_SECONDS);
                }

                require(actor.bIsStun == bStunned && ReferenceEquals(track, animation.AnimationState.GetCurrent(0)),
                    "The expected stun state must hold before the original active marker.");

                int callbacks = 0;
                Spine.AnimationState.TrackEntryEventDelegate witness = (seen, entry) =>
                {
                    if (ReferenceEquals(seen, track) && ReferenceEquals(seen, animation.AnimationState.GetCurrent(0)) &&
                        entry.Data.Name == clip && actor.bIsStun == bStunned)
                    {
                        callbacks++;
                    }
                };
                animation.AnimationState.Event += witness;
                try
                {
                    animation.Update(marker.Time + .001f - track.TrackTime);
                }
                finally { animation.AnimationState.Event -= witness; }
                require(callbacks == 1 && actor.bIsStun == bStunned,
                    "Observe exactly one emitted " + clip + " marker from the current native track with the expected stun state.");
            }
        }
        finally
        {
            if (fixture != null)
            {
                LunaSpawn.CancelRound(fixture.Round);
            }

            Time.timeScale = timeScale;
        }
        if (fixture != null)
        {
            yield return retireFixture(fixture.Round);
        }

        endCase("Pending native attack and skill markers respect actual stun, recovery and death retirement.");
    }

    private IEnumerator buffContracts()
    {
        yield return joeBasicProcOwnership();
        yield return stunBlocksPendingAnimationMarker();
        if (!includes("buffs", "durations-overlap-damage-and-interrupted-reuse"))
        {
            yield break;
        }

        yield return ensureFixtureLobby();
        beginCase("buffs", "durations-overlap-damage-and-interrupted-reuse");
        float oldScale = Time.timeScale;
        HeroFixture fixture = null;
        try
        {
            Time.timeScale = 4f;
            yield return createHeroFixture("Pochi", EUltState.STAR3, value => fixture = value);
            UnitLogic target = fixture.Soldier;
            float speed = target.coefficient.AttackSpeed;
            float move = target.coefficient.MoveSpeed;
            target.RoenSkill(3f);
            target.TakeBerserkMode(5f);
            require(Mathf.Abs(target.coefficient.AttackSpeed - speed - 0.9f) < 0.001f, "Overlapping speed buffs did not combine additively.");
            yield return new WaitForSeconds(3.3f);
            require(Mathf.Abs(target.coefficient.AttackSpeed - speed - 0.5f) < 0.001f && target.IsBerserk, "Roen expiry removed or leaked the overlapping berserk modifier.");
            yield return new WaitForSeconds(2.1f);
            require(!target.IsBerserk && Mathf.Abs(target.coefficient.AttackSpeed - speed) < 0.001f && Mathf.Abs(target.coefficient.MoveSpeed - move) < 0.001f, "Timed speed/movement modifiers did not restore their baseline.");

            fixture.Hero.Skill();
            float barrierStarted = Time.time;
            require(target.HasPochiBarrier, "Pochi STAR3 ability did not apply its barrier.");
            target.stat.Armour = 0f;
            float targetHp = target.stat.Hp;
            target.AttackRecursive(fixture.Enemy.gameObject, 100f);
            require(target.stat.Hp == targetHp, "Barrier allowed normal damage.");
            yield return new WaitForSeconds(4.8f);
            require(target.HasPochiBarrier, "STAR3 barrier expired before its authored five seconds.");
            yield return until(() => !target.HasPochiBarrier, "Barrier natural expiry", 5f);
            require(Time.time - barrierStarted >= 5f && Time.time - barrierStarted < 5.6f, "STAR3 barrier duration differs from five game seconds.");

            target.stat.Armour = 0f;
            target.stat.AttackAvoidance = target.stat.SkillAvoidance = target.stat.DebuffAvoidance = 0f;
            float enemyHp = fixture.Enemy.stat.Hp;
            target.TakePochiBarrier(1f, 0.3f);
            target.AttackRecursive(fixture.Enemy.gameObject, 100f);
            require(Mathf.Abs((enemyHp - fixture.Enemy.stat.Hp) - 30f) <= 1f, "Barrier reflection did not apply 30% once without recursion.");
            yield return new WaitForSeconds(1.2f);

            target.Invincible(1f);
            targetHp = target.stat.Hp;
            target.AttackRecursive(fixture.Enemy.gameObject, 100f, false, true);
            require(target.stat.Hp == targetHp, "Invincibility did not prevent actual skill damage.");
            yield return new WaitForSeconds(1.2f);
            require(!target.IsInvincible && target.stat.SkillAvoidance < 100f, "Invincibility avoidance leaked after expiry.");
            target.stat.Armour = 0f;
            target.AttackRecursive(fixture.Enemy.gameObject, 100f, false, true);
            require(target.stat.Hp < targetHp, "Damage remained blocked after invincibility ended.");

            for (int i = 0; i < 6; i++)
            {
                target.Curse();
            }

            require(Mathf.Abs(target.CurseSeverity - 80f) < 0.001f, "Curse did not cap at 80 percentage points.");
            target.CleanseCurse(10f);
            require(Mathf.Abs(target.CurseSeverity - 70f) < 0.001f, "Cleanse did not remove ten percentage points.");
            targetHp = target.stat.Hp;
            target.TakeBleeding(10f, 2f);
            target.TakePoisoning(10f, 2f);
            yield return new WaitForSeconds(2.4f);
            require(!target.IsBleeding && !target.IsPoisoning && Mathf.Abs((targetHp - target.stat.Hp) - 40f) <= 1f, "Independent bleed/poison ticks or their natural expiry are incorrect.");

            target.TakeBerserkMode(5f);
            target.GrowUp(5f);
            target.Stealth(5f);
            yield return new WaitForSeconds(0.5f);
            int previousID = target.ID;
            target.SafeHide();
            yield return null;
            GameObject prefab = Resources.Load<GameObject>("Prefabs/02Soldiers/PorongSword");
            UnitData data = UnitData.CreateFrom(prefab.GetComponent<UnitView>(), Vector3.zero);
            data.RoundID = fixture.Round;
            data.InitialMode = EUnitSpawnMode.Staged;
            UnitLogic reused = null;
            yield return showFixture<UnitLogic>(prefab, data, actor => reused = actor);
            require(reused.ID != previousID && LunaSpawn.FindOrNull<UnitLogic>(previousID) == null, "Old buff target identity still resolves.");
            require(!reused.IsBerserk && !reused.IsStealthed && !reused.HasPochiBarrier && reused.CurseSeverity == 0f && !reused.IsBleeding && !reused.IsPoisoning, "Pooled unit retained interrupted buff/debuff flags.");
            require(Vector3.Distance(reused.transform.localScale, prefab.transform.localScale) < 0.001f && Mathf.Abs(reused.coefficient.AttackSpeed - 1f) < 0.001f, "Pooled unit retained modified scale or coefficients.");
            mCurrent.observations.Add("Overlapping 3s/5s modifiers, STAR3 5s barrier, 30% reflection, invincibility, 4 DOT ticks, curse cap/cleanse and interrupted reuse verified.");
        }
        finally { if (fixture != null) { LunaSpawn.CancelRound(fixture.Round); } Time.timeScale = oldScale; }
        if (fixture != null)
        {
            yield return retireFixture(fixture.Round);
        }

        endCase("Timed buffs, actual hit prevention/reflection, damage-over-time, curse cleanup and pooled interruption state matched explicit gameplay contracts.");
    }
}
#endif
