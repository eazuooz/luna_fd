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
    public sealed class DownloadFailureEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(DownloadFailureEventArgs).GetHashCode();

        public DownloadFailureEventArgs()
        {
            SerialID = 0;
            DownloadPath = null;
            DownloadURI = null;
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

        public string DownloadPath
        {
            get;
            private set;
        }

        public string DownloadURI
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

        public static DownloadFailureEventArgs Create(GameFramework.Download.DownloadFailureEventArgs e)
        {
            DownloadFailureEventArgs downloadFailureEventArgs = ReferencePool.Acquire<DownloadFailureEventArgs>();
            downloadFailureEventArgs.SerialID = e.SerialID;
            downloadFailureEventArgs.DownloadPath = e.DownloadPath;
            downloadFailureEventArgs.DownloadURI = e.DownloadURI;
            downloadFailureEventArgs.ErrorMessage = e.ErrorMessage;
            downloadFailureEventArgs.UserData = e.UserData;
            return downloadFailureEventArgs;
        }

        public override void Clear()
        {
            SerialID = 0;
            DownloadPath = null;
            DownloadURI = null;
            ErrorMessage = null;
            UserData = null;
        }
    }
}
