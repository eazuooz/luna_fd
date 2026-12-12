using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luna.Gameplay;

[CreateAssetMenu(fileName = "PlayerVar", menuName = "Scriptable Object Asset/PlayerVar")]
public class PlayerData : ScriptableObject//SingletonSO<PlayerData>
{
    #region PLAYER_INFO
    /// <summary>
    /// ITEM NUMBER와 맞춰주세요!
    /// </summary>
    public enum ELunaSkin
    {
        Basic,
        Wood,
        SkullAx,
        Slime,
        Rich,
        Dragon,
        Lene,
    }

    public List<string> UnitNamesInDeck
        = new List<string>();

    [UnityEngine.Serialization.FormerlySerializedAs("IsBegining")]
    public bool bBeginning = true;
    public string SaveStageName;


    [HideInInspector]
    private const int MAX_LUNA_LEVEL = 20;
    private const int MAX_LUNA_MOVE_SPEED_LEVEL = 5;
    private const int MAX_GOLD_SPEED_LEVEL = 20;
    private const int MAX_TOWER_HP_LEVEL = 10;
    private const int MAX_AURORA_LEVEL = 3;
    private const int MAX_UNIT_MOVE_SPEED_LEVEL = 5;
    private const int MAX_LUNA_REVIVAL_TIME_LEVEL = 3;

    public int RewardGold = 0;
    public int Gold = LunaEconomy.STARTING_GOLD;
    public int StarStone;
    public int UnlockedFloor = 1;
    [UnityEngine.Serialization.FormerlySerializedAs("CampaignComplete")]
    public bool bCampaignComplete;
    public List<string> ClearedDungeons = new List<string>();
    public List<EndlessRecord> EndlessRecords = new List<EndlessRecord>();

    [System.Serializable]
    public sealed class EndlessRecord
    {
        public string stage;
        public int floor;
    }

    public int BestEndlessFloor(string stage) => (((EndlessRecords.Find(record => record.stage == stage)?.floor) is { } coalescedValue1) ? (int)coalescedValue1 : (int)(0));

    public int RecordEndlessFloor(string stage, int floor)
    {
        EndlessRecord record = EndlessRecords.Find(value => value.stage == stage);
        int previous = (((record?.floor) is { } coalescedValue2) ? (int)coalescedValue2 : (int)(0));
        if (floor <= previous)
        {
            return previous;
        }

        if (record == null)
        {
            var newRecord = new EndlessRecord();
            newRecord.stage = stage;
            newRecord.floor = floor;
            EndlessRecords.Add(newRecord);
        }
        else
        {
            record.floor = floor;
        }

        return previous;
    }

    public int LunaLevel = 1;
    public int LunaMoveSpeedLevel = 1;
    public int GoldSpeedLevel = 1;
    public int TowerHPLevel = 1;
    public int AuroraLevel = 1;
    public int UnitMoveSpeedLevel = 1;
    public int LunaReviveTimeLevel = 1;

    //EQUIP
    public ELunaSkin SkinType = ELunaSkin.Basic;

    public void ReleaseUnitNameDeck()
    {
        UnitNamesInDeck.Clear();

        for (int i = 0; i < 6; i++)
        {
            UnitNamesInDeck.Add(null);
        }
    }

    public string GetStringSkinType()
    {
        string returnStr = "";

        switch (SkinType)
        {
            case ELunaSkin.Basic:
                {
                    returnStr = "Basic";
                }
                break;
            case ELunaSkin.Wood:
                {
                    returnStr = "Wood";
                }
                break;
            case ELunaSkin.SkullAx:
                {
                    returnStr = "Skull";
                }
                break;
            case ELunaSkin.Slime:
                {
                    returnStr = "Slime";
                }
                break;
            case ELunaSkin.Rich:
                {
                    returnStr = "Rich";
                }
                break;
            case ELunaSkin.Dragon:
                {
                    returnStr = "Dragon";
                }
                break;
            case ELunaSkin.Lene:
                {
                    returnStr = "Lene";
                }
                break;
            default:
                break;
        }

        return returnStr;
    }

    [HideInInspector]
    public GameObject PlayerPrefab;

    #endregion

