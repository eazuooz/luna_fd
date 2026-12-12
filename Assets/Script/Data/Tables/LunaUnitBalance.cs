using System;
using System.Collections.Generic;
using System.IO;
using GameFramework;
using GameFramework.DataTable;
using UnityEngine;

/// <summary>CSV is the balance authority; saves overlay only mutable player progression.</summary>
public static class LunaUnitBalance
{
    public const string RESOURCE_NAME = "DataTables/UnitBalance";
    public const string CSV_ASSET_PATH = "Assets/Resources/DataTables/UnitBalance.csv";
    public const string TABLE_NAME = "UnitBalance";
    private static readonly Dictionary<ObjectData, LunaUnitBalanceRow> mRowsBySource = new Dictionary<ObjectData, LunaUnitBalanceRow>();
    public static IDataTable<LunaUnitBalanceRow> Table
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
            throw new InvalidDataException("Missing unit balance CSV: " + CSV_ASSET_PATH + ". Run the initial exporter first.");
        }

        List<string[]> records = LunaCsv.Read(csv.text);
        List<LunaUnitBalanceRow> parsed = LunaUnitBalanceRow.ParseDocument(csv.text); // Validate before creating a partial framework table.
        var sourceRows = new Dictionary<ObjectData, LunaUnitBalanceRow>();
        foreach (LunaUnitBalanceRow row in parsed)
        {
            ObjectData source = Resources.Load<ObjectData>(row.ResourcePath);
            if (source == null)
            {
                throw new InvalidDataException("Unit balance resource is missing: " + row.ResourcePath);
            }

            if (sourceRows.ContainsKey(source))
            {
                throw new InvalidDataException("Multiple unit rows map to " + row.ResourcePath);
            }

            sourceRows.Add(source, row);
        }
        IDataTableManager manager = GameFrameworkEntry.GetModule<IDataTableManager>();
        IDataTable<LunaUnitBalanceRow> table = manager.CreateDataTable<LunaUnitBalanceRow>(TABLE_NAME);
        try
        {
            for (int i = 1; i < records.Count; i++)
            {
                if (!table.AddDataRow(LunaCsv.WriteRow(records[i]), null))
                {
                    throw new InvalidDataException("Game Framework rejected unit balance row " + (i + 1));
                }
            }

            mRowsBySource.Clear();
            foreach (KeyValuePair<ObjectData, LunaUnitBalanceRow> pair in sourceRows)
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

    public static LunaUnitBalanceRow GetRow(ObjectData source)
    {
        Initialize();
        LunaUnitBalanceRow row;
        if (source != null && mRowsBySource.TryGetValue(source, out row))
        {
            return row;
        }

        throw new InvalidDataException("ObjectData has no CSV balance row: " + (source != null ? source.name : "null"));
    }

    public static void Apply(ObjectData source, ObjectData runtimeView)
    {
        GetRow(source).ApplyTo(runtimeView);
    }
}
