using System;
using System.Collections.Generic;
using Luna.Gameplay;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Battle HUD. The Procedure-owned round retains currency, cooldowns and native summon requests.</summary>
public class UIPlayer : UILuna
{
    public sealed class CardData
    {
        public Button button;
        public Image cardImage;
        public GameObject slotEffect;
        public Text levelText;
        public Vector3 AuthoredPosition;
        public LunaBattleRoster.Slot Slot;
        public Text StatusText;
        public GameObject unitPrefab => Slot.Prefab;
        public ObjectData Definition => Slot.Definition;
        public int EntityID => Slot.EntityID;
        public bool IsPending => Slot.IsPending;
        public GameObject heroInstance => Slot.LiveUnit != null ? Slot.LiveUnit.gameObject : null;
        public float leftTime => Slot.Remaining;
        public float coolTime => Slot.Cooldown;
    }
    private LunaGame mRound;
    private LunaBattleRoster mRoster;
    private readonly List<CardData> mCards = new List<CardData>();
    public List<CardData> SummonCards => mCards;
    public int Money
    {
        get => (((mRoster?.Gold) is { } coalescedValue1) ? (int)coalescedValue1 : (int)(0)); set
        {
            if (mRoster != null)
            {
                mRoster.Gold = value;
            }
        }
    }
    public int Mana
    {
        get => (((mRoster?.Mana) is { } coalescedValue2) ? (int)coalescedValue2 : (int)(0)); set
        {
            if (mRoster != null)
            {
                mRoster.Mana = value;
            }
        }
    }
    private Image mGoldGauge;
    private Image mManaGauge;
    private Text mGoldText;
    private Text mManaText;
    private Text mTimeText;
    private Text mGuidanceText;
    private Text mWarningText;
    private Image mWarningArea;
    private Image mPlayerHealthFill;
    private Text mPlayerHealthText;
    private Text mSpeedText;
    private bool mbKeyboardMovementActive;

