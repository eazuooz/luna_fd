//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Event;
using GameFramework.Network;

namespace UnityGameFramework.Runtime
{
    public sealed class NetworkConnectedEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(NetworkConnectedEventArgs).GetHashCode();

        public NetworkConnectedEventArgs()
        {
            NetworkChannel = null;
            UserData = null;
        }

        public override int ID
        {
            get
            {
                return EVENT_ID;
            }
        }

        public INetworkChannel NetworkChannel
        {
            get;
            private set;
        }

        public object UserData
        {
            get;
            private set;
        }

        public static NetworkConnectedEventArgs Create(GameFramework.Network.NetworkConnectedEventArgs e)
        {
            NetworkConnectedEventArgs networkConnectedEventArgs = ReferencePool.Acquire<NetworkConnectedEventArgs>();
            networkConnectedEventArgs.NetworkChannel = e.NetworkChannel;
            networkConnectedEventArgs.UserData = e.UserData;
            return networkConnectedEventArgs;
        }

        public override void Clear()
        {
            NetworkChannel = null;
            UserData = null;
        }
    }
}
