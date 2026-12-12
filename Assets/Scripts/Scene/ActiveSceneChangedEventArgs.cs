//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Event;
using UnityEngine.SceneManagement;

namespace UnityGameFramework.Runtime
{
    public sealed class ActiveSceneChangedEventArgs : GameEventArgs
    {
        public static readonly int EVENT_ID = typeof(ActiveSceneChangedEventArgs).GetHashCode();

        public ActiveSceneChangedEventArgs()
        {
            LastActiveScene = default(Scene);
            ActiveScene = default(Scene);
        }

        public override int ID
        {
            get
            {
                return EVENT_ID;
            }
        }

        public Scene LastActiveScene
        {
            get;
            private set;
        }

        public Scene ActiveScene
        {
            get;
            private set;
        }

        public static ActiveSceneChangedEventArgs Create(Scene lastActiveScene, Scene activeScene)
        {
            ActiveSceneChangedEventArgs activeSceneChangedEventArgs = ReferencePool.Acquire<ActiveSceneChangedEventArgs>();
            activeSceneChangedEventArgs.LastActiveScene = lastActiveScene;
            activeSceneChangedEventArgs.ActiveScene = activeScene;
            return activeSceneChangedEventArgs;
        }

        public override void Clear()
        {
            LastActiveScene = default(Scene);
            ActiveScene = default(Scene);
        }
    }
}
