//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.WebRequest;
using System;
#if UNITY_5_4_OR_NEWER
using UnityEngine.Networking;
#else
using UnityEngine.Experimental.Networking;
#endif
using Utility = GameFramework.Utility;

namespace UnityGameFramework.Runtime
{
    public class UnityWebRequestAgentHelper : WebRequestAgentHelperBase, IDisposable
    {
        private UnityWebRequest mUnityWebRequest = null;
        private bool mbDisposed = false;

        private EventHandler<WebRequestAgentHelperCompleteEventArgs> mWebRequestAgentHelperCompleteEventHandler = null;
        private EventHandler<WebRequestAgentHelperErrorEventArgs> mWebRequestAgentHelperErrorEventHandler = null;

        public override event EventHandler<WebRequestAgentHelperCompleteEventArgs> WebRequestAgentHelperComplete
        {
            add
            {
                mWebRequestAgentHelperCompleteEventHandler += value;
            }
            remove
            {
                mWebRequestAgentHelperCompleteEventHandler -= value;
            }
        }

        public override event EventHandler<WebRequestAgentHelperErrorEventArgs> WebRequestAgentHelperError
        {
            add
            {
                mWebRequestAgentHelperErrorEventHandler += value;
            }
            remove
            {
                mWebRequestAgentHelperErrorEventHandler -= value;
            }
        }

        public override void Request(string webRequestURI, object userData)
        {
            if (mWebRequestAgentHelperCompleteEventHandler == null || mWebRequestAgentHelperErrorEventHandler == null)
            {
                Log.Fatal("Web request agent helper handler is invalid.");
                return;
            }

            WWWFormInfo wwwFormInfo = (WWWFormInfo)userData;
            if (wwwFormInfo.WWWForm == null)
            {
                mUnityWebRequest = UnityWebRequest.Get(webRequestURI);
            }
            else
            {
                mUnityWebRequest = UnityWebRequest.Post(webRequestURI, wwwFormInfo.WWWForm);
            }

#if UNITY_2017_2_OR_NEWER
            mUnityWebRequest.SendWebRequest();
#else
            mUnityWebRequest.Send();
#endif
        }

        public override void Request(string webRequestURI, byte[] postData, object userData)
        {
            if (mWebRequestAgentHelperCompleteEventHandler == null || mWebRequestAgentHelperErrorEventHandler == null)
            {
                Log.Fatal("Web request agent helper handler is invalid.");
                return;
            }

            mUnityWebRequest = UnityWebRequest.PostWwwForm(webRequestURI, Utility.Converter.GetString(postData));
#if UNITY_2017_2_OR_NEWER
            mUnityWebRequest.SendWebRequest();
#else
            mUnityWebRequest.Send();
#endif
        }

        public override void Reset()
        {
            if (mUnityWebRequest != null)
            {
                mUnityWebRequest.Dispose();
                mUnityWebRequest = null;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool bDisposing)
        {
            if (mbDisposed)
            {
                return;
            }

            if (bDisposing)
            {
                if (mUnityWebRequest != null)
                {
                    mUnityWebRequest.Dispose();
                    mUnityWebRequest = null;
                }
            }

            mbDisposed = true;
        }

        private void Update()
        {
            if (mUnityWebRequest == null || !mUnityWebRequest.isDone)
            {
                return;
            }

            bool bError = false;
#if UNITY_2020_2_OR_NEWER
            bError = mUnityWebRequest.result != UnityWebRequest.Result.Success;
#elif UNITY_2017_1_OR_NEWER
            bError = mUnityWebRequest.isNetworkError || mUnityWebRequest.isHttpError;
#else
            bError = mUnityWebRequest.bError;
#endif
            if (bError)
            {
                WebRequestAgentHelperErrorEventArgs webRequestAgentHelperErrorEventArgs = WebRequestAgentHelperErrorEventArgs.Create(mUnityWebRequest.error);
                mWebRequestAgentHelperErrorEventHandler(this, webRequestAgentHelperErrorEventArgs);
                ReferencePool.Release(webRequestAgentHelperErrorEventArgs);
            }
            else if (mUnityWebRequest.downloadHandler.isDone)
            {
                WebRequestAgentHelperCompleteEventArgs webRequestAgentHelperCompleteEventArgs = WebRequestAgentHelperCompleteEventArgs.Create(mUnityWebRequest.downloadHandler.data);
                mWebRequestAgentHelperCompleteEventHandler(this, webRequestAgentHelperCompleteEventArgs);
                ReferencePool.Release(webRequestAgentHelperCompleteEventArgs);
            }
        }
    }
}