    protected override void OnOpen(object userData)
    {
        base.OnOpen(userData);
        mRound = (((LunaScenes.CurrentGame) is { } coalescedValue3) ? (LunaGame)coalescedValue3 : throw new InvalidOperationException("Battle HUD requires its native round."));
        mRoster = (((mRound.Roster) is { } coalescedValue4) ? (LunaBattleRoster)coalescedValue4 : throw new InvalidOperationException("Battle roster is not initialized."));
        mGoldText = transform.Find("GoldText").GetComponent<Text>();
        mManaText = transform.Find("ManaText").GetComponent<Text>();
        mTimeText = transform.Find("TimeText").GetComponent<Text>();
        mTimeText.resizeTextForBestFit = true;
        mTimeText.resizeTextMinSize = 14;
        mTimeText.resizeTextMaxSize = 24;
        mGuidanceText = createBattleText(transform, "BattleGuidance", new Vector2(800f, 48f),
            new Vector2(0.5f, 1f), new Vector2(0f, -137f), 18);
        mWarningArea = new GameObject("AttackWarning", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        mWarningArea.transform.SetParent(transform, false);
        mWarningArea.color = new Color(1f, 0.25f, 0.08f, 0.65f);
        mWarningArea.raycastTarget = false;
        mWarningText = createBattleText(mWarningArea.transform, "WarningText", new Vector2(200f, 30f),
            new Vector2(0.5f, 1f), new Vector2(0f, 22f), 19);
        mWarningArea.gameObject.SetActive(false);
        mGoldGauge = transform.Find("GoldGaugeImage").GetComponent<Image>();
        mManaGauge = transform.Find("ManaGaugeImage").GetComponent<Image>();
        createBattleText(mGoldGauge.transform, "ResourceName", new Vector2(110f, 22f), new Vector2(0f, 0.5f), new Vector2(65f, 0f), 14).text = "소환 보급";
        createBattleText(mManaGauge.transform, "ResourceName", new Vector2(110f, 22f), new Vector2(0f, 0.5f), new Vector2(65f, 0f), 14).text = "스킬 마나";
        Image health = LunaUIPresentation.Panel(transform, "PlayerHealth", Vector2.zero, new Vector2(240f, 27f), LunaUIPresentation.INK);
        health.rectTransform.anchorMin = health.rectTransform.anchorMax = new Vector2(0f, 1f);
        health.rectTransform.pivot = new Vector2(0f, 1f);
        health.rectTransform.anchoredPosition = new Vector2(8f, -215f);
        mPlayerHealthFill = LunaUIPresentation.Panel(health.transform, "Fill", Vector2.zero, new Vector2(236f, 23f), new Color32(148, 54, 62, 255), false);
        mPlayerHealthFill.rectTransform.anchorMin = mPlayerHealthFill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        mPlayerHealthFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        mPlayerHealthFill.rectTransform.anchoredPosition = new Vector2(2f, 0f);
        mPlayerHealthText = LunaUIPresentation.Label(health.transform, "HealthText", "", Vector2.zero, new Vector2(236f, 23f), 15, TextAnchor.MiddleCenter);
        mSpeedText = createBattleText(transform, "BattleSpeed", new Vector2(180f, 26f), new Vector2(1f, 1f), new Vector2(-98f, -108f), 14);
        transform.Find("GoldMaxText").GetComponent<Text>().text = "/" + mRoster.MaxGold;
        transform.Find("ManaMaxText").GetComponent<Text>().text = "/" + mRoster.MaxMana;
        transform.Find("NameBackImage/LevelText").GetComponent<Text>().text = "LV. <color=#D1A606>" + LunaDataTable.Instance.playerData.LunaLevel + "</color>";
        mCards.Clear();
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int index = 0; index < 6; index++)
        {
            int slotIndex = index;
            Button button = Array.Find(buttons, value => value.name == "Button_" + index);
            if (button == null)
            {
                throw new InvalidOperationException("Battle card button is missing: " + index);
            }

            CardData initializedValue = new CardData();
            initializedValue.button = button;
            initializedValue.cardImage = button.GetComponent<Image>();
            initializedValue.Slot = mRoster.GetSlot(index);
            initializedValue.AuthoredPosition = button.transform.localPosition;
            CardData card = initializedValue;
            card.StatusText = createBattleText(button.transform, "SummonStatus", new Vector2(118f, 27f),
                new Vector2(0.5f, 1f), new Vector2(0f, 16f), 16);
            card.slotEffect = button.transform.Find("SlotEffect")?.gameObject;
            card.levelText = button.transform.Find("LevelText")?.GetComponent<Text>();
            button.onClick.AddListener(() => OnClickSummon(slotIndex));
            Transform portrait = button.transform.Find("Image");
            Transform stars = button.transform.Find("Stars");
            Transform slider = button.transform.Find("Slider");
            bool bHasUnit = card.Definition != null;
            portrait.gameObject.SetActive(bHasUnit && card.Definition.profilePicture != null);
            if (stars != null)
            {
                stars.gameObject.SetActive(bHasUnit);
            }

            if (slider != null)
            {
                slider.gameObject.SetActive(bHasUnit && card.Definition.UnitType == EUnitType.Hero);
            }

            if (bHasUnit)
            {
                card.cardImage.sprite = card.Definition.cardPicture;
                portrait.GetComponent<Image>().sprite = card.Definition.profilePicture;
                button.transform.Find("Summons/Text").GetComponent<Text>().text = card.Definition.Price.ToString();
                if (card.levelText != null)
                {
                    card.levelText.text = card.Definition.Level.ToString();
                }
            }
            else
            {
                button.transform.Find("Summons/Text").GetComponent<Text>().text = string.Empty;
                if (card.levelText != null)
                {
                    card.levelText.text = string.Empty;
                }
            }
            mCards.Add(card);
        }
        refreshDisplay();
    }
    protected override void OnUpdate(float elapsed, float realElapsed)
    {
        base.OnUpdate(elapsed, realElapsed);
        refreshDisplay();
        if (mRound == null || !mRound.IsActive || mRound.IsStageStopped)
        {
            stopMovement();
            return;
        }
        for (int i = 0; i < 6; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
            {
                OnClickSummon(i);
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            OnClickEscape();
        }

        ApplyKeyboardMovement(Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow), Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow));
    }
    private void refreshDisplay()
    {
        if (mRoster == null)
        {
            return;
        }

        mGoldText.text = mRoster.Gold.ToString();
        mManaText.text = mRoster.Mana.ToString();
        mGoldGauge.fillAmount = (float)mRoster.Gold / mRoster.MaxGold;
        mManaGauge.fillAmount = (float)mRoster.Mana / mRoster.MaxMana;
        mGuidanceText.text = mRound.IsStageStopped ? string.Empty : mRound.GuidanceText;
        mSpeedText.text = "배속 ×" + Time.timeScale.ToString("0.#");
        UnitLogic player = mRound.Player;
        float health = player != null ? Mathf.Clamp01(player.stat.Hp / Mathf.Max(1f, player.HealthBarHpPoint)) : 0f;
        mPlayerHealthFill.rectTransform.localScale = new Vector3(health, 1f, 1f);
        mPlayerHealthText.text = player == null || health <= 0f ? (mRound.IsPlayerRespawnPending ? "루나 부활 대기" : "루나 체력 0") :
            "루나 체력 " + Mathf.CeilToInt(player.stat.Hp) + " / " + Mathf.CeilToInt(player.HealthBarHpPoint);
        refreshAttackWarning();
        float timeLeft;
        if (mRound is BossDungeon boss)
        {
            timeLeft = boss.dungeonCount;
            mTimeText.text = Mathf.CeilToInt(timeLeft) + "초 · " + Mathf.CeilToInt(boss.BossHealth * 100f) + "%";
        }
        else if (mRound is EndlessDungeon endless)
        {
            timeLeft = endless.FloorTimeRemaining;
            mTimeText.text = (endless.dungeonLevel + 1) + "층 · " + Mathf.CeilToInt(timeLeft) + "초";
        }
        else
        {
            timeLeft = Mathf.Max(0f, mRound.TimeLimit - mRound.StageCount);
            mTimeText.text = TimeSpan.FromSeconds(Mathf.Ceil(timeLeft)).ToString(@"mm\:ss");
            if (mRound is BasicDungeon basic && basic.SecondsUntilWave <= 4f)
            {
                mTimeText.text += "\n증원 " + Mathf.CeilToInt(basic.SecondsUntilWave) + "초";
            }
        }
        mTimeText.color = timeLeft <= 10f ? new Color(1f, 0.38f, 0.34f) : timeLeft <= 20f ? LunaUIPresentation.GOLD : Color.white;
        if (LunaDeveloperMode.IsTimeLimitDisabled)
        {
            mTimeText.text = "시간 무제한";
            mTimeText.color = Color.yellow;
        }
        for (int i = 0; i < mCards.Count; i++)
        {
            CardData card = mCards[i];
            UnitLogic unit = card.Slot.LiveUnit;
            bool bLiveHero = card.Definition != null && card.Definition.UnitType == EUnitType.Hero && unit != null;
            bool bAffordable = card.Definition != null && mRoster.Gold >= card.Definition.Price;
            bool bCooling = card.IsPending || card.leftTime > 0f;
            card.button.enabled = true;
            card.button.interactable = mRoster.CanSummon(i);
            card.cardImage.color = bAffordable && !bCooling && !bLiveHero ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
            card.button.transform.localPosition = card.AuthoredPosition;
            if (card.slotEffect != null)
            {
                card.slotEffect.SetActive(bCooling);
            }

            card.StatusText.text = SummonStatus(i);
            card.StatusText.color = bLiveHero ? new Color(0.65f, 1f, 0.65f) : Color.white;
            if (bLiveHero && unit.stat.Hp <= unit.HealthBarHpPoint * 0.3f)
            {
                card.StatusText.color = new Color(1f, 0.45f, 0.35f);
            }

            Slider slider = card.button.transform.Find("Slider")?.GetComponent<Slider>();
            if (slider != null)
            {
                slider.value = unit != null ? Mathf.Clamp01(unit.stat.Mp / 100f) : 0f;
            }
        }
    }
    public string SummonStatus(int index)
    {
        LunaBattleRoster.Slot slot = mRoster.GetSlot(index);
        if (slot.Definition == null)
        {
            return "빈 슬롯";
        }

        if (slot.IsPending)
        {
            return "합류 중";
        }

        UnitLogic unit = slot.LiveUnit;
        if (slot.Definition.UnitType == EUnitType.Hero && unit != null)
        {
            return unit.stat.Hp <= 0f ? "전사" : "출전 · HP " +
                        Mathf.CeilToInt(Mathf.Clamp01(unit.stat.Hp / Mathf.Max(1f, unit.HealthBarHpPoint)) * 100f) + "%";
        }

        if (mRound.IsStageStopped)
        {
            return "전투 대기";
        }

        if (mRound is EndlessDungeon && LunaSession.Current.bDoNotSummonMode)
        {
            return "자동 편성";
        }

        if (slot.Remaining > 0f)
        {
            return "대기 " + Mathf.CeilToInt(slot.Remaining / 5f) + "초";
        }

        int missing = slot.Definition.Price - mRoster.Gold;
        return missing > 0 ? "골드 " + missing + " 부족" : "소환 가능";
    }

    private Text createBattleText(Transform parent, string name, Vector2 size, Vector2 anchor, Vector2 position, int fontSize)
    {
        Text label = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
        RectTransform rect = label.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        label.font = mTimeText.font;
        label.fontSize = fontSize;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.color = Color.white;
        return label;
    }

    private void refreshAttackWarning()
    {
        EnemySkillLogic threat = null;
        foreach (UnitLogic unit in UnitLogic.ActiveUnits)
        {
            if (unit is EnemySkillLogic enemy && enemy.Data != null && enemy.Data.RoundID == mRound.RoundID &&
                        enemy.UnitSide == EUnitSide.Enemy && enemy.WarningPosition.HasValue)
            {
                threat = enemy;
                break;
            }
        }

        Camera camera = LunaBootstrap.GameplayCamera;
        bool bVisible = !mRound.IsStageStopped && threat != null && camera != null;
        mWarningArea.gameObject.SetActive(bVisible);
        if (!bVisible)
        {
            return;
        }

        Vector3 point = threat.WarningPosition.Value;
        Vector3 left = camera.WorldToViewportPoint(point - Vector3.right * threat.WarningRadius);
        Vector3 right = camera.WorldToViewportPoint(point + Vector3.right * threat.WarningRadius);
        if (right.x < 0f || left.x > 1f || left.z <= 0f)
        {
            mWarningArea.gameObject.SetActive(false);
            return;
        }
        var root = (RectTransform)transform;
        float min = Mathf.Clamp01(left.x);
        float max = Mathf.Clamp01(right.x);
        RectTransform rect = mWarningArea.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(Mathf.Max(8f, (max - min) * root.rect.width), 24f);
        rect.anchoredPosition = new Vector2(((min + max) * 0.5f - 0.5f) * root.rect.width,
            (left.y - 0.5f) * root.rect.height);
        float labelX = Mathf.Clamp(rect.anchoredPosition.x, -root.rect.width * 0.5f + 105f, root.rect.width * 0.5f - 105f);
        mWarningText.rectTransform.anchoredPosition = new Vector2(labelX - rect.anchoredPosition.x, 22f);
        mWarningText.text = threat.WarningName + " " + threat.WarningSeconds.ToString("F1") + "초";
    }
    public void ButtonDisableChecker() => refreshDisplay();
    public void OnClickSummon(int index)
    {
        if (mRoster != null)
        {
            mRoster.TrySummon(index);
        }
    }
    public void ApplyKeyboardMovement(bool bLeftHeld, bool bRightHeld)
    {
        bool bHeld = bLeftHeld || bRightHeld;
        if (!bHeld && !mbKeyboardMovementActive)
        {
            return;
        }

        mbKeyboardMovementActive = bHeld;
        var player = UnitLogic.From(LunaSession.Current?.LunaPlayer) as PlayerLogic;
        if (player == null || !player.IsAvailable || player.IsHiding)
        {
            return;
        }

        if (bLeftHeld == bRightHeld)
        {
            player.NMove();
        }
        else if (bLeftHeld)
        {
            player.LMove();
        }
        else
        {
            player.RMove();
        }
    }
    private void stopMovement()
    {
        mbKeyboardMovementActive = false;
        (UnitLogic.From(LunaSession.Current?.LunaPlayer) as PlayerLogic)?.NMove();
    }
    protected override void OnPause()
    {
        stopMovement();
        base.OnPause();
    }
    protected override void OnClose(bool bShutdown, object userData)
    {
        stopMovement();
        mCards.Clear();
        mRoster = null;
        mRound = null;
        base.OnClose(bShutdown, userData);
    }
    public void OnClickEscape()
    {
        stopMovement();
        LunaScenes.FadeIn(1.5f, () => LunaScenes.Load("Lobby"));
    }
}
