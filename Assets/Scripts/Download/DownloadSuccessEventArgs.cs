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
    public sealed class DownloadSuccessEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(DownloadSuccessEventArgs).GetHashCode();

        public DownloadSuccessEventArgs()
        {
            SerialID = 0;
            DownloadPath = null;
            DownloadURI = null;
            CurrentLength = 0L;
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

        public long CurrentLength
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public static DownloadSuccessEventArgs Create(GameFramework.Download.DownloadSuccessEventArgs e)
        {
            DownloadSuccessEventArgs downloadSuccessEventArgs = ReferencePool.Acquire<DownloadSuccessEventArgs>();
            downloadSuccessEventArgs.SerialID = e.SerialID;
            downloadSuccessEventArgs.DownloadPath = e.DownloadPath;
            downloadSuccessEventArgs.DownloadURI = e.DownloadURI;
            downloadSuccessEventArgs.CurrentLength = e.CurrentLength;
            downloadSuccessEventArgs.UserData = e.UserData;
            return downloadSuccessEventArgs;
        }

        public override void Clear()
        {
            SerialID = 0;
            DownloadPath = null;
            DownloadURI = null;
            CurrentLength = 0L;
            UserData = null;
        }
    }
}
