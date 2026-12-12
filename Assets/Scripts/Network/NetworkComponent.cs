//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Network;
using System.Collections.Generic;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Framework/Network")]
    public sealed class NetworkComponent : GameFrameworkComponent
    {
        private INetworkManager mNetworkManager = null;
        private EventComponent mEventComponent = null;

        public int NetworkChannelCount
        {
            get
            {
                return mNetworkManager.NetworkChannelCount;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            mNetworkManager = GameFrameworkEntry.GetModule<INetworkManager>();
            if (mNetworkManager == null)
            {
                Log.Fatal("Network manager is invalid.");
                return;
            }

            mNetworkManager.NetworkConnected += onNetworkConnected;
            mNetworkManager.NetworkClosed += onNetworkClosed;
            mNetworkManager.NetworkMissHeartBeat += onNetworkMissHeartBeat;
            mNetworkManager.NetworkError += onNetworkError;
            mNetworkManager.NetworkCustomError += onNetworkCustomError;
        }

        private void Start()
        {
            mEventComponent = GameEntry.GetComponentOrNull<EventComponent>();
            if (mEventComponent == null)
            {
                Log.Fatal("Event component is invalid.");
                return;
            }
        }

        public bool HasNetworkChannel(string name)
        {
            return mNetworkManager.HasNetworkChannel(name);
        }

        public INetworkChannel GetNetworkChannelOrNull(string name)
        {
            return mNetworkManager.GetNetworkChannelOrNull(name);
        }

        public INetworkChannel[] GetAllNetworkChannels()
        {
            return mNetworkManager.GetAllNetworkChannels();
        }

        public void GetAllNetworkChannels(List<INetworkChannel> results)
        {
            mNetworkManager.GetAllNetworkChannels(results);
        }

        public INetworkChannel CreateNetworkChannel(string name, EServiceType serviceType, INetworkChannelHelper networkChannelHelper)
        {
            return mNetworkManager.CreateNetworkChannel(name, serviceType, networkChannelHelper);
        }

        public bool DestroyNetworkChannel(string name)
        {
            return mNetworkManager.DestroyNetworkChannel(name);
        }

        private void onNetworkConnected(object sender, GameFramework.Network.NetworkConnectedEventArgs e)
        {
            mEventComponent.Fire(this, NetworkConnectedEventArgs.Create(e));
        }

        private void onNetworkClosed(object sender, GameFramework.Network.NetworkClosedEventArgs e)
        {
            mEventComponent.Fire(this, NetworkClosedEventArgs.Create(e));
        }

        private void onNetworkMissHeartBeat(object sender, GameFramework.Network.NetworkMissHeartBeatEventArgs e)
        {
            mEventComponent.Fire(this, NetworkMissHeartBeatEventArgs.Create(e));
        }

        private void onNetworkError(object sender, GameFramework.Network.NetworkErrorEventArgs e)
        {
            mEventComponent.Fire(this, NetworkErrorEventArgs.Create(e));
        }

        private void onNetworkCustomError(object sender, GameFramework.Network.NetworkCustomErrorEventArgs e)
        {
            mEventComponent.Fire(this, NetworkCustomErrorEventArgs.Create(e));
        }
    }
}
