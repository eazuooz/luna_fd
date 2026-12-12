#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GameFramework;
using GameFramework.Setting;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class LunaNativeValidation
{
    private const string EQUIPMENT_PROGRESS_KEY = "Luna.Progress.v1";
    private const string EQUIPMENT_NONCE_KEY = "Luna.Validation.EquipmentNonce";
    private const string SKULL_SWORD_KEY = "LunaEquipmentSkullSword";

    private IEnumerator equipmentEnhancementContract()
    {
        const int DESIGN_ID = (int)PlayerData.ELunaSkin.SkullAx;
        const string CASE_NAME = "equipment-stone-skull-axe";
        string mode = (((Environment.GetEnvironmentVariable("LUNA_EQUIPMENT_VALIDATION")) is { } coalescedValue1) ? (string)coalescedValue1 : (string)(""));
        require(mode == "" || mode == "seed" || mode == "reopen", "Unknown isolated equipment validation mode.");
        LunaDataTable table = LunaDataTable.Instance;
        var design = (EquipDesignItemData)table.itemTable[DESIGN_ID];
        ItemData stones = table.itemTable[LunaEquipmentEnhancements.STONE_ID];
        ISettingManager settings = GameFrameworkEntry.GetModule<ISettingManager>();
        LunaEquipmentEnhancementRow rule = LunaEquipmentEnhancements.Find(DESIGN_ID);
        require(rule != null && rule.Rank == 1 && rule.StoneCost == 2 && rule.EquipmentSkill == SKULL_SWORD_KEY &&
            rule.PartyAttackBonusPoints == 5, "The authorized Skull Axe enhancement row differs.");
        string noncePath = Path.Combine(Environment.GetEnvironmentVariable("LUNA_VALIDATION_DIRECTORY"), "equipment-nonce.txt");
        if (mode == "reopen")
        {
            beginCase("ui", CASE_NAME);
            require(File.Exists(noncePath) && settings.GetString(EQUIPMENT_NONCE_KEY, "") == File.ReadAllText(noncePath),
                "A separate process did not load the equipment payment generation.");
            require(design.EnhancementRank == 1 && design.level == 4 && stones.itemCount == 0 &&
                table.playerData.SkinType == PlayerData.ELunaSkin.SkullAx && equipmentSwordBonus(PlayerLoadoutSnapshot.Capture()) == 15f,
                "The reopened equipment rank, paid stones, 4/4 parts or effective attack differ.");
            yield return uiLobby();
            yield return openNativeUi(EUI_TYPE.UPGRADE);
            yield return openSkullEquipmentForm();
            UILuna reopened = nativeUi(EUI_TYPE.EQUIPDESIGN);
            require(!reopened.transform.Find("LevelUpButton").GetComponent<Button>().interactable &&
                reopened.transform.Find("Weapon/Text").GetComponent<Text>().text.Contains("15%"),
                "The reopened native form offered another purchase or showed the old effect.");
            yield return closeNativeUi(EUI_TYPE.EQUIPDESIGN);
            yield return closeNativeUi(EUI_TYPE.UPGRADE);
            endCase("A second process read the same paid equipment generation and the native form retained the completed +15% set bonus.");
            yield break;
        }

        int originalStones = stones.itemCount;
        int originalRank = design.EnhancementRank;
        int originalParts = design.level;
        PlayerData.ELunaSkin originalSkin = table.playerData.SkinType;
        int originalSelection = LunaSession.Current.EquipDesignNumber;
        bool bKeptSeed = false;
        int round = 0;
        try
        {
            yield return uiLobby();
            beginCase("ui", CASE_NAME);
            require(design.level == 4, "The authored Skull Axe part count differs.");
            table.playerData.SkinType = PlayerData.ELunaSkin.SkullAx;
            design.EnhancementRank = 0;
            stones.itemCount = 1;
            require(LunaRuntimeData.SaveNow(), "Could not seed the isolated equipment save.");

            string legacy = Regex.Replace(settings.GetString(EQUIPMENT_PROGRESS_KEY), @",""equipmentRank"":\d+", "");
            require(!legacy.Contains("equipmentRank"), "The fixture must use a legacy payload without equipment ranks.");
            settings.SetString(EQUIPMENT_PROGRESS_KEY, legacy);
            require(settings.Save(), "Could not write the legacy equipment payload.");
            design.EnhancementRank = 1;
            require(LunaRuntimeData.Reload() && design.EnhancementRank == 0 && design.level == 4 && stones.itemCount == 1,
                "The legacy snapshot did not default enhancement rank to zero while preserving the four parts and stones.");

            PlayerLoadoutSnapshot before = PlayerLoadoutSnapshot.Capture();
            int[] activeLevels = table.playerData.equippedSkill.Select(key => table.skiiTable[key].level).ToArray();
            var wood = (EquipDesignItemData)table.itemTable[(int)PlayerData.ELunaSkin.Wood];
            table.playerData.SkinType = PlayerData.ELunaSkin.Wood;
            float woodCoefficient = PlayerLoadoutSnapshot.Capture().Equipment.Single(skill => skill.name == "LunaEquipmentWoodSword").multipleSkillDamageBuff;
            table.playerData.SkinType = PlayerData.ELunaSkin.SkullAx;

            yield return openNativeUi(EUI_TYPE.UPGRADE);
            yield return openSkullEquipmentForm();
            UILuna equipment = nativeUi(EUI_TYPE.EQUIPDESIGN);
            Button button = equipment.transform.Find("LevelUpButton").GetComponent<Button>();
            Text caption = button.transform.Find("EquipmentEnhanceCaption").GetComponent<Text>();
            require(button.gameObject.activeSelf && !button.interactable && caption.text.Contains("+10%") && caption.text.Contains("+15%"),
                "The authored equipment button did not show the two real effects or block insufficient material.");
            button.onClick.Invoke();
            require(stones.itemCount == 1 && design.EnhancementRank == 0, "An insufficient purchase changed equipment progress.");

            yield return closeNativeUi(EUI_TYPE.EQUIPDESIGN);
            stones.itemCount = 2;
            require(LunaRuntimeData.SaveNow() && LunaRuntimeData.SaveNow(), "Could not seed both committed save generations.");
            yield return openSkullEquipmentForm();
            equipment = nativeUi(EUI_TYPE.EQUIPDESIGN);
            button = equipment.transform.Find("LevelUpButton").GetComponent<Button>();
            caption = button.transform.Find("EquipmentEnhanceCaption").GetComponent<Text>();
            require(button.interactable && !equipment.transform.Find("Melisa").gameObject.activeSelf,
                "The paid Skull Axe button or resource presentation differs.");

            if (Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer)
            {
                string primary = Path.Combine(LunaRuntimeData.SaveDirectory, "LunaSave.dat");
                string backup = primary + ".bak";
                byte[] oldPrimary = File.ReadAllBytes(primary);
                byte[] oldBackup = File.ReadAllBytes(backup);
                string oldPayload = settings.GetString(EQUIPMENT_PROGRESS_KEY);
                int warningsBefore = mReport.warnings.Count;
                using (var locked = new FileStream(backup, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    button.onClick.Invoke();
                    require(button.interactable && caption.text.Contains("취소") && stones.itemCount == 2 &&
                        design.EnhancementRank == 0 && settings.GetString(EQUIPMENT_PROGRESS_KEY) == oldPayload &&
                        File.ReadAllBytes(primary).SequenceEqual(oldPrimary) && File.ReadAllBytes(backup).SequenceEqual(oldBackup),
                        "The blocked physical save did not restore count, rank, cached progress and both committed files.");
                }
                string[] warnings = mReport.warnings.Skip(warningsBefore).ToArray();
                require(warnings.Length == 1 && warnings[0].StartsWith("Could not save Luna progress:", StringComparison.Ordinal),
                    "The intentional write-lock failure did not produce its expected diagnostic.");
                mReport.expectedWarnings.AddRange(warnings);
            }

            string nonce = mode == "seed" ? Guid.NewGuid().ToString("N") : "";
            if (mode == "seed")
            {
                settings.SetString(EQUIPMENT_NONCE_KEY, nonce);
            }

            button.onClick.Invoke();
            require(!button.interactable && caption.text.Contains("완료") && equipment.transform.Find("Weapon/Text").GetComponent<Text>().text.Contains("15%") &&
                stones.itemCount == 0 && design.EnhancementRank == 1 && design.level == 4,
                "One real authored button event did not spend exactly two stones and apply exactly one rank.");
            require(equipmentSwordBonus(before) == 10f && equipmentSwordBonus(PlayerLoadoutSnapshot.Capture()) == 15f &&
                table.skiiTable[SKULL_SWORD_KEY].coefficient == 10f && table.playerData.equippedSkill.Select(key => table.skiiTable[key].level).SequenceEqual(activeLevels),
                "The enhancement changed an immutable old loadout, the authored base or an active skill.");
            button.onClick.Invoke();
            require(stones.itemCount == 0 && design.EnhancementRank == 1, "A capped/duplicate purchase changed equipment progress.");
            require(!LunaEconomy.TryEnhanceEquipment(wood, out _) && wood.EnhancementRank == 0 && stones.itemCount == 0,
                "An unsupported kit accepted the enhancement payment.");

            yield return closeNativeUi(EUI_TYPE.EQUIPDESIGN);
            design.EnhancementRank = 0;
            stones.itemCount = 99;
            require(LunaRuntimeData.Reload() && stones.itemCount == 0 && design.EnhancementRank == 1 && design.level == 4,
                "The saved payment did not survive reload of its physical snapshot.");
            yield return openSkullEquipmentForm();
            button = nativeUi(EUI_TYPE.EQUIPDESIGN).transform.Find("LevelUpButton").GetComponent<Button>();
            require(!button.interactable, "Reopening the equipment form enabled a capped purchase.");
            yield return closeNativeUi(EUI_TYPE.EQUIPDESIGN);

            LunaSession.Current.EquipDesignNumber = wood.itemNumber;
            yield return openNativeUi(EUI_TYPE.EQUIPDESIGN);
            equipment = nativeUi(EUI_TYPE.EQUIPDESIGN);
            Button equipWood = equipment.transform.Find("EquipButton").GetComponent<Button>();
            require(!equipment.transform.Find("LevelUpButton").gameObject.activeSelf && !equipment.transform.Find("Keystone").gameObject.activeSelf &&
                !equipment.transform.Find("Melisa").gameObject.activeSelf && equipWood.gameObject.activeSelf && equipWood.interactable,
                "The unsupported kit displayed its mock enhancement controls or hid its original equip button.");
            equipWood.onClick.Invoke();
            require(table.playerData.SkinType == PlayerData.ELunaSkin.Wood &&
                PlayerLoadoutSnapshot.Capture().Equipment.Single(skill => skill.name == "LunaEquipmentWoodSword").multipleSkillDamageBuff == woodCoefficient,
                "The original Wood equip action or its captured coefficient changed.");
            yield return until(() => LunaSpawn.PendingCount == 0, "Original Wood equipment preview refresh");
            yield return closeNativeUi(EUI_TYPE.EQUIPDESIGN);
            yield return closeNativeUi(EUI_TYPE.UPGRADE);

            table.playerData.SkinType = PlayerData.ELunaSkin.SkullAx;
            round = newFixtureRound();
            GameObject allyPrefab = Resources.Load<GameObject>("Prefabs/02Soldiers/PorongSword");
            UnitData allyData = UnitData.CreateFrom(allyPrefab.GetComponent<UnitView>(), Vector3.zero);
            allyData.RoundID = round;
            allyData.Side = EUnitSide.Allied;
            allyData.InitialMode = EUnitSpawnMode.Staged;
            UnitLogic ally = null;
            yield return showFixture<UnitLogic>(allyPrefab, allyData, value => ally = value);
            holdAutomaticActions(ally);
            float baseAttack = ally.stat.AttackDamage;
            GameObject ownerPrefab = LunaSession.Current.Players[DESIGN_ID];
            UnitData ownerData = UnitData.CreateFrom(ownerPrefab.GetComponent<UnitView>(), Vector3.left * 3f);
            ownerData.RoundID = round;
            ownerData.Side = EUnitSide.Allied;
            ownerData.InitialMode = EUnitSpawnMode.Staged;
            PlayerLogic owner = null;
            yield return showFixture<PlayerLogic>(ownerPrefab, ownerData, value => owner = value);
            holdAutomaticActions(owner);
            require(baseAttack > 0f && equipmentSwordBonus(owner.Abilities.Loadout) == 15f &&
                Mathf.Abs(ally.stat.AttackDamage - baseAttack * 1.15f) < 0.05f,
                "A real equipped player did not apply the +15% party attack to its own round.");
            yield return retireFixture(round);
            round = 0;

            if (mode == "seed")
            {
                File.WriteAllText(noncePath, nonce);
                bKeptSeed = true;
            }
            endCase("The real equipment form exercised a legacy save, insufficient and capped no-ops, physical save rollback, exact payment, save/reopen, unchanged other skills, and the live +15% party attack.");
        }
        finally
        {
            if (round != 0)
            {
                LunaSpawn.CancelRound(round);
            }

            LunaSession.Current.EquipDesignNumber = originalSelection;
            if (!bKeptSeed)
            {
                table.playerData.SkinType = originalSkin;
                stones.itemCount = originalStones;
                design.EnhancementRank = originalRank;
                design.level = originalParts;
                require(LunaRuntimeData.SaveNow(), "Could not restore the isolated equipment fixture.");
            }
        }
    }

    private IEnumerator openSkullEquipmentForm()
    {
        UILuna upgrade = nativeUi(EUI_TYPE.UPGRADE);
        GameObject card = LunaUIViews.FindChildObjectOrNull(upgrade.gameObject, "luna_skull_ax");
        Button details = LunaUIViews.FindComponentByChildObject<Button>(card, "DesignButton");
        require(details != null, "The authored Skull Axe details button is missing.");
        details.onClick.Invoke();
        yield return until(() => nativeUi(EUI_TYPE.EQUIPDESIGN) != null, "Actual Skull Axe design selection");
        yield return null;
    }

    private static float equipmentSwordBonus(PlayerLoadoutSnapshot snapshot) =>
        snapshot.Equipment.Single(skill => skill.name == SKULL_SWORD_KEY).coefficient;
}
#endif
