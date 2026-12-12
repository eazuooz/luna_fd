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
    public sealed class DownloadUpdateEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(DownloadUpdateEventArgs).GetHashCode();

        public DownloadUpdateEventArgs()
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

        public static DownloadUpdateEventArgs Create(GameFramework.Download.DownloadUpdateEventArgs e)
        {
            DownloadUpdateEventArgs downloadUpdateEventArgs = ReferencePool.Acquire<DownloadUpdateEventArgs>();
            downloadUpdateEventArgs.SerialID = e.SerialID;
            downloadUpdateEventArgs.DownloadPath = e.DownloadPath;
            downloadUpdateEventArgs.DownloadURI = e.DownloadURI;
            downloadUpdateEventArgs.CurrentLength = e.CurrentLength;
            downloadUpdateEventArgs.UserData = e.UserData;
            return downloadUpdateEventArgs;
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
