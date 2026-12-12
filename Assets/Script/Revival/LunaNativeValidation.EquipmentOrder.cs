#if UNITY_EDITOR || DEBUG
using System.Collections;
using System.Linq;
using Luna.Gameplay;
using UnityEngine;

public sealed partial class LunaNativeValidation
{
    private IEnumerator gearOrderContracts()
    {
        yield return ensureFixtureLobby();
        PlayerData progression = LunaDataTable.Instance.playerData;
        PlayerData.ELunaSkin oldSkin = progression.SkinType;
        float oldScale = Time.timeScale;
        try
        {
            Time.timeScale = 4f;
            foreach (PlayerData.ELunaSkin skin in new[] { PlayerData.ELunaSkin.SkullAx, PlayerData.ELunaSkin.Slime })
            {
                foreach (bool bBuffFirst in new[] { false, true })
                {
                    string label = "equipment-order-" + skin + (bBuffFirst ? "-buff-before-gear" : "-gear-before-buff");
                    if (!includes("buffs", label))
                    {
                        continue;
                    }

                    beginCase("buffs", label);
                    int round = newFixtureRound();
                    try
                    {
                        progression.SkinType = skin;
                        GameObject targetPrefab = Resources.Load<GameObject>("Prefabs/02Soldiers/PorongSword");
                        UnitData targetData = UnitData.CreateFrom(targetPrefab.GetComponent<UnitView>(), Vector3.zero);
                        targetData.RoundID = round;
                        targetData.Side = EUnitSide.Allied;
                        targetData.InitialMode = EUnitSpawnMode.Staged;
                        UnitLogic target = null;
                        yield return showFixture<UnitLogic>(targetPrefab, targetData, actor => target = actor);
                        holdAutomaticActions(target);
                        float baselineAttack = target.stat.AttackDamage;
                        float baselineInterval = target.stat.AttackSpeed;
                        if (bBuffFirst)
                        {
                            target.TakeBeleifWaveMode(5f);
                            target.TakeBerserkMode(5f);
                        }

                        GameObject playerPrefab = LunaSession.Current.Players[(int)skin];
                        UnitData playerData = UnitData.CreateFrom(playerPrefab.GetComponent<UnitView>(), Vector3.left * 3f);
                        playerData.RoundID = round;
                        playerData.Side = EUnitSide.Allied;
                        playerData.InitialMode = EUnitSpawnMode.Staged;
                        PlayerLogic player = null;
                        yield return showFixture<PlayerLogic>(playerPrefab, playerData, actor => player = actor);
                        holdAutomaticActions(player);
                        float attackFactor = player.Abilities.Loadout.Equipment.Where(gear => gear.name == "LunaEquipmentSkullSword").Aggregate(1f, (product, gear) => product * (1f + gear.coefficient / 100f));
                        float speedFactor = player.Abilities.Loadout.Equipment.Where(gear => gear.name == "LunaEquipmentSlimeShield").Aggregate(1f, (product, gear) => product * (1f + gear.coefficient / 100f));
                        require(attackFactor > 1f || speedFactor > 1f, "Equipment-order fixture has no actual attack/speed equipment.");
                        if (!bBuffFirst)
                        {
                            target.TakeBeleifWaveMode(5f);
                            target.TakeBerserkMode(5f);
                        }
                        requireEquipmentStats(target, baselineAttack * 1.15f * attackFactor, baselineInterval / (1.5f * speedFactor), "gear + both timed buffs");
                        require(Mathf.Abs(target.coefficient.AttackDamage - 1.15f) < 0.0001f && Mathf.Abs(target.coefficient.AttackSpeed - 1.5f) < 0.0001f,
                            "Equipment mutated the additive timed-buff coefficients.");

                        int ownerID = player.ID;
                        if (!bBuffFirst)
                        {
                            player.stat.Hp = 0f;
                            player.BeginDeath();
                            requireEquipmentStats(target, baselineAttack * 1.15f, baselineInterval / 1.5f, "owner death with both buffs still active");
                            require(target.IsBerserk, "Owner death cancelled an independently owned recipient buff.");
                        }
                        yield return until(() => !target.IsBerserk && Mathf.Abs(target.coefficient.AttackDamage - 1f) < 0.0001f, "Natural equipment-overlap buff expiry", 8f);
                        requireEquipmentStats(target, baselineAttack * (bBuffFirst ? attackFactor : 1f), baselineInterval / (bBuffFirst ? speedFactor : 1f), "natural buff expiry");
                        if (bBuffFirst)
                        {
                            player.stat.Hp = 0f;
                            player.BeginDeath();
                            requireEquipmentStats(target, baselineAttack, baselineInterval, "owner death after natural buff expiry");
                        }
                        yield return until(() => LunaSpawn.FindOrNull<PlayerLogic>(ownerID) == null, "Equipment source native death retirement");

                        // Interrupt a new modifier on a real source identity and verify the pooled target cannot inherit it.
                        UnitData nextPlayerData = UnitData.CreateFrom(playerPrefab.GetComponent<UnitView>(), Vector3.left * 3f);
                        nextPlayerData.RoundID = round;
                        nextPlayerData.Side = EUnitSide.Allied;
                        nextPlayerData.InitialMode = EUnitSpawnMode.Staged;
                        yield return showFixture<PlayerLogic>(playerPrefab, nextPlayerData, actor => player = actor);
                        requireEquipmentStats(target, baselineAttack * attackFactor, baselineInterval / speedFactor, "new owner identity reapplies once");
                        int oldTargetID = target.ID;
                        target.SafeHide();
                        yield return null;
                        UnitData freshData = UnitData.CreateFrom(targetPrefab.GetComponent<UnitView>(), Vector3.zero);
                        freshData.RoundID = round;
                        freshData.Side = EUnitSide.Allied;
                        freshData.InitialMode = EUnitSpawnMode.Staged;
                        yield return showFixture<UnitLogic>(targetPrefab, freshData, actor => target = actor);
                        require(target.ID != oldTargetID && LunaSpawn.FindOrNull<UnitLogic>(oldTargetID) == null, "Retired equipment target identity still resolves.");
                        requireEquipmentStats(target, baselineAttack, baselineInterval, "new staged target has no retired-life equipment");
                        mCurrent.observations.Add("Attack factor=" + attackFactor + "; speed factor=" + speedFactor + "; additive buffs restored exactly across source death and target reuse.");
                        endCase("Actual player gear and native recipient buffs are order-independent, source-owned, and removed exactly once without coefficient residue.");
                    }
                    finally { LunaSpawn.CancelRound(round); }
                    yield return retireFixture(round);
                }
            }

            yield return dragonEquipmentOrderContract();
        }
        finally { progression.SkinType = oldSkin; Time.timeScale = oldScale; }
    }

