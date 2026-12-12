#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Linq;
using GameFramework.Event;
using Luna.Gameplay;
using UnityEngine;
using UnityGameFramework.Runtime;

public sealed partial class LunaNativeValidation
{
    private IEnumerator skinContracts()
    {
        yield return ensureFixtureLobby();
        PlayerData playerData = LunaDataTable.Instance.playerData;
        PlayerData.ELunaSkin oldSkin = playerData.SkinType;
        float oldTimeScale = Time.timeScale;
        try
        {
            Time.timeScale = 4f;
            foreach (PlayerData.ELunaSkin skin in Enum.GetValues(typeof(PlayerData.ELunaSkin)))
            {
                if (!includes("skins", skin.ToString()))
                {
                    continue;
                }

                beginCase("skins", skin.ToString());
                int round = newFixtureRound();
                int deaths = 0;
                int expectedPlayer = 0;
                EventComponent events = GameEntry.GetComponentOrNull<EventComponent>();
                PlayerLogic observedPlayer = null;
                Spine.AnimationState.TrackEntryDelegate completedTrace = null;
                EventHandler<GameEventArgs> onDeath = (sender, args) =>
                {
                    var death = (PlayerDiedEventArgs)args;
                    if (death.RoundID != round)
                    {
                        return;
                    }

                    require(death.EntityID == expectedPlayer, "Skin death event contained the wrong native spawn identity.");
                    deaths++;
                };
                events.Subscribe(PlayerDiedEventArgs.EVENT_ID, onDeath);
                try
                {
                    playerData.SkinType = skin;
                    GameObject prefab = LunaSession.Current.Players[(int)skin];
                    UnitView view = prefab.GetComponent<UnitView>();
                    float sourceHp = view.Definition.Hp;
                    UnitData data = UnitData.CreateFrom(view, Vector3.zero);
                    data.RoundID = round;
                    data.Level = 1;
                    data.Side = EUnitSide.Allied;
                    data.InitialMode = EUnitSpawnMode.Staged;
                    PlayerLogic player = null;
                    yield return showFixture<PlayerLogic>(prefab, data, actor => player = actor);
                    expectedPlayer = player.ID;
                    require(player.Abilities != null && player.Data.Definition != view.Definition, "Player did not initialize owned abilities/runtime data.");
                    FsmComponent fsms = GameEntry.GetComponentOrNull<FsmComponent>();
                    require(fsms.HasFsm<PlayerLogic>("LunaPlayer/" + player.ID) && !fsms.HasFsm<UnitLogic>(player.ID.ToString()), "Player did not replace the automatic unit FSM with its one native player FSM.");
                    float attackCoefficient = player.coefficient.AttackDamage;
                    float armourCoefficient = player.coefficient.Armour;
                    GameObject targetPrefab = Resources.Load<GameObject>("Prefabs/02Soldiers/PorongSword");
                    UnitData targetData = UnitData.CreateFrom(targetPrefab.GetComponent<UnitView>(), Vector3.right);
                    targetData.RoundID = round;
                    targetData.Side = EUnitSide.Enemy;
                    targetData.InitialMode = EUnitSpawnMode.Staged;
                    targetData.HealthMultiplier = 1000f;
                    UnitLogic target = null;
                    yield return showFixture<UnitLogic>(targetPrefab, targetData, actor => target = actor);
                    holdAutomaticActions(target);
                    target.stat.AttackDamage = target.stat.Armour = 0f;
                    UnitLogic splashTarget = null;
                    float splashHp = 0f;
                    if (skin == PlayerData.ELunaSkin.SkullAx)
                    {
                        UnitData splashData = UnitData.CreateFrom(targetPrefab.GetComponent<UnitView>(), player.transform.position + Vector3.right * (player.stat.AttackRange + 1.2f));
                        splashData.RoundID = round;
                        splashData.Side = EUnitSide.Enemy;
                        splashData.InitialMode = EUnitSpawnMode.Staged;
                        splashData.HealthMultiplier = 1000f;
                        yield return showFixture<UnitLogic>(targetPrefab, splashData, actor => splashTarget = actor);
                        holdAutomaticActions(splashTarget);
                        splashTarget.stat.AttackDamage = splashTarget.stat.Armour = splashTarget.stat.SkillResistance = 0f;
                        splashHp = splashTarget.stat.Hp;
                    }
                    holdAutomaticActions(player);
                    player.Data.TargetID = target.ID;
                    player.unitState.bIsActionDelay = false;
                    float hp = target.stat.Hp;
                    yield return until(() => target.stat.Hp < hp, "Skin native FSM attack: " + skin, 8f);
                    if (splashTarget != null)
                    {
                        require(Mathf.Abs(splashHp - splashTarget.stat.Hp - player.View.GetFloat("attackDamage", 200f)) <= 1f, "Skull's ordinary attack did not also deliver its authored splash to a separate target.");
                    }

                    player.unitState.bIsActionDelay = true;
                    player.stat.AttackDelayTime = -1000f;
                    require(finite(player.stat.Hp) && finite(player.stat.Mp) && finite(player.stat.Stamina), "Skin has non-finite combat values.");
                    int petID = 0;
                    if (player is DragonPlayerLogic dragon)
                    {
                        yield return until(() => dragon.DragonPet != null, "Dragon native pet show");
                        UnitLogic pet = dragon.DragonPet;
                        petID = pet.ID;
                        require(pet.Data.OwnerID == player.ID && pet.Data.RoundID == round && pet.transform.parent == player.transform, "Dragon pet lost typed owner/round/parent binding.");
                        require(UnitLogic.ActiveUnits.Count(actor => actor.Data.OwnerID == player.ID && actor is DragonPetLogic) == 1, "Dragon skin has duplicate or missing native pets.");
                        require(finite(pet.stat.Mp) && finite(pet.stat.Stamina), "Zero-stamina pet has non-finite resource values.");
                    }
                    player.transform.localScale = prefab.transform.localScale * 1.5f;
                    int firstID = player.ID;
                    observedPlayer = player;
                    completedTrace = entry =>
                    {
                        if (entry.Animation.Name == "idle" || mCurrent.observations.Count >= 64)
                        {
                            return;
                        }

                        Spine.TrackEntry activeTrack = player.Animation.AnimationState.GetCurrent(0);
                        mCurrent.observations.Add("Complete=" + entry.Animation.Name + ", current=" + activeTrack?.Animation.Name + ", sameTrack=" + ReferenceEquals(entry, activeTrack) + ", FSM=" + player.CurrentStateName + ", HP=" + (player.Data != null ? player.stat.Hp.ToString() : "hidden"));
                    };
                    player.Animation.AnimationState.Complete += completedTrace;
                    mCurrent.observations.Add("Before death: animation=" + player.Animation.AnimationState.GetCurrent(0)?.Animation.Name + ", FSM=" + player.CurrentStateName);
                    player.stat.Hp = 0f;
                    player.BeginDeath();
                    mCurrent.observations.Add("After BeginDeath: animation=" + player.Animation.AnimationState.GetCurrent(0)?.Animation.Name);
                    if (petID != 0)
                    {
                        require(LunaSpawn.FindOrNull<UnitLogic>(petID) == null, "Dragon pet continued living after owner death-start.");
                    }

                    float deathStarted = Time.realtimeSinceStartup;
                    yield return until(() =>
                    {
                        if (deaths == 1 && LunaSpawn.FindOrNull<PlayerLogic>(firstID) == null)
                        {
                            return true;
                        }

                        if (Time.realtimeSinceStartup - deathStarted > 9f)
                        {
                            Spine.TrackEntry track = player.Animation.AnimationState.GetCurrent(0);
                            throw new InvalidOperationException("Skin death stalled: events=" + deaths + ", resolves=" + (LunaSpawn.FindOrNull<PlayerLogic>(firstID) != null) + ", available=" + player.IsAvailable + ", hiding=" + player.IsHiding + ", HP=" + (player.Data != null ? player.stat.Hp.ToString() : "null") + ", mode=" + player.Data?.InitialMode + ", FSM=" + player.CurrentStateName + ", animation=" + track?.Animation.Name + ", trackTime=" + track?.TrackTime);
                        }
                        return false;
                    }, "Skin death notification and native retirement", 10f);
                    yield return until(() => !UnitLogic.ActiveUnits.Any(actor => actor.Data.OwnerID == firstID) && LunaSpawn.PendingCount == 0, "Skin-owned summon cleanup");
                    yield return null;
                    UnitData next = UnitData.CreateFrom(view, Vector3.zero);
                    next.RoundID = round;
                    next.Level = 1;
                    next.Side = EUnitSide.Allied;
                    next.InitialMode = EUnitSpawnMode.Staged;
                    PlayerLogic reused = null;
                    yield return showFixture<PlayerLogic>(prefab, next, actor => reused = actor);
                    require(reused.ID != firstID && reused.Abilities != null && !reused.unitState.bIsDeath && reused.stat.Hp > 0f, "Skin reuse retained dead identity or lost its controller.");
                    require(Vector3.Distance(reused.transform.localScale, prefab.transform.localScale) < 0.001f, "Skin reuse retained modified local scale.");
                    require(Mathf.Abs(reused.coefficient.AttackDamage - attackCoefficient) < 0.001f && Mathf.Abs(reused.coefficient.Armour - armourCoefficient) < 0.001f, "Skin/equipment coefficients stacked across native hide/show.");
                    if (reused is DragonPlayerLogic reusedDragon)
                    {
                        yield return until(() => reusedDragon.DragonPet != null, "Dragon pet recreated for new owner ID");
                        require(reusedDragon.DragonPet.ID != petID && reusedDragon.DragonPet.Data.OwnerID == reused.ID, "Reused dragon retained the previous pet identity.");
                    }
                    require(view.Definition.Hp == sourceHp && deaths == 1, "Skin changed its authored source data or emitted duplicate death events.");
                    mCurrent.observations.Add("First ID=" + firstID + ", reused ID=" + reused.ID + ", target damage=" + (hp - target.stat.Hp) + ", death events=" + deaths + ", armour coefficient=" + reused.coefficient.Armour);
                }
                finally
                {
                    if (observedPlayer != null && completedTrace != null)
                    {
                        observedPlayer.Animation.AnimationState.Complete -= completedTrace;
                    }

                    events.Unsubscribe(PlayerDiedEventArgs.EVENT_ID, onDeath);
                    LunaSpawn.CancelRound(round);
                }
                yield return retireFixture(round);
                endCase("Actual player FSM attack, finite resources, one death event, owned child cleanup, typed fresh-ID reuse and stat/scale reset.");
            }
        }
        finally { playerData.SkinType = oldSkin; Time.timeScale = oldTimeScale; }
    }
}
#endif
