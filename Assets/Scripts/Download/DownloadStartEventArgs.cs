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
    public sealed class DownloadStartEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(DownloadStartEventArgs).GetHashCode();

        public DownloadStartEventArgs()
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

        public static DownloadStartEventArgs Create(GameFramework.Download.DownloadStartEventArgs e)
        {
            DownloadStartEventArgs downloadStartEventArgs = ReferencePool.Acquire<DownloadStartEventArgs>();
            downloadStartEventArgs.SerialID = e.SerialID;
            downloadStartEventArgs.DownloadPath = e.DownloadPath;
            downloadStartEventArgs.DownloadURI = e.DownloadURI;
            downloadStartEventArgs.CurrentLength = e.CurrentLength;
            downloadStartEventArgs.UserData = e.UserData;
            return downloadStartEventArgs;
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
