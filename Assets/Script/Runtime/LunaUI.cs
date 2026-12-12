using System;
using System.Collections.Generic;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    // Game content identifiers, with the original serialized integer values retained.
    public enum EUI_TYPE
    {
        NONE, LOADING, LOBBY, CHARACTERLIST, UPGRADE, SELECTSTAGE, PLAYER, RESULT, PROGRESSBAR, STAGETEXT, GAMEOPTION, POPUP, CHARACTERINFO, GOODS, GAMESHOP, ACCOUNTSHOP, ADVENTURE, DUNGEON, PVP, LOTTERY, SKILL, EQUIPDESIGN, SELECTPOPUP, STAGEINFO, DUNGEONINFO, INVENTORY, QUITPOPUP, ITEMINFO, SKILLINFO
    }

    public sealed class LunaUIFormData
    {
        public EUI_TYPE Type
        {
            get; internal set;
        }
        public string AssetName
        {
            get; internal set;
        }
        public string GroupName
        {
            get; internal set;
        }
        public bool ShouldPauseCoveredForms
        {
            get; internal set;
        }
    }

    /// <summary>Game UI addresses only. Native UIComponent owns forms, depth, pause and loading.</summary>
    public static class LunaUI
    {
        private static readonly Dictionary<EUI_TYPE, LunaUIFormData> mDefinitions = new Dictionary<EUI_TYPE, LunaUIFormData>();
        private static readonly Dictionary<EUI_TYPE, int> mRequestedSerials = new Dictionary<EUI_TYPE, int>();
        private static UIComponent UI => GameEntry.GetComponentOrNull<UIComponent>();
        public static IEnumerable<LunaUIFormData> Definitions
        {
            get
            {
                EnsureDefinitions();
                return mDefinitions.Values;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            mDefinitions.Clear();
            mRequestedSerials.Clear();
        }
        internal static void Shutdown() => Reset();
        public static void Register(EUI_TYPE type, string assetName, string groupName, bool bPauseCovered)
        {
            var definition = new LunaUIFormData();
            definition.Type = type;
            definition.AssetName = assetName;
            definition.GroupName = groupName;
            definition.ShouldPauseCoveredForms = bPauseCovered;
            mDefinitions[type] = definition;
        }
        internal static void Initialize()
        {
            configureGroup("Main", 0);
            configureGroup("Hud", 1);
            configureGroup("Popup", 2);
            UI.InstanceCapacity = 0;
            UI.InstanceExpireTime = 0f;
            UI.InstanceAutoReleaseInterval = 0f;
            EnsureDefinitions();
        }
        private static void configureGroup(string name, int depth)
        {
            if (UI.HasUIGroup(name))
            {
                UI.GetUIGroupOrNull(name).Depth = depth;
            }
            else
            {
                UI.AddUIGroup(name, depth);
            }
        }
        public static void EnsureDefinitions()
        {
            if (mDefinitions.Count != 0)
            {
                return;
            }

            Register(EUI_TYPE.LOADING, "Luna/UI/LOADING", "Main", true);
            Register(EUI_TYPE.LOBBY, "Luna/UI/LOBBY", "Main", true);
            Register(EUI_TYPE.CHARACTERLIST, "Luna/UI/CHARACTERLIST", "Main", true);
            Register(EUI_TYPE.UPGRADE, "Luna/UI/UPGRADE", "Main", false);
            Register(EUI_TYPE.SELECTSTAGE, "Luna/UI/SELECTSTAGE", "Main", true);
            Register(EUI_TYPE.PLAYER, "Luna/UI/PLAYER", "Hud", false);
            Register(EUI_TYPE.RESULT, "Luna/UI/RESULT", "Popup", false);
            Register(EUI_TYPE.PROGRESSBAR, "Luna/UI/PROGRESSBAR", "Hud", false);
            Register(EUI_TYPE.STAGETEXT, "Luna/UI/STAGETEXT", "Hud", false);
            Register(EUI_TYPE.GAMEOPTION, "Luna/UI/GAMEOPTION", "Hud", false);
            Register(EUI_TYPE.POPUP, "Luna/UI/POPUP", "Popup", false);
            Register(EUI_TYPE.CHARACTERINFO, "Luna/UI/CHARACTERINFO", "Popup", false);
            Register(EUI_TYPE.GOODS, "Luna/UI/GOODS", "Hud", false);
            Register(EUI_TYPE.GAMESHOP, "Luna/UI/GAMESHOP", "Popup", false);
            Register(EUI_TYPE.ACCOUNTSHOP, "Luna/UI/ACCOUNTSHOP", "Popup", false);
            Register(EUI_TYPE.PVP, "Luna/UI/PVP", "Popup", false);
            Register(EUI_TYPE.LOTTERY, "Luna/UI/LOTTERY", "Popup", true);
            Register(EUI_TYPE.SKILL, "Luna/UI/SKILL", "Hud", false);
            Register(EUI_TYPE.EQUIPDESIGN, "Luna/UI/EQUIPDESIGN", "Popup", false);
            Register(EUI_TYPE.SELECTPOPUP, "Luna/UI/SELECTPOPUP", "Popup", false);
            Register(EUI_TYPE.STAGEINFO, "Luna/UI/STAGEINFO", "Popup", false);
            Register(EUI_TYPE.DUNGEONINFO, "Luna/UI/DUNGEONINFO", "Popup", false);
            Register(EUI_TYPE.INVENTORY, "Luna/UI/INVENTORY", "Popup", false);
            Register(EUI_TYPE.QUITPOPUP, "Luna/UI/QUITPOPUP", "Popup", false);
            Register(EUI_TYPE.ITEMINFO, "Luna/UI/ITEMINFO", "Popup", false);
            Register(EUI_TYPE.SKILLINFO, "Luna/UI/SKILLINFO", "Popup", false);
        }
        public static int Open(EUI_TYPE type)
        {
            if (type == EUI_TYPE.NONE)
            {
                return 0;
            }

            EnsureDefinitions();
            LunaUIFormData data;
            if (!mDefinitions.TryGetValue(type, out data))
            {
                throw new ArgumentException("Unknown UI form: " + type);
            }

            UIForm loaded = UI.GetUIFormOrNull(data.AssetName);
            if (loaded != null)
            {
                UI.RefocusUIForm(loaded);
                LunaScenes.CurrentLobbyGame?.RefreshInteraction();
                return loaded.SerialID;
            }
            if (UI.IsLoadingUIForm(data.AssetName))
            {
                int pending;
                return mRequestedSerials.TryGetValue(type, out pending) ? pending : 0;
            }

            int serial = UI.OpenUIForm(data.AssetName, data.GroupName, data.ShouldPauseCoveredForms, data);
            mRequestedSerials[type] = serial;
            LunaScenes.CurrentLobbyGame?.RefreshInteraction();
            return serial;
        }
        public static void Close(EUI_TYPE type)
        {
            LunaUIFormData data;
            if (!mDefinitions.TryGetValue(type, out data) || UI == null)
            {
                return;
            }

            int serial;
            if (mRequestedSerials.TryGetValue(type, out serial) && UI.IsLoadingUIForm(serial))
            {
                UI.CloseUIForm(serial);
            }

            mRequestedSerials.Remove(type);
            foreach (UIForm form in UI.GetUIForms(data.AssetName))
            {
                UI.CloseUIForm(form);
            }

            LunaScenes.CurrentLobbyGame?.RefreshInteraction();
        }
        internal static bool AllowsLobbyInteraction()
        {
            if (LunaDeveloperMode.IsMenuOpen)
            {
                return false;
            }

            EnsureDefinitions();
            if (UI == null || UI.GetUIFormOrNull(mDefinitions[EUI_TYPE.LOBBY].AssetName) == null)
            {
                return false;
            }

            foreach (LunaUIFormData data in mDefinitions.Values)
            {
                if (data.Type == EUI_TYPE.LOBBY || data.Type == EUI_TYPE.GOODS || data.Type == EUI_TYPE.GAMEOPTION)
                {
                    continue;
                }

                if (UI.IsLoadingUIForm(data.AssetName) || UI.GetUIFormOrNull(data.AssetName) != null)
                {
                    return false;
                }
            }
            return true;
        }
        public static bool IsTop(EUI_TYPE type)
        {
            LunaUIFormData data;
            if (!mDefinitions.TryGetValue(type, out data) || UI == null)
            {
                return false;
            }

            UIForm form = UI.GetUIFormOrNull(data.AssetName);
            return form != null && ReferenceEquals(form.UIGroup.CurrentUIForm, form);
        }
        internal static bool IsOpenOrLoading(EUI_TYPE type)
        {
            LunaUIFormData data;
            return mDefinitions.TryGetValue(type, out data) && UI != null &&
                (UI.IsLoadingUIForm(data.AssetName) || UI.GetUIFormOrNull(data.AssetName) != null);
        }
        public static void CloseSceneForms()
        {
            mRequestedSerials.Clear();
            if (UI == null)
            {
                return;
            }

            UI.CloseAllLoadingUIForms();
            UI.CloseAllLoadedUIForms();
        }
    }
}
