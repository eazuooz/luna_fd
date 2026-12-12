using System;
using System.Collections.Generic;
using System.IO;
using GameFramework;
using GameFramework.DataTable;
using UnityEngine;

/// <summary>Native CSV authority for active skills and equipment. Saved level progression is applied separately.</summary>
public static class LunaSkillBalance
{
    public const string RESOURCE_NAME = "DataTables/SkillBalance";
    public const string CSV_ASSET_PATH = "Assets/Resources/DataTables/SkillBalance.csv";
    public const string TABLE_NAME = "SkillBalance";
    private static readonly Dictionary<SkillData, LunaSkillBalanceRow> mRowsBySource = new Dictionary<SkillData, LunaSkillBalanceRow>();
    public static IDataTable<LunaSkillBalanceRow> Table
    {
        get; private set;
    }
    public static int Count => (((Table?.Count) is { } coalescedValue1) ? (int)coalescedValue1 : (int)(0));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        mRowsBySource.Clear();
        Table = null;
    }
    internal static void ReleaseRuntimeTable() => Reset();

    public static void Initialize()
    {
        if (Table != null)
        {
            return;
        }

        TextAsset csv = Resources.Load<TextAsset>(RESOURCE_NAME);
        if (csv == null)
        {
            throw new InvalidDataException("Missing skill balance CSV: " + CSV_ASSET_PATH + ". Run the initial exporter first.");
        }

        List<string[]> records = LunaCsv.Read(csv.text);
        List<LunaSkillBalanceRow> parsed = LunaSkillBalanceRow.ParseDocument(csv.text); // Validate before creating a partial framework table.
        var sourceRows = new Dictionary<SkillData, LunaSkillBalanceRow>();
        foreach (LunaSkillBalanceRow row in parsed)
        {
            SkillData source = Resources.Load<SkillData>(row.ResourcePath);
            if (source == null)
            {
                throw new InvalidDataException("Skill balance resource is missing: " + row.ResourcePath);
            }

            if (sourceRows.ContainsKey(source))
            {
                throw new InvalidDataException("Multiple skill rows map to " + row.ResourcePath);
            }

            sourceRows.Add(source, row);
        }
        SkillData[] allSources = Resources.LoadAll<SkillData>("ScriptableObjects/LunaSkills");
        if (allSources.Length != sourceRows.Count)
        {
            throw new InvalidDataException("Skill balance coverage differs from source assets.");
        }

        foreach (SkillData source in allSources)
        {
            if (!sourceRows.ContainsKey(source))
            {
                throw new InvalidDataException("Skill source has no CSV balance row: " + source.name);
            }
        }

        IDataTableManager manager = GameFrameworkEntry.GetModule<IDataTableManager>();
        IDataTable<LunaSkillBalanceRow> table = manager.CreateDataTable<LunaSkillBalanceRow>(TABLE_NAME);
        try
        {
            for (int i = 1; i < records.Count; i++)
            {
                if (!table.AddDataRow(LunaCsv.WriteRow(records[i]), null))
                {
                    throw new InvalidDataException("Game Framework rejected skill balance row " + (i + 1));
                }
            }

            mRowsBySource.Clear();
            foreach (KeyValuePair<SkillData, LunaSkillBalanceRow> pair in sourceRows)
            {
                mRowsBySource.Add(pair.Key, table.GetDataRow(pair.Value.ID));
            }

            Table = table;
        }
        catch
        {
            manager.DestroyDataTable(table);
            mRowsBySource.Clear();
            throw;
        }
    }

    public static LunaSkillBalanceRow GetRow(SkillData source)
    {
        Initialize();
        LunaSkillBalanceRow row;
        if (source != null && mRowsBySource.TryGetValue(source, out row))
        {
            return row;
        }

        throw new InvalidDataException("SkillData has no CSV balance row: " + (source != null ? source.name : "null"));
    }

    public static void Apply(SkillData source, SkillData runtimeView)
    {
        GetRow(source).ApplyTo(runtimeView);
    }
}
