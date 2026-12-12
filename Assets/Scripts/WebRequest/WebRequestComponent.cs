//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.WebRequest;
using System.Collections.Generic;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Framework/Web Request")]
    public sealed class WebRequestComponent : GameFrameworkComponent
    {
        private const int DEFAULT_PRIORITY = 0;

        private IWebRequestManager mWebRequestManager = null;
        private EventComponent mEventComponent = null;

        [SerializeField]
        private Transform mInstanceRoot = null;

        [SerializeField]
        private string mWebRequestAgentHelperTypeName = "UnityGameFramework.Runtime.UnityWebRequestAgentHelper";

        [SerializeField]
        private WebRequestAgentHelperBase mCustomWebRequestAgentHelper = null;

        [SerializeField]
        private int mWebRequestAgentHelperCount = 1;

        [SerializeField]
        private float mTimeout = 30f;

        public int TotalAgentCount
        {
            get
            {
                return mWebRequestManager.TotalAgentCount;
            }
        }

        public int FreeAgentCount
        {
            get
            {
                return mWebRequestManager.FreeAgentCount;
            }
        }

        public int WorkingAgentCount
        {
            get
            {
                return mWebRequestManager.WorkingAgentCount;
            }
        }

        public int WaitingTaskCount
        {
            get
            {
                return mWebRequestManager.WaitingTaskCount;
            }
        }

        public float Timeout
        {
            get
            {
                return mWebRequestManager.Timeout;
            }
            set
            {
                mWebRequestManager.Timeout = mTimeout = value;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            mWebRequestManager = GameFrameworkEntry.GetModule<IWebRequestManager>();
            if (mWebRequestManager == null)
            {
                Log.Fatal("Web request manager is invalid.");
                return;
            }

            mWebRequestManager.Timeout = mTimeout;
            mWebRequestManager.WebRequestStart += onWebRequestStart;
            mWebRequestManager.WebRequestSuccess += onWebRequestSuccess;
            mWebRequestManager.WebRequestFailure += onWebRequestFailure;
        }

        private void Start()
        {
            mEventComponent = GameEntry.GetComponentOrNull<EventComponent>();
            if (mEventComponent == null)
            {
                Log.Fatal("Event component is invalid.");
                return;
            }

            if (mInstanceRoot == null)
            {
                mInstanceRoot = new GameObject("Web Request Agent Instances").transform;
                mInstanceRoot.SetParent(gameObject.transform);
                mInstanceRoot.localScale = Vector3.one;
            }

            for (int i = 0; i < mWebRequestAgentHelperCount; i++)
            {
                addWebRequestAgentHelper(i);
            }
        }

        public STaskInfo GetWebRequestInfo(int serialID)
        {
            return mWebRequestManager.GetWebRequestInfo(serialID);
        }

        public STaskInfo[] GetWebRequestInfos(string tag)
        {
            return mWebRequestManager.GetWebRequestInfos(tag);
        }

        public void GetAllWebRequestInfos(string tag, List<STaskInfo> results)
        {
            mWebRequestManager.GetAllWebRequestInfos(tag, results);
        }

        public STaskInfo[] GetAllWebRequestInfos()
        {
            return mWebRequestManager.GetAllWebRequestInfos();
        }

        public void GetAllWebRequestInfos(List<STaskInfo> results)
        {
            mWebRequestManager.GetAllWebRequestInfos(results);
        }

        public int AddWebRequest(string webRequestURI)
        {
            return addWebRequest(webRequestURI, null, null, null, DEFAULT_PRIORITY, null);
        }

        public int AddWebRequest(string webRequestURI, byte[] postData)
        {
            return addWebRequest(webRequestURI, postData, null, null, DEFAULT_PRIORITY, null);
        }

        public int AddWebRequest(string webRequestURI, WWWForm wwwForm)
        {
            return addWebRequest(webRequestURI, null, wwwForm, null, DEFAULT_PRIORITY, null);
        }

        public int AddWebRequest(string webRequestURI, string tag)
        {
            return addWebRequest(webRequestURI, null, null, tag, DEFAULT_PRIORITY, null);
        }

        public int AddWebRequest(string webRequestURI, int priority)
        {
            return addWebRequest(webRequestURI, null, null, null, priority, null);
        }

        public int AddWebRequest(string webRequestURI, object userData)
        {
            return addWebRequest(webRequestURI, null, null, null, DEFAULT_PRIORITY, userData);
        }

        public int AddWebRequest(string webRequestURI, byte[] postData, string tag)
        {
            return addWebRequest(webRequestURI, postData, null, tag, DEFAULT_PRIORITY, null);
        }

        public int AddWebRequest(string webRequestURI, WWWForm wwwForm, string tag)
        {
            return addWebRequest(webRequestURI, null, wwwForm, tag, DEFAULT_PRIORITY, null);
        }

        public int AddWebRequest(string webRequestURI, byte[] postData, int priority)
        {
            return addWebRequest(webRequestURI, postData, null, null, priority, null);
        }

        public int AddWebRequest(string webRequestURI, WWWForm wwwForm, int priority)
        {
            return addWebRequest(webRequestURI, null, wwwForm, null, priority, null);
        }

        public int AddWebRequest(string webRequestURI, byte[] postData, object userData)
        {
            return addWebRequest(webRequestURI, postData, null, null, DEFAULT_PRIORITY, userData);
        }

        public int AddWebRequest(string webRequestURI, WWWForm wwwForm, object userData)
        {
            return addWebRequest(webRequestURI, null, wwwForm, null, DEFAULT_PRIORITY, userData);
        }

        public int AddWebRequest(string webRequestURI, string tag, int priority)
        {
            return addWebRequest(webRequestURI, null, null, tag, priority, null);
        }

        public int AddWebRequest(string webRequestURI, string tag, object userData)
        {
            return addWebRequest(webRequestURI, null, null, tag, DEFAULT_PRIORITY, userData);
        }

        public int AddWebRequest(string webRequestURI, int priority, object userData)
        {
            return addWebRequest(webRequestURI, null, null, null, priority, userData);
        }

        public int AddWebRequest(string webRequestURI, byte[] postData, string tag, int priority)
        {
            return addWebRequest(webRequestURI, postData, null, tag, priority, null);
        }

        public int AddWebRequest(string webRequestURI, WWWForm wwwForm, string tag, int priority)
        {
            return addWebRequest(webRequestURI, null, wwwForm, tag, priority, null);
        }

        public int AddWebRequest(string webRequestURI, byte[] postData, string tag, object userData)
        {
            return addWebRequest(webRequestURI, postData, null, tag, DEFAULT_PRIORITY, userData);
        }

        public int AddWebRequest(string webRequestURI, WWWForm wwwForm, string tag, object userData)
        {
            return addWebRequest(webRequestURI, null, wwwForm, tag, DEFAULT_PRIORITY, userData);
        }

        public int AddWebRequest(string webRequestURI, byte[] postData, int priority, object userData)
        {
            return addWebRequest(webRequestURI, postData, null, null, priority, userData);
        }

        public int AddWebRequest(string webRequestURI, WWWForm wwwForm, int priority, object userData)
        {
            return addWebRequest(webRequestURI, null, wwwForm, null, priority, userData);
        }

        public int AddWebRequest(string webRequestURI, string tag, int priority, object userData)
        {
            return addWebRequest(webRequestURI, null, null, tag, priority, userData);
        }

        public int AddWebRequest(string webRequestURI, byte[] postData, string tag, int priority, object userData)
        {
            return addWebRequest(webRequestURI, postData, null, tag, priority, userData);
        }

        public int AddWebRequest(string webRequestURI, WWWForm wwwForm, string tag, int priority, object userData)
        {
            return addWebRequest(webRequestURI, null, wwwForm, tag, priority, userData);
        }

        public bool RemoveWebRequest(int serialID)
        {
            return mWebRequestManager.RemoveWebRequest(serialID);
        }

        public int RemoveWebRequests(string tag)
        {
            return mWebRequestManager.RemoveWebRequests(tag);
        }

        public int RemoveAllWebRequests()
        {
            return mWebRequestManager.RemoveAllWebRequests();
        }

        private void addWebRequestAgentHelper(int index)
        {
            WebRequestAgentHelperBase webRequestAgentHelper = Helper.CreateHelperOrNull(mWebRequestAgentHelperTypeName, mCustomWebRequestAgentHelper, index);
            if (webRequestAgentHelper == null)
            {
                Log.Error("Can not create web request agent helper.");
                return;
            }

            webRequestAgentHelper.name = Utility.Text.Format("Web Request Agent Helper - {0}", index);
            Transform transform = webRequestAgentHelper.transform;
            transform.SetParent(mInstanceRoot);
            transform.localScale = Vector3.one;

            mWebRequestManager.AddWebRequestAgentHelper(webRequestAgentHelper);
        }

        private int addWebRequest(string webRequestURI, byte[] postData, WWWForm wwwForm, string tag, int priority, object userData)
        {
            return mWebRequestManager.AddWebRequest(webRequestURI, postData, tag, priority, WWWFormInfo.Create(wwwForm, userData));
        }

        private void onWebRequestStart(object sender, GameFramework.WebRequest.WebRequestStartEventArgs e)
        {
            mEventComponent.Fire(this, WebRequestStartEventArgs.Create(e));
        }

        private void onWebRequestSuccess(object sender, GameFramework.WebRequest.WebRequestSuccessEventArgs e)
        {
            mEventComponent.Fire(this, WebRequestSuccessEventArgs.Create(e));
        }

        private void onWebRequestFailure(object sender, GameFramework.WebRequest.WebRequestFailureEventArgs e)
        {
            Log.Warning("Web request failure, web request serial id '{0}', web request uri '{1}', error message '{2}'.", e.SerialID, e.WebRequestURI, e.ErrorMessage);
            mEventComponent.Fire(this, WebRequestFailureEventArgs.Create(e));
        }
    }
}
