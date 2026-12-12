#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Luna.Gameplay;
using UnityEngine;
using UnityGameFramework.Runtime;

public sealed partial class LunaNativeValidation
{
    private IEnumerator resourceFailureOwnership()
    {
        yield return ensureFixtureLobby();
        beginCase("ownership", "resource-failure-and-retry");
        var catalog = (Dictionary<GameObject, LunaEntityCatalog.Entry>)typeof(LunaSpawn)
            .GetField("catalog", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        GameObject prefab = Resources.Load<GameObject>("Prefabs/01Heroes/Alice");
        LunaEntityCatalog.Entry original = catalog[prefab];
        int round = newFixtureRound();
        int baseline = referenceUsage(typeof(LunaNativeFaultData));
        string missing = "LUNA_INJECTED_OWNERSHIP/missing-resource-" + Guid.NewGuid().ToString("N");
        mExpectedErrorToken = "LUNA_INJECTED_OWNERSHIP";
        mExpectedErrors.Clear();
        try
        {
            var missingEntry = new LunaEntityCatalog.Entry();
            missingEntry.Prefab = prefab;
            missingEntry.Address = missing;
            missingEntry.Group = original.Group;
            missingEntry.LogicType = typeof(LunaNativeFaultLogic).FullName;
            catalog[prefab] = missingEntry;
            LunaNativeFaultData data = LunaEntityData.Create<LunaNativeFaultData>();
            data.RoundID = round;
            data.Token = Guid.NewGuid().ToString("N");
            data.ReleaseCount = 0;
            string token = data.Token;
            int id = data.ID;
            int completed = 0;
            int failures = 0;
            LunaSpawn.Show<LunaNativeFaultLogic>(prefab, data, actor => completed++, error =>
            {
                require(error.Contains(missing), "Missing-resource failure lost its exact requested address: " + error);
                failures++;
            });
            yield return until(() => failures > 0, "Actual native unknown-address load failure");
            yield return null;
            require(failures == 1 && completed == 0, "Unknown resource completed or delivered duplicate failures.");
            require(data.ReleaseCount == 1 && LunaNativeFaultData.ClearCounts[token] == 1, "Unknown resource payload was not returned exactly once.");
            require(!GameEntry.GetComponentOrNull<EntityComponent>().HasEntity(id) && LunaSpawn.PendingCount == 0, "Unknown resource retained a native ID or pending request.");
            require(referenceUsage(typeof(LunaNativeFaultData)) == baseline, "Failed native resource load leaked a ReferencePool payload.");
            require(mExpectedErrors.Count > 0 && mExpectedErrors.All(error => error.Contains(missing)), "Native resource failure did not produce its exact tagged diagnostics.");
            mReport.expectedDiagnostics.AddRange(mExpectedErrors);
            mCurrent.observations.AddRange(mExpectedErrors);
            string[] resourceWarnings = mReport.warnings.Where(warning => warning.Contains(missing)).ToArray();
            require(resourceWarnings.Length == 1 && resourceWarnings[0].Contains("NotExist"), "Missing resource did not produce exactly one native NotExist warning for its requested address.");
            mReport.expectedWarnings.Add(resourceWarnings[0]);
            mCurrent.observations.Add("Expected resource-failure warning verified; retained verbatim in raw warnings: " + resourceWarnings[0]);
            // Restore a valid resource but keep the same diagnostic logic/data type for a real retry.
            var recoveredEntry = new LunaEntityCatalog.Entry();
            recoveredEntry.Prefab = prefab;
            recoveredEntry.Address = original.Address;
            recoveredEntry.Group = original.Group;
            recoveredEntry.LogicType = typeof(LunaNativeFaultLogic).FullName;
            catalog[prefab] = recoveredEntry;
            LunaNativeFaultData retry = LunaEntityData.Create<LunaNativeFaultData>();
            retry.RoundID = round;
            retry.Token = Guid.NewGuid().ToString("N");
            retry.ReleaseCount = 0;
            string retryToken = retry.Token;
            LunaNativeFaultLogic recovered = null;
            yield return showFixture<LunaNativeFaultLogic>(prefab, retry, actor => recovered = actor);
            recovered.SafeHide();
            yield return until(() => LunaSpawn.PendingCount == 0 && LunaNativeFaultData.ClearCounts.ContainsKey(retryToken), "Recovered native resource retirement");
            require(retry.ReleaseCount == 1 && LunaNativeFaultData.ClearCounts[retryToken] == 1 && referenceUsage(typeof(LunaNativeFaultData)) == baseline,
                "Valid retry did not return its payload exactly once to the original pool baseline.");
        }
        finally { catalog[prefab] = original; LunaSpawn.CancelRound(round); mExpectedErrorToken = null; }
        endCase("Real missing Addressables resource failed once, returned its unclaimed payload, removed its pending ID, then a valid native retry succeeded and returned to the pool baseline.");
    }

    private static int referenceUsage(Type type) => GameFramework.ReferencePool.GetAllReferencePoolInfos()
        .Where(info => info.Type == type).Select(info => info.UsingReferenceCount).DefaultIfEmpty(0).Single();

    private void assertEntityDataOwnershipBalance(string checkpoint)
    {
        require(LunaSpawn.PendingCount == 0, "EntityData balance sampled during pending native loads.");
        EntityLogicBase[] loaded = entities();
        require(loaded.All(actor => actor != null && actor.IsAvailable && !actor.IsHiding && actor.SpawnData != null && actor.SpawnData.bOwnedByEntity),
            "EntityData balance found an unavailable actor or missing/uncharged payload owner.");
        Dictionary<Type, int> owned = loaded.GroupBy(actor => actor.SpawnData.GetType()).ToDictionary(group => group.Key, group => group.Count());
        GameFramework.SReferencePoolInfo[] pools = GameFramework.ReferencePool.GetAllReferencePoolInfos()
            .Where(info => typeof(LunaEntityData).IsAssignableFrom(info.Type)).ToArray();
        var failures = new List<string>();
        foreach (Type type in owned.Keys)
        {
            if (!pools.Any(info => info.Type == type))
            {
                failures.Add("Live payload has no ReferencePool record: " + type.FullName);
            }
        }

        foreach (GameFramework.SReferencePoolInfo info in pools)
        {
            int count;
            int expected = owned.TryGetValue(info.Type, out count) ? count : 0;
            if (info.UsingReferenceCount != expected)
            {
                failures.Add(info.Type.FullName + ": used=" + info.UsingReferenceCount + ", native owners=" + expected +
                                ", acquired=" + info.AcquireReferenceCount + ", released=" + info.ReleaseReferenceCount);
            }
        }
        // Several content cases close their behavioral result before finally/retirement.
        // Attach this cleanup evidence to that same case and revoke its pass if cleanup fails.
        CaseResult context = (((mCurrent) is { } coalescedValue1) ? (CaseResult)coalescedValue1 : (CaseResult)(mReport.cases.LastOrDefault()));
        context?.observations.Add(checkpoint + ": EntityData usage/ownership: " + string.Join("; ", pools.OrderBy(info => info.Type.FullName)
            .Select(info => info.Type.Name + "=" + info.UsingReferenceCount + " (acquired=" + info.AcquireReferenceCount + ", released=" + info.ReleaseReferenceCount + ")")));
        if (failures.Count != 0 && mCurrent == null && context != null)
        {
            context.success = false;
            context.finishedUtc = DateTime.UtcNow.ToString("O");
            context.detail = "Behavior completed, but native EntityData cleanup failed.";
            mReport.checks.RemoveAll(check => check.StartsWith(context.group + "/" + context.name + ":", StringComparison.Ordinal));
        }
        require(failures.Count == 0, checkpoint + ": native EntityData leak/ownership mismatch: " + string.Join("; ", failures));
    }

    private IEnumerator playerLoadoutOwnership()
    {
        yield return ensureFixtureLobby();
        beginCase("ownership", "pending-player-loadout-snapshots");
        LunaDataTable table = LunaDataTable.Instance;
        PlayerData player = table.playerData;
        List<string> originalSkills = player.equippedSkill.ToList();
        PlayerData.ELunaSkin originalSkin = player.SkinType;
        int originalMoveLevel = player.LunaMoveSpeedLevel;
        int originalAuraLevel = player.AuroraLevel;
        GameObject originalPlayer = LunaSession.Current.LunaPlayer;
        Vector3 originalLeft = Defined.AllyTowerPosition;
        Vector3 originalRight = Defined.EnemyTowerPosition;
        SkillData fire = table.skiiTable["FireBall"];
        int originalMana = fire.mana;
        int originalLevel = fire.level;
        float originalCooldown = fire.coolTime;
        int round = newFixtureRound();
        int baseline = referenceUsage(typeof(UnitData));
        PlayerLogic first = null;
        PlayerLogic second = null;
        GameObject prefab = LunaSession.Current.Players[0];
        UnitView view = prefab.GetComponent<UnitView>();
        try
        {
            player.LunaMoveSpeedLevel = originalMoveLevel + 2;
            player.AuroraLevel = originalAuraLevel + 3;
            int firstAura = player.AuroraLevel;
            ObjectData definition = LunaRuntimeData.ResolveObjectData(view.Definition);
            float authoredMove = definition.MoveSpeed + definition.LevelUpMoveSpeed * Mathf.Max(0, definition.moveSpeedLevel - 1);
            float firstMove = Mathf.Abs(authoredMove + Defined.ADD_MOVE_SPEED_VALUE * player.LunaMoveSpeedLevel);
            player.SkinType = PlayerData.ELunaSkin.Basic;
            player.equippedSkill = new List<string> { "FireBall", "Healing", "Thunder" };
            UnitData a = UnitData.CreateFrom(view, new Vector3(-3f, -50f));
            a.RoundID = round;
            a.InitialMode = EUnitSpawnMode.Staged;
            a.Level = 2;
            a.Side = EUnitSide.Allied;
            PlayerLoadoutSnapshot capturedA = a.PlayerLoadout;
            require(capturedA != null, "Typed player request did not capture its loadout before Show.");
            fire.mana = 7;
            fire.coolTime = 1f;
            fire.level = originalLevel + 9;
            player.LunaMoveSpeedLevel = originalMoveLevel + 5;
            player.AuroraLevel = originalAuraLevel + 6;
            int secondAura = player.AuroraLevel;
            float secondMove = Mathf.Abs(authoredMove + Defined.ADD_MOVE_SPEED_VALUE * player.LunaMoveSpeedLevel);
            player.SkinType = PlayerData.ELunaSkin.Wood;
            player.equippedSkill = new List<string> { "Blizzard", "Healing", "Thunder" };
            UnitData b = UnitData.CreateFrom(view, new Vector3(3f, -50f));
            b.RoundID = round;
            b.InitialMode = EUnitSpawnMode.Staged;
            b.Level = 4;
            b.Side = EUnitSide.Enemy;
            PlayerLoadoutSnapshot capturedB = b.PlayerLoadout;
            int firstID = a.ID;
            int secondID = b.ID;
            int completions = 0;
            LunaSpawn.Show<PlayerLogic>(prefab, a, actor => { first = actor; completions++; });
            LunaSpawn.Show<PlayerLogic>(prefab, b, actor => { second = actor; completions++; });
            require(completions == 0 && LunaSpawn.PendingCount >= 2, "Fixture did not exercise overlapping native pending requests.");
            // Change the global selection again while both requests are pending. The first
            // native OnShow must consume its own immutable request, not these later values.
            player.equippedSkill = new List<string> { "GoldyBlessing", "Dwarf", "AngerArmy" };
            fire.mana = 99;
            fire.coolTime = 123f;
            fire.level = originalLevel + 20;
            player.LunaMoveSpeedLevel = originalMoveLevel + 11;
            player.AuroraLevel = originalAuraLevel + 12;
            yield return until(() => completions == 2, "Overlapping typed player load requests");
            require(first.ID == firstID && second.ID == secondID && firstID != secondID, "Overlapping player shows mixed native IDs.");
            require(first.Data.Level == 2 && first.UnitSide == EUnitSide.Allied && second.Data.Level == 4 && second.UnitSide == EUnitSide.Enemy,
                "Overlapping player requests mixed scalar initialization data.");
            require(Mathf.Abs(first.Data.BaseMoveSpeed - firstMove) < 0.0001f && Mathf.Abs(second.Data.BaseMoveSpeed - secondMove) < 0.0001f &&
                first.Data.AuraLevel == firstAura && second.Data.AuraLevel == secondAura,
                "Pending player requests consumed later global movement/aura upgrades.");
            require(Mathf.Abs(first.stat.MoveSpeed - firstMove) < 0.0001f && Mathf.Abs(second.stat.MoveSpeed + secondMove) < 0.0001f,
                "First native initialization did not use each captured movement value and requested side.");
            first.coefficient.MoveSpeed = 1.5f;
            second.coefficient.MoveSpeed = 0.75f;
            first.StatusAfterReady();
            second.StatusAfterReady();
            require(Mathf.Abs(first.stat.MoveSpeed - firstMove * 1.5f) < 0.0001f && Mathf.Abs(second.stat.MoveSpeed + secondMove * 0.75f) < 0.0001f,
                "Status recomputation reread changed global upgrades instead of the per-request movement base.");
            require(first.Abilities != null && second.Abilities != null, "Staged player requests completed before their owned ability controllers were initialized.");
            require(ReferenceEquals(first.Abilities.Loadout, capturedA) && ReferenceEquals(second.Abilities.Loadout, capturedB), "Player OnShow replaced a request loadout with global state.");
            require(first.Abilities.Loadout.Skills[0].name == "FireBall" && second.Abilities.Loadout.Skills[0].name == "Blizzard", "Pending player requests mixed skill selections.");
            PlayerSkillSnapshot skill = first.Abilities.Loadout.Skills[0];
            require(skill.mana == originalMana && skill.coolTime == originalCooldown && skill.level == originalLevel, "Mutable runtime SkillData changed a pending player's captured values.");
            require(first.Abilities.Loadout.Equipment.Count == capturedA.Equipment.Count && second.Abilities.Loadout.Equipment.Count == capturedB.Equipment.Count,
                "Pending player requests mixed equipment selections.");
            // Measure the ordinary native movement handler of a same-round ally. Its
            // own captured aura/global progression differ from the actual player's value.
            GameObject soldierPrefab = Resources.Load<GameObject>("Prefabs/02Soldiers/PorongSword");
            UnitData soldierData = UnitData.CreateFrom(soldierPrefab.GetComponent<UnitView>(), Vector3.right);
            soldierData.RoundID = round;
            soldierData.Side = EUnitSide.Allied;
            soldierData.InitialMode = EUnitSpawnMode.Staged;
            UnitLogic recipient = null;
            yield return showFixture<UnitLogic>(soldierPrefab, soldierData, actor => recipient = actor);
            Defined.AllyTowerPosition = new Vector3(-100f, 0f);
            Defined.EnemyTowerPosition = new Vector3(100f, 0f);
            first.transform.position = Vector3.zero;
            recipient.transform.position = Vector3.right;
            LunaSession.Current.LunaPlayer = first.gameObject;
            holdAutomaticActions(recipient);
            yield return until(() => entities().OfType<EffectLogic>().Any(effect => effect.SpawnData != null && effect.SpawnData.OwnerID == recipient.ID && effect.SpawnData.RoundID == round),
                "Matching player's aura reached its native ally");
            float beforeX = recipient.transform.position.x;
            float expectedDistance = (Mathf.Abs(recipient.stat.MoveSpeed) + Mathf.Max(0, firstAura - 1) * 0.15f) * 0.25f;
            recipient.MoveCombat(1f, 0.25f);
            float moved = recipient.transform.position.x - beforeX;
            require(Mathf.Abs(moved - expectedDistance) < 0.0001f,
                "Native aura movement used recipient/global progression rather than the matching player's captured aura: expected " + expectedDistance + ", actual " + moved);
            mCurrent.observations.Add("Two pending native IDs kept level2/4, opposing sides, FireBall/Blizzard selections and captured mana/cooldown/level despite later global changes.");
            mCurrent.observations.Add("Captured movement=" + firstMove + "/" + secondMove + ", aura=" + firstAura + "/" + secondAura +
                "; signed status recomputation retained snapshots; allied native movement with captured player aura=" + moved);
        }
        finally
        {
            player.equippedSkill = originalSkills;
            player.SkinType = originalSkin;
            player.LunaMoveSpeedLevel = originalMoveLevel;
            player.AuroraLevel = originalAuraLevel;
            LunaSession.Current.LunaPlayer = originalPlayer;
            Defined.AllyTowerPosition = originalLeft;
            Defined.EnemyTowerPosition = originalRight;
            fire.mana = originalMana;
            fire.coolTime = originalCooldown;
            fire.level = originalLevel;
            LunaSpawn.CancelRound(round);
        }
        yield return retireFixture(round);
        require(referenceUsage(typeof(UnitData)) == baseline, "Overlapping player requests retained UnitData after round retirement.");
        endCase("Two real pending native loads consumed independent immutable player loadouts; no global post-request selection/value change leaked into OnShow, and all fixture payloads returned to their pool baseline.");
    }

    private IEnumerator failureOwnership()
    {
        beginCase("ownership", "callback-failure-disposal");
        FieldInfo catalogField = typeof(LunaSpawn).GetField("catalog", BindingFlags.NonPublic | BindingFlags.Static);
        var catalog = catalogField?.GetValue(null) as Dictionary<GameObject, LunaEntityCatalog.Entry>;
        require(catalog != null, "Native fault fixture could not locate the private spawn catalog.");
        // A dedicated development fixture temporarily substitutes logic for an existing resource.
        // No production registration API or prefab is added for diagnostics.
        GameObject prefab = Resources.LoadAll<GameObject>("Prefabs/01Heroes").OrderBy(asset => asset.name).First();
        LunaEntityCatalog.Entry original;
        require(catalog.TryGetValue(prefab, out original), "Fault fixture prefab is not registered.");
        LunaEntityCatalog.Entry initializedValue = new LunaEntityCatalog.Entry();
        initializedValue.Prefab = prefab;
        initializedValue.Address = original.Address;
        initializedValue.Group = original.Group;
        initializedValue.LogicType = typeof(LunaNativeFaultLogic).FullName;
        LunaEntityCatalog.Entry replacement = initializedValue;
        catalog[prefab] = replacement;
        int round = newFixtureRound();
        var temporaryParent = new GameObject("Native fault fixture owner");
        mExpectedErrorToken = "LUNA_INJECTED_OWNERSHIP";
        mExpectedErrors.Clear();
        try
        {
            for (int mode = 1; mode <= 3; mode++)
            {
                LunaNativeFaultData data = LunaEntityData.Create<LunaNativeFaultData>();
                data.RoundID = round;
                data.Position = new Vector3(0f, -100f);
                data.Mode = mode;
                data.ReleaseCount = 0;
                if (mode == 3)
                {
                    data.Parent = temporaryParent.transform;
                }

                data.Token = Guid.NewGuid().ToString("N");
                string token = data.Token;
                int id = data.ID;
                int completed = 0;
                int failed = 0;
                LunaNativeFaultLogic actor = null;
                LunaSpawn.Show<LunaNativeFaultLogic>(prefab, data, shown => { actor = shown; completed++; }, error =>
                {
                    require(error.Contains(mExpectedErrorToken), "Fault fixture failed for an unrelated reason: " + error);
                    failed++;
                });
                yield return until(() => failed != 0 || completed != 0, "Injected callback mode " + mode);
                if (mode == 3)
                {
                    require(completed == 1 && failed == 0 && actor != null, "OnHide fault did not initialize successfully first.");
                    actor.SafeHide();
                    actor.SafeHide();
                }
                else
                {
                    require(failed == 1 && completed == 0, "OnShow failure was reported as successful or duplicated.");
                }

                yield return until(() =>
                    {
                        int clears;
                        return LunaNativeFaultData.ClearCounts.TryGetValue(token, out clears) && clears > 0;
                    }, "Fault data returned to ReferencePool");
                yield return null;
                require(LunaNativeFaultData.ClearCounts[token] == 1, "Fault data released more than once, mode " + mode);
                require(data.ReleaseCount == 1, "The same fault payload received multiple Clear calls, mode " + mode);
                require(!GameEntry.GetComponentOrNull<EntityComponent>().HasEntity(id) && LunaSpawn.PendingCount == 0, "Fault retained loaded or pending native entity, mode " + mode);
                if (mode == 3)
                {
                    require(actor != null && !actor.IsAvailable && !actor.gameObject.activeSelf, "Failed OnHide left its recycled entity available or visible.");
                    require(!actor.transform.IsChildOf(temporaryParent.transform), "Failed OnHide retained the caller parent after recycling.");
                }
                mCurrent.observations.Add("Mode " + mode + ": success=" + completed + ", failure=" + failed + ", Clear=" + LunaNativeFaultData.ClearCounts[token] + ", pending=0.");
            }
            require(mExpectedErrors.Count == 3, "Expected exactly three tagged native callback failures; observed " + mExpectedErrors.Count);
            mCurrent.observations.AddRange(mExpectedErrors);
            mReport.expectedDiagnostics.AddRange(mExpectedErrors);
        }
        finally
        {
            LunaSpawn.CancelRound(round);
            catalog[prefab] = original;
            mExpectedErrorToken = null;
            Destroy(temporaryParent);
        }
        endCase("Native callbacks failed before and after data ownership transfer and during Hide; every data instance returned exactly once, no success escaped an initialization failure, no pending/loaded ID remained.");
    }
}

/// <summary>Diagnostic-only reference payload; never participates in normal gameplay.</summary>
public sealed class LunaNativeFaultData : LunaEntityData
{
    public static readonly Dictionary<string, int> ClearCounts = new Dictionary<string, int>();
    public string Token;
    public int Mode;
    public int ReleaseCount;
    public override void Clear()
    {
        ReleaseCount++;
        if (Token != null)
        {
            int count;
            ClearCounts.TryGetValue(Token, out count);
            ClearCounts[Token] = count + 1;
        }
        base.Clear();
        Mode = 0;
        Token = null;
    }
}

/// <summary>Deliberately failing native lifecycle, installed only by an explicitly enabled isolated diagnostic.</summary>
public sealed class LunaNativeFaultLogic : EntityLogicBase
{
    private int mMode;
    protected override void OnShow(object userData)
    {
        if (!Application.isEditor && !Debug.isDebugBuild)
        {
            throw new InvalidOperationException("Fault logic is development-only.");
        }

        mMode = ((LunaNativeFaultData)userData).Mode;
        if (mMode == 1)
        {
            throw new InvalidOperationException("LUNA_INJECTED_OWNERSHIP before base.OnShow");
        }

        base.OnShow(userData);
        if (mMode == 2)
        {
            throw new InvalidOperationException("LUNA_INJECTED_OWNERSHIP after base.OnShow");
        }
    }
    protected override void OnHide(bool bShutdown, object userData)
    {
        if (mMode == 3)
        {
            throw new InvalidOperationException("LUNA_INJECTED_OWNERSHIP before base.OnHide");
        }

        base.OnHide(bShutdown, userData);
    }
}
#endif
