//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Entity;
using GameFramework.Event;

namespace UnityGameFramework.Runtime
{
    public sealed class HideEntityCompleteEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(HideEntityCompleteEventArgs).GetHashCode();

        public HideEntityCompleteEventArgs()
        {
            EntityID = 0;
            EntityAssetName = null;
            EntityGroup = null;
            UserData = null;
        }

        public override int ID
        {
            get
            {
                return EVENT_ID;
            }
        }

        public int EntityID
        {
            get;
            private set;
        }

        public string EntityAssetName
        {
            get;
            private set;
        }

        public IEntityGroup EntityGroup
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public static HideEntityCompleteEventArgs Create(GameFramework.Entity.HideEntityCompleteEventArgs e)
        {
            HideEntityCompleteEventArgs hideEntityCompleteEventArgs = ReferencePool.Acquire<HideEntityCompleteEventArgs>();
            hideEntityCompleteEventArgs.EntityID = e.EntityID;
            hideEntityCompleteEventArgs.EntityAssetName = e.EntityAssetName;
            hideEntityCompleteEventArgs.EntityGroup = e.EntityGroup;
            hideEntityCompleteEventArgs.UserData = e.UserData;
            return hideEntityCompleteEventArgs;
        }

        public override void Clear()
        {
            EntityID = 0;
            EntityAssetName = null;
            EntityGroup = null;
            UserData = null;
        }
    }
}
