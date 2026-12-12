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
    public sealed class WebRequestStartEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(WebRequestStartEventArgs).GetHashCode();

        public WebRequestStartEventArgs()
        {
            SerialID = 0;
            WebRequestURI = null;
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

        public static WebRequestStartEventArgs Create(GameFramework.WebRequest.WebRequestStartEventArgs e)
        {
            WWWFormInfo wwwFormInfo = (WWWFormInfo)e.UserData;
            WebRequestStartEventArgs webRequestStartEventArgs = ReferencePool.Acquire<WebRequestStartEventArgs>();
            webRequestStartEventArgs.SerialID = e.SerialID;
            webRequestStartEventArgs.WebRequestURI = e.WebRequestURI;
            webRequestStartEventArgs.UserData = wwwFormInfo.UserData;
            return webRequestStartEventArgs;
        }

        public override void Clear()
        {
            SerialID = 0;
            WebRequestURI = null;
            UserData = null;
        }
    }
}
