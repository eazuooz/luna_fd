using System;
using System.IO;
using System.Linq;
using GameFramework;
using GameFramework.DataTable;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    public sealed class LunaEquipmentEnhancementRow : DataRowBase
    {
        internal static readonly string[] HEADER = { "DesignId", "Rank", "StoneCost", "EquipmentSkill", "PartyAttackBonusPoints" };
        private int mDesignID;
        public override int ID => mDesignID;
        public int Rank
        {
            get; private set;
        }
        public int StoneCost
        {
            get; private set;
        }
        public string EquipmentSkill
        {
            get; private set;
        }
        public int PartyAttackBonusPoints
        {
            get; private set;
        }

        public override bool ParseDataRow(string source, object userData)
        {
            string[] cells = StageCsv.Cells(source, HEADER.Length);
            mDesignID = StageCsv.Positive(cells[0]);
            Rank = StageCsv.Positive(cells[1]);
            StoneCost = StageCsv.Positive(cells[2]);
            EquipmentSkill = cells[3];
            PartyAttackBonusPoints = StageCsv.Positive(cells[4]);
            if (Rank != 1 || string.IsNullOrWhiteSpace(EquipmentSkill) || PartyAttackBonusPoints > 100)
            {
                throw new InvalidDataException("Invalid equipment enhancement for design " + mDesignID + ".");
            }

            return true;
        }
    }

    public static class LunaEquipmentEnhancements
    {
        public const int STONE_ID = 1000;
        private const string TABLE_NAME = "EquipmentEnhancements";
        private static IDataTable<LunaEquipmentEnhancementRow> mTable;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => mTable = null;
        internal static void ReleaseRuntimeTable() => Reset();

        internal static void Initialize(LunaDataTable data)
        {
            if (mTable != null)
            {
                return;
            }

            IDataTable<LunaEquipmentEnhancementRow> loaded = LunaStageTables.Load<LunaEquipmentEnhancementRow>(TABLE_NAME, LunaEquipmentEnhancementRow.HEADER);
            try
            {
                ItemData material;
                if (!data.itemTable.TryGetValue(STONE_ID, out material) || material.type != ItemData.EItemType.MATERIAL || loaded.Count == 0)
                {
                    throw new InvalidDataException("The equipment enhancement catalogue is incomplete.");
                }

                foreach (LunaEquipmentEnhancementRow row in loaded.GetAllDataRows())
                {
                    ItemData item;
                    SkillData skill;
                    if (!data.itemTable.TryGetValue(row.ID, out item) || !(item is EquipDesignItemData design) ||
                        !design.equipSkills.Any(part => part != null && part.name == row.EquipmentSkill) ||
                        !data.skiiTable.TryGetValue(row.EquipmentSkill, out skill) || skill.type != SkillData.ESkillType.Passive)
                    {
                        throw new InvalidDataException("Equipment enhancement references a missing design or passive.");
                    }
                }
                mTable = loaded;
            }
            catch
            {
                GameFrameworkEntry.GetModule<IDataTableManager>().DestroyDataTable(loaded);
                throw;
            }
        }

        public static LunaEquipmentEnhancementRow Find(int designID) =>
            mTable != null && mTable.HasDataRow(designID) ? mTable.GetDataRow(designID) : null;

        internal static int RestoreRank(int designID, int savedRank) =>
            Mathf.Clamp(savedRank, 0, (((Find(designID)?.Rank) is { } coalescedValue1) ? (int)coalescedValue1 : (int)(0)));
    }
}
