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
    private static readonly string[] PLAYER_SKILL_NAMES = { "FireBall", "Blizzard", "Healing", "Thunder", "GoldyBlessing", "LoneBleesing", "WaterDropBarrier", "Dwarf", "AngerArmy", "DemiGod", "SerenBlessing", "BeleifWave", "KingSlime", "SkeletonArcher" };

    private IEnumerator playerSkillContracts()
    {
        yield return nativeSkillDataContracts();
        PlayerData playerData = LunaDataTable.Instance.playerData;
        List<string> oldSkills = playerData.equippedSkill.ToList();
        PlayerData.ELunaSkin oldSkin = playerData.SkinType;
        float oldScale = Time.timeScale;
        try
        {
            Time.timeScale = 8f;
            playerData.SkinType = PlayerData.ELunaSkin.Basic;
            foreach (string name in PLAYER_SKILL_NAMES)
            {
                if (!includes("skills", name))
                {
                    continue;
                }

                beginCase("skills", name);
                playerData.equippedSkill = new[] { name }.Concat(new[] { "FireBall", "Healing", "Thunder" }.Where(key => key != name).Take(2)).ToList();
                yield return loadStage("Stage01-01");
                // Each actual round intentionally starts at its own 1.5x speed.
                // Apply the diagnostic acceleration after that normal intro completes.
                Time.timeScale = 8f;
                LunaGame round = LunaScenes.CurrentGame;
                var player = (PlayerLogic)round.Player;
                PlayerAbilityController ability = player.Abilities;
                SkillData skill = LunaDataTable.Instance.skiiTable[name];
                UIPlayer hud = active<UIPlayer>();
                UISkill ui = active<UISkill>();
                require(hud != null && ui != null && ability != null, "Player skill UI/owned controller was not initialized.");
                // Hold round wave/currency production, but allow the native actor clock to advance the real cooldown.
                round.IsStageStopped = true;
                foreach (UnitLogic actor in UnitLogic.ActiveUnits.Where(actor => actor.Data.RoundID == round.RoundID).ToArray())
                {
                    if (actor.hitPriority == EHitPriority.TOWER)
                    {
                        actor.Invincible(0f);
                    }
                    else if (actor.UnitSide == EUnitSide.Enemy)
                    {
                        actor.SafeHide();
                    }
                    else
                    {
                        holdAutomaticActions(actor);
                        actor.ResetAnimation();
                    }
                }
                yield return until(() => ability.Ready(skill), "Natural initial ability cooldown: " + name, 45f);
                GameObject soldierPrefab = Resources.Load<GameObject>("Prefabs/02Soldiers/PorongSword");
                UnitLogic ally = null;
                UnitLogic enemy = null;
                foreach (bool bOpposing in new[] { false, true })
                {
                    UnitData data = UnitData.CreateFrom(soldierPrefab.GetComponent<UnitView>(), player.transform.position + Vector3.right * (bOpposing ? 1f : -0.7f));
                    data.RoundID = round.RoundID;
                    data.Side = bOpposing ? EUnitSide.Enemy : EUnitSide.Allied;
                    data.InitialMode = EUnitSpawnMode.Staged;
                    data.HealthMultiplier = 10000f;
                    yield return showFixture<UnitLogic>(soldierPrefab, data, actor => { if (bOpposing) { enemy = actor; } else { ally = actor; } });
                }
                foreach (UnitLogic actor in new[] { ally, enemy })
                {
                    holdAutomaticActions(actor);
                    actor.stat.AttackDamage = 0f;
                }
                enemy.stat.Armour = enemy.stat.SkillResistance = enemy.stat.AttackAvoidance = enemy.stat.SkillAvoidance = enemy.stat.DebuffAvoidance = 0f;
                ally.stat.Hp = ally.HealthBarHpPoint * 0.5f;
                player.Data.TargetID = enemy.ID;
                float beforeEnemy = enemy.stat.Hp;
                float beforeAlly = ally.stat.Hp;
                float beforeArmour = ally.coefficient.Armour;
                float beforeAttack = ally.coefficient.AttackDamage;
                float beforeAvoidance = ally.stat.SkillAvoidance;
                float beforePlayerHp = player.stat.Hp;
                int manaCost = skill.mana;
                Button button = ui.transform.Find("Skill_Button_0").GetComponent<Button>();
                round.IsStageStopped = false;
                hud.Mana = Mathf.Max(0, manaCost - 1);
                int insufficient = hud.Mana;
                require(!ability.TryUse(skill, name == "Thunder" ? enemy.transform.position : (Vector3?)null) && hud.Mana == insufficient && ability.Remaining(skill) <= 0f, "Insufficient-mana request altered state or bypassed the controller's business rule.");
                hud.Mana = 100;
                string unequipped = PLAYER_SKILL_NAMES.First(key => !playerData.equippedSkill.Contains(key));
                require(!ability.TryUse(LunaDataTable.Instance.skiiTable[unequipped], enemy.transform.position) && hud.Mana == 100, "Unequipped ability bypassed the player-owned loadout.");
                float priorTargetingScale = Time.timeScale;
                button.onClick.Invoke();
                if (name == "Thunder")
                {
                    require(hud.Mana == 100 && Mathf.Approximately(Time.timeScale, 0.5f), "Thunder paid before target acceptance or failed to enter targeting.");
                    require(!ui.TrySubmitThunderTarget(new Vector3(float.NaN, 0f)), "Thunder accepted an invalid world target.");
                    require(ui.TrySubmitThunderTarget(enemy.transform.position), "Thunder rejected a valid target selection.");
                    require(!ui.TrySubmitThunderTarget(enemy.transform.position), "Thunder accepted the same target twice.");
                    require(Mathf.Approximately(Time.timeScale, priorTargetingScale), "Thunder failed to restore the prior simulation speed: expected " + priorTargetingScale + ", actual " + Time.timeScale);
                }
                require(hud.Mana == 100 - manaCost && ability.Remaining(skill) > 0f, "Normal UI activation did not pay exactly once/start cooldown.");
                button.onClick.Invoke();
                require(hud.Mana == 100 - manaCost, "Repeated UI event spent mana during cooldown.");
                round.IsStageStopped = true;

                if (name == "WaterDropBarrier")
                {
                    player.stat.Armour = player.stat.AttackAvoidance = player.stat.SkillAvoidance = 0f;
                    player.AttackRecursive(enemy.gameObject, 100f);
                    require(Mathf.Abs(beforePlayerHp - player.stat.Hp - 50f) < 0.1f, "Water barrier did not halve actual incoming damage.");
                }
                bool bStun = false;
                bool bBerserk = false;
                bool bAuraAlive = false;
                int peakOwned = 0;
                var ownerIds = new HashSet<int>();
                float maximumArmour = beforeArmour;
                float maximumAttack = beforeAttack;
                float maximumAvoidance = beforeAvoidance;
                string serenAddress = null;
                if (name == "SerenBlessing")
                {
                    GameObject effect = player.GetLunaAssetBundle().serenBlessing;
                    serenAddress = Resources.Load<LunaEntityCatalog>("Luna/EntityCatalog").Entries.Single(entry => entry.Prefab == effect).Address;
                }
                float started = Time.time;
                while (Time.time - started < 2.8f)
                {
                    bStun |= enemy.bIsStun;
                    bBerserk |= ally.IsBerserk;
                    maximumArmour = Mathf.Max(maximumArmour, ally.coefficient.Armour);
                    maximumAttack = Mathf.Max(maximumAttack, ally.coefficient.AttackDamage);
                    maximumAvoidance = Mathf.Max(maximumAvoidance, ally.stat.SkillAvoidance);
                    UnitLogic[] owned = UnitLogic.ActiveUnits.Where(actor => actor.Data.OwnerID == player.ID && actor.Data.RoundID == round.RoundID).ToArray();
                    peakOwned = Mathf.Max(peakOwned, owned.Length);
                    foreach (UnitLogic actor in owned)
                    {
                        ownerIds.Add(actor.ID);
                    }

                    if (serenAddress != null)
                    {
                        bAuraAlive |= entities().OfType<EffectLogic>().Any(effect => effect.Entity.EntityAssetName == serenAddress && effect.SpawnData.OwnerID == ally.ID && effect.GetComponentsInChildren<ParticleSystem>().Any(particles => particles.IsAlive(true)));
                    }

                    yield return null;
                }
                float damage = beforeEnemy - enemy.stat.Hp;
                float healing = ally.stat.Hp - beforeAlly;
                switch (name)
                {
                    case "FireBall":
                    case "Thunder":
                        require(damage > 0f, "Native projectile/targeted skill produced no damage.");
                        break;
                    case "Blizzard":
                        require(damage > 0f && bStun, "Blizzard did not damage and stun its actual target.");
                        break;
                    case "Healing":
                        require(Mathf.Abs(healing - skill.damage) <= 1f, "Healing did not apply its authored HP amount.");
                        break;
                    case "LoneBleesing":
                        require(Mathf.Abs(maximumArmour - beforeArmour - 1f) < 0.001f, "Lone blessing armour was missing or double-applied.");
                        break;
                    case "BeleifWave":
                        require(Mathf.Abs(maximumAttack - beforeAttack - 0.15f) < 0.001f, "Belief wave did not apply authored +15% attack coefficient.");
                        break;
                    case "SerenBlessing":
                        require(Mathf.Abs(maximumAvoidance - beforeAvoidance - 25f) < 0.001f && bAuraAlive, "Seren resistance or its live nested-particle aura was missing.");
                        break;
                    case "AngerArmy":
                        require(bBerserk, "Anger Army did not affect the live soldier.");
                        break;
                    case "Dwarf":
                    case "KingSlime":
                    case "SkeletonArcher":
                        require(peakOwned == 1, "Single-summon ability did not create one owned native actor.");
                        break;
                    case "DemiGod":
                        require(peakOwned == 2 && ownerIds.Count == 2, "DemiGod did not create exactly two independently owned clones.");
                        break;
                    case "GoldyBlessing":
                        require(ability.GoldBonus == 6f + Mathf.Clamp(skill.level / 5, 0, 4), "Gold blessing did not apply its reviewed level bonus.");
                        round.Roster.Gold = 0;
                        round.IsStageStopped = false;
                        float incomeStart = Time.time;
                        yield return new WaitForSeconds(5f);
                        float elapsed = Time.time - incomeStart;
                        float rate = 2f * (1f + Defined.ADD_GOLD_SPEED_VALUE * (playerData.GoldSpeedLevel + ability.GoldBonus));
                        require(Mathf.Abs(round.Roster.Gold - rate * elapsed) <= 2f, "Round-owned gold income did not consume the player's blessing bonus.");
                        round.IsStageStopped = true;
                        mCurrent.observations.Add("Measured gold=" + round.Roster.Gold + " over " + elapsed + " game seconds; expected rate=" + rate);
                        break;
                    default:
                        break;
                }
                if (name == "SerenBlessing")
                {
                    yield return new WaitForSeconds(7.6f);
                    require(Mathf.Abs(ally.stat.SkillAvoidance - beforeAvoidance) < 0.001f, "Seren's ten-second resistance did not expire.");
                    require(!entities().OfType<EffectLogic>().Any(effect => effect.Entity.EntityAssetName == serenAddress && effect.SpawnData.OwnerID == ally.ID), "Seren aura outlived its owner's ten-second status effect.");
                }
                if (name == "DemiGod")
                {
                    float lifetime = 5f + Mathf.FloorToInt(skill.level / 5f) * 5f;
                    yield return until(() => ownerIds.All(id => LunaSpawn.FindOrNull<UnitLogic>(id) == null), "DemiGod natural lifetime", lifetime / 8f + 5f);
                }
                mCurrent.observations.Add("Paid mana=" + manaCost + "; target damage=" + damage + "; healing=" + healing + "; peak owned=" + peakOwned + "; aura alive=" + bAuraAlive);
                checkOwnership();
                endCase("Normal UI activation, controller-owned loadout/mana/cooldown rejection, exactly-once payment and observed native skill outcome.");
            }
        }
        finally { playerData.equippedSkill = oldSkills; playerData.SkinType = oldSkin; Time.timeScale = oldScale; }
    }
}
#endif
