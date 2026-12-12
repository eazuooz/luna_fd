using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GameFramework;
using GameFramework.DataTable;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    public enum ELunaStageKind
    {
        Basic, Boss, Endless
    }
    public sealed class LunaStageRow : DataRowBase
    {
        public static readonly string[] HEADER = { "RowId", "Key", "Kind", "DisplayName", "Width", "TimeLimit", "StartGold", "Gold", "RandomY", "IsBossStage", "Background", "AllyTower", "EnemyTower", "Boss", "FirstClearGold", "FirstClearStones", "UnlockAfter", "RecommendedLevel", "ObjectiveHealth", "ObjectiveAttack", "Tip", "WaveHealth", "WaveAttack", "StartMana" };
        private int mID;
        public override int ID => mID;
        public string Key;
        public string DisplayName;
        public string Background;
        public string AllyTower;
        public string EnemyTower;
        public string Boss;
        public ELunaStageKind Kind;
        public float Width;
        public float TimeLimit;
        public float ObjectiveHealth;
        public float ObjectiveAttack;
        public float WaveHealth;
        public float WaveAttack;
        public int StartGold;
        public int StartMana;
        public int Gold;
        public int FirstClearGold;
        public int FirstClearStones;
        public int UnlockAfter;
        public int RecommendedLevel;
        public string Tip;
        public bool bRandomY;
        public bool bIsBossStage;
        public override bool ParseDataRow(string source, object userData)
        {
            string[] c = StageCsv.Cells(source, HEADER.Length);
            mID = StageCsv.Positive(c[0]);
            Key = c[1];
            int kind = StageCsv.Integer(c[2]);
            if (!Enum.IsDefined(typeof(ELunaStageKind), kind))
            {
                throw new InvalidDataException("Unknown stage kind.");
            }

            Kind = (ELunaStageKind)kind;
            DisplayName = c[3];
            Width = StageCsv.Number(c[4]);
            TimeLimit = StageCsv.Number(c[5]);
            StartGold = StageCsv.Integer(c[6]);
            Gold = StageCsv.Integer(c[7]);
            bRandomY = StageCsv.Boolean(c[8]);
            bIsBossStage = StageCsv.Boolean(c[9]);
            Background = c[10];
            AllyTower = c[11];
            EnemyTower = c[12];
            Boss = c[13];
            FirstClearGold = StageCsv.Integer(c[14]);
            FirstClearStones = StageCsv.Integer(c[15]);
            UnlockAfter = StageCsv.Integer(c[16]);
            RecommendedLevel = StageCsv.Positive(c[17]);
            ObjectiveHealth = StageCsv.Number(c[18]);
            ObjectiveAttack = StageCsv.Number(c[19]);
            Tip = c[20];
            WaveHealth = StageCsv.Number(c[21]);
            WaveAttack = StageCsv.Number(c[22]);
            StartMana = StageCsv.Integer(c[23]);
            if (string.IsNullOrWhiteSpace(Key) || Width <= 0 || TimeLimit < 30 || TimeLimit > 180 ||
                StartGold < 0 || StartGold > 100 || StartMana < 0 || StartMana > 100 ||
                Gold < 0 || Gold > 100000 || FirstClearGold < 0 ||
                FirstClearGold > 100000 || FirstClearStones < 0 || FirstClearStones > 1000 ||
                UnlockAfter < 0 || UnlockAfter > 30 || RecommendedLevel > 20 ||
                ObjectiveHealth <= 0 || ObjectiveAttack <= 0 || WaveHealth <= 0 || WaveAttack <= 0 || string.IsNullOrWhiteSpace(Tip))
            {
                throw new InvalidDataException("Invalid stage settings: " + Key);
            }

            return true;
        }
    }
    public sealed class LunaStageWaveRow : DataRowBase
    {
        public static readonly string[] HEADER = { "RowId", "StageId", "Phase", "Prefab", "Count", "Level", "Order", "At" };
        private int mID;
        public override int ID => mID;
        public int StageID;
        public int Count;
        public int Level;
        public int Order;
        public float At;
        public string Phase;
        public string Prefab;
        public override bool ParseDataRow(string source, object userData)
        {
            string[] c = StageCsv.Cells(source, HEADER.Length);
            mID = StageCsv.Positive(c[0]);
            StageID = StageCsv.Positive(c[1]);
            Phase = c[2];
            Prefab = c[3];
            Count = StageCsv.Positive(c[4]);
            Level = StageCsv.Integer(c[5]);
            Order = StageCsv.Integer(c[6]);
            At = StageCsv.Number(c[7]);
            if ((Phase != "Start" && Phase != "Timed" && Phase != "Endless" && Phase != "BossPhase") ||
                Level < 1 || Level > 30 || Order < 0 || Count > 8 || At < 0 || Prefab.Length == 0)
            {
                throw new InvalidDataException("Invalid stage wave: " + mID);
            }

            return true;
        }
    }
    public sealed class LunaStageRewardRow : DataRowBase
    {
        public static readonly string[] HEADER = { "RowId", "StageId", "Trigger", "Item", "Probability" };
        private int mID;
        public override int ID => mID;
        public int StageID;
        public string Trigger;
        public string Item;
        public float Probability;
        public override bool ParseDataRow(string source, object userData)
        {
            string[] c = StageCsv.Cells(source, HEADER.Length);
            mID = StageCsv.Positive(c[0]);
            StageID = StageCsv.Positive(c[1]);
            Trigger = c[2];
            Item = c[3];
            Probability = StageCsv.Number(c[4]);
            if ((Trigger != "Victory" && Trigger != "FirstClear" && Trigger != "Monster" && Trigger != "EndlessBoss") || Item.Length == 0 || Probability < 0 || Probability > 1)
            {
                throw new InvalidDataException("Invalid stage reward: " + mID);
            }

            return true;
        }
    }
    internal static class StageCsv
    {
        internal static string[] Cells(string source, int width)
        {
            List<string[]> rows = LunaCsv.Read(source);
            if (rows.Count != 1 || rows[0].Length != width)
            {
                throw new InvalidDataException("Invalid stage CSV record width.");
            }

            return rows[0];
        }
        internal static int Integer(string value) => int.Parse(value, CultureInfo.InvariantCulture);
        internal static int Positive(string value)
        {
            int n = Integer(value);
            if (n <= 0)
            {
                throw new InvalidDataException("Expected positive row ID/count.");
            }
            return n;
        }
        internal static float Number(string value)
        {
            float n = float.Parse(value, CultureInfo.InvariantCulture);
            if (float.IsNaN(n) || float.IsInfinity(n))
            {
                throw new InvalidDataException("Non-finite stage value.");
            }

            return n;
        }
        internal static bool Boolean(string value)
        {
            if (value != "0" && value != "1")
            {
                throw new InvalidDataException("Stage boolean must be 0 or 1.");
            }

            return value == "1";
        }
    }
    /// <summary>Native DataTables are the sole source of stage rules, waves and reward probabilities.</summary>
    public static class LunaStageTables
    {
        public static IDataTable<LunaStageRow> Stages
        {
            get; private set;
        }
        public static IDataTable<LunaStageWaveRow> Waves
        {
            get; private set;
        }
        public static IDataTable<LunaStageRewardRow> Rewards
        {
            get; private set;
        }
        private static readonly Dictionary<string, LunaStageRow> mByKey = new Dictionary<string, LunaStageRow>(StringComparer.Ordinal);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Stages = null;
            Waves = null;
            Rewards = null;
            mByKey.Clear();
        }
        internal static void ReleaseRuntimeTables() => Reset();
        public static void Initialize()
        {
            if (Stages != null)
            {
                return;
            }

            IDataTableManager manager = GameFrameworkEntry.GetModule<IDataTableManager>();
            IDataTable<LunaStageRow> stages = null;
            IDataTable<LunaStageWaveRow> waves = null;
            IDataTable<LunaStageRewardRow> rewards = null;
            try
            {
                stages = Load<LunaStageRow>("Stages", LunaStageRow.HEADER);
                waves = Load<LunaStageWaveRow>("StageWaves", LunaStageWaveRow.HEADER);
                rewards = Load<LunaStageRewardRow>("StageRewards", LunaStageRewardRow.HEADER);
                foreach (LunaStageRow row in stages.GetAllDataRows())
                {
                    if (mByKey.ContainsKey(row.Key))
                    {
                        throw new InvalidDataException("Duplicate stage key " + row.Key);
                    }

                    mByKey.Add(row.Key, row);
                    RequireAsset<GameObject>(row.Background);
                    if (row.Kind == ELunaStageKind.Basic)
                    {
                        RequireAsset<GameObject>(row.AllyTower);
                        RequireAsset<GameObject>(row.EnemyTower);
                    }
                    if (row.Kind == ELunaStageKind.Boss)
                    {
                        RequireAsset<GameObject>(row.Boss);
                    }
                }
                foreach (LunaStageWaveRow row in waves.GetAllDataRows())
                {
                    if (!stages.HasDataRow(row.StageID))
                    {
                        throw new InvalidDataException("Wave references missing stage.");
                    }
                }
                foreach (LunaStageRewardRow row in rewards.GetAllDataRows())
                {
                    if (!stages.HasDataRow(row.StageID))
                    {
                        throw new InvalidDataException("Reward references missing stage.");
                    }

                    RequireAsset<ItemData>(row.Item);
                }
                foreach (LunaStageRow stage in stages.GetAllDataRows())
                {
                    ValidateWavePlan(stage, Array.FindAll(waves.GetAllDataRows(), wave => wave.StageID == stage.ID));
                }

                Stages = stages;
                Waves = waves;
                Rewards = rewards;
            }
            catch
            {
                if (stages != null)
                {
                    manager.DestroyDataTable(stages);
                }

                if (waves != null)
                {
                    manager.DestroyDataTable(waves);
                }

                if (rewards != null)
                {
                    manager.DestroyDataTable(rewards);
                }

                mByKey.Clear();
                throw;
            }
        }
        public static void ValidateWavePlan(LunaStageRow stage, IEnumerable<LunaStageWaveRow> plan)
        {
            var groups = new Dictionary<float, int>();
            foreach (LunaStageWaveRow wave in plan)
            {
                UnitView view = RequireAsset<GameObject>(wave.Prefab).GetComponent<UnitView>();
                if (view == null || view.Definition == null || view.Definition.UnitSide != EUnitSide.Enemy)
                {
                    throw new InvalidDataException("Wave must spawn an authored enemy: " + wave.Prefab);
                }

                bool bValid;
                switch (stage.Kind)
                {
                    case ELunaStageKind.Basic:
                        bValid = (wave.Phase == "Start" && wave.At == 0) ||
                            (wave.Phase == "Timed" && wave.At > 0 && wave.At < stage.TimeLimit);
                        break;
                    case ELunaStageKind.Endless:
                        bValid = wave.Phase == "Endless" && wave.At == 0 && wave.Order < 5;
                        break;
                    default:
                        bValid = wave.Phase == "BossPhase" && wave.At > 0 && wave.At < 1;
                        break;
                }
                if (!bValid)
                {
                    throw new InvalidDataException("Wave timing does not match stage " + stage.Key + ": " + wave.ID);
                }

                float trigger = stage.Kind == ELunaStageKind.Endless ? wave.Order : wave.At;
                int count;
                groups.TryGetValue(trigger, out count);
                groups[trigger] = count + wave.Count;
                if (groups[trigger] > 8)
                {
                    throw new InvalidDataException("Encounter burst exceeds eight enemies: " + stage.Key);
                }
            }
            if (stage.Kind == ELunaStageKind.Basic && (!groups.ContainsKey(0) || groups.Count < 2))
            {
                throw new InvalidDataException("Campaign needs an opener and timed waves: " + stage.Key);
            }

            if (stage.Kind == ELunaStageKind.Endless && groups.Count != 5)
            {
                throw new InvalidDataException("Endless needs five authored floor patterns: " + stage.Key);
            }

            if (stage.Kind == ELunaStageKind.Boss && groups.Count != 2)
            {
                throw new InvalidDataException("Boss needs two distinct health thresholds: " + stage.Key);
            }
        }
        internal static IDataTable<T> Load<T>(string name, string[] header) where T : class, IDataRow, new()
        {
            TextAsset csv = Resources.Load<TextAsset>("DataTables/" + name);
            if (csv == null)
            {
                throw new InvalidDataException("Missing CSV DataTables/" + name);
            }

            List<string[]> records = LunaCsv.Read(csv.text);
            if (records.Count == 0 || records[0].Length != header.Length)
            {
                throw new InvalidDataException("Invalid " + name + " header.");
            }

            for (int i = 0; i < header.Length; i++)
            {
                if (records[0][i] != header[i])
                {
                    throw new InvalidDataException("Invalid " + name + " column: " + header[i]);
                }
            }

            IDataTableManager manager = GameFrameworkEntry.GetModule<IDataTableManager>();
            IDataTable<T> table = manager.CreateDataTable<T>(name);
            try
            {
                for (int i = 1; i < records.Count; i++)
                {
                    if (!table.AddDataRow(LunaCsv.WriteRow(records[i]), null))
                    {
                        throw new InvalidDataException("Rejected " + name + " row " + i);
                    }
                }

                return table;
            }
            catch { manager.DestroyDataTable(table); throw; }
        }
        public static T RequireAsset<T>(string path) where T : UnityEngine.Object
        {
            if (string.IsNullOrWhiteSpace(path) || path.Contains("..") || path.Contains("\\"))
            {
                throw new InvalidDataException("Invalid resource path: " + path);
            }

            return (((Resources.Load<T>(path)) is { } coalescedValue1) ? (T)coalescedValue1 : throw new InvalidDataException("Missing resource: " + path));
        }
        public static LunaStageRow Get(string key)
        {
            Initialize();
            LunaStageRow row;
            if (mByKey.TryGetValue(key, out row))
            {
                return row;
            }

            throw new InvalidDataException("Unknown stage key: " + key);
        }
        public static List<LunaStageWaveRow> GetWaves(int stageID, string phase)
        {
            Initialize();
            var result = new List<LunaStageWaveRow>();
            foreach (LunaStageWaveRow row in Waves.GetAllDataRows())
            {
                if (row.StageID == stageID && row.Phase == phase)
                {
                    result.Add(row);
                }
            }

            result.Sort((a, b) =>
            {
                int timing = phase == "BossPhase" ? b.At.CompareTo(a.At) : a.At.CompareTo(b.At);
                if (timing != 0)
                {
                    return timing;
                }

                int order = a.Order.CompareTo(b.Order);
                return order != 0 ? order : a.ID.CompareTo(b.ID);
            });
            return result;
        }
        public static bool IsUnlocked(LunaStageRow stage, PlayerData player)
        {
            if (stage.Kind == ELunaStageKind.Basic)
            {
                return stage.ID <= player.UnlockedFloor;
            }

            return stage.UnlockAfter == 0 || player.UnlockedFloor > stage.UnlockAfter ||
                (stage.UnlockAfter == 30 && player.bCampaignComplete);
        }
        public static List<LunaStageRewardRow> GetRewards(int stageID, string trigger)
        {
            Initialize();
            var result = new List<LunaStageRewardRow>();
            foreach (LunaStageRewardRow row in Rewards.GetAllDataRows())
            {
                if (row.StageID == stageID && row.Trigger == trigger)
                {
                    result.Add(row);
                }
            }

            return result;
        }
    }
}
