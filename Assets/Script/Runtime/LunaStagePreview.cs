using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Luna.Gameplay
{
    public static class LunaStagePreview
    {
        public static void Layout(Transform form, bool bBesideMap)
        {
            var board = (RectTransform)form.Find("BackGround");
            float scale = bBesideMap ? 0.88f : 1f;
            if (bBesideMap)
            {
                form.Find("Image").gameObject.SetActive(false);
                board.sizeDelta = new Vector2(703f, 520f);
                board.anchoredPosition = new Vector2(226f, -58f);
            }
            var title = (RectTransform)board.Find("Title");
            title.sizeDelta = new Vector2(630f, 70f * scale);
            title.anchoredPosition = new Vector2(0f, 227f * scale);
            Text name = title.Find("Text").GetComponent<Text>();
            name.rectTransform.sizeDelta = new Vector2(550f, 50f * scale);
            name.rectTransform.anchoredPosition = Vector2.zero;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 18;
            name.resizeTextMaxSize = 24;
            name.lineSpacing = 1f;
            var skull = title.Find("Skull") as RectTransform;
            if (skull != null)
            {
                skull.anchoredPosition = new Vector2(-280f, 0f);
            }

            foreach (Text text in board.GetComponentsInChildren<Text>(true))
            {
                if (text.transform.parent == board)
                {
                    text.rectTransform.anchoredPosition = new Vector2(-235f, (text.text.Contains("출현") ? 85f : -55f) * scale);
                    text.fontSize = 20;
                    text.lineSpacing = 1f;
                }
            }

            foreach (string button in new[] { "SelectButton", "StartButton" })
            {
                var rect = (RectTransform)board.Find(button);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -235f * scale);
                rect.sizeDelta = new Vector2(319f, 95f * scale);
            }
            foreach (string path in new[] { "Monster_ScrollView", "Item_ScrollView" })
            {
                var rect = (RectTransform)form.Find(path);
                rect.anchoredPosition = board.anchoredPosition + new Vector2(0f, (path.StartsWith("Monster") ? 20f : -115f) * scale);
                rect.sizeDelta = new Vector2(610f, 100f * scale);
                ScrollRect scroll = rect.GetComponent<ScrollRect>();
                scroll.horizontal = true;
                scroll.vertical = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                RectTransform content = scroll.content;
                content.anchorMin = content.anchorMax = content.pivot = new Vector2(0f, 1f);
                content.anchoredPosition = new Vector2(2f, -2f);
                content.sizeDelta = new Vector2(0f, 84f);
                HorizontalLayoutGroup layout = content.GetComponent<HorizontalLayoutGroup>();
                layout.childAlignment = TextAnchor.UpperLeft;
                layout.childControlWidth = layout.childControlHeight = false;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                layout.spacing = 12f;
                ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            }
            if (bBesideMap)
            {
                title.anchoredPosition = new Vector2(0f, 205f);
                title.sizeDelta = new Vector2(630f, 48f);
                foreach (Text text in board.GetComponentsInChildren<Text>(true))
                {
                    if (text.transform.parent == board)
                    {
                        text.rectTransform.anchoredPosition = new Vector2(-235f, text.text.Contains("출현") ? 8f : -96f);
                        text.fontSize = 18;
                    }
                }

                foreach (string path in new[] { "Monster_ScrollView", "Item_ScrollView" })
                {
                    var rect = (RectTransform)form.Find(path);
                    rect.anchoredPosition = board.anchoredPosition + new Vector2(0f, path.StartsWith("Monster") ? -40f : -143f);
                    rect.sizeDelta = new Vector2(610f, 76f);
                }
                foreach (string path in new[] { "SelectButton", "StartButton" })
                {
                    var rect = (RectTransform)board.Find(path);
                    rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -225f);
                    rect.sizeDelta = new Vector2(319f, 72f);
                }
            }
        }
        public static void AddBriefing(Transform form, LunaStageRow row, float height)
        {
            Transform board = form.Find("BackGround");
            var label = new GameObject("StageBriefing", typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)label.transform;
            rect.SetParent(board, false);
            rect.anchoredPosition = new Vector2(0f, height);
            rect.sizeDelta = new Vector2(630f, 65f);
            Text text = label.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 18;
            text.lineSpacing = 1f;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            string reward = row.Kind == ELunaStageKind.Endless
                ? "층당 " + row.Gold + " G · 최고 " + LunaDataTable.Instance.playerData.BestEndlessFloor(row.Key) + "층"
                : hasCleared(row) ? "재도전 보상 " + row.Gold + " G · 첫 승리 보상 획득 완료"
                    : "첫 승리 " + (row.Gold + row.FirstClearGold) + " G · 재도전 " + row.Gold + " G";
            text.text = reward + "\n" + row.Tip;
            if (form.GetComponent<UIStageInfo>() != null)
            {
                rect.anchoredPosition = new Vector2(0f, 64f);
                rect.sizeDelta = new Vector2(630f, 88f);
                text.fontSize = 14;
                text.text = "목표: 적 거점 파괴 · 제한 " + row.TimeLimit + "초\n권장 Lv. " + row.RecommendedLevel + " · 루나 Lv. " + LunaDataTable.Instance.playerData.LunaLevel +
                    (LunaStageTables.IsUnlocked(row, LunaDataTable.Instance.playerData) ? "" : " · " + row.UnlockAfter + "층 클리어 후 해금") + "\n" + reward + "\n" + row.Tip;
                Image frame = LunaUIPresentation.Panel(board, "StageArtwork", new Vector2(0f, 140f), new Vector2(630f, 76f), LunaUIPresentation.INK, false);
                frame.gameObject.AddComponent<RectMask2D>();
                GameObject prefab = LunaStageTables.RequireAsset<GameObject>(row.Background);
                Sprite sprite = null;
                foreach (SpriteRenderer renderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer.sprite != null && (sprite == null || renderer.sprite.rect.width * renderer.sprite.rect.height > sprite.rect.width * sprite.rect.height))
                    {
                        sprite = renderer.sprite;
                    }
                }

                Image image = LunaUIPresentation.Panel(frame.transform, "Art", Vector2.zero, new Vector2(630f, 300f), Color.white, false);
                image.sprite = sprite;
                image.preserveAspect = true;
            }
        }

        public static void Fill(Transform form, LunaStageDefinition stage)
        {
            if (stage == null)
            {
                throw new System.ArgumentNullException(nameof(stage));
            }

            Transform monsterRoot = form.Find("Monster_ScrollView/Monster_Scroll View_Viewport/Monster_Content");
            Transform itemRoot = form.Find("Item_ScrollView/Item_Scroll View_Viewport/Item_Content");
            GameObject prefab = Resources.Load<GameObject>("Prefabs/09UI/ProfileInformation");
            var names = new HashSet<string>();
            foreach (string phase in new[] { "Start", "Timed", "Endless", "BossPhase" })
            {
                foreach (LunaStageWaveRow wave in LunaStageTables.GetWaves(stage.Row.ID, phase))
                {
                    names.Add(wave.Prefab);
                }
            }

            if (!string.IsNullOrEmpty(stage.Row.Boss))
            {
                names.Add(stage.Row.Boss);
            }

            foreach (string name in names)
            {
                UnitView unit = LunaStageTables.RequireAsset<GameObject>(name).GetComponent<UnitView>();
                if (unit != null && unit.Data != null)
                {
                    add(prefab, monsterRoot, unit.Data.profilePicture);
                }
            }
            var rewards = new HashSet<string>();
            foreach (string trigger in new[] { "Victory", "FirstClear", "Monster", "EndlessBoss" })
            {
                if (trigger == "FirstClear" && hasCleared(stage.Row))
                {
                    continue;
                }

                foreach (LunaStageRewardRow row in LunaStageTables.GetRewards(stage.Row.ID, trigger))
                {
                    rewards.Add(row.Item);
                }
            }
            foreach (string name in rewards)
            {
                ItemData item = LunaStageTables.RequireAsset<ItemData>(name);
                add(prefab, itemRoot, LunaUIViews.CreateSpriteOrNull(item.IconImage));
            }
        }
        private static bool hasCleared(LunaStageRow row)
        {
            LunaDataTable progress = LunaDataTable.Instance;
            StageData stage;
            return progress.StageTable.TryGetValue(row.Key, out stage)
                ? stage.bCleared : progress.playerData.ClearedDungeons.Contains(row.Key);
        }
        private static void add(GameObject prefab, Transform parent, Sprite sprite)
        {
            if (sprite == null || parent == null)
            {
                return;
            }

            GameObject row = Object.Instantiate(prefab, parent, false);
            RectTransform rect = row.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(68f, 68f);
            if (parent.GetComponentInParent<UIStageInfo>() != null)
            {
                rect.sizeDelta = new Vector2(60f, 60f);
            }

            var image = (RectTransform)row.transform.Find("Button");
            image.anchorMin = Vector2.zero;
            image.anchorMax = Vector2.one;
            image.offsetMin = image.offsetMax = Vector2.zero;
            ProfileInformation profile = row.GetComponent<ProfileInformation>();
            profile.DisableCountText();
            profile.SetProfilePicture(sprite);
        }
    }
}
