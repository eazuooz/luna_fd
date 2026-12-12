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
    public sealed class WebRequestFailureEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(WebRequestFailureEventArgs).GetHashCode();

        public WebRequestFailureEventArgs()
        {
            SerialID = 0;
            WebRequestURI = null;
            ErrorMessage = null;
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

        public string ErrorMessage
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public static WebRequestFailureEventArgs Create(GameFramework.WebRequest.WebRequestFailureEventArgs e)
        {
            WWWFormInfo wwwFormInfo = (WWWFormInfo)e.UserData;
            WebRequestFailureEventArgs webRequestFailureEventArgs = ReferencePool.Acquire<WebRequestFailureEventArgs>();
            webRequestFailureEventArgs.SerialID = e.SerialID;
            webRequestFailureEventArgs.WebRequestURI = e.WebRequestURI;
            webRequestFailureEventArgs.ErrorMessage = e.ErrorMessage;
            webRequestFailureEventArgs.UserData = wwwFormInfo.UserData;
            ReferencePool.Release(wwwFormInfo);
            return webRequestFailureEventArgs;
        }

        public override void Clear()
        {
            SerialID = 0;
            WebRequestURI = null;
            ErrorMessage = null;
            UserData = null;
        }
    }
}
