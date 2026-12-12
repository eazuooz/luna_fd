//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework.Download;
using System;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public abstract class DownloadAgentHelperBase : MonoBehaviour, IDownloadAgentHelper
    {
        protected const int RANGE_NOT_SATISFIABLE_ERROR_CODE = 416;

        public abstract event EventHandler<DownloadAgentHelperUpdateBytesEventArgs> DownloadAgentHelperUpdateBytes;

        public abstract event EventHandler<DownloadAgentHelperUpdateLengthEventArgs> DownloadAgentHelperUpdateLength;

        public abstract event EventHandler<DownloadAgentHelperCompleteEventArgs> DownloadAgentHelperComplete;

        public abstract event EventHandler<DownloadAgentHelperErrorEventArgs> DownloadAgentHelperError;

        public abstract void Download(string downloadURI, object userData);

        public abstract void Download(string downloadURI, long fromPosition, object userData);

        public abstract void Download(string downloadURI, long fromPosition, long toPosition, object userData);

        public abstract void Reset();
    }
}
