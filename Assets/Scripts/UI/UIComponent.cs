//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.ObjectPool;
using GameFramework.Resource;
using GameFramework.UI;
using System.Collections.Generic;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Framework/UI")]
    public sealed partial class UIComponent : GameFrameworkComponent
    {
        private const int DEFAULT_PRIORITY = 0;

        private IUIManager mUIManager = null;
        private EventComponent mEventComponent = null;

        private readonly List<IUIForm> mInternalUIFormResults = new List<IUIForm>();

        [UnityEngine.Serialization.FormerlySerializedAs("mEnableOpenUIFormSuccessEvent")]
        [SerializeField]
        private bool mbEnableOpenUIFormSuccessEvent = true;

        [UnityEngine.Serialization.FormerlySerializedAs("mEnableOpenUIFormFailureEvent")]
        [SerializeField]
        private bool mbEnableOpenUIFormFailureEvent = true;

        [UnityEngine.Serialization.FormerlySerializedAs("mEnableOpenUIFormUpdateEvent")]
        [SerializeField]
        private bool mbEnableOpenUIFormUpdateEvent = false;

        [UnityEngine.Serialization.FormerlySerializedAs("mEnableOpenUIFormDependencyAssetEvent")]
        [SerializeField]
        private bool mbEnableOpenUIFormDependencyAssetEvent = false;

        [UnityEngine.Serialization.FormerlySerializedAs("mEnableCloseUIFormCompleteEvent")]
        [SerializeField]
        private bool mbEnableCloseUIFormCompleteEvent = true;

        [SerializeField]
        private float mInstanceAutoReleaseInterval = 60f;

        [SerializeField]
        private int mInstanceCapacity = 16;

        [SerializeField]
        private float mInstanceExpireTime = 60f;

        [SerializeField]
        private int mInstancePriority = 0;

        [SerializeField]
        private Transform mInstanceRoot = null;

        [SerializeField]
        private string mUIFormHelperTypeName = "UnityGameFramework.Runtime.DefaultUIFormHelper";

        [SerializeField]
        private UIFormHelperBase mCustomUIFormHelper = null;

        [SerializeField]
        private string mUIGroupHelperTypeName = "UnityGameFramework.Runtime.DefaultUIGroupHelper";

        [SerializeField]
        private UIGroupHelperBase mCustomUIGroupHelper = null;

        [SerializeField]
        private UIGroup[] mUIGroups = null;

        public int UIGroupCount
        {
            get
            {
                return mUIManager.UIGroupCount;
            }
        }

        public float InstanceAutoReleaseInterval
        {
            get
            {
                return mUIManager.InstanceAutoReleaseInterval;
            }
            set
            {
                mUIManager.InstanceAutoReleaseInterval = mInstanceAutoReleaseInterval = value;
            }
        }

        public int InstanceCapacity
        {
            get
            {
                return mUIManager.InstanceCapacity;
            }
            set
            {
                mUIManager.InstanceCapacity = mInstanceCapacity = value;
            }
        }

        public float InstanceExpireTime
        {
            get
            {
                return mUIManager.InstanceExpireTime;
            }
            set
            {
                mUIManager.InstanceExpireTime = mInstanceExpireTime = value;
            }
        }

        public int InstancePriority
        {
            get
            {
                return mUIManager.InstancePriority;
            }
            set
            {
                mUIManager.InstancePriority = mInstancePriority = value;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            mUIManager = GameFrameworkEntry.GetModule<IUIManager>();
            if (mUIManager == null)
            {
                Log.Fatal("UI manager is invalid.");
                return;
            }

            if (mbEnableOpenUIFormSuccessEvent)
            {
                mUIManager.OpenUIFormSuccess += onOpenUIFormSuccess;
            }

            mUIManager.OpenUIFormFailure += onOpenUIFormFailure;

            if (mbEnableOpenUIFormUpdateEvent)
            {
                mUIManager.OpenUIFormUpdate += onOpenUIFormUpdate;
            }

            if (mbEnableOpenUIFormDependencyAssetEvent)
            {
                mUIManager.OpenUIFormDependencyAsset += onOpenUIFormDependencyAsset;
            }

            if (mbEnableCloseUIFormCompleteEvent)
            {
                mUIManager.CloseUIFormComplete += onCloseUIFormComplete;
            }
        }

        private void Start()
        {
            BaseComponent baseComponent = GameEntry.GetComponentOrNull<BaseComponent>();
            if (baseComponent == null)
            {
                Log.Fatal("Base component is invalid.");
                return;
            }

            mEventComponent = GameEntry.GetComponentOrNull<EventComponent>();
            if (mEventComponent == null)
            {
                Log.Fatal("Event component is invalid.");
                return;
            }

            mUIManager.SetResourceManager(GameEntry.GetComponentOrNull<ResourceComponent>().ResourceManager);

            mUIManager.SetObjectPoolManager(GameFrameworkEntry.GetModule<IObjectPoolManager>());
            mUIManager.InstanceAutoReleaseInterval = mInstanceAutoReleaseInterval;
            mUIManager.InstanceCapacity = mInstanceCapacity;
            mUIManager.InstanceExpireTime = mInstanceExpireTime;
            mUIManager.InstancePriority = mInstancePriority;

            UIFormHelperBase uiFormHelper = Helper.CreateHelperOrNull(mUIFormHelperTypeName, mCustomUIFormHelper);
            if (uiFormHelper == null)
            {
                Log.Error("Can not create UI form helper.");
                return;
            }

            uiFormHelper.name = "UI Form Helper";
            Transform transform = uiFormHelper.transform;
            transform.SetParent(this.transform);
            transform.localScale = Vector3.one;

            mUIManager.SetUIFormHelper(uiFormHelper);

            if (mInstanceRoot == null)
            {
                mInstanceRoot = new GameObject("UI Form Instances").transform;
                mInstanceRoot.SetParent(gameObject.transform);
                mInstanceRoot.localScale = Vector3.one;
            }

            mInstanceRoot.gameObject.layer = LayerMask.NameToLayer("UI");

            for (int i = 0; i < mUIGroups.Length; i++)
            {
                if (!AddUIGroup(mUIGroups[i].Name, mUIGroups[i].Depth))
                {
                    Log.Warning("Add UI group '{0}' failure.", mUIGroups[i].Name);
                    continue;
                }
            }
        }

        public bool HasUIGroup(string uiGroupName)
        {
            return mUIManager.HasUIGroup(uiGroupName);
        }

        public IUIGroup GetUIGroupOrNull(string uiGroupName)
        {
            return mUIManager.GetUIGroupOrNull(uiGroupName);
        }

        public IUIGroup[] GetAllUIGroups()
        {
            return mUIManager.GetAllUIGroups();
        }

        public void GetAllUIGroups(List<IUIGroup> results)
        {
            mUIManager.GetAllUIGroups(results);
        }

        public bool AddUIGroup(string uiGroupName)
        {
            return AddUIGroup(uiGroupName, 0);
        }

        public bool AddUIGroup(string uiGroupName, int depth)
        {
            if (mUIManager.HasUIGroup(uiGroupName))
            {
                return false;
            }

            UIGroupHelperBase uiGroupHelper = Helper.CreateHelperOrNull(mUIGroupHelperTypeName, mCustomUIGroupHelper, UIGroupCount);
            if (uiGroupHelper == null)
            {
                Log.Error("Can not create UI group helper.");
                return false;
            }

            uiGroupHelper.name = Utility.Text.Format("UI Group - {0}", uiGroupName);
            uiGroupHelper.gameObject.layer = LayerMask.NameToLayer("UI");
            Transform transform = uiGroupHelper.transform;
            transform.SetParent(mInstanceRoot);
            transform.localScale = Vector3.one;

            return mUIManager.AddUIGroup(uiGroupName, depth, uiGroupHelper);
        }

        public bool HasUIForm(int serialID)
        {
            return mUIManager.HasUIForm(serialID);
        }

        public bool HasUIForm(string uiFormAssetName)
        {
            return mUIManager.HasUIForm(uiFormAssetName);
        }

        public UIForm GetUIFormOrNull(int serialID)
        {
            return (UIForm)mUIManager.GetUIFormOrNull(serialID);
        }

        public UIForm GetUIFormOrNull(string uiFormAssetName)
        {
            return (UIForm)mUIManager.GetUIFormOrNull(uiFormAssetName);
        }

        public UIForm[] GetUIForms(string uiFormAssetName)
        {
            IUIForm[] uiForms = mUIManager.GetUIForms(uiFormAssetName);
            UIForm[] uiFormImpls = new UIForm[uiForms.Length];
            for (int i = 0; i < uiForms.Length; i++)
            {
                uiFormImpls[i] = (UIForm)uiForms[i];
            }

            return uiFormImpls;
        }

        public void GetUIForms(string uiFormAssetName, List<UIForm> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            mUIManager.GetUIForms(uiFormAssetName, mInternalUIFormResults);
            foreach (IUIForm uiForm in mInternalUIFormResults)
            {
                results.Add((UIForm)uiForm);
            }
        }

        public UIForm[] GetAllLoadedUIForms()
        {
            IUIForm[] uiForms = mUIManager.GetAllLoadedUIForms();
            UIForm[] uiFormImpls = new UIForm[uiForms.Length];
            for (int i = 0; i < uiForms.Length; i++)
            {
                uiFormImpls[i] = (UIForm)uiForms[i];
            }

            return uiFormImpls;
        }

        public void GetAllLoadedUIForms(List<UIForm> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            mUIManager.GetAllLoadedUIForms(mInternalUIFormResults);
            foreach (IUIForm uiForm in mInternalUIFormResults)
            {
                results.Add((UIForm)uiForm);
            }
        }

        public int[] GetAllLoadingUIFormSerialIds()
        {
            return mUIManager.GetAllLoadingUIFormSerialIds();
        }

        public void GetAllLoadingUIFormSerialIds(List<int> results)
        {
            mUIManager.GetAllLoadingUIFormSerialIds(results);
        }

        public bool IsLoadingUIForm(int serialID)
        {
            return mUIManager.IsLoadingUIForm(serialID);
        }

        public bool IsLoadingUIForm(string uiFormAssetName)
        {
            return mUIManager.IsLoadingUIForm(uiFormAssetName);
        }

        public bool IsValidUIForm(UIForm uiForm)
        {
            return mUIManager.IsValidUIForm(uiForm);
        }

        public int OpenUIForm(string uiFormAssetName, string uiGroupName)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, DEFAULT_PRIORITY, false, null);
        }

        public int OpenUIForm(string uiFormAssetName, string uiGroupName, int priority)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, priority, false, null);
        }

        public int OpenUIForm(string uiFormAssetName, string uiGroupName, bool bPauseCoveredUIForm)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, DEFAULT_PRIORITY, bPauseCoveredUIForm, null);
        }

        public int OpenUIForm(string uiFormAssetName, string uiGroupName, object userData)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, DEFAULT_PRIORITY, false, userData);
        }

        public int OpenUIForm(string uiFormAssetName, string uiGroupName, int priority, bool bPauseCoveredUIForm)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, priority, bPauseCoveredUIForm, null);
        }

        public int OpenUIForm(string uiFormAssetName, string uiGroupName, int priority, object userData)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, priority, false, userData);
        }

        public int OpenUIForm(string uiFormAssetName, string uiGroupName, bool bPauseCoveredUIForm, object userData)
        {
            return OpenUIForm(uiFormAssetName, uiGroupName, DEFAULT_PRIORITY, bPauseCoveredUIForm, userData);
        }

        public int OpenUIForm(string uiFormAssetName, string uiGroupName, int priority, bool bPauseCoveredUIForm, object userData)
        {
            return mUIManager.OpenUIForm(uiFormAssetName, uiGroupName, priority, bPauseCoveredUIForm, userData);
        }

        public void CloseUIForm(int serialID)
        {
            mUIManager.CloseUIForm(serialID);
        }

        public void CloseUIForm(int serialID, object userData)
        {
            mUIManager.CloseUIForm(serialID, userData);
        }

        public void CloseUIForm(UIForm uiForm)
        {
            mUIManager.CloseUIForm(uiForm);
        }

        public void CloseUIForm(UIForm uiForm, object userData)
        {
            mUIManager.CloseUIForm(uiForm, userData);
        }

        public void CloseAllLoadedUIForms()
        {
            mUIManager.CloseAllLoadedUIForms();
        }

        public void CloseAllLoadedUIForms(object userData)
        {
            mUIManager.CloseAllLoadedUIForms(userData);
        }

        public void CloseAllLoadingUIForms()
        {
            mUIManager.CloseAllLoadingUIForms();
        }

        public void RefocusUIForm(UIForm uiForm)
        {
            mUIManager.RefocusUIForm(uiForm);
        }

        public void RefocusUIForm(UIForm uiForm, object userData)
        {
            mUIManager.RefocusUIForm(uiForm, userData);
        }

        public void SetUIFormInstanceLocked(UIForm uiForm, bool bLocked)
        {
            if (uiForm == null)
            {
                Log.Warning("UI form is invalid.");
                return;
            }

            mUIManager.SetUIFormInstanceLocked(uiForm.gameObject, bLocked);
        }

        public void SetUIFormInstancePriority(UIForm uiForm, int priority)
        {
            if (uiForm == null)
            {
                Log.Warning("UI form is invalid.");
                return;
            }

            mUIManager.SetUIFormInstancePriority(uiForm.gameObject, priority);
        }

        private void onOpenUIFormSuccess(object sender, GameFramework.UI.OpenUIFormSuccessEventArgs e)
        {
            mEventComponent.Fire(this, OpenUIFormSuccessEventArgs.Create(e));
        }

        private void onOpenUIFormFailure(object sender, GameFramework.UI.OpenUIFormFailureEventArgs e)
        {
            Log.Warning("Open UI form failure, asset name '{0}', UI group name '{1}', pause covered UI form '{2}', error message '{3}'.", e.UIFormAssetName, e.UIGroupName, e.ShouldPauseCoveredUIForm, e.ErrorMessage);
            if (mbEnableOpenUIFormFailureEvent)
            {
                mEventComponent.Fire(this, OpenUIFormFailureEventArgs.Create(e));
            }
        }

        private void onOpenUIFormUpdate(object sender, GameFramework.UI.OpenUIFormUpdateEventArgs e)
        {
            mEventComponent.Fire(this, OpenUIFormUpdateEventArgs.Create(e));
        }

        private void onOpenUIFormDependencyAsset(object sender, GameFramework.UI.OpenUIFormDependencyAssetEventArgs e)
        {
            mEventComponent.Fire(this, OpenUIFormDependencyAssetEventArgs.Create(e));
        }

        private void onCloseUIFormComplete(object sender, GameFramework.UI.CloseUIFormCompleteEventArgs e)
        {
            mEventComponent.Fire(this, CloseUIFormCompleteEventArgs.Create(e));
        }
    }
}
