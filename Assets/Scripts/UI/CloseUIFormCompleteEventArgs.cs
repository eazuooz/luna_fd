//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Event;
using GameFramework.UI;

namespace UnityGameFramework.Runtime
{
    public sealed class CloseUIFormCompleteEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(CloseUIFormCompleteEventArgs).GetHashCode();

        public CloseUIFormCompleteEventArgs()
        {
            SerialID = 0;
            UIFormAssetName = null;
            UIGroup = null;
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

        public string UIFormAssetName
        {
            get;
            private set;
        }

        public IUIGroup UIGroup
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public static CloseUIFormCompleteEventArgs Create(GameFramework.UI.CloseUIFormCompleteEventArgs e)
        {
            CloseUIFormCompleteEventArgs closeUIFormCompleteEventArgs = ReferencePool.Acquire<CloseUIFormCompleteEventArgs>();
            closeUIFormCompleteEventArgs.SerialID = e.SerialID;
            closeUIFormCompleteEventArgs.UIFormAssetName = e.UIFormAssetName;
            closeUIFormCompleteEventArgs.UIGroup = e.UIGroup;
            closeUIFormCompleteEventArgs.UserData = e.UserData;
            return closeUIFormCompleteEventArgs;
        }

        public override void Clear()
        {
            SerialID = 0;
            UIFormAssetName = null;
            UIGroup = null;
            UserData = null;
        }
    }
}
