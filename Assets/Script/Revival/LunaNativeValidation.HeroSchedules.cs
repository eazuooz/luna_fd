#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;

public sealed partial class LunaNativeValidation
{
    // These cases advance actual scaled game time. They never modify a private timer,
    // lifetime, rank implementation flag, or periodic callback.
    private IEnumerator heroScheduleContracts()
    {
        yield return ensureFixtureLobby();
        float originalScale = Time.timeScale;
        UnityEngine.Random.State random = UnityEngine.Random.state;
        try
        {
            foreach (string name in new[] { "Ria", "Lena", "Matilda", "Clare", "Tira", "Joe", "Lene" })
            {
                EUltState[] ranks = name == "Ria" ? new[] { EUltState.STAR1, EUltState.ULT1, EUltState.ULT2 }
                    : name == "Matilda" ? new[] { EUltState.STAR4, EUltState.STAR5, EUltState.ULT1, EUltState.ULT2 }
                    : name == "Tira" ? new[] { EUltState.STAR4, EUltState.STAR5 }
                    : new[] { EUltState.ULT1, EUltState.ULT2 };
                foreach (EUltState rank in ranks)
                {
                    string label = "schedule-" + name + "/" + rank;
                    if (!includes("heroes", label))
                    {
                        continue;
                    }

                    beginCase("heroes", label);
                    // Resource setup at normal speed avoids counting asynchronous fixture loading
                    // as dozens of seconds of Joe's real coroutine lifetime.
                    Time.timeScale = 1f;
                    HeroFixture fixture = null;
                    Dictionary<UnityEngine.Object, string> source = captureScheduleSources(name);
                    yield return createHeroFixture(name, rank, value => fixture = value);
                    try
                    {
                        UnityEngine.Random.InitState(19483);
                        Time.timeScale = 8f;
                        bool bSummoner = name == "Ria" || name == "Lena" || name == "Matilda";
                        if (bSummoner)
                        {
                            // No enemy can detonate a bomb or kill a timed summon during its
                            // lifetime measurement. The normal staged-target predicate does this.
                            fixture.Enemy.Data.InitialMode = EUnitSpawnMode.Staged;
                            fixture.Enemy.unitState.bIsLobbyMove = true;
                        }
                        switch (name)
                        {
                            case "Ria":
                                yield return riaSchedule(fixture, rank);
                                break;
                            case "Lena":
                                yield return lenaSchedule(fixture, rank);
                                break;
                            case "Matilda":
                                yield return matildaSchedule(fixture, rank);
                                break;
                            case "Clare":
                                yield return clareSchedule(fixture, rank);
                                break;
                            case "Tira":
                                yield return tiraSchedule(fixture, rank);
                                break;
                            case "Joe":
                                yield return joeSchedule(fixture, rank);
                                break;
                            case "Lene":
                                yield return leneSchedule(fixture, rank);
                                break;
                            default:
                                break;
                        }
                        foreach (KeyValuePair<UnityEngine.Object, string> pair in source)
                        {
                            require(JsonUtility.ToJson(pair.Key) == pair.Value, "Scheduled ability changed authored data/bindings: " + pair.Key.name);
                        }

                        int owner = fixture.Hero.ID;
                        // Alternate actual death and explicit scene-style retirement. Both must
                        // cancel scheduled activity and every pending/live child of this life.
                        if (rank == EUltState.ULT2)
                        {
                            fixture.Hero.stat.Hp = 0f;
                            fixture.Hero.BeginDeath();
                            yield return until(() => UnitLogic.FindOrNull(owner) == null, "Scheduled hero real death retirement", 15f);
                        }
                        else
                        {
                            fixture.Hero.SafeHide();
                        }

                        yield return until(() => !entities().Any(actor => actor.SpawnData != null && actor.SpawnData.OwnerID == owner)
                            && LunaSpawn.PendingCount == 0, "Scheduled hero owned cleanup", 15f);
                        float afterDeathHp = fixture.Enemy.stat.Hp;
                        yield return scheduleWait(fixture, 4f, _ => require(!entities().Any(actor => actor.SpawnData != null && actor.SpawnData.OwnerID == owner),
                            "Retired hero created a new owned entity from a surviving timer."), false);
                        require(Mathf.Abs(fixture.Enemy.stat.Hp - afterDeathHp) < 0.01f, "Retired hero's delayed ability still damaged its target.");
                    }
                    finally { LunaSpawn.CancelRound(fixture.Round); }
                    yield return retireFixture(fixture.Round);
                    endCase("Natural native timers, below-rank gates, observable duration/repetition, immutable authored sources and per-life cleanup.");
                }
            }
        }
        finally { Time.timeScale = originalScale; UnityEngine.Random.state = random; }
    }

