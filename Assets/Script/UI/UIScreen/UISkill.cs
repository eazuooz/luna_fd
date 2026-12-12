using System.Collections.Generic;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Native HUD presentation. PlayerLogic owns skill rules, cooldowns, summons and equipment effects.</summary>
public class UISkill : UILuna
{
    public sealed class SkillInfo
    {
        public PlayerSkillSnapshot skillData;
        public GameObject skillButton;
        public GameObject slotEffect;
        public bool bIsActive;
        public float currentCoolTime;
        internal UnityAction Click;
    }
    private readonly List<SkillInfo> mLunaSkillDatas = new List<SkillInfo>();
    private readonly List<SkillInfo> mEquipDesignSkillDatas = new List<SkillInfo>();
    private GameObject mMaskObject;
    private SkillInfo mPendingThunder;
    private int mTargetingPlayerID;
    private float mPreviousTimeScale;
    private LunaGame mRound;
    public int BoundPlayerID
    {
        get; private set;
    }
    public bool IsAutoCastEnabled
    {
        get; set;
    }
    private PlayerLogic Player
    {
        get
        {
            if (mRound == null || !mRound.IsActive || !ReferenceEquals(mRound, LunaScenes.CurrentGame))
            {
                return null;
            }

            var player = mRound.Player as PlayerLogic;
            return player != null && player.Data != null && player.stat.Hp > 0f && !player.unitState.bIsDeath ? player : null;
        }
    }
    private UIPlayer Hud => Object.FindAnyObjectByType<UIPlayer>();

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        clearButtons();
        mMaskObject = transform.Find("mask").gameObject;
        mMaskObject.SetActive(false);
        IsAutoCastEnabled = false;
        BoundPlayerID = 0;
        mRound = LunaScenes.CurrentGame;
        bindPlayer();
    }

    private void bindPlayer()
    {
        PlayerLogic player = Player;
        // Native UI loading can finish after the player has died. Keep the form
        // inert until this round owns a live player, and rebind on resurrection.
        if (player == null || player.Abilities == null || player.ID == BoundPlayerID)
        {
            return;
        }

        finishThunderTargeting();
        clearButtons();
        BoundPlayerID = player.ID;
        IReadOnlyList<PlayerSkillSnapshot> equipped = player.Abilities.Loadout.Skills;
        for (int i = 0; i < equipped.Count && i < 3; i++)
        {
            createButton(equipped[i], "Skill_Button_" + i, false);
        }

        IReadOnlyList<PlayerSkillSnapshot> equipment = player.Abilities.Loadout.Equipment;
        for (int i = 0; i < equipment.Count && i < 3; i++)
        {
            createButton(equipment[i], "Equip_" + i, true);
        }
    }

    private void createButton(PlayerSkillSnapshot data, string path, bool bEquipment)
    {
        SkillInfo initializedValue = new SkillInfo();
        initializedValue.skillData = data;
        initializedValue.skillButton = transform.Find(path).gameObject;
        SkillInfo info = initializedValue;
        info.skillButton.SetActive(true);
        Transform image = info.skillButton.transform.Find(bEquipment ? "Equip_Image" : "Skill_Button_Image");
        image.GetComponent<Image>().sprite = data.skillImage;
        Transform slot = info.skillButton.transform.Find("SKillSlotEffect");
        if (slot != null)
        {
            info.slotEffect = slot.gameObject;
            info.slotEffect.SetActive(false);
        }
        Transform mana = info.skillButton.transform.Find("Mana/SkillPoint");
        if (mana != null)
        {
            mana.GetComponent<Text>().text = data.mana.ToString();
        }

        if (!bEquipment)
        {
            info.Click = () => requestSkill(info);
            info.skillButton.GetComponent<Button>().onClick.AddListener(info.Click);
        }
        (bEquipment ? mEquipDesignSkillDatas : mLunaSkillDatas).Add(info);
    }

    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
        bindPlayer();
        PlayerLogic player = Player;
        UIPlayer hud = Hud;
        foreach (SkillInfo info in mLunaSkillDatas)
        {
            info.currentCoolTime = player != null && player.Abilities != null ? player.Abilities.Remaining(info.skillData) : info.skillData.coolTime;
            info.bIsActive = player != null && player.Abilities != null && player.Abilities.Ready(info.skillData);
            bool bAffordable = info.bIsActive && hud != null && hud.Mana >= info.skillData.mana;
            info.skillButton.transform.Find("Skill_Button_Image").GetComponent<Image>().color = bAffordable ? Color.white : Color.grey;
            if (info.slotEffect != null)
            {
                info.slotEffect.SetActive(bAffordable);
            }

            PlayerSkillCoolChecker checker = info.skillButton.GetComponent<PlayerSkillCoolChecker>();
            if (checker != null)
            {
                checker.skillCooltime = Mathf.CeilToInt(info.currentCoolTime);
            }

            if (IsAutoCastEnabled && bAffordable && mPendingThunder == null)
            {
                requestSkill(info);
            }
        }
        if (mPendingThunder == null)
        {
            return;
        }

        if (player == null || player.ID != mTargetingPlayerID || player.IsHiding || player.stat.Hp <= 0f)
        {
            finishThunderTargeting();
            return;
        }
        if (IsAutoCastEnabled)
        {
            foreach (UnitLogic target in UnitLogic.ActiveUnits)
            {
                if (target.Data != null && target.Data.RoundID == player.Data.RoundID && target.UnitSide != player.UnitSide && LunaCombat.IsInCombat(target))
                {
                    TrySubmitThunderTarget(target.transform.position);
                    break;
                }
            }
        }
        else if (Input.GetMouseButtonDown(0) && LunaBootstrap.GameplayCamera != null)
        {
            TrySubmitThunderTarget(LunaBootstrap.GameplayCamera.ScreenToWorldPoint(Input.mousePosition));
        }
    }

    private bool requestSkill(SkillInfo info)
    {
        PlayerLogic player = Player;
        UIPlayer hud = Hud;
        if (player == null || player.ID != BoundPlayerID || player.Abilities == null || hud == null || !player.Abilities.Ready(info.skillData) || hud.Mana < info.skillData.mana)
        {
            return false;
        }

        if (info.skillData.name == "Thunder")
        {
            if (mPendingThunder != null)
            {
                return false;
            }

            mPendingThunder = info;
            mTargetingPlayerID = player.ID;
            mPreviousTimeScale = Time.timeScale;
            Time.timeScale = 0.5f;
            mMaskObject.SetActive(true);
            return true;
        }
        if (!player.Abilities.TryUse(info.skillData))
        {
            return false;
        }

        return true;
    }

    public bool TrySubmitThunderTarget(Vector3 position)
    {
        if (mPendingThunder == null || !float.IsFinite(position.x))
        {
            return false;
        }

        SkillInfo info = mPendingThunder;
        PlayerLogic player = Player;
        UIPlayer hud = Hud;
        position.y = position.z = 0f;
        bool bAccepted = player != null && player.ID == mTargetingPlayerID && player.Abilities != null && hud != null && hud.Mana >= info.skillData.mana && player.Abilities.TryUse(info.skillData, position);
        finishThunderTargeting();
        return bAccepted;
    }

    private void finishThunderTargeting()
    {
        if (mPendingThunder == null)
        {
            return;
        }

        mPendingThunder = null;
        mTargetingPlayerID = 0;
        Time.timeScale = mPreviousTimeScale;
        if (mMaskObject != null)
        {
            mMaskObject.SetActive(false);
        }
    }

    public void OnClickSkillAuto() => IsAutoCastEnabled = !IsAutoCastEnabled;
    public bool FireBall(SkillData data) => Player != null && Player.Abilities != null && Player.Abilities.TryUse(data);

    private void clearButtons()
    {
        foreach (SkillInfo info in mLunaSkillDatas)
        {
            if (info.skillButton != null && info.Click != null)
            {
                info.skillButton.GetComponent<Button>().onClick.RemoveListener(info.Click);
            }
        }

        mLunaSkillDatas.Clear();
        mEquipDesignSkillDatas.Clear();
        for (int i = 0; i < 3; i++)
        {
            transform.Find("Skill_Button_" + i)?.gameObject.SetActive(false);
            transform.Find("Equip_" + i)?.gameObject.SetActive(false);
        }
    }
    protected override void OnClose(bool bShutdown, object userData)
    {
        finishThunderTargeting();
        clearButtons();
        BoundPlayerID = 0;
        mRound = null;
        base.OnClose(bShutdown, userData);
    }
}