    private IEnumerator dragonEquipmentOrderContract()
    {
        const string LABEL = "equipment-order-Dragon-pet";
        if (!includes("buffs", LABEL))
        {
            yield break;
        }

        beginCase("buffs", LABEL);
        int round = newFixtureRound();
        try
        {
            LunaDataTable.Instance.playerData.SkinType = PlayerData.ELunaSkin.Dragon;
            GameObject prefab = LunaSession.Current.Players[(int)PlayerData.ELunaSkin.Dragon];
            UnitData data = UnitData.CreateFrom(prefab.GetComponent<UnitView>(), Vector3.zero);
            data.RoundID = round;
            data.Side = EUnitSide.Allied;
            data.InitialMode = EUnitSpawnMode.Staged;
            DragonPlayerLogic player = null;
            yield return showFixture<DragonPlayerLogic>(prefab, data, actor => player = actor);
            yield return until(() => player.DragonPet != null, "Dragon equipment recipient native show");
            UnitLogic pet = player.DragonPet;
            holdAutomaticActions(pet);
            float baseline = (pet.objectData.AttackDamage + (pet.Level - 1) * pet.objectData.LevelUpAttPoint) * pet.Data.AttackMultiplier;
            float factor = player.Abilities.Loadout.Equipment.Where(gear => gear.name == "LunaEquipmentDragonShield").Aggregate(1f, (product, gear) => product * (1f + gear.coefficient / 100f));
            require(baseline > 0f && factor > 1f, "Dragon fixture has no real pet attack or shield multiplier.");
            pet.TakeBeleifWaveMode(3f);
            holdAutomaticActions(player);
            yield return until(() => Mathf.Abs(pet.stat.AttackDamage - baseline * 1.15f * factor) < 0.05f, "Dragon pet gear with pre-existing timed attack buff");
            require(Mathf.Abs(pet.coefficient.AttackDamage - 1.15f) < 0.0001f, "Dragon gear changed the pet's timed coefficient.");
            yield return until(() => Mathf.Abs(pet.coefficient.AttackDamage - 1f) < 0.0001f, "Dragon pet natural attack-buff expiry");
            require(Mathf.Abs(pet.stat.AttackDamage - baseline * factor) < 0.05f, "Dragon pet retained an attack-buff residue.");
            int petID = pet.ID;
            int ownerID = player.ID;
            pet.TakeBeleifWaveMode(10f);
            player.stat.Hp = 0f;
            player.BeginDeath();
            yield return until(() => LunaSpawn.FindOrNull<UnitLogic>(petID) == null && LunaSpawn.FindOrNull<PlayerLogic>(ownerID) == null, "Dragon owner death retires the buffed pet");
            UnitData next = UnitData.CreateFrom(prefab.GetComponent<UnitView>(), Vector3.zero);
            next.RoundID = round;
            next.Side = EUnitSide.Allied;
            next.InitialMode = EUnitSpawnMode.Staged;
            yield return showFixture<DragonPlayerLogic>(prefab, next, actor => player = actor);
            holdAutomaticActions(player);
            yield return until(() => player.DragonPet != null, "New dragon pet native show");
            holdAutomaticActions(player.DragonPet);
            yield return until(() => Mathf.Abs(player.DragonPet.stat.AttackDamage - baseline * factor) < 0.05f, "New dragon pet receives its gear once");
            require(player.DragonPet.ID != petID && Mathf.Abs(player.DragonPet.coefficient.AttackDamage - 1f) < 0.0001f, "Dragon pet reused an interrupted buff or previous identity.");
            mCurrent.observations.Add("Pet base ATK=" + baseline + "; shield factor=" + factor + "; natural expiry and owner-death/reuse verified.");
            endCase("Dragon-specific and ordinary owner gear share one final modifier without mutating pet buff coefficients.");
        }
        finally { LunaSpawn.CancelRound(round); }
        yield return retireFixture(round);
    }

    private static void requireEquipmentStats(UnitLogic target, float attack, float interval, string phase)
    {
        require(Mathf.Abs(target.stat.AttackDamage - attack) < Mathf.Max(0.001f, Mathf.Abs(attack) * 0.00001f) &&
            Mathf.Abs(target.stat.AttackSpeed - interval) < Mathf.Max(0.0001f, Mathf.Abs(interval) * 0.00001f),
            "Equipment arithmetic mismatch after " + phase + ": ATK=" + target.stat.AttackDamage + "/" + attack + ", interval=" + target.stat.AttackSpeed + "/" + interval);
    }
}
#endif