    #region LEVEL UP
    public bool TrySpendGold(int cost)
    {
        if (cost < 0 || Gold < cost)
        {
            return false;
        }

        int resultGold = Gold - cost;
        if (resultGold < 0)
        {
            return false;
        }

        Gold = resultGold;
        return true;
    }
    public bool LunaLevelUp(int cost)
    {
        if (LunaLevel >= MAX_LUNA_LEVEL || !TrySpendGold(cost))
        {
            return false;
        }

        LunaLevel++;
        return true;
    }
    public bool LunaMoveSpeedLevelUp(int cost)
    {
        if (LunaMoveSpeedLevel >= MAX_LUNA_MOVE_SPEED_LEVEL || !TrySpendGold(cost))
        {
            return false;
        }

        LunaMoveSpeedLevel++;
        return true;
    }
    public bool GoldSpeedLevelUp(int cost)
    {
        if (GoldSpeedLevel >= MAX_GOLD_SPEED_LEVEL || !TrySpendGold(cost))
        {
            return false;
        }

        GoldSpeedLevel++;
        return true;
    }
    public bool TowerHpLevelUp(int cost)
    {
        if (TowerHPLevel >= MAX_TOWER_HP_LEVEL || !TrySpendGold(cost))
        {
            return false;
        }

        TowerHPLevel++;
        return true;
    }
    public bool AuroraLevelUp(int cost)
    {
        if (AuroraLevel >= MAX_AURORA_LEVEL || !TrySpendGold(cost))
        {
            return false;
        }

        AuroraLevel++;
        return true;
    }
    public bool UnitMoveSpeedLevelUp(int cost)
    {
        if (UnitMoveSpeedLevel >= MAX_UNIT_MOVE_SPEED_LEVEL || !TrySpendGold(cost))
        {
            return false;
        }

        UnitMoveSpeedLevel++;
        return true;
    }
    public bool LunaReviveTimeLevelUp(int cost)
    {
        if (LunaReviveTimeLevel >= MAX_LUNA_REVIVAL_TIME_LEVEL || !TrySpendGold(cost))
        {
            return false;
        }

        LunaReviveTimeLevel++;
        return true;
    }

    #endregion
    #region ITEM


    #endregion
    #region SKILL
    public List<string> equippedSkill
        = new List<string>(3);
    #endregion
    #region FUNC
    public void ValidateDefaults()
    {
        UnlockedFloor = Mathf.Clamp(UnlockedFloor, 1, 30);
        if (ClearedDungeons is null)
        {
            ClearedDungeons = new List<string>();
        }
        if (EndlessRecords is null)
        {
            EndlessRecords = new List<EndlessRecord>();
        }
        EndlessRecords.RemoveAll(record => record == null || string.IsNullOrWhiteSpace(record.stage) || record.floor <= 0);
        if (string.IsNullOrEmpty(SaveStageName) || Resources.Load<GameObject>("Prefabs/10Stage/" + SaveStageName) == null)
        {
            SaveStageName = "Stage01-01";
        }

        string[] defaultDeck = { "Lene", "Alice", "Dren", "Tira", "PorongSword", "PorongArcher" };
        if (UnitNamesInDeck == null)
        {
            UnitNamesInDeck = new List<string>();
        }

        while (UnitNamesInDeck.Count < 6)
        {
            UnitNamesInDeck.Add(defaultDeck[UnitNamesInDeck.Count]);
        }

        if (UnitNamesInDeck.Count > 6)
        {
            UnitNamesInDeck.RemoveRange(6, UnitNamesInDeck.Count - 6);
        }

        for (int i = 0; i < 6; i++)
        {
            if (string.IsNullOrEmpty(UnitNamesInDeck[i]))
            {
                continue;
            }

            string path = (i < 4 ? "Prefabs/01Heroes/" : "Prefabs/02Soldiers/") + UnitNamesInDeck[i];
            if (Resources.Load<GameObject>(path) == null)
            {
                UnitNamesInDeck[i] = defaultDeck[i];
            }
        }
        string[] defaultSkills = { "FireBall", "Thunder", "Healing" };
        if (equippedSkill == null)
        {
            equippedSkill = new List<string>();
        }

        while (equippedSkill.Count < 3)
        {
            equippedSkill.Add(defaultSkills[equippedSkill.Count]);
        }

        if (equippedSkill.Count > 3)
        {
            equippedSkill.RemoveRange(3, equippedSkill.Count - 3);
        }

        for (int i = 0; i < 3; i++)
        {
            if (string.IsNullOrEmpty(equippedSkill[i]) || Resources.Load<SkillData>("ScriptableObjects/LunaSkills/" + equippedSkill[i]) == null)
            {
                equippedSkill[i] = defaultSkills[i];
            }
        }

        LunaLevel = Mathf.Clamp(LunaLevel, 1, MAX_LUNA_LEVEL);
        LunaMoveSpeedLevel = Mathf.Clamp(LunaMoveSpeedLevel, 1, MAX_LUNA_MOVE_SPEED_LEVEL);
        GoldSpeedLevel = Mathf.Clamp(GoldSpeedLevel, 1, MAX_GOLD_SPEED_LEVEL);
        TowerHPLevel = Mathf.Clamp(TowerHPLevel, 1, MAX_TOWER_HP_LEVEL);
        AuroraLevel = Mathf.Clamp(AuroraLevel, 1, MAX_AURORA_LEVEL);
        UnitMoveSpeedLevel = Mathf.Clamp(UnitMoveSpeedLevel, 1, MAX_UNIT_MOVE_SPEED_LEVEL);
        LunaReviveTimeLevel = Mathf.Clamp(LunaReviveTimeLevel, 1, MAX_LUNA_REVIVAL_TIME_LEVEL);
        SkinType = (ELunaSkin)Mathf.Clamp((int)SkinType, 0, 6);
        PlayerPrefab = null;
    }

    public void SetCurPlayer()
    {
        PlayerPrefab = LunaSession.Current.Players[(int)SkinType];
    }
    public GameObject CurPlayer()
    {
        if (PlayerPrefab == null)
        {
            return LunaSession.Current.Players[0];
        }
        else
        {
            return PlayerPrefab;
        }
    }
    #endregion
}
