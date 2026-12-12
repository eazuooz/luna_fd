using System;
using GameFramework.Debugger;
using UnityEngine;
using UnityEngine.UI;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    /// <summary>Development-only commands driven by the native Procedure and Debugger modules.</summary>
    public static class LunaDeveloperMode
    {
        public const string WINDOW_PATH = "Luna";
        public static bool IsAvailable => Application.isEditor || Debug.isDebugBuild;
        public static bool IsActive => IsAvailable && LunaRuntimeData.IsDeveloperSessionActive;
        public static bool IsInvincible
        {
            get; private set;
        }
        public static bool IsInfiniteMoneyEnabled
        {
            get; private set;
        }
        public static bool IsInfiniteBattleResourcesEnabled
        {
            get; private set;
        }
        public static bool IsTimeLimitDisabled
        {
            get; private set;
        }
        public static bool IsRestoring
        {
            get; private set;
        }
        private static bool mbCharactersUnlocked;
        private static DebuggerComponent mDebugger;
        private static GameObject mIndicator;
        private static GameObject mInputBlocker;
        public static bool IsMenuOpen => mDebugger != null && mDebugger.IsActiveWindow && mDebugger.ShouldShowFullWindow;
        private static string mMessage = "F2~F8을 누르면 테스트를 시작합니다. 일반 진행은 보호됩니다.";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            mDebugger = null;
            mIndicator = null;
            mInputBlocker = null;
            IsInvincible = IsInfiniteMoneyEnabled = IsInfiniteBattleResourcesEnabled = IsTimeLimitDisabled = mbCharactersUnlocked = IsRestoring = false;
            mMessage = "F2~F8을 누르면 테스트를 시작합니다. 일반 진행은 보호됩니다.";
        }

        internal static void Initialize()
        {
            if (!IsAvailable)
            {
                return;
            }

            mDebugger = GameEntry.GetComponentOrNull<DebuggerComponent>();
            if (mDebugger != null && mDebugger.GetDebuggerWindowOrNull(WINDOW_PATH) == null)
            {
                mDebugger.RegisterDebuggerWindow(WINDOW_PATH, new CommandsWindow());
            }
        }

        internal static void Tick()
        {
            if (!IsAvailable || !LunaBootstrap.IsReady || LunaBootstrap.IsShuttingDown)
            {
                return;
            }

            if (IsRestoring && LunaScenes.CurrentScene == "Lobby" && !LunaScenes.IsTransitioning &&
                LunaScenes.RequestedScene == null && LunaScenes.CurrentGame == null && LunaScenes.CurrentLobbyGame != null)
            {
                LunaRuntimeData.EndDeveloperSession();
                IsRestoring = false;
                LunaScenes.CurrentLobbyGame.RefreshRoster();
                LunaUI.Close(EUI_TYPE.LOBBY);
                LunaUI.Open(EUI_TYPE.LOBBY);
                mMessage = "테스트 종료 · 원래 재화, 캐릭터, 편성, 진행을 복원했습니다.";
            }
            for (int key = (int)KeyCode.F1; key <= (int)KeyCode.F10; key++)
            {
                if (Input.GetKeyDown((KeyCode)key))
                {
                    Execute((KeyCode)key);
                }
            }

            refreshInputBlocker();
            applyCheats();
        }

        public static bool Execute(KeyCode key)
        {
            if (!IsAvailable || !LunaBootstrap.IsReady || LunaBootstrap.IsShuttingDown)
            {
                return false;
            }

            if (key == KeyCode.F1)
            {
                if (mDebugger == null)
                {
                    return false;
                }

                mDebugger.IsActiveWindow = true;
                mDebugger.ShouldShowFullWindow = !mDebugger.ShouldShowFullWindow;
                mDebugger.WindowRect = new Rect(10f, 90f, Mathf.Min(650f, Screen.width - 20f), Mathf.Min(600f, Screen.height - 100f));
                mDebugger.SelectDebuggerWindow(WINDOW_PATH);
                refreshInputBlocker();
                return true;
            }
            if (IsRestoring || LunaScenes.IsTransitioning || LunaScenes.RequestedScene != null)
            {
                return false;
            }

            if (key == KeyCode.F10)
            {
                if (!IsActive)
                {
                    return false;
                }

                IsInvincible = IsInfiniteMoneyEnabled = IsInfiniteBattleResourcesEnabled = IsTimeLimitDisabled = mbCharactersUnlocked = false;
                IsRestoring = true;
                if (mIndicator != null)
                {
                    UnityEngine.Object.Destroy(mIndicator);
                }

                mIndicator = null;
                // The leaving round settles with its frozen normal snapshot before restoration.
                LunaScenes.Load("Lobby");
                mMessage = "로비로 돌아가 원래 진행을 복원하는 중입니다.";
                return true;
            }
            if ((int)key < (int)KeyCode.F2 || (int)key > (int)KeyCode.F8)
            {
                return false;
            }

            if (!IsActive && !LunaRuntimeData.BeginDeveloperSession())
            {
                mMessage = "현재 진행을 저장할 수 없어 테스트를 시작하지 못했습니다.";
                return false;
            }
            switch (key)
            {
                case KeyCode.F2:
                    IsInvincible = !IsInvincible;
                    break;
                case KeyCode.F3:
                    mbCharactersUnlocked = true;
                    foreach (ObjectData unit in LunaDataTable.Instance.UnitTable.Values)
                    {
                        unit.cardCount = Mathf.Max(1, unit.cardCount);
                    }

                    refreshForm(EUI_TYPE.CHARACTERLIST);
                    break;
                case KeyCode.F4:
                    IsInfiniteMoneyEnabled = !IsInfiniteMoneyEnabled;
                    break;
                case KeyCode.F5:
                    IsInfiniteBattleResourcesEnabled = !IsInfiniteBattleResourcesEnabled;
                    break;
                case KeyCode.F6:
                    LunaDataTable.Instance.playerData.UnlockedFloor = 30;
                    refreshForm(EUI_TYPE.SELECTSTAGE);
                    break;
                case KeyCode.F7:
                    IsTimeLimitDisabled = !IsTimeLimitDisabled;
                    break;
                case KeyCode.F8:
                    LunaGame round = LunaScenes.CurrentGame;
                    if (round == null || round.IsStageStopped)
                    {
                        mMessage = "전투 중에 사용할 수 있습니다.";
                        return false;
                    }
                    if (round is BasicDungeon basic)
                    {
                        UnitLogic tower = UnitLogic.From(basic.gameEnemyTower);
                        if (tower == null)
                        {
                            return false;
                        }

                        tower.stat.Hp = 0f;
                    }
                    else if (round is BossDungeon boss && boss.Boss != null)
                    {
                        boss.Boss.stat.Hp = 0f;
                    }
                    else if (round is EndlessDungeon)
                    {
                        foreach (UnitLogic unit in UnitLogic.ActiveUnits)
                        {
                            if (unit.Data != null && unit.Data.RoundID == round.RoundID && unit.UnitSide == EUnitSide.Enemy)
                            {
                                unit.stat.Hp = 0f;
                            }
                        }
                    }

                    break;
                default:
                    break;
            }
            mMessage = "테스트 중 변경은 일반 진행에 저장되지 않습니다. F10으로 원상복구합니다.";
            showIndicator();
            applyCheats();
            return true;
        }

        public static bool PreventsDamage(UnitLogic unit) => IsActive && IsInvincible && unit != null &&
            unit.Data != null && unit.Data.RoundID > 0 && unit.UnitSide == EUnitSide.Allied;

        private static void refreshForm(EUI_TYPE type)
        {
            if (!LunaUI.IsOpenOrLoading(type))
            {
                return;
            }

            LunaUI.Close(type);
            LunaUI.Open(type);
        }

        private static void applyCheats()
        {
            if (!IsActive || IsRestoring)
            {
                return;
            }

            LunaDataTable table = LunaDataTable.Instance;
            if (IsInfiniteMoneyEnabled)
            {
                table.playerData.Gold = Mathf.Max(table.playerData.Gold, 1000000);
                table.playerData.StarStone = Mathf.Max(table.playerData.StarStone, 100000);
            }
            if (mbCharactersUnlocked)
            {
                foreach (ObjectData unit in table.UnitTable.Values)
                {
                    unit.cardCount = Mathf.Max(1, unit.cardCount);
                }
            }

            LunaGame round = LunaScenes.CurrentGame;
            if (IsInfiniteBattleResourcesEnabled && round?.Roster != null)
            {
                round.Roster.Gold = round.Roster.MaxGold;
                round.Roster.Mana = round.Roster.MaxMana;
            }
            if (IsInvincible && round != null)
            {
                foreach (UnitLogic unit in UnitLogic.ActiveUnits)
                {
                    if (PreventsDamage(unit) && unit.stat.Hp > 0f)
                    {
                        unit.stat.Hp = unit.HealthBarHpPoint;
                    }
                }
            }
        }

        private static void showIndicator()
        {
            if (mIndicator != null)
            {
                return;
            }

            mIndicator = new GameObject("DeveloperModeIndicator", typeof(RectTransform), typeof(Canvas), typeof(Text), typeof(Shadow));
            var rect = (RectTransform)mIndicator.transform;
            rect.SetParent(LunaBootstrap.RootCanvas.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-16f, -145f);
            rect.sizeDelta = new Vector2(500f, 30f);
            Canvas canvas = mIndicator.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 31000;
            Text label = mIndicator.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 18;
            label.alignment = TextAnchor.MiddleRight;
            label.color = Color.yellow;
            label.raycastTarget = false;
            label.text = "개발자 모드 · F1 메뉴 · F10 원상복구";
        }

        private static void refreshInputBlocker()
        {
            if (IsMenuOpen && mInputBlocker == null)
            {
                mInputBlocker = new GameObject("DeveloperMenuInputBlocker", typeof(RectTransform), typeof(Canvas), typeof(Image), typeof(GraphicRaycaster));
                var rect = (RectTransform)mInputBlocker.transform;
                rect.SetParent(LunaBootstrap.RootCanvas.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                Canvas canvas = mInputBlocker.GetComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 32000;
                mInputBlocker.GetComponent<Image>().color = Color.clear;
            }
            if (mInputBlocker != null)
            {
                mInputBlocker.SetActive(IsMenuOpen);
            }
        }

        internal static void Shutdown()
        {
            if (mIndicator != null)
            {
                UnityEngine.Object.Destroy(mIndicator);
            }

            if (mInputBlocker != null)
            {
                UnityEngine.Object.Destroy(mInputBlocker);
            }

            mIndicator = null;
            mInputBlocker = null;
            mDebugger = null;
            IsInvincible = IsInfiniteMoneyEnabled = IsInfiniteBattleResourcesEnabled = IsTimeLimitDisabled = mbCharactersUnlocked = IsRestoring = false;
        }

        private sealed class CommandsWindow : IDebuggerWindow
        {
            public void Initialize(params object[] args)
            {
            }
            public void Shutdown() => LunaDeveloperMode.Shutdown();
            public void OnEnter()
            {
            }
            public void OnLeave()
            {
            }
            public void OnUpdate(float elapsed, float realElapsed)
            {
            }
            public void OnDraw()
            {
                GUILayout.Label("<b>루나 개발자 모드 · 일반 저장 보호</b>");
                GUILayout.Label(mMessage);
                GUILayout.BeginVertical("box");
                draw(KeyCode.F2, "아군 체력 무한 (루나·동료·거점)", IsInvincible);
                draw(KeyCode.F3, "모든 영웅·병사 해금", mbCharactersUnlocked);
                draw(KeyCode.F4, "골드·별석 무한", IsInfiniteMoneyEnabled);
                draw(KeyCode.F5, "전투 골드·마나 무한", IsInfiniteBattleResourcesEnabled);
                draw(KeyCode.F6, "모든 스테이지·던전 해금", IsActive && LunaDataTable.Instance.playerData.UnlockedFloor == 30);
                draw(KeyCode.F7, "제한시간 무제한", IsTimeLimitDisabled);
                if (GUILayout.Button("F8  현재 스테이지 / 무한던전 층 클리어"))
                {
                    Execute(KeyCode.F8);
                }

                GUILayout.EndVertical();
                if (GUILayout.Button("F10  테스트 종료 · 로비로 복귀하고 원상복구"))
                {
                    Execute(KeyCode.F10);
                }

                GUILayout.Label("F1: 메뉴 열기/닫기 · 메뉴를 닫아도 적용한 기능은 유지됩니다.");
            }
            private static void draw(KeyCode key, string label, bool bOn)
            {
                if (GUILayout.Button(key + "  " + label + (bOn ? "  [ON]" : "  [OFF]")))
                {
                    Execute(key);
                }
            }
        }
    }
}