    private static Dictionary<UnityEngine.Object, string> captureScheduleSources(string name)
    {
        var sources = new Dictionary<UnityEngine.Object, string>();
        UnitView view = Resources.Load<GameObject>("Prefabs/01Heroes/" + name).GetComponent<UnitView>();
        Action<UnitView> capture = binding =>
        {
            if (binding == null)
            {
                return;
            }

            sources[binding] = JsonUtility.ToJson(binding);
            if (binding.Definition != null)
            {
                sources[binding.Definition] = JsonUtility.ToJson(binding.Definition);
            }
        };
        capture(view);
        foreach (SPrefabBinding binding in view.Prefabs)
        {
            if (binding.Value != null)
            {
                capture(binding.Value.GetComponent<UnitView>());
            }
        }

        return sources;
    }

    private static UnitLogic[] scheduledChildren(HeroFixture fixture, GameObject prefab = null)
    {
        string key = prefab != null ? prefab.GetComponent<UnitView>().ParameterKey : null;
        int owner = fixture.Hero.ID;
        return UnitLogic.ActiveUnits.Where(actor => actor != null && actor.Data != null && !actor.IsHiding
            && actor.Data.OwnerID == owner && actor.Data.RoundID == fixture.Round
            && (prefab == null || actor.View.ParameterKey == key)).ToArray();
    }

    private void observeSchedule(HeroFixture fixture)
    {
        observeSchedule(fixture, true);
    }

    private void observeSchedule(HeroFixture fixture, bool bRequireOwner)
    {
        // Retirement assertions use the captured original ID in their caller; the pooled
        // object must no longer be read as the identity of that retired life.
        if (!bRequireOwner)
        {
            return;
        }

        require(fixture.Hero.Data != null && fixture.Hero.stat.Hp > 0f && fixture.Hero.IsRankReady,
            "Schedule owner died or lost initialized rank before its timer completed.");
        foreach (UnitLogic child in scheduledChildren(fixture))
        {
            require(child.Data.RoundID == fixture.Round && child.UnitSide == EUnitSide.Allied && child.ID > 0,
                "Scheduled summon lost typed round/owner/side identity.");
            require(child.Data.Definition != child.View.Definition && finite(child.stat.Hp) && finite(child.stat.Mp),
                "Scheduled summon reused its immutable definition or produced non-finite state.");
            // Prevent ordinary combat from obscuring cap/lifetime observations. This leaves
            // native FSMs, summon motion, periodic updates and expiry running normally.
            if (!child.unitState.bIsActionDelay || child.stat.AttackDelayTime > -500f)
            {
                holdAutomaticActions(child);
            }
        }
    }

    private IEnumerator scheduleWait(HeroFixture fixture, float seconds, Action<float> sample = null)
    {
        return scheduleWait(fixture, seconds, sample, true);
    }

    private IEnumerator scheduleWait(HeroFixture fixture, float seconds, Action<float> sample, bool bRequireOwner)
    {
        float start = Time.time;
        float realStart = Time.realtimeSinceStartup;
        while (Time.time - start < seconds)
        {
            observeSchedule(fixture, bRequireOwner);
            sample?.Invoke(Time.time - start);
            require(Time.realtimeSinceStartup - realStart < seconds + 15f, "Scaled schedule time stopped advancing.");
            yield return null;
        }
        observeSchedule(fixture, bRequireOwner);
        sample?.Invoke(Time.time - start);
    }

    private IEnumerator scheduleUntil(HeroFixture fixture, Func<bool> condition, float gameSeconds, string label)
    {
        float start = Time.time;
        while (!condition())
        {
            observeSchedule(fixture);
            require(Time.time - start <= gameSeconds, label + " did not occur within " + gameSeconds + " game seconds.");
            yield return null;
        }
        observeSchedule(fixture);
    }

