using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Luna.Gameplay;
using Spine;
using Spine.Unity;
using UnityEngine.UI;



public class UICharacterButton : MonoBehaviour
{
    private ObjectData mObserved;
    private void OnDestroy()
    {
        if (mObserved != null)
        {
            mObserved.Changed -= OnResponse;
        }
    }
    public GameObject characterObj;
    private GameObject mCharacterUI;
    private GameObject mCharacterBg;
    private GameObject mInstCharBg;
    private GameObject mInstCharacterUI;

    private GameObject[] mStarts;
    private string mPrefabDir;
    public GameObject CharacterUI
    {
        get
        {
            return mCharacterUI;
        }
    }
    public GameObject CharacterBg
    {
        get
        {
            return mCharacterBg;
        }
    }


    public void OnResponse(object obj)
    {
        updateStarImgae();
        updateCardCount();
        updateLevelText();
    }

    public void SetCharacterPrefab(EUnitType type, string name)
    {
        switch (type)
        {
            case EUnitType.Hero:
                {
                    characterObj
                        = Resources.Load<GameObject>("Prefabs/01Heroes/" + name);
                }
                break;
            case EUnitType.Soldier:
                {
                    characterObj
                        = Resources.Load<GameObject>("Prefabs/02Soldiers/" + name);
                }
                break;
            default:
                break;
        }

    }
    public void SetUICharacter(string charName)
    {
        if (characterObj == null)
        {
            return;
        }

        mPrefabDir = "Prefabs/09UI/UICharcter/";
        mPrefabDir += charName + "UI";
        mCharacterUI =
            Resources.Load(mPrefabDir) as GameObject;

        if (mCharacterUI == null)
        {
            Debug.Log(charName + "prefab is not found\n");
        }
    }

    public void InstantiateUIObject()
    {
        if (mCharacterUI == null)
        {
            Debug.LogWarning("Character UI prefab is not assigned: " + mPrefabDir);

            return;
        }

        mInstCharacterUI = Instantiate(mCharacterUI, transform.position, Quaternion.identity, transform);

        if (mInstCharacterUI == null)
        {
            Debug.Log(mCharacterUI.name + "is not found\n");
        }

        mInstCharacterUI.transform.SetParent(gameObject.transform);
        mInstCharacterUI.transform.localScale = mCharacterUI.transform.localScale;
        mInstCharacterUI.transform.position = gameObject.transform.position;
        mInstCharacterUI.transform.localPosition = new Vector2(0.0f, -30.0f);

    }

    public void SetBGImageInfo(int fontSize = 20)
    {
        ObjectData objData = mInstCharacterUI.GetComponent<UnitView>().Data;
        if (mObserved != null)
        {
            mObserved.Changed -= OnResponse;
        }

        mObserved = LunaDataTable.Instance.UnitTable[objData.engName];
        mObserved.Changed += OnResponse;

        mPrefabDir = "Prefabs/09UI/";
        mPrefabDir += "CharacterUIBackground";

        mCharacterBg =
            Resources.Load(mPrefabDir) as GameObject;

        mInstCharBg = Instantiate(mCharacterBg);

        mInstCharBg.transform.SetParent(gameObject.transform);
        mInstCharBg.transform.localScale = Vector3.one;
        mInstCharBg.transform.position = gameObject.transform.position;

        mStarts = new GameObject[5];
        for (int i = 0; i < 5; i++)
        {
            GameObject starObj
                = LunaUIViews.FindChildObjectOrNull(mInstCharBg, "StarImage" + i.ToString());

            mStarts[i] = starObj;
            mStarts[i].SetActive(false);
        }

        if (!LunaUIPresentation.Owned(objData))
        {
            mInstCharacterUI.transform.Find("SkeletonGraphic").GetComponent<SkeletonGraphic>().color
                = Color.black;
        }


        Transform charTr = mInstCharBg.transform.Find("NameText");
        Text charText = charTr.GetComponent<Text>();
        charText.fontSize = fontSize;
        charText.text = mInstCharacterUI.GetComponent<UnitView>().Data.UnitName;
        int characterLevel = mCharacterUI.GetComponent<UnitView>().Data.Level;
        charText.text += " LV";
        charText.text += characterLevel.ToString();
        charText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        charText.fontSize = 16;
        charText.rectTransform.anchoredPosition = new Vector2(0f, -58f);
        charText.rectTransform.sizeDelta = new Vector2(150f, 36f);
        charText.resizeTextForBestFit = true;
        charText.resizeTextMinSize = 12;
        charText.resizeTextMaxSize = 16;
        charText.alignment = TextAnchor.MiddleCenter;

        Text cardCountText
            = LunaUIViews.FindComponentByChildObject<Text>(mInstCharBg, "CardText");

        LunaUIPresentation.CardQuantity(cardCountText, objData.cardCount);
        LunaUIPresentation.Label(transform, "UnitRole", LunaUIPresentation.Role(objData), new Vector2(0f, -80f), new Vector2(150f, 20f), 12, TextAnchor.MiddleCenter);

        int starLength = (int)mInstCharacterUI.GetComponent<UnitView>().Data.ultState;
        for (int i = 0; i < starLength; i++)
        {
            if (i > 4)
            {
                break;
            }

            mStarts[i].SetActive(true);
        }
    }
    public void SetEquipped(bool bEquipped)
    {
        Text label = transform.Find("UnitRole")?.GetComponent<Text>();
        if (label == null)
        {
            return;
        }

        ObjectData data = mCharacterUI.GetComponent<UnitView>().Data;
        label.text = (bEquipped ? "편성 · " : LunaUIPresentation.Owned(data) ? "보유 · " : "미보유 · ") + (data.AttackRange >= 3f ? "원거리" : "근접");
    }
    void updateLevelText()
    {
        Transform charTr = mInstCharBg.transform.Find("NameText");

        Text charText = charTr.GetComponent<Text>();

        charText.text = mInstCharacterUI.GetComponent<UnitView>().Data.UnitName;
        //charText.text = charText.text.Remove(charText.text.Length-2, 2);
        charText.text += " LV";
        charText.text += mCharacterUI.GetComponent<UnitView>().Data.Level;
    }

    void updateStarImgae()
    {
        int starLength = (int)mInstCharacterUI.GetComponent<UnitView>().Data.ultState;
        for (int i = 0; i < starLength; i++)
        {
            if (i > 4)
            {
                break;
            }

            mStarts[i].SetActive(true);
        }
    }

    void updateCardCount()
    {
        Text cardText
            = LunaUIViews.FindComponentByChildObject<Text>(gameObject, "CardText");

        LunaUIPresentation.CardQuantity(cardText, mCharacterUI.GetComponent<UnitView>().Data.cardCount);
    }
}
