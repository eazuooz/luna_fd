using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityGameFramework.Runtime;

/// <summary>Native skill and equipment balance row. Art references and saved skill levels are not table fields.</summary>
public sealed class LunaSkillBalanceRow : DataRowBase
{
    // This explicit schema deliberately excludes Sprite/Prefab references and localized descriptions.
    public static readonly string[] BALANCE_FIELDS =
    {
        "type", "isMultiple", "mana", "passiveDelay", "activeDelay", "damage", "range", "splashRange",
        "coolTime", "stunTime", "burfTime", "probablity", "multipleSkillDamageBuff",
        "multipleSkillResistanceBuff", "coefficient", "levelUpPoint", "maxSummonCount", "ableSkill"
    };
    public static readonly string[] HEADER = buildHeader();
    private static readonly FieldInfo[] mFields = buildFields();
    private object[] mValues;
    private int mID;
    public override int ID => mID;
    public string Key
    {
        get; private set;
    }
    public string ResourcePath
    {
        get; private set;
    }

    public override bool ParseDataRow(string dataRowString, object userData)
    {
        List<string[]> rows = LunaCsv.Read(dataRowString);
        if (rows.Count != 1)
        {
            throw new InvalidDataException("Expected one skill balance CSV record.");
        }

        ParseCells(rows[0]);
        return true;
    }

    public void ParseCells(string[] cells)
    {
        if (cells.Length != HEADER.Length)
        {
            throw new InvalidDataException("Skill balance row has " + cells.Length + " columns; expected " + HEADER.Length + ".");
        }

        mID = int.Parse(cells[0], NumberStyles.Integer, CultureInfo.InvariantCulture);
        if (mID <= 0)
        {
            throw new InvalidDataException("Skill balance RowId must be positive.");
        }

        Key = cells[1];
        if (Key.Length != 32 || !Guid.TryParseExact(Key, "N", out _))
        {
            throw new InvalidDataException("Skill balance Key must be the source asset GUID.");
        }

        ResourcePath = cells[2];
        if (string.IsNullOrWhiteSpace(ResourcePath) || ResourcePath.Contains("\\") || ResourcePath.StartsWith("/") || ResourcePath.Contains(".."))
        {
            throw new InvalidDataException("Invalid skill resource path: " + ResourcePath);
        }

        mValues = new object[mFields.Length];
        for (int i = 0; i < mFields.Length; i++)
        {
            try
            {
                mValues[i] = parseValue(mFields[i].FieldType, cells[i + 3]);
            }
            catch (Exception exception) { throw new InvalidDataException("Skill " + Key + " has invalid " + mFields[i].Name + ": " + cells[i + 3], exception); }
        }
        if ((int)GetValue("mana") < 0 || (int)GetValue("maxSummonCount") < 0)
        {
            throw new InvalidDataException("Skill mana and summon limits cannot be negative: " + Key);
        }

        foreach (string field in new[] { "passiveDelay", "activeDelay", "range", "splashRange", "coolTime", "stunTime", "burfTime" })
        {
            if ((float)GetValue(field) < 0f)
            {
                throw new InvalidDataException("Skill " + field + " cannot be negative: " + Key);
            }
        }

        float probability = (float)GetValue("probablity");
        if (probability < 0f || probability > 100f)
        {
            throw new InvalidDataException("Skill probability must be a percentage in [0,100]: " + Key);
        }
    }

    public void ApplyTo(SkillData target)
    {
        if (target == null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        for (int i = 0; i < mFields.Length; i++)
        {
            mFields[i].SetValue(target, mValues[i]);
        }
    }

    public object GetValue(string field)
    {
        int index = Array.IndexOf(BALANCE_FIELDS, field);
        if (index < 0)
        {
            throw new ArgumentException("Unknown balance field: " + field);
        }

        return mValues[index];
    }

    public static string[] Capture(int rowID, string key, string resourcePath, SkillData source)
    {
        var cells = new string[HEADER.Length];
        cells[0] = rowID.ToString(CultureInfo.InvariantCulture);
        cells[1] = key;
        cells[2] = resourcePath;
        for (int i = 0; i < mFields.Length; i++)
        {
            object value = mFields[i].GetValue(source);
            if (value is float number)
            {
                cells[i + 3] = number.ToString("R", CultureInfo.InvariantCulture);
            }
            else if (value is bool bBoolean)
            {
                cells[i + 3] = bBoolean ? "true" : "false";
            }
            else if (mFields[i].FieldType.IsEnum)
            {
                cells[i + 3] = Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                cells[i + 3] = Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }
        return cells;
    }

    public static List<LunaSkillBalanceRow> ParseDocument(string text)
    {
        List<string[]> records = LunaCsv.Read(text);
        if (records.Count < 2)
        {
            throw new InvalidDataException("Skill balance CSV requires a header and at least one row.");
        }

        if (records[0].Length != HEADER.Length)
        {
            throw new InvalidDataException("Skill balance CSV schema width differs.");
        }

        for (int i = 0; i < HEADER.Length; i++)
        {
            if (records[0][i] != HEADER[i])
            {
                throw new InvalidDataException("Skill balance column " + i + " must be " + HEADER[i] + ".");
            }
        }

        var rows = new List<LunaSkillBalanceRow>();
        var ids = new HashSet<int>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var paths = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 1; i < records.Count; i++)
        {
            var row = new LunaSkillBalanceRow();
            row.ParseCells(records[i]);
            if (!ids.Add(row.ID) || !keys.Add(row.Key) || !paths.Add(row.ResourcePath))
            {
                throw new InvalidDataException("Duplicate skill RowId, Key or ResourcePath at CSV row " + (i + 1) + ".");
            }

            rows.Add(row);
        }
        return rows;
    }

    private static object parseValue(Type type, string text)
    {
        if (type == typeof(float))
        {
            float value = float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new FormatException("Non-finite balance value.");
            }

            return value;
        }
        if (type == typeof(int))
        {
            return int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        if (type == typeof(bool))
        {
            return bool.Parse(text);
        }

        if (type.IsEnum)
        {
            int value = int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
            if (!Enum.IsDefined(type, value))
            {
                throw new FormatException("Undefined enum value.");
            }

            return Enum.ToObject(type, value);
        }
        throw new InvalidOperationException("Unsupported balance schema type " + type);
    }

    private static string[] buildHeader()
    {
        var header = new string[BALANCE_FIELDS.Length + 3];
        header[0] = "RowId";
        header[1] = "Key";
        header[2] = "ResourcePath";
        Array.Copy(BALANCE_FIELDS, 0, header, 3, BALANCE_FIELDS.Length);
        return header;
    }

    private static FieldInfo[] buildFields()
    {
        var fields = new FieldInfo[BALANCE_FIELDS.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            fields[i] = (((typeof(SkillData).GetField(BALANCE_FIELDS[i], BindingFlags.Instance | BindingFlags.Public)) is { } coalescedValue1) ? (FieldInfo)coalescedValue1 : throw new InvalidOperationException("SkillData balance field removed: " + BALANCE_FIELDS[i]));
        }

        return fields;
    }
}