    private IEnumerator riaSchedule(HeroFixture fixture, EUltState rank)
    {
        var ria = (Ria)fixture.Hero;
        float started = Time.time;
        int normalCap = rank >= EUltState.ULT1 ? 3 : 2;
        yield return scheduleWait(fixture, 5f, _ => require(scheduledChildren(fixture, ria.NormalMinion).Length == 0,
            "Ria normal skeleton appeared before its six-second interval."));
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, ria.NormalMinion).Length == normalCap, 3f, "Ria normal batch");
        int[] firstNormal = scheduledChildren(fixture, ria.NormalMinion).Select(actor => actor.ID).ToArray();
        yield return scheduleWait(fixture, 7f, _ => require(scheduledChildren(fixture, ria.NormalMinion).Select(actor => actor.ID).OrderBy(id => id)
            .SequenceEqual(firstNormal.OrderBy(id => id)), "Ria duplicated/replaced living capped skeletons."));
        UnitLogic.FindOrNull(firstNormal[0]).SafeHide();
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, ria.NormalMinion).Length == normalCap, 7f, "Ria natural replenishment");
        require(scheduledChildren(fixture, ria.NormalMinion).All(actor => actor.ID != firstNormal[0]), "Ria replenished an old native identity.");
        // The king is independently gated at ULT2; normal summons continue at every rank.
        if (rank < EUltState.ULT2)
        {
            yield return scheduleWait(fixture, 35f, _ =>
            {
                require(scheduledChildren(fixture, ria.UltMinion).Length == 0, "Ria king unlocked below ULT2.");
                require(scheduledChildren(fixture, ria.NormalMinion).Length <= normalCap, "Ria normal cap was exceeded.");
            });
            mCurrent.observations.Add("Normal skeleton cap=" + normalCap + "; replenished after retirement; no king across >33s at " + rank);
            yield break;
        }
        yield return scheduleWait(fixture, Mathf.Max(0f, 31f - (Time.time - started)), _ => require(scheduledChildren(fixture, ria.UltMinion).Length == 0,
            "Ria king appeared before its thirty-three-second threshold."));
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, ria.UltMinion).Length == 1, 5f, "Ria 33-second king");
        require(Time.time - started >= 31f && Time.time - started <= 36f, "Ria first king interval differs from thirty-three seconds.");
        UnitLogic king = scheduledChildren(fixture, ria.UltMinion).Single();
        int firstID = king.ID;
        float birth = Time.time;
        require(Mathf.Abs(king.Data.Lifetime - 60f) < 0.001f, "Ria king request did not declare sixty-second lifetime.");
        yield return scheduleWait(fixture, 58.5f, _ => require(UnitLogic.FindOrNull(firstID) != null && scheduledChildren(fixture, ria.UltMinion).Length == 1,
            "Ria king expired early or duplicated while alive."));
        yield return scheduleUntil(fixture, () => UnitLogic.FindOrNull(firstID) == null, 3f, "Ria king natural sixty-second expiry");
        float lifetime = Time.time - birth;
        require(lifetime >= 58.5f && lifetime <= 61.5f, "Ria observed lifetime differs from sixty seconds: " + lifetime);
        yield return scheduleWait(fixture, 31f, _ => require(scheduledChildren(fixture, ria.UltMinion).Length == 0,
            "Ria cooldown ran while the preceding king was alive."));
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, ria.UltMinion).Length == 1, 5f, "Ria king full cooldown after expiry");
        require(scheduledChildren(fixture, ria.UltMinion).Single().ID != firstID, "Ria king reused a retired spawn identity.");
        mCurrent.observations.Add("King lifetime=" + lifetime + "s; one live king; natural expiry then complete 33s cooldown and fresh ID.");
    }

    private IEnumerator lenaSchedule(HeroFixture fixture, EUltState rank)
    {
        var lena = (Lena)fixture.Hero;
        float started = Time.time;
        yield return scheduleWait(fixture, 3f, _ => require(scheduledChildren(fixture, lena.NormalMinion).Length == 0,
            "Lena normal slime appeared before four seconds."));
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, lena.NormalMinion).Length == 2, 3f, "Lena normal slime batch");
        if (rank < EUltState.ULT2)
        {
            yield return scheduleWait(fixture, 26f, _ =>
            {
                require(scheduledChildren(fixture, lena.UltMinion).Length == 0, "Lena king unlocked below ULT2.");
                require(scheduledChildren(fixture, lena.NormalMinion).Length == 2, "Lena duplicated its two living normal slimes.");
            });
            mCurrent.observations.Add("Two normal slimes; no king over two twelve-second intervals below ULT2.");
            yield break;
        }
        yield return scheduleWait(fixture, Mathf.Max(0f, 10.5f - (Time.time - started)), _ => require(scheduledChildren(fixture, lena.UltMinion).Length == 0,
            "Lena king appeared before its twelve-second threshold."));
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, lena.UltMinion).Length == 1, 4f, "Lena twelve-second king");
        UnitLogic king = scheduledChildren(fixture, lena.UltMinion).Single();
        int firstID = king.ID;
        require(king.Data.Lifetime == 0f, "Lena king must live until death/owner retirement, without invented expiry.");
        yield return scheduleWait(fixture, 26f, _ => require(scheduledChildren(fixture, lena.UltMinion).Length == 1 && UnitLogic.FindOrNull(firstID) != null,
            "Lena king expired or duplicated while living through two further intervals."));
        king.stat.Hp = 0f;
        king.BeginDeath();
        yield return scheduleUntil(fixture, () => UnitLogic.FindOrNull(firstID) == null, 8f, "Lena king actual death");
        yield return scheduleWait(fixture, 10.5f, _ => require(scheduledChildren(fixture, lena.UltMinion).Length == 0,
            "Lena replacement did not wait a complete absence cooldown."));
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, lena.UltMinion).Length == 1, 4f, "Lena replacement after twelve seconds");
        require(scheduledChildren(fixture, lena.UltMinion).Single().ID != firstID, "Lena replacement retained the dead king's ID.");
        mCurrent.observations.Add("King Lifetime=0; one live ID across >24s; actual death followed by full12s replacement cooldown.");
    }

    private IEnumerator matildaSchedule(HeroFixture fixture, EUltState rank)
    {
        var matilda = (Matilda)fixture.Hero;
        if (rank < EUltState.STAR5)
        {
            yield return scheduleWait(fixture, 32f, _ => require(scheduledChildren(fixture).Length == 0,
                "Matilda periodic fire/Martin appeared below their rank thresholds."));
            mCurrent.observations.Add("No automatic fire or Martin below STAR5 across 32s.");
            yield break;
        }
        yield return scheduleWait(fixture, 11.5f, _ => require(scheduledChildren(fixture, matilda.minion2).Length == 0,
            "Matilda fire batch appeared before thirteen seconds."));
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, matilda.minion2).Length == 2, 4f, "Matilda two-fire batch");
        UnitLogic[] firstFire = scheduledChildren(fixture, matilda.minion2);
        int[] firstFireIds = firstFire.Select(actor => actor.ID).ToArray();
        float fireBirth = Time.time;
        foreach (UnitLogic fire in firstFire)
        {
            require(Mathf.Abs(fire.Data.Lifetime - 30f) < 0.001f, "Matilda fire request did not declare thirty-second lifetime.");
            float hp = fire.stat.Hp;
            fire.AttackRecursive(fixture.Enemy.gameObject, 25f, false, true);
            require(rank >= EUltState.ULT1 ? Mathf.Abs(fire.stat.Hp - hp) < 0.01f : fire.stat.Hp < hp,
                "Matilda fire invulnerability does not match ULT1 gate.");
        }
        if (rank < EUltState.ULT2)
        {
            yield return scheduleWait(fixture, 20f, _ => require(scheduledChildren(fixture, matilda.minion3).Length == 0,
                "Matilda Martin appeared below ULT2."));
            require(scheduledChildren(fixture, matilda.minion2).Length >= 4, "Matilda failed to repeat the fire batch at twenty-six seconds.");
            mCurrent.observations.Add("Two fire per13s; declared lifetime30; ULT1 invulnerability gate observed; no Martin past30s.");
            yield break;
        }
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, matilda.minion2).Length == 4, 15f, "Matilda second fire batch");
        require(scheduledChildren(fixture, matilda.minion2).Select(actor => actor.ID).Distinct().Count() == 4, "Matilda fire batches shared native identities.");
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, matilda.minion3).Length == 1, 7f, "Matilda thirty-second Martin");
        UnitLogic martin = scheduledChildren(fixture, matilda.minion3).Single();
        int martinID = martin.ID;
        float martinBirth = Time.time;
        require(Mathf.Abs(martin.Data.Lifetime - 16f) < 0.001f, "Matilda Martin request did not declare sixteen-second lifetime.");
        var fireExpiry = new Dictionary<int, float>();
        yield return scheduleWait(fixture, 14.5f, _ =>
        {
            require(UnitLogic.FindOrNull(martinID) != null && scheduledChildren(fixture, matilda.minion3).Length == 1,
                "Matilda Martin expired early or duplicated.");
            foreach (int id in firstFireIds)
            {
                if (UnitLogic.FindOrNull(id) == null && !fireExpiry.ContainsKey(id))
                {
                    fireExpiry.Add(id, Time.time - fireBirth);
                }
            }

            if (Time.time - fireBirth < 28.5f)
            {
                require(fireExpiry.Count == 0, "Matilda fire expired before its thirty-second lifetime.");
            }
        });
        require(firstFireIds.All(id => UnitLogic.FindOrNull(id) == null), "Matilda first fire batch did not naturally expire after thirty seconds.");
        require(Time.time - fireBirth >= 30f, "Fire expiry was checked before its full lifetime.");
        require(fireExpiry.Count == 2 && fireExpiry.Values.All(value => value >= 28.5f && value <= 31.5f),
            "Observed fire lifetimes differ from thirty seconds.");
        yield return scheduleUntil(fixture, () => UnitLogic.FindOrNull(martinID) == null, 3f, "Matilda Martin sixteen-second expiry");
        float martinLifetime = Time.time - martinBirth;
        require(martinLifetime >= 14.5f && martinLifetime <= 17.5f, "Observed Martin lifetime differs from sixteen seconds.");
        yield return scheduleUntil(fixture, () => scheduledChildren(fixture, matilda.minion3).Length == 1, 17f, "Matilda next thirty-second Martin");
        require(scheduledChildren(fixture, matilda.minion3).Single().ID != martinID, "Matilda repeated Martin reused a retired ID.");
        mCurrent.observations.Add("Fire batches2 at13/26s with actual30s expiry; Martin at30s, actual lifetime=" + martinLifetime + "s, fresh next ID at60s.");
    }

    private IEnumerator clareSchedule(HeroFixture fixture, EUltState rank)
    {
        if (rank < EUltState.ULT2)
        {
            yield return scheduleWait(fixture, 15f, _ => require(!fixture.Hero.IsStealthed, "Clare stealth unlocked below ULT2."));
            yield break;
        }
        float attackAvoid = fixture.Hero.stat.AttackAvoidance;
        float skillAvoid = fixture.Hero.stat.SkillAvoidance;
        float debuffAvoid = fixture.Hero.stat.DebuffAvoidance;
        yield return scheduleWait(fixture, 11.5f, _ => require(!fixture.Hero.IsStealthed, "Clare stealth started before thirteen seconds."));
        yield return scheduleUntil(fixture, () => fixture.Hero.IsStealthed, 4f, "Clare periodic stealth");
        float started = Time.time;
        require(fixture.Hero.stat.AttackAvoidance >= attackAvoid + 99.9f && fixture.Hero.stat.SkillAvoidance >= skillAvoid + 99.9f,
            "Clare's visible stealth flag did not apply avoidance.");
        yield return scheduleWait(fixture, 2.5f, _ => require(fixture.Hero.IsStealthed, "Clare stealth ended before3.5s."));
        yield return scheduleUntil(fixture, () => !fixture.Hero.IsStealthed, 2f, "Clare stealth expiry");
        require(Mathf.Abs(fixture.Hero.stat.AttackAvoidance - attackAvoid) < 0.01f && Mathf.Abs(fixture.Hero.stat.SkillAvoidance - skillAvoid) < 0.01f
            && Mathf.Abs(fixture.Hero.stat.DebuffAvoidance - debuffAvoid) < 0.01f, "Clare stealth did not restore exact avoidance values.");
        yield return scheduleUntil(fixture, () => fixture.Hero.IsStealthed, 11f, "Clare repeated stealth");
        require(Time.time - started >= 12f && Time.time - started <= 14.5f, "Clare repeated stealth interval is not thirteen seconds.");
        mCurrent.observations.Add("Natural13s stealth cadence;3.5s duration and exact avoidance restoration; repeated second activation.");
    }

    private IEnumerator tiraSchedule(HeroFixture fixture, EUltState rank)
    {
        Vector3 scale = fixture.Enemy.transform.localScale;
        if (rank < EUltState.STAR5)
        {
            yield return scheduleWait(fixture, 22f, _ => require(Vector3.Distance(fixture.Enemy.transform.localScale, scale) < 0.001f,
                "Tira shrink unlocked below STAR5."));
            yield break;
        }
        yield return scheduleWait(fixture, 18.5f, _ => require(Vector3.Distance(fixture.Enemy.transform.localScale, scale) < 0.001f,
            "Tira shrink started before twenty seconds."));
        yield return scheduleUntil(fixture, () => fixture.Enemy.transform.localScale.x <= scale.x * 0.66f, 4f, "Tira periodic shrink");
        float started = Time.time;
        yield return scheduleWait(fixture, 2.5f, _ => require(fixture.Enemy.transform.localScale.x <= scale.x * 0.66f,
            "Tira shrink ended before its four-second duration."));
        yield return scheduleUntil(fixture, () => Vector3.Distance(fixture.Enemy.transform.localScale, scale) < 0.001f, 3f, "Tira shrink exact restoration");
        yield return scheduleUntil(fixture, () => fixture.Enemy.transform.localScale.x <= scale.x * 0.66f, 18f, "Tira repeated shrink");
        require(Time.time - started >= 18.5f && Time.time - started <= 21.5f, "Tira repeated shrink interval differs from twenty seconds.");
        mCurrent.observations.Add("Natural20s cadence,0.65 scale for4s then authored scale restored, followed by repeat.");
    }

    private IEnumerator joeSchedule(HeroFixture fixture, EUltState rank)
    {
        if (rank < EUltState.ULT2)
        {
            yield return scheduleWait(fixture, 22f, _ => require(!fixture.Hero.IsBerserk, "Joe periodic berserk unlocked below ULT2."));
            yield break;
        }
        float speed = fixture.Hero.coefficient.AttackSpeed;
        float move = fixture.Hero.coefficient.MoveSpeed;
        yield return scheduleUntil(fixture, () => fixture.Hero.IsBerserk, 21f, "Joe twenty-second berserk");
        float started = Time.time;
        require(Mathf.Abs(fixture.Hero.coefficient.AttackSpeed - speed - 0.5f) < 0.001f
            && Mathf.Abs(fixture.Hero.coefficient.MoveSpeed - move - 1f) < 0.001f, "Joe periodic berserk did not apply authored coefficients.");
        yield return scheduleWait(fixture, 3f, _ => require(fixture.Hero.IsBerserk, "Joe berserk ended before four seconds."));
        yield return scheduleUntil(fixture, () => !fixture.Hero.IsBerserk, 2f, "Joe berserk expiry");
        require(Mathf.Abs(fixture.Hero.coefficient.AttackSpeed - speed) < 0.001f && Mathf.Abs(fixture.Hero.coefficient.MoveSpeed - move) < 0.001f,
            "Joe periodic berserk left coefficient residue.");
        yield return scheduleUntil(fixture, () => fixture.Hero.IsBerserk, 18f, "Joe repeated twenty-second berserk");
        require(Time.time - started >= 19f && Time.time - started <= 21.5f, "Joe repeated berserk interval differs from twenty seconds.");
        mCurrent.observations.Add("Actual20s coroutine cadence,4s berserk, exact coefficient restoration and repeat.");
    }

    private IEnumerator leneSchedule(HeroFixture fixture, EUltState rank)
    {
        float hp = fixture.Enemy.stat.Hp;
        if (rank < EUltState.ULT2)
        {
            yield return scheduleWait(fixture, 8f, _ => require(Mathf.Abs(fixture.Enemy.stat.Hp - hp) < 0.01f,
                "Lene periodic strike unlocked below ULT2."));
            yield break;
        }
        float damage = fixture.Hero.stat.AttackDamage * 6f;
        yield return scheduleWait(fixture, 2f, _ => require(Mathf.Abs(fixture.Enemy.stat.Hp - hp) < 0.01f,
            "Lene periodic strike fired before its three-second timer."));
        for (int pulse = 1; pulse <= 3; pulse++)
        {
            int expectedPulse = pulse;
            yield return scheduleUntil(fixture, () => hp - fixture.Enemy.stat.Hp >= damage * expectedPulse - 2f, 4f, "Lene natural periodic strike " + pulse);
            require(Mathf.Abs(hp - fixture.Enemy.stat.Hp - damage * pulse) <= 2f,
                "Lene periodic strike duplicated or used a different damage multiplier.");
        }
        mCurrent.observations.Add("Three natural3s strikes, each6x current ATK, no duplicate damage.");
    }
}
#endif
