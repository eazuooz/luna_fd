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
    public sealed class NetworkClosedEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(NetworkClosedEventArgs).GetHashCode();

        public NetworkClosedEventArgs()
        {
            NetworkChannel = null;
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

        public static NetworkClosedEventArgs Create(GameFramework.Network.NetworkClosedEventArgs e)
        {
            NetworkClosedEventArgs networkClosedEventArgs = ReferencePool.Acquire<NetworkClosedEventArgs>();
            networkClosedEventArgs.NetworkChannel = e.NetworkChannel;
            return networkClosedEventArgs;
        }

        public override void Clear()
        {
            NetworkChannel = null;
        }
    }
}
