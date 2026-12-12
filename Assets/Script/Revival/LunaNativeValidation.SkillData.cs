#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using GameFramework;
using GameFramework.DataTable;
using Luna.Gameplay;
using UnityEngine;

public sealed partial class LunaNativeValidation
{
    private IEnumerator nativeSkillDataContracts()
    {
        if (!includes("skills", "native-csv-balance-and-equipment-snapshots"))
        {
            yield break;
        }

        yield return ensureFixtureLobby();
        beginCase("skills", "native-csv-balance-and-equipment-snapshots");
        SkillData[] sources = Resources.LoadAll<SkillData>("ScriptableObjects/LunaSkills").OrderBy(source => source.name).ToArray();
        LunaDataTable table = LunaDataTable.Instance;
        IDataTable<LunaSkillBalanceRow> native = GameFrameworkEntry.GetModule<IDataTableManager>().GetDataTableOrNull<LunaSkillBalanceRow>(LunaSkillBalance.TABLE_NAME);
        require(sources.Length == 32 && native != null && ReferenceEquals(native, LunaSkillBalance.Table) && native.Count == sources.Length,
            "Native SkillBalance table does not cover all fourteen skills and eighteen equipment definitions.");
        require(!LunaSkillBalanceRow.BALANCE_FIELDS.Contains("level"), "Mutable skill progression was folded into static CSV balance.");
        System.Collections.Generic.Dictionary<SkillData, string> sourceJson = sources.ToDictionary(source => source, source => JsonUtility.ToJson(source));
        foreach (SkillData source in sources)
        {
            SkillData runtime;
            require(table.skiiTable.TryGetValue(source.name, out runtime) && runtime != null && runtime != source,
                "Skill runtime view is missing or aliases its immutable source: " + source.name);
            LunaSkillBalanceRow row = LunaSkillBalance.GetRow(source);
            require(ReferenceEquals(native.GetDataRow(row.ID), row), "Skill lookup returned a row outside the native Game Framework table.");
            require(Resources.Load<SkillData>(row.ResourcePath) == source, "Skill row resource identity differs from the authored source.");
            foreach (string fieldName in LunaSkillBalanceRow.BALANCE_FIELDS)
            {
                System.Reflection.FieldInfo field = typeof(SkillData).GetField(fieldName);
                require(field != null && Equals(field.GetValue(runtime), row.GetValue(fieldName)),
                    "Runtime skill balance differs from its native CSV row: " + source.name + "." + fieldName);
            }
            require(runtime.effectPrefab == source.effectPrefab && runtime.skillImage == source.skillImage,
                "CSV initialization replaced a skill's immutable art references.");
        }
        // Parse the actual production document under a comma-decimal culture. Runtime
        // data must have the same typed values, not merely the same number of rows.
        CultureInfo culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            System.Collections.Generic.List<LunaSkillBalanceRow> parsed = LunaSkillBalanceRow.ParseDocument(Resources.Load<TextAsset>(LunaSkillBalance.RESOURCE_NAME).text);
            require(parsed.Count == native.Count, "Skill CSV row coverage depends on process culture.");
            foreach (LunaSkillBalanceRow row in parsed)
            {
                foreach (string field in LunaSkillBalanceRow.BALANCE_FIELDS)
                {
                    require(Equals(row.GetValue(field), native.GetDataRow(row.ID).GetValue(field)), "Skill CSV numeric/enum parsing depends on process culture: " + field);
                }
            }
        }
        finally { CultureInfo.CurrentCulture = culture; }

        SkillData gearSource = sources.Single(source => source.name == "LunaEquipmentWoodSword");
        SkillData gear = table.skiiTable[gearSource.name];
        int originalLevel = gear.level;
        float originalMultiplier = gear.multipleSkillDamageBuff;
        PlayerData.ELunaSkin originalSkin = table.playerData.SkinType;
        int round = newFixtureRound();
        try
        {
            table.playerData.SkinType = PlayerData.ELunaSkin.Wood;
            table.SKillLevelUp(gear.name);
            int capturedLevel = gear.level;
            gear.multipleSkillDamageBuff = 2.75f;
            GameObject prefab = LunaSession.Current.Players[(int)PlayerData.ELunaSkin.Wood];
            UnitData data = UnitData.CreateFrom(prefab.GetComponent<UnitView>(), new Vector3(0f, -50f));
            data.RoundID = round;
            data.InitialMode = EUnitSpawnMode.Staged;
            PlayerLoadoutSnapshot capturedLoadout = data.PlayerLoadout;
            // Change the live upgrade view after request construction. This must not
            // alter the coefficients used on the player's first native OnShow.
            table.SKillLevelUp(gear.name);
            gear.multipleSkillDamageBuff = 3.5f;
            PlayerLogic player = null;
            yield return showFixture<PlayerLogic>(prefab, data, actor => player = actor);
            require(player.Abilities != null && ReferenceEquals(player.Abilities.Loadout, capturedLoadout), "Equipment owner did not consume its pre-Show request snapshot.");
            PlayerSkillSnapshot captured = player.Abilities.Loadout.Equipment.Single(skill => skill.name == gearSource.name);
            require(captured.level == capturedLevel && captured.multipleSkillDamageBuff == 2.75f &&
                Mathf.Abs(player.coefficient.SkillPoint - 2.75f) < 0.001f,
                "Equipment captured authored SO defaults/later global values instead of the requested runtime upgrade and applied multiplier.");
            int savedLevel = gear.level;
            require(LunaRuntimeData.SaveNow(), "Saving equipment progression failed in the isolated directory.");
            gear.level = 1;
            require(LunaRuntimeData.Reload() && gear.level == savedLevel, "Equipment upgrade progression did not survive actual save/reload.");
            require(captured.level == capturedLevel && captured.multipleSkillDamageBuff == 2.75f &&
                Mathf.Abs(player.coefficient.SkillPoint - 2.75f) < 0.001f, "Save reload changed the living player's immutable equipment request.");
            foreach (SkillData source in sources)
            {
                require(JsonUtility.ToJson(source) == sourceJson[source], "Runtime skill upgrades/snapshots changed the source asset: " + source.name);
            }

            mCurrent.observations.Add("Native rows=" + native.Count + "; checked numeric/enum/bool fields=" + LunaSkillBalanceRow.BALANCE_FIELDS.Length +
                "; de-DE parsing unchanged; requested WoodSword level=" + capturedLevel + "/multiplier2.75; later runtime level=" + savedLevel + "/multiplier3.5; live player coefficient remained2.75.");
        }
        finally
        {
            gear.level = originalLevel;
            gear.multipleSkillDamageBuff = originalMultiplier;
            table.playerData.SkinType = originalSkin;
            LunaSpawn.CancelRound(round);
            require(LunaRuntimeData.SaveNow(), "Restoring the isolated equipment progression fixture failed.");
        }
        yield return retireFixture(round);
        endCase("All32 native CSV rows configure independent runtime views; culture parsing and art identity held; runtime equipment upgrades were captured before Show, applied to real native player stats, persisted, and never mutated source assets or an already living player.");
    }
}
#endif
