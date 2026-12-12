//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Event;

namespace UnityGameFramework.Runtime
{
    public sealed class WebRequestSuccessEventArgs : GameEventArgs
    {
        private byte[] mWebResponseBytes = null;

        public static readonly int EVENT_ID = typeof(WebRequestSuccessEventArgs).GetHashCode();

        public WebRequestSuccessEventArgs()
        {
            SerialID = 0;
            WebRequestURI = null;
            mWebResponseBytes = null;
            UserData = null;
        }

        public override int ID
        {
            get
            {
                return EVENT_ID;
            }
        }

        public int SerialID
        {
            get;
            private set;
        }

        public string WebRequestURI
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public byte[] GetWebResponseBytes()
        {
            return mWebResponseBytes;
        }

        public static WebRequestSuccessEventArgs Create(GameFramework.WebRequest.WebRequestSuccessEventArgs e)
        {
            WWWFormInfo wwwFormInfo = (WWWFormInfo)e.UserData;
            WebRequestSuccessEventArgs webRequestSuccessEventArgs = ReferencePool.Acquire<WebRequestSuccessEventArgs>();
            webRequestSuccessEventArgs.SerialID = e.SerialID;
            webRequestSuccessEventArgs.WebRequestURI = e.WebRequestURI;
            webRequestSuccessEventArgs.mWebResponseBytes = e.GetWebResponseBytes();
            webRequestSuccessEventArgs.UserData = wwwFormInfo.UserData;
            ReferencePool.Release(wwwFormInfo);
            return webRequestSuccessEventArgs;
        }

        public override void Clear()
        {
            SerialID = 0;
            WebRequestURI = null;
            mWebResponseBytes = null;
            UserData = null;
        }
    }
}
