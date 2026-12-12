//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public class DefaultLogHelper : GameFrameworkLog.ILogHelper
    {
        public void Log(EGameFrameworkLogLevel level, object message)
        {
            switch (level)
            {
                case EGameFrameworkLogLevel.Debug:
                    Debug.Log(Utility.Text.Format("<color=#888888>{0}</color>", message));
                    break;

                case EGameFrameworkLogLevel.Info:
                    Debug.Log(message.ToString());
                    break;

                case EGameFrameworkLogLevel.Warning:
                    Debug.LogWarning(message.ToString());
                    break;

                case EGameFrameworkLogLevel.Error:
                    Debug.LogError(message.ToString());
                    break;

                default:
                    throw new GameFrameworkException(message.ToString());
            }
        }
    }
}
