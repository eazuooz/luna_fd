#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class LunaNativeValidation
{
    private static void protectHudRound(BasicDungeon round)
    {
        require(round != null && round.Player != null && round.gameAllyTower != null && round.gameEnemyTower != null, "HUD fixture actor graph is incomplete.");
        round.Player.Invincible(0f);
        UnitLogic.From(round.gameAllyTower).Invincible(0f);
        UnitLogic.From(round.gameEnemyTower).Invincible(0f);
    }

    private IEnumerator hudContracts()
    {
        if (includes("lifecycle", "hud-round-ownership"))
        {
            beginCase("lifecycle", "hud-round-ownership");
            float previousScale = Time.timeScale;
            var pickups = new Dictionary<int, int>(LunaSession.Current.pickUpData);
            try
            {
                yield return loadStage("Stage01-01");
                var round = (BasicDungeon)LunaScenes.CurrentGame;
                protectHudRound(round);
                LunaBattleRoster roster = round.Roster;
                int index = Enumerable.Range(0, 6).First(value => roster.GetSlot(value).Prefab != null && roster.GetSlot(value).Definition.Price <= roster.MaxGold);
                LunaBattleRoster.Slot slot = roster.GetSlot(index);
                roster.Gold = roster.MaxGold;
                Time.timeScale = 8f;
                yield return until(() => roster.CanSummon(index), "Normal summon cooldown", 30f);
                Time.timeScale = 0f;
                yield return until(() => LunaSpawn.PendingCount == 0, "Pre-existing round requests settled");
                roster.Mana = 73;
                var player = (PlayerLogic)round.Player;
                int playerID = player.ID;
                PlayerAbilityController abilities = player.Abilities;
                Dictionary<string, float> abilityCooldowns = LunaDataTable.Instance.playerData.equippedSkill.Distinct().ToDictionary(key => key, key => abilities.Remaining(LunaDataTable.Instance.skiiTable[key]));
                int equipmentEntities = entities().Count(actor => actor.SpawnData.OwnerID == playerID);
                LunaSession.Current.pickUpData.Clear();
                int item = LunaDataTable.Instance.itemTable.Keys.First();
                LunaSession.Current.pickUpData.Add(item, 3);
                require(roster.TrySummon(index), "Ready round-owned summon was rejected.");
                require(slot.IsPending && roster.PendingCount == 1, "HUD fixture did not exercise an outstanding native summon.");
                // Keep a nonzero balance which visibly lowers unaffordable, non-live cards.
                roster.Gold = 1;
                int id = slot.EntityID;
                int gold = roster.Gold;
                int mana = roster.Mana;
                float cooldown = slot.Remaining;
                // Close both forms before the asynchronous shown callback can be dispatched.
                LunaUI.Close(EUI_TYPE.PLAYER);
                LunaUI.Close(EUI_TYPE.SKILL);
                yield return until(() => nativeUi(EUI_TYPE.PLAYER) == null && nativeUi(EUI_TYPE.SKILL) == null, "HUD pair closed");
                yield return until(() => !slot.IsPending, "Summon completed while HUD was closed");
                require(slot.LiveUnit != null && slot.EntityID == id && slot.LiveUnit.Data.RoundID == round.RoundID,
                    "Closing the HUD canceled or orphaned the native summon.");
                require(roster.SlotsReadOnly.Any(value => value.Definition != null && value.Definition.Price > gold && value.LiveUnit == null),
                    "HUD position fixture has no unaffordable, non-live card.");
                Vector3[] cardPositions = null;
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    yield return openNativeUi(EUI_TYPE.PLAYER);
                    yield return openNativeUi(EUI_TYPE.SKILL);
                    var hud = (UIPlayer)nativeUi(EUI_TYPE.PLAYER);
                    require(ReferenceEquals(round.Roster, roster), "HUD reopen replaced the round roster.");
                    require(roster.Gold == gold && roster.Mana == mana && hud.Money == gold && hud.Mana == mana,
                        "HUD reopen changed round-owned currency.");
                    require(slot.EntityID == id && slot.Remaining == cooldown && !slot.IsPending && roster.PendingCount == 0,
                        "HUD reopen reset summon identity, cooldown or pending accounting.");
                    require(hud.SummonCards.Count == 6 && ReferenceEquals(hud.SummonCards[index].Slot, slot), "HUD cards do not observe their existing round slots.");
                    hud.ButtonDisableChecker();
                    Vector3[] positions = hud.SummonCards.Select(card => card.button.transform.localPosition).ToArray();
                    if (cycle == 0)
                    {
                        cardPositions = positions;
                    }
                    else
                    {
                        for (int card = 0; card < positions.Length; card++)
                        {
                            require((positions[card] - cardPositions[card]).sqrMagnitude < 0.000001f,
                                                    "Frozen HUD card changed position on reopen: slot " + card + ", " + cardPositions[card] + " -> " + positions[card]);
                        }
                    }

                    require(round.Player.ID == playerID && ReferenceEquals(((PlayerLogic)round.Player).Abilities, abilities), "HUD reopen recreated the player ability controller.");
                    require(abilityCooldowns.All(pair => abilities.Remaining(LunaDataTable.Instance.skiiTable[pair.Key]) == pair.Value), "HUD reopen changed a player-owned ability cooldown.");
                    require(entities().Count(actor => actor.ID == id) == 1 && entities().Count(actor => actor.SpawnData.OwnerID == playerID) == equipmentEntities,
                        "HUD reopen duplicated a native summon or equipment entity.");
                    int count;
                    require(LunaSession.Current.pickUpData.Count == 1 && LunaSession.Current.pickUpData.TryGetValue(item, out count) && count == 3,
                        "HUD reopen discarded or modified pending round loot.");
                    checkOwnership();
                    if (cycle < 2)
                    {
                        yield return closeNativeUi(EUI_TYPE.PLAYER);
                        yield return closeNativeUi(EUI_TYPE.SKILL);
                    }
                }
                endCase("A pending native summon survived closed forms; a baseline open and two reopens preserved six card positions, the same roster, exact frozen currencies/cooldown/loot, native IDs and player abilities.");
            }
            finally
            {
                Time.timeScale = previousScale;
                LunaSession.Current.pickUpData.Clear();
                foreach (KeyValuePair<int, int> pair in pickups)
                {
                    LunaSession.Current.pickUpData.Add(pair.Key, pair.Value);
                }
            }
        }

        if (includes("lifecycle", "skill-hud-rebinds-after-player-death"))
        {
            beginCase("lifecycle", "skill-hud-rebinds-after-player-death");
            float previousScale = Time.timeScale;
            PlayerData playerData = LunaDataTable.Instance.playerData;
            string[] savedSkills = playerData.equippedSkill.ToArray();
            PlayerData.ELunaSkin savedSkin = playerData.SkinType;
            try
            {
                playerData.SkinType = PlayerData.ELunaSkin.Basic;
                playerData.equippedSkill.Clear();
                playerData.equippedSkill.Add("Thunder");
                Time.timeScale = 1f;
                yield return loadStage("Stage01-01");
                var round = (BasicDungeon)LunaScenes.CurrentGame;
                protectHudRound(round);
                holdRoundActors(round);
                var dying = (PlayerLogic)round.Player;
                int deadID = dying.ID;
                require(((UISkill)nativeUi(EUI_TYPE.SKILL)).BoundPlayerID == deadID,
                    "Initial skill HUD is not bound to the round player.");
                dying.stat.Hp = 0f;
                dying.BeginDeath();
                yield return until(() => round.IsPlayerRespawnPending, "Actual player death scheduled round respawn", 15f);
                Time.timeScale = 0f;
                yield return closeNativeUi(EUI_TYPE.SKILL);
                yield return openNativeUi(EUI_TYPE.SKILL);
                var skill = (UISkill)nativeUi(EUI_TYPE.SKILL);
                require(skill.BoundPlayerID == 0 && !skill.transform.Find("Skill_Button_0").gameObject.activeSelf,
                    "Skill HUD reopened during death with stale player bindings or an actionable button.");
                playerData.equippedSkill.Clear();
                playerData.equippedSkill.Add("FireBall");
                Time.timeScale = 8f;
                yield return until(() => round.Player != null && round.Player.ID != deadID && !round.IsPlayerRespawnPending &&
                    skill.BoundPlayerID == round.Player.ID, "Skill HUD rebound to the native respawn", 30f);
                var revived = (PlayerLogic)round.Player;
                revived.Invincible(0f);
                require(revived.Abilities != null && revived.Abilities.Loadout.Skills.Count == 1 &&
                    revived.Abilities.Loadout.Skills[0].name == "FireBall", "Respawn did not capture the changed player loadout.");
                PlayerSkillSnapshot snapshot = revived.Abilities.Loadout.Skills[0];
                Button button = skill.transform.Find("Skill_Button_0").GetComponent<Button>();
                require(button.gameObject.activeSelf && button.transform.Find("Skill_Button_Image").GetComponent<Image>().sprite == snapshot.skillImage &&
                    !skill.transform.Find("Skill_Button_1").gameObject.activeSelf && !skill.transform.Find("Skill_Button_2").gameObject.activeSelf,
                    "Rebound skill HUD retained obsolete icons or extra skill slots.");
                yield return until(() => revived.Abilities.Ready(snapshot), "Rebound skill's normal cooldown", 30f);
                Time.timeScale = 0f;
                round.Roster.Mana = round.Roster.MaxMana;
                int before = round.Roster.Mana;
                require(snapshot.mana > 0 && before >= snapshot.mana, "Rebind skill payment fixture is not affordable.");
                button.onClick.Invoke();
                button.onClick.Invoke();
                require(round.Roster.Mana == before - snapshot.mana && revived.Abilities.Remaining(snapshot) == snapshot.coolTime,
                    "Rebound button failed its new skill or charged multiple times during one cooldown.");
                require(!skill.transform.Find("mask").gameObject.activeSelf && !skill.TrySubmitThunderTarget(Vector3.zero),
                    "Rebound FireBall button retained the dead player's Thunder targeting callback.");
                checkOwnership();
                endCase("The real Basic player died; a skill HUD opened while dead stayed inert, then rebound to the new native ID and changed loadout, showed its exact snapshot icon, and charged once for repeated button requests.");
            }
            finally
            {
                LunaUI.Close(EUI_TYPE.SKILL);
                Time.timeScale = previousScale;
                playerData.SkinType = savedSkin;
                playerData.equippedSkill.Clear();
                playerData.equippedSkill.AddRange(savedSkills);
            }
        }

        if (includes("lifecycle", "targeting-close-cancels-without-payment"))
        {
            beginCase("lifecycle", "targeting-close-cancels-without-payment");
            float previousScale = Time.timeScale;
            List<string> equipped = LunaDataTable.Instance.playerData.equippedSkill;
            string[] savedSkills = equipped.ToArray();
            try
            {
                equipped[0] = "Thunder";
                yield return loadStage("Stage01-01");
                var round = (BasicDungeon)LunaScenes.CurrentGame;
                protectHudRound(round);
                var player = (PlayerLogic)round.Player;
                SkillData thunder = LunaDataTable.Instance.skiiTable["Thunder"];
                Time.timeScale = 8f;
                yield return until(() => player.Abilities.Ready(thunder), "Real Thunder cooldown", 30f);
                Time.timeScale = 1.25f;
                round.Roster.Mana = 100;
                var skill = (UISkill)nativeUi(EUI_TYPE.SKILL);
                require(skill != null, "Real skill HUD is missing.");
                skill.transform.Find("Skill_Button_0").GetComponent<Button>().onClick.Invoke();
                require(Time.timeScale == 0.5f && skill.transform.Find("mask").gameObject.activeSelf, "Real Thunder button did not enter targeting mode.");
                require(round.Roster.Mana == 100, "Targeting charged mana before a target was accepted.");
                LunaUI.Close(EUI_TYPE.SKILL);
                require(Time.timeScale == 1.25f, "Closing the target form did not restore the previous time scale.");
                require(round.Roster.Mana == 100 && player.Abilities.Ready(thunder), "Canceled targeting spent mana or started an ability cooldown.");
                require(!skill.TrySubmitThunderTarget(Vector3.zero), "Closed skill form retained a live target request.");
                Time.timeScale = 0f;
                yield return openNativeUi(EUI_TYPE.SKILL);
                require(!nativeUi(EUI_TYPE.SKILL).transform.Find("mask").gameObject.activeSelf, "Reopened skill form retained its targeting overlay.");
                checkOwnership();
                endCase("The actual Thunder button entered targeting after its real cooldown; closing the native form restored time scale and canceled without mana or cooldown payment.");
            }
            finally
            {
                LunaUI.Close(EUI_TYPE.SKILL);
                Time.timeScale = previousScale;
                equipped.Clear();
                equipped.AddRange(savedSkills);
            }
        }
    }
}
#endif
