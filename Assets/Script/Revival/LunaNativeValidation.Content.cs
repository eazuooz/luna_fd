#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;
using UnityGameFramework.Runtime;

public sealed partial class LunaNativeValidation
{
    private static Type catalogType(LunaEntityCatalog.Entry entry) => Type.GetType(entry.LogicType + ", Assembly-CSharp");
    private static GameObject PassivePrefab => Resources.Load<GameObject>("Prefabs/02Soldiers/PorongSword");
    private static UnitData controlledData(GameObject prefab, Vector3 position, int round, EUnitSide side)
    {
        UnitData data = UnitData.CreateFrom(prefab.GetComponent<UnitView>(), position);
        data.RoundID = round;
        data.Side = side;
        data.Level = 1;
        data.InitialMode = EUnitSpawnMode.Staged;
        data.HealthMultiplier = 10000f;
        return data;
    }
    private static void noDefence(UnitLogic unit)
    {
        unit.stat.Armour = unit.stat.AttackAvoidance = unit.stat.SkillAvoidance = unit.stat.DebuffAvoidance = unit.stat.SkillResistance = 0f;
    }
    private static void requireFiniteActor(UnitLogic unit)
    {
        require(unit.Data != null && unit.SpawnData == unit.Data && unit.ID == unit.Data.ID, "Actor lost its typed native data identity.");
        require(finite(unit.stat.Hp) && finite(unit.stat.Mp) && finite(unit.stat.MoveSpeed) && finite(unit.stat.AttackDamage), "Actor produced non-finite stats.");
        require(finite(unit.transform.position.x) && finite(unit.transform.position.y), "Actor produced non-finite coordinates.");
        require(unit.transform.position.x >= Mathf.Min(Defined.AllyTowerPosition.x, Defined.EnemyTowerPosition.x) - 0.02f &&
            unit.transform.position.x <= Mathf.Max(Defined.AllyTowerPosition.x, Defined.EnemyTowerPosition.x) + 0.02f, "Actor escaped combat world bounds.");
    }
    private IEnumerator actorContracts()
    {
        yield return ensureFixtureLobby();
        float originalTime = Time.timeScale;
        UnityEngine.Random.State random = UnityEngine.Random.state;
        try
        {
            Time.timeScale = 4f;
            foreach (LunaEntityCatalog.Entry entry in Resources.Load<LunaEntityCatalog>("Luna/EntityCatalog").Entries.OrderBy(value => value.Address))
            {
                Type type = catalogType(entry);
                if (type == null || !typeof(UnitLogic).IsAssignableFrom(type) || typeof(HeroUnitLogic).IsAssignableFrom(type) ||
                    typeof(PlayerLogic).IsAssignableFrom(type) || typeof(TowerLogic).IsAssignableFrom(type))
                {
                    continue;
                }

                string name = entry.Address.Replace("Assets/Resources/Prefabs/", string.Empty).Replace(".prefab", string.Empty);
                if (!includes("actors", name))
                {
                    continue;
                }

                beginCase("actors", name);
                int round = newFixtureRound();
                int otherRound = 0;
                UnitLogic actor = null;
                UnitLogic target = null;
                UnitLogic decoy = null;
                float decoyHp = 0f;
                var unboundEffects = new List<int>();
                EventComponent events = GameEntry.GetComponentOrNull<EventComponent>();
                EventHandler<GameFramework.Event.GameEventArgs> observeEffects = (sender, args) =>
                {
                    var shown = (ShowEntitySuccessEventArgs)args;
                    if (shown.Entity.Logic is EffectLogic effect && effect.SpawnData != null
                        && effect.SpawnData.OwnerID == 0 && effect.SpawnData.RoundID == 0)
                    {
                        unboundEffects.Add(effect.ID);
                    }
                };
                events.Subscribe(ShowEntitySuccessEventArgs.EVENT_ID, observeEffects);
                try
                {
                    UnitView view = entry.Prefab.GetComponent<UnitView>();
                    string source = JsonUtility.ToJson(view.Definition);
                    EUnitSide side = view.Data.UnitSide;
                    float direction = side == EUnitSide.Enemy ? -1f : 1f;
                    yield return showFixture<UnitLogic>(PassivePrefab, controlledData(PassivePrefab, new Vector3(direction * 0.45f, 0f), round,
                        side == EUnitSide.Enemy ? EUnitSide.Allied : EUnitSide.Enemy), value => target = value);
                    holdAutomaticActions(target);
                    target.stat.AttackDamage = 0f;
                    noDefence(target);
                    if (type == typeof(Bellerin) || type == typeof(Skeleton_ax_skill) || type == typeof(Rugani)
                        || type == typeof(Dekoo_skill) || type == typeof(Deus_skill) || type == typeof(Wolf)
                        || type == typeof(Skeleton_magicianLeader_skill))
                    {
                        otherRound = newFixtureRound();
                        yield return showFixture<UnitLogic>(PassivePrefab, controlledData(PassivePrefab, target.transform.position,
                            otherRound, target.UnitSide), value => decoy = value);
                        holdAutomaticActions(decoy);
                        decoy.stat.AttackDamage = 0f;
                        noDefence(decoy);
                        decoy.stat.Hp = decoyHp = 10000f;
                    }
                    UnitData data = controlledData(entry.Prefab, Vector3.zero, round, side);
                    data.TargetID = target.ID;
                    yield return showFixture<UnitLogic>(entry.Prefab, data, value => actor = value);
                    int firstID = actor.ID;
                    float originalMaxHp = actor.HealthBarHpPoint;
                    require(actor.GetType() == type && actor.Target == target, "Catalog type or pre-Show target snapshot differs from its request.");
                    holdAutomaticActions(actor);
                    actor.unitState.bIsActionDelay = false;
                    actor.stat.AttackDelayTime = 0f;
                    float before = target.stat.Hp;
                    if (actor is DwarfLogic)
                    {
                        yield return until(() => actor.Animation.AnimationName == "defense", "Dwarf native defensive action", 8f);
                        noDefence(actor);
                        actor.stat.Hp = Mathf.Min(actor.stat.Hp, 10000f);
                        float hp = actor.stat.Hp;
                        actor.AttackRecursive(target.gameObject, 23f);
                        require(Mathf.Abs(hp - actor.stat.Hp - 23f) < 0.01f, "Defensive summon is not damageable before an explicit invincibility upgrade.");
                    }
                    else if (actor.stat.AttackDamage > 0f || actor is MiniMartinLogic)
                    {
                        yield return until(() => target.stat.Hp < before, "Actual native attack/impact: " + name, 12f);
                        if (actor is EnemySkillLogic && (actor.stat.AttackRange <= 0f || actor.Animation == null
                            || actor.Animation.Skeleton.Data.FindAnimation("attack") == null))
                        {
                            mCurrent.observations.Add("Initial damage came from the naturally charged native skill; this actor has no normal attack range/animation.");
                        }
                    }
                    else
                    {
                        noDefence(actor);
                        float hp = actor.stat.Hp;
                        actor.AttackRecursive(target.gameObject, 23f);
                        require(actor.stat.Hp < hp, "Passive actor did not accept combat damage.");
                    }
                    if (actor.IsAvailable && !actor.IsHiding && actor.Data != null)
                    {
                        requireFiniteActor(actor);
                        if (actor is EnemySkillLogic enemySkill)
                        {
                            holdAutomaticActions(actor);
                            actor.Data.TargetID = target.ID;
                            // Skill-only actors can satisfy the initial damage wait at their skill
                            // event, before that same track completes. Respect the real duplicate-
                            // cast guard instead of submitting a rejected overlapping request.
                            if (actor.Animation != null && actor.Animation.AnimationState.GetCurrent(0)?.Animation.Name == "skill")
                            {
                                yield return until(() => actor.Animation.AnimationState.GetCurrent(0)?.Animation.Name != "skill",
                                    "Previous native skill track completion before a distinct request", 10f);
                                mCurrent.observations.Add("Waited for the previous skill track to finish before requesting a separate observable skill.");
                            }
                            float skillBefore = target.stat.Hp;
                            actor.BeginSkill();
                            if (actor is MartinKing king)
                            {
                                yield return until(() => king.IsCharging, "MartinKing real charge request", 10f);
                            }
                            else
                            {
                                yield return until(() => target.stat.Hp < skillBefore || target.IsBleeding || target.IsPoisoning || target.bIsStun,
                                                            "Actual enemy skill outcome: " + name, 15f);
                            }
                        }
                        actor.stat.Hp = 0f;
                        yield return until(() => LunaSpawn.FindOrNull<UnitLogic>(firstID) == null, "Native actor death retirement", 12f);
                    }
                    yield return null;
                    UnitData reusedData = controlledData(entry.Prefab, Vector3.zero, round, side);
                    reusedData.TargetID = target.ID;
                    UnitLogic reused = null;
                    yield return showFixture<UnitLogic>(entry.Prefab, reusedData, value => reused = value);
                    require(reused.ID != firstID && reused.Data.TargetID == target.ID, "Reuse retained an old spawn identity/target.");
                    require(Mathf.Abs(reused.stat.Hp - originalMaxHp) < 0.01f && !reused.unitState.bIsDeath && !reused.IsBleeding && !reused.IsPoisoning,
                        "Reuse retained health or status from the completed life.");
                    if (reused is MartinKing reusedKing)
                    {
                        require(!reusedKing.IsCharging && reused.transform.Find("Sprite").gameObject.activeSelf,
                        "MartinKing reused a charged flag or hidden sprite.");
                    }

                    require(JsonUtility.ToJson(view.Definition) == source, "Combat mutated the authored source definition.");
                    yield return until(() => LunaSpawn.PendingCount == 0, "Actor effect requests before ownership assertions");
                    require(unboundEffects.Count == 0, "Actor spawned ownerless effects outside its round: " + string.Join(",", unboundEffects));
                    if (decoy != null)
                    {
                        require(Mathf.Abs(decoy.stat.Hp - decoyHp) < 0.01f && !decoy.IsBleeding && !decoy.IsPoisoning && !decoy.bIsStun,
                            "Actor area skill affected an identically positioned target from another round.");
                        mCurrent.observations.Add("Live other-round decoy remained undamaged and free of bleed/poison/stun.");
                    }
                    mCurrent.observations.Add("firstId=" + firstID + "; freshId=" + reused.ID + "; target damage=" + (before - target.stat.Hp));
                    checkOwnership();
                    endCase("Real native attack/skill or defensive damage response, completed death, fresh-life reset, immutable source and ownership checked.");
                }
                finally
                {
                    events.Unsubscribe(ShowEntitySuccessEventArgs.EVENT_ID, observeEffects);
                    LunaSpawn.CancelRound(round);
                    if (otherRound != 0)
                    {
                        LunaSpawn.CancelRound(otherRound);
                    }
                }
                yield return retireFixture(round);
                if (otherRound != 0)
                {
                    yield return retireFixture(otherRound);
                }
            }
            yield return backdropContracts();
        }
        finally { Time.timeScale = originalTime; UnityEngine.Random.state = random; }
    }
    private IEnumerator backdropContracts()
    {
        foreach (GameObject prefab in Resources.LoadAll<GameObject>("Prefabs/08StageBackground").Where(value => value.GetComponent<LunaStageBackdropView>() != null).OrderBy(value => value.name))
        {
            if (!includes("actors", "backdrop/" + prefab.name))
            {
                continue;
            }

            beginCase("actors", "backdrop/" + prefab.name);
            int round = newFixtureRound();
            try
            {
                LunaStageBackdropLogic backdrop = null;
                LunaStageEntityData data = LunaEntityData.Create<LunaStageEntityData>();
                data.RoundID = round;
                yield return showFixture<LunaStageBackdropLogic>(prefab, data, value => backdrop = value);
                LunaStageBackdropView view = backdrop.GetComponent<LunaStageBackdropView>();
                Vector3 root = backdrop.transform.position;
                Vector3[] plates = view.ScrollingPlates.Select(value => value.localPosition).ToArray();
                Vector3[] demons = view.WanderingDemons.Select(value => value.Root.localPosition).ToArray();
                Vector3 doorClosed = view.Door != null ? view.Door.localPosition : Vector3.zero;
                if (view.Door != null)
                {
                    backdrop.OpenDoor();
                    backdrop.OpenDoor();
                }
                float begin = Time.time;
                int peak = 0;
                bool bCheckedDoorSpeed = false;
                while (Time.time - begin < 2f)
                {
                    peak = Mathf.Max(peak, entities().Count(value => value.SpawnData.OwnerID == backdrop.ID));
                    if (view.Door != null)
                    {
                        require(view.Door.localPosition.y >= doorClosed.y && view.Door.localPosition.y <= 2.5001f, "Lobby door moved outside its authored closed/open bounds.");
                        if (!bCheckedDoorSpeed && Time.time - begin >= 0.5f)
                        {
                            float expectedY = Mathf.Min(2.5f, doorClosed.y + 1.2f * (Time.time - begin));
                            require(Mathf.Abs(view.Door.localPosition.y - expectedY) < 0.3f, "Repeated OpenDoor multiplied movement or ignored the original 60 FPS speed.");
                            bCheckedDoorSpeed = true;
                        }
                    }
                    yield return null;
                }
                require(backdrop.transform.position == root, "Ambient scroll moved the whole stage root.");
                for (int i = 0; i < plates.Length; i++)
                {
                    require(view.ScrollingPlates[i].localPosition.x < plates[i].x - 0.1f, "Authored scrolling plate did not move.");
                }

                for (int i = 0; i < demons.Length; i++)
                {
                    require(view.WanderingDemons[i].Root.localPosition.x > demons[i].x + 0.5f, "Authored background demon did not pace.");
                }

                if (view.Emitters.Length > 0)
                {
                    require(peak > 0, "Authored backdrop emitters created no owned native effects.");
                }

                if (view.Door != null)
                {
                    require(bCheckedDoorSpeed && backdrop.IsDoorOpen && Mathf.Abs(view.Door.localPosition.y - 2.5f) < 0.001f, "Native lobby door did not reach its authored open position.");
                }

                int owner = backdrop.ID;
                backdrop.SafeHide();
                yield return until(() => !entities().Any(value => value.SpawnData.OwnerID == owner) && LunaSpawn.PendingCount == 0, "Backdrop-owned effect cleanup");
                if (view.Door != null)
                {
                    LunaStageEntityData reusedData = LunaEntityData.Create<LunaStageEntityData>();
                    reusedData.RoundID = round;
                    LunaStageBackdropLogic reused = null;
                    yield return showFixture<LunaStageBackdropLogic>(prefab, reusedData, value => reused = value);
                    require(reused.ID != owner && !reused.IsDoorOpen && reused.GetComponent<LunaStageBackdropView>().Door.localPosition == doorClosed,
                        "Lobby backdrop reuse retained an open door or old identity.");
                }
                endCase("Stationary world root, explicit ambient motion/emission, owned cleanup and (for lobby) idempotent bounded door motion plus closed-state reuse checked.");
            }
            finally { LunaSpawn.CancelRound(round); }
            yield return retireFixture(round);
        }
    }
    private IEnumerator projectileContracts()
    {
        yield return ensureFixtureLobby();
        float originalTime = Time.timeScale;
        try
        {
            Time.timeScale = 4f;
            foreach (LunaEntityCatalog.Entry entry in Resources.Load<LunaEntityCatalog>("Luna/EntityCatalog").Entries.OrderBy(value => value.Address))
            {
                Type type = catalogType(entry);
                if (type == null || !typeof(ProjectileLogic).IsAssignableFrom(type) || !includes("projectiles", entry.Prefab.name))
                {
                    continue;
                }

                beginCase("projectiles", entry.Prefab.name);
                int round = newFixtureRound();
                try
                {
                    UnitLogic shooter = null;
                    UnitLogic target = null;
                    yield return showFixture<UnitLogic>(PassivePrefab, controlledData(PassivePrefab, new Vector3(-2f, 0f), round, EUnitSide.Allied), value => shooter = value);
                    yield return showFixture<UnitLogic>(PassivePrefab, controlledData(PassivePrefab, new Vector3(2f, 0f), round, EUnitSide.Enemy), value => target = value);
                    holdAutomaticActions(shooter);
                    holdAutomaticActions(target);
                    noDefence(target);
                    float hp = target.stat.Hp;
                    ProjectileData data = ProjectileData.Create(entry.Prefab, shooter.ID, target.ID, shooter.ProjecttileArrivalLocation.transform.position, 123f, roundID: round);
                    int shotID = data.ID;
                    LunaSpawn.Show<ProjectileLogic>(entry.Prefab, data);
                    yield return until(() => LunaSpawn.PendingCount == 0 && LunaSpawn.FindOrNull<ProjectileLogic>(shotID) == null, "Projectile impact and retirement", 15f);
                    require(Mathf.Abs(hp - target.stat.Hp - 123f) < 0.1f, "Projectile did not deliver its immutable damage snapshot exactly once.");
                    yield return new WaitForSeconds(0.4f);
                    require(Mathf.Abs(hp - target.stat.Hp - 123f) < 0.1f, "Retired projectile hit twice.");
                    int retiredTargetID = target.ID;
                    ProjectileData orphan = ProjectileData.Create(entry.Prefab, shooter.ID, target.ID, new Vector3(-7f, 2f), 777f, roundID: round);
                    int orphanID = orphan.ID;
                    LunaSpawn.Show<ProjectileLogic>(entry.Prefab, orphan);
                    target.SafeHide();
                    yield return null;
                    yield return showFixture<UnitLogic>(PassivePrefab, controlledData(PassivePrefab, new Vector3(2f, 0f), round, EUnitSide.Enemy), value => target = value);
                    holdAutomaticActions(target);
                    noDefence(target);
                    float freshHp = target.stat.Hp;
                    require(target.ID != retiredTargetID, "Projectile fixture reused a spawn identity.");
                    yield return until(() => LunaSpawn.PendingCount == 0 && LunaSpawn.FindOrNull<ProjectileLogic>(orphanID) == null, "Projectile invalid target retirement", 15f);
                    require(Mathf.Abs(target.stat.Hp - freshHp) < 0.01f, "Old projectile damaged a reused target object under a new ID.");
                    endCase("Actual prefab hit exactly once; stale target identity could not hit its replacement life.");
                }
                finally { LunaSpawn.CancelRound(round); }
                yield return retireFixture(round);
            }
        }
        finally { Time.timeScale = originalTime; }
    }
    private IEnumerator combinationContracts()
    {
        yield return ensureFixtureLobby();
        float originalTime = Time.timeScale;
        string[][] parties = { new[] { "Lene", "Alice", "Tira" }, new[] { "Ria", "Lena", "Pochi" }, new[] { "Roen", "Rose", "Dren" } };
        try
        {
            Time.timeScale = 4f;
            foreach (string[] party in parties)
            {
                string label = string.Join("+", party) + "-vs-mixed-enemies";
                if (!includes("combos", label))
                {
                    continue;
                }

                beginCase("combos", label);
                int round = newFixtureRound();
                var actors = new List<UnitLogic>();
                try
                {
                    foreach (string name in party)
                    {
                        GameObject prefab = Resources.Load<GameObject>("Prefabs/01Heroes/" + name);
                        HeroData data = HeroData.CreateFrom(prefab.GetComponent<UnitView>(), new Vector3(-1f, 0f, actors.Count * 0.001f));
                        data.RoundID = round;
                        data.Rank = EUltState.ULT2;
                        data.Side = EUnitSide.Allied;
                        data.HealthMultiplier = 10f;
                        data.InitialMode = EUnitSpawnMode.Staged;
                        yield return showFixture<HeroUnitLogic>(prefab, data, value => actors.Add(value));
                    }
                    foreach (string name in new[] { "SkeletonSword", "SkeletonArcher", "PoisonSlime" })
                    {
                        GameObject prefab = Resources.Load<GameObject>("Prefabs/04Monsters/" + name);
                        UnitData data = controlledData(prefab, new Vector3(1f, 0f, actors.Count * 0.001f), round, EUnitSide.Enemy);
                        data.HealthMultiplier = 10f;
                        yield return showFixture<UnitLogic>(prefab, data, value => actors.Add(value));
                    }
                    Dictionary<int, float> initial = actors.ToDictionary(value => value.ID, value => value.stat.Hp);
                    foreach (UnitLogic actor in actors)
                    {
                        actor.Data.InitialMode = EUnitSpawnMode.Battle;
                        actor.unitState.bIsLobbyMove = false;
                        actor.stat.Mp = 100f;
                    }
                    float begin = Time.time;
                    float measuredDamage = 0f;
                    while (Time.time - begin < 8f)
                    {
                        foreach (UnitLogic actor in UnitLogic.ActiveUnits.Where(value => value.Data != null && value.Data.RoundID == round))
                        {
                            requireFiniteActor(actor);
                        }

                        measuredDamage = initial.Sum(pair => pair.Value - ((((UnitLogic.FindOrNull(pair.Key)?.stat.Hp) is { } coalescedValue1) ? (float)coalescedValue1 : (float)(0f))));
                        yield return null;
                    }
                    require(measuredDamage > 0.1f, "Concurrent native combat produced no actual damage/death.");
                    mCurrent.observations.Add("Named party only; net measured damage=" + measuredDamage + "; native units including summons=" +
                        UnitLogic.ActiveUnits.Count(value => value.Data != null && value.Data.RoundID == round));
                    checkOwnership();
                    endCase("Three real heroes and three enemy types fought through their native FSMs; measured damage, bounds and ownership checked.");
                }
                finally { LunaSpawn.CancelRound(round); }
                yield return retireFixture(round);
            }
        }
        finally { Time.timeScale = originalTime; }
    }
    private IEnumerator loadDungeonFixture(string key)
    {
        yield return ensureFixtureLobby();
        GameObject prefab = Resources.Load<GameObject>("Prefabs/11Dungeons/" + key);
        require(prefab != null, "Dungeon fixture asset is missing: " + key);
        LunaSession.Current.selectDungeon = prefab;
        LunaSession.Current.SelectDungeonString = key;
        LunaScenes.Load("Dungeon");
        yield return until(() => LunaScenes.CurrentScene == "Dungeon" && !LunaScenes.IsTransitioning && LunaScenes.CurrentGame != null && LunaScenes.CurrentGame.StageKey == key, "Native dungeon entry: " + key);
        yield return until(() => LunaScenes.CurrentGame.FailureMessage != null || (LunaScenes.CurrentGame.Player != null && !LunaScenes.CurrentGame.IsStageStopped), "Dungeon combat intro");
        require(LunaScenes.CurrentGame.FailureMessage == null, "Dungeon failed: " + LunaScenes.CurrentGame.FailureMessage);
        holdRoundActors(LunaScenes.CurrentGame);
    }
    private static void holdRoundActors(LunaGame game)
    {
        foreach (UnitLogic actor in UnitLogic.ActiveUnits.Where(value => value.Data != null && value.Data.RoundID == game.RoundID).ToArray())
        {
            holdAutomaticActions(actor);
            if (actor.UnitSide == EUnitSide.Allied)
            {
                actor.Invincible(0f);
            }
        }
    }
    private IEnumerator completeEndlessFloor(EndlessDungeon game)
    {
        int previous = game.dungeonLevel;
        foreach (UnitLogic enemy in UnitLogic.ActiveUnits.Where(value => value.Data != null && value.Data.RoundID == game.RoundID && value.UnitSide == EUnitSide.Enemy).ToArray())
        {
            enemy.stat.Hp = 0f;
        }

        yield return until(() => game.dungeonLevel == previous + 1 && game.PhaseName == "Combat" && !game.IsStageStopped && game.PendingSpawnCount == 0,
            "Actual endless floor transition", 30f);
        holdRoundActors(game);
        foreach (UnitLogic unit in UnitLogic.ActiveUnits.Where(value => value.Data != null && value.Data.RoundID == game.RoundID))
        {
            requireFiniteActor(unit);
        }
    }
    private IEnumerator dungeonContracts()
    {
        float originalTime = Time.timeScale;
        try
        {
            Time.timeScale = 4f;
            foreach (GameObject prefab in Resources.LoadAll<GameObject>("Prefabs/11Dungeons").Where(value => value.GetComponent<LunaStageDefinition>() != null).OrderBy(value => value.name))
            {
                if (!includes("dungeons", prefab.name))
                {
                    continue;
                }

                beginCase("dungeons", prefab.name);
                yield return loadDungeonFixture(prefab.name);
                LunaGame game = LunaScenes.CurrentGame;
                int oldRound = game.RoundID;
                if (game is EndlessDungeon endless)
                {
                    yield return completeEndlessFloor(endless);
                    require(endless.dungeonLevel == 1, "Endless transition did not commit exactly one completed floor.");
                    game.Player.stat.Hp = 0f;
                }
                else
                {
                    foreach (UnitLogic enemy in UnitLogic.ActiveUnits.Where(value => value.Data != null && value.Data.RoundID == oldRound && value.UnitSide == EUnitSide.Enemy).ToArray())
                    {
                        enemy.stat.Hp = 0f;
                    }
                }
                yield return until(() => active<UIResult>() != null && game.IsStageStopped, "Normal dungeon result", 20f);
                require(game.IsStageWon == (game is BossDungeon), "Dungeon result outcome differs from actual boss defeat/player defeat.");
                require(!active<UIResult>().transform.Find("ImagePlate/NextStage").gameObject.activeSelf, "Dungeon result incorrectly exposes campaign next-floor navigation.");
                require(!game.IsPlayerRespawnPending, "Completed dungeon retained a player respawn.");
                active<UIResult>().ReStage();
                yield return until(() => LunaScenes.CurrentGame != null && LunaScenes.CurrentGame.RoundID != oldRound &&
                    LunaScenes.CurrentScene == "Dungeon" && !LunaScenes.IsTransitioning, "Normal dungeon retry navigation");
                yield return until(() => LunaScenes.CurrentGame.Player != null && !LunaScenes.CurrentGame.IsStageStopped, "Retried dungeon combat");
                LunaGame retry = LunaScenes.CurrentGame;
                require(retry.StageKey == prefab.name, "Retry selected a different dungeon.");
                require(!entities().Any(value => value.SpawnData.RoundID == oldRound), "Retry retained the completed round's entities.");
                holdRoundActors(retry);
                retry.Player.stat.Hp = 0f;
                yield return until(() => active<UIResult>() != null && retry.IsStageStopped, "Dungeon player defeat result", 20f);
                require(!retry.IsStageWon && !retry.IsPlayerRespawnPending, "Dungeon player defeat incorrectly entered campaign resurrection.");
                active<UIResult>().ReleaseBt();
                yield return until(() => LunaScenes.CurrentScene == "Lobby" && !LunaScenes.IsTransitioning && LunaScenes.CurrentGame == null, "Dungeon result return to lobby");
                checkOwnership();
                endCase("Actual intro, boss/floor completion, result, same-dungeon retry, player defeat and return navigation checked.");
            }
        }
        finally { Time.timeScale = originalTime; }
    }
    private static Dictionary<int, int> itemCounts() => LunaDataTable.Instance.itemTable.ToDictionary(pair => pair.Key, pair => pair.Value.itemCount);
    private static int inventoryDelta(Dictionary<int, int> before) => LunaDataTable.Instance.itemTable.Sum(pair =>
        {
            int value;
            return pair.Value.itemCount - (before.TryGetValue(pair.Key, out value) ? value : 0);
        });
    private IEnumerator rewardContracts()
    {
        float originalTime = Time.timeScale;
        UnityEngine.Random.State random = UnityEngine.Random.state;
        try
        {
            Time.timeScale = 4f;
            if (includes("rewards", "native-loot-prefab-identity"))
            {
                yield return lootIdentityContract();
            }

            if (includes("rewards", "campaign-victory-fast-leave"))
            {
                beginCase("rewards", "campaign-victory-fast-leave");
                yield return loadStage("Stage01-01");
                var game = (BasicDungeon)LunaScenes.CurrentGame;
                holdRoundActors(game);
                PlayerData player = LunaDataTable.Instance.playerData;
                int goldBefore = player.Gold;
                Dictionary<int, int> itemsBefore = itemCounts();
                UnitLogic.From(game.gameEnemyTower).stat.Hp = 0f;
                yield return until(() => game.IsStageWon && game.IsStageStopped && game.PendingLootCount > 0, "Victory creates owned reward records");
                int earned = game.PendingLootCount;
                int rewardBefore = player.RewardGold;
                require(earned >= 1, "Stage gold was not registered before asynchronous visuals.");
                LunaScenes.Load("Lobby");
                yield return until(() => LunaScenes.CurrentScene == "Lobby" && !LunaScenes.IsTransitioning, "Immediate victory exit");
                int goldAfter = player.Gold;
                int delta = goldAfter - goldBefore;
                LunaStageRow stage = game.Definition.Row;
                require(delta == stage.Gold + stage.FirstClearGold ||
                    (player.SkinType == PlayerData.ELunaSkin.Rich && delta == 2 * stage.Gold + stage.FirstClearGold),
                    "Fast exit lost or duplicated first-clear gold.");
                require(game.PendingLootCount == 0 && inventoryDelta(itemsBefore) == 0, "Victory exit did not settle its ledger or invented an unauthored first-stage item reward.");
                game.SettleLoot();
                yield return new WaitForSeconds(2f);
                require(player.Gold == goldAfter && game.PendingLootCount == 0, "Late pickup or repeated settlement granted victory twice.");
                mCurrent.observations.Add("registered=" + earned + "; goldDelta=" + delta + "; rewardCountBeforeExit=" + rewardBefore);
                endCase("Natural campaign victory registered coins before visual load; immediate exit settled once and late callbacks did not duplicate income.");
            }
            if (includes("rewards", "campaign-enemy-death"))
            {
                yield return monsterRewardContract();
            }

            if (includes("rewards", "endless-authored-and-controlled-payout"))
            {
                yield return endlessRewardContract();
            }
        }
        finally { Time.timeScale = originalTime; UnityEngine.Random.state = random; }
    }
    private IEnumerator lootIdentityContract()
    {
        beginCase("rewards", "native-loot-prefab-identity");
        yield return ensureFixtureLobby();
        int round = newFixtureRound();
        GameObject priorPlayer = LunaSession.Current.LunaPlayer;
        try
        {
            PlayerLogic player = null;
            GameObject prefab = LunaSession.Current.Players[0];
            yield return showFixture<PlayerLogic>(prefab, controlledData(prefab, Vector3.zero, round, EUnitSide.Allied), value => player = value);
            holdAutomaticActions(player);
            LunaSession.Current.LunaPlayer = player.gameObject;
            foreach (ItemData source in Resources.LoadAll<ItemData>("ScriptableObjects/Items").Where(value => value.cunnectPrefab != null).OrderBy(value => value.itemNumber))
            {
                ItemData runtime;
                if (!LunaDataTable.Instance.itemTable.TryGetValue(source.itemNumber, out runtime))
                {
                    continue;
                }

                string original = JsonUtility.ToJson(source);
                int before = runtime.itemCount;
                LootData data = LootData.Create(source.itemNumber, 2, new Vector3(0.2f, 0f), roundID: round);
                int id = data.ID;
                LunaSpawn.Show<DropItemLogic>(source.cunnectPrefab, data);
                yield return until(() => runtime.itemCount == before + 2 && LunaSpawn.FindOrNull<DropItemLogic>(id) == null, "Actual item pickup " + source.itemNumber, 12f);
                require(JsonUtility.ToJson(source) == original, "Item pickup mutated its source asset.");
                mCurrent.observations.Add("ItemId " + source.itemNumber + " -> " + source.cunnectPrefab.name + ": +2 exactly.");
            }
            endCase("Each real item prefab collected the pre-Show item identity/count; source ItemData assets stayed unchanged.");
        }
        finally { LunaSession.Current.LunaPlayer = priorPlayer; LunaSpawn.CancelRound(round); }
        yield return retireFixture(round);
    }
    private IEnumerator monsterRewardContract()
    {
        beginCase("rewards", "campaign-enemy-death");
        yield return loadStage("Stage01-01");
        LunaGame game = LunaScenes.CurrentGame;
        holdRoundActors(game);
        LunaStageRewardRow row = LunaStageTables.GetRewards(game.Definition.Row.ID, "Monster").Single();
        ItemData item = Resources.Load<ItemData>(row.Item);
        int before = LunaDataTable.Instance.itemTable[item.itemNumber].itemCount;
        UnitLogic enemy = null;
        game.SpawnUnit(Resources.Load<GameObject>("Prefabs/04Monsters/SkeletonSword"), Vector3.zero, shown: value => enemy = value);
        yield return until(() => enemy != null, "Reward-bearing enemy spawn");
        holdAutomaticActions(enemy);
        int seed = 0;
        for (; seed < 100000; seed++)
        {
            UnityEngine.Random.InitState(seed);
            if (Defined.CanProbability(row.Probability * 100f))
            {
                break;
            }
        }
        require(seed < 100000, "No deterministic success roll found for the authored monster probability.");
        UnityEngine.Random.InitState(seed);
        enemy.stat.Hp = 0f;
        yield return until(() => game.PendingLootCount > 0 || LunaDataTable.Instance.itemTable[item.itemNumber].itemCount > before, "Completed native enemy death reward", 12f);
        game.SettleLoot();
        require(LunaDataTable.Instance.itemTable[item.itemNumber].itemCount == before + 1, "One eligible enemy death did not grant exactly one authored monster reward.");
        game.SettleLoot();
        yield return new WaitForSeconds(2f);
        require(LunaDataTable.Instance.itemTable[item.itemNumber].itemCount == before + 1, "Death/pickup completion duplicated its monster reward.");
        mCurrent.observations.Add("Seed=" + seed + "; item=" + item.itemNumber + "; configured probability=" + row.Probability);
        endCase("A real completed enemy death used the authored probability/table, with one grant across settlement and late visual pickup.");
        yield return ensureFixtureLobby();
    }
    private IEnumerator endlessRewardContract()
    {
        beginCase("rewards", "endless-authored-and-controlled-payout");
        const string KEY = "Dungeon04";
        LunaStageRow stage = LunaStageTables.Get(KEY);
        PlayerData profile = LunaDataTable.Instance.playerData;
        yield return loadDungeonFixture(KEY);
        var authored = (EndlessDungeon)LunaScenes.CurrentGame;
        Dictionary<int, int> authoredBefore = itemCounts();
        int startingGold = profile.Gold;
        authored.Player.stat.Hp = 0f;
        yield return until(() => active<UIResult>() != null, "Authored zero-floor Endless defeat", 20f);
        require(!authored.IsStageWon && authored.dungeonLevel == 0 && authored.PendingLootCount == 0 &&
            inventoryDelta(authoredBefore) == 0 && profile.Gold == startingGold, "Zero completed floors invented loot.");
        yield return ensureFixtureLobby();
        yield return loadDungeonFixture(KEY);
        var run = (EndlessDungeon)LunaScenes.CurrentGame;
        Time.timeScale = 4f;
        List<LunaStageRewardRow> rewards = LunaStageTables.GetRewards(stage.ID, "EndlessBoss");
        require(rewards.Count == 1 && rewards[0].Probability == 1f, "Endless milestone needs its guaranteed authored reward.");
        int item = Resources.Load<ItemData>(rewards[0].Item).itemNumber;
        int stonesBefore = profile.StarStone;
        Dictionary<int, int> inventoryBefore = itemCounts();
        for (int floor = 0; floor < 5; floor++)
        {
            yield return completeEndlessFloor(run);
        }

        run.Player.stat.Hp = 0f;
        yield return until(() => active<UIResult>() != null, "Five completed floors payout", 20f);
        require(run.dungeonLevel == 5 && !run.IsStageWon && profile.BestEndlessFloor(KEY) == 5, "Best floor or result did not reflect completed encounters.");
        require(profile.Gold - startingGold == 5 * stage.Gold + stage.FirstClearGold &&
            profile.StarStone - stonesBefore == stage.FirstClearStones &&
            LunaDataTable.Instance.itemTable[item].itemCount - inventoryBefore[item] == 1, "Floor and milestone payout was wrong.");
        int settledGold = profile.Gold;
        run.SettleLoot();
        yield return ensureFixtureLobby();
        require(profile.Gold == settledGold && inventoryDelta(inventoryBefore) == 1, "Endless result paid twice.");
        require(LunaRuntimeData.Reload() && profile.BestEndlessFloor(KEY) == 5, "Endless best floor did not survive reload.");
        endCase("No reward at floor zero. Five actual floor transitions paid one milestone and bounded gold, then persisted the best floor.");
    }
}
#endif
