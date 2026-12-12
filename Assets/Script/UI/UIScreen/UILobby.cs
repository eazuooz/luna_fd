using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luna.Gameplay;
using UnityEngine.UI;
using UnityEngine.SceneManagement;


public class UILobby : UILuna
{
    public bool IsProfileReady
    {
        get; private set;
    }



    public void OnResponse(object obj)
    {
        setStageInfo();
    }


    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        IsProfileReady = false;


        LunaSession.Current.CurrentStageName
            = LunaDataTable.Instance.playerData.SaveStageName;


        setStageInfo();

        UpdateLunaProfile();

        LunaSession.Current.CurrentStageChanged += OnResponse;
    }





    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);

    }



    protected override void OnClose(bool bShutdown, object userData)
    {
        try
        {
            IsProfileReady = false;
            if (LunaSession.Current != null)
            {
                LunaSession.Current.CurrentStageChanged -= OnResponse;
            }
        }
        finally { base.OnClose(bShutdown, userData); }
    }

    public void OnClickCharacterList()
    {
        LunaUI.Open(EUI_TYPE.CHARACTERLIST);
    }

    public void OnClickUpgrade()
    {
        LunaUI.Open(EUI_TYPE.GOODS);
        LunaUI.Open(EUI_TYPE.UPGRADE);
    }

    public void OnClickAdventure()
    {
        LunaUI.Open(EUI_TYPE.ADVENTURE);
    }
    public void OnClickShop()
    {
        LunaUI.Open(EUI_TYPE.GAMESHOP);
    }
    public void OnClickSelectDungeon()
    {
        LunaUI.Open(EUI_TYPE.SELECTSTAGE);
    }
    public void OnClickInventory()
    {
        LunaUI.Open(EUI_TYPE.INVENTORY);
    }

    private void moveLobbyUnits()
    {
        foreach (GameObject unit in LunaSession.Current.lobbyUnits)
        {
            if (unit != null)
            {
                unit.GetComponent<UnitLogic>().unitState.bIsLobbyStartMove = true;
            }
        }
    }

    private void loadStage()
    {
        PlayerData profile = LunaDataTable.Instance.playerData;
        LunaStageRow stage = LunaStageTables.Get(profile.SaveStageName);
        string key = LunaStageTables.IsUnlocked(stage, profile) ? stage.Key : "Stage01-01";
        LunaSession.Current.CurrentStageName = key;
        LunaSession.Current.SetStagePrefab(key);
    }

    private void moveGameScene()
    {
        LunaScenes.FadeIn(1.5f, () =>
        {
            LunaScenes.Load("Game");
        });
    }

    public void OnClickStart()
    {
        loadStage();

        LunaScenes.CurrentLobbyGame?.OpenDoor();

        moveLobbyUnits();
        moveGameScene();
    }

    public void PushPopupUI()
    {
        LunaUI.Open(EUI_TYPE.POPUP);
    }

    private void setStageInfo()
    {
        Text stageName
            = LunaUIViews.FindComponentByChildObject<Text>(this.gameObject, "DungeonText");

        stageName.text = LunaSession.Current.CurrentStageLevelString("지하 ");

    }

    public void OnClickLunaProfile()
    {
        LunaUI.Open(EUI_TYPE.UPGRADE);
    }

    public void UpdateLunaProfile()
    {
        Transform lunaProfile = transform.Find("Luna");
        Text levelText
            = lunaProfile.Find("NameBackImage")
            .Find("LevelText").GetComponent<Text>();

        // Lobby actors load asynchronously; profile data already exists in the session.
        levelText.text = "LV ​<color=#D1A606>" + LunaDataTable.Instance.playerData.LunaLevel.ToString() + "</color>";

        List<GameObject> skillObjects = new List<GameObject>();
        skillObjects.Add(lunaProfile.Find("LunaImage").Find("Skill_01").gameObject);
        skillObjects.Add(lunaProfile.Find("LunaImage").Find("Skill_02").gameObject);
        skillObjects.Add(lunaProfile.Find("LunaImage").Find("Skill_03").gameObject);

        int i = 0;
        foreach (GameObject obj in skillObjects)
        {
            string skillName = LunaDataTable.Instance.playerData.equippedSkill[i];
            SkillData skillData = LunaDataTable.Instance.skiiTable[skillName];

            obj.GetComponent<Image>().sprite = skillData.skillImage;
            i++;
        }

        int itemNumber = (int)LunaDataTable.Instance.playerData.SkinType;
        EquipDesignItemData data = LunaDataTable.Instance.itemTable[itemNumber] as EquipDesignItemData;

        GameObject design = lunaProfile.Find("LunaImage").Find("EquipDesign_00").gameObject;
        GameObject weapon = lunaProfile.Find("LunaImage").Find("EquipDesign_01").gameObject;
        GameObject shiled = lunaProfile.Find("LunaImage").Find("EquipDesign_02").gameObject;
        GameObject ring = lunaProfile.Find("LunaImage").Find("EquipDesign_03").gameObject;


        design.GetComponent<Image>().sprite
            = LunaUIViews.CreateSpriteOrNull(data.equipIcon);

        weapon.GetComponent<Image>().sprite
            = LunaUIViews.CreateSpriteOrNull(data.weapon);

        shiled.GetComponent<Image>().sprite
            = LunaUIViews.CreateSpriteOrNull(data.shield);

        ring.GetComponent<Image>().sprite
            = LunaUIViews.CreateSpriteOrNull(data.ring);
        IsProfileReady = true;
    }
}
