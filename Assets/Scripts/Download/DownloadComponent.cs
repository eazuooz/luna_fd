//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Download;
using System.Collections.Generic;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Framework/Download")]
    public sealed class DownloadComponent : GameFrameworkComponent
    {
        private const int DEFAULT_PRIORITY = 0;
        private const int ONE_MEGA_BYTES = 1024 * 1024;

        private IDownloadManager mDownloadManager = null;
        private EventComponent mEventComponent = null;

        [SerializeField]
        private Transform mInstanceRoot = null;

        [SerializeField]
        private string mDownloadAgentHelperTypeName = "UnityGameFramework.Runtime.UnityWebRequestDownloadAgentHelper";

        [SerializeField]
        private DownloadAgentHelperBase mCustomDownloadAgentHelper = null;

        [SerializeField]
        private int mDownloadAgentHelperCount = 3;

        [SerializeField]
        private float mTimeout = 30f;

        [SerializeField]
        private int mFlushSize = ONE_MEGA_BYTES;

        public bool IsPaused
        {
            get
            {
                return mDownloadManager.IsPaused;
            }
            set
            {
                mDownloadManager.IsPaused = value;
            }
        }

        public int TotalAgentCount
        {
            get
            {
                return mDownloadManager.TotalAgentCount;
            }
        }

        public int FreeAgentCount
        {
            get
            {
                return mDownloadManager.FreeAgentCount;
            }
        }

        public int WorkingAgentCount
        {
            get
            {
                return mDownloadManager.WorkingAgentCount;
            }
        }

        public int WaitingTaskCount
        {
            get
            {
                return mDownloadManager.WaitingTaskCount;
            }
        }

        public float Timeout
        {
            get
            {
                return mDownloadManager.Timeout;
            }
            set
            {
                mDownloadManager.Timeout = mTimeout = value;
            }
        }

        public int FlushSize
        {
            get
            {
                return mDownloadManager.FlushSize;
            }
            set
            {
                mDownloadManager.FlushSize = mFlushSize = value;
            }
        }

        public float CurrentSpeed
        {
            get
            {
                return mDownloadManager.CurrentSpeed;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            mDownloadManager = GameFrameworkEntry.GetModule<IDownloadManager>();
            if (mDownloadManager == null)
            {
                Log.Fatal("Download manager is invalid.");
                return;
            }

            mDownloadManager.DownloadStart += onDownloadStart;
            mDownloadManager.DownloadUpdate += onDownloadUpdate;
            mDownloadManager.DownloadSuccess += onDownloadSuccess;
            mDownloadManager.DownloadFailure += onDownloadFailure;
            mDownloadManager.FlushSize = mFlushSize;
            mDownloadManager.Timeout = mTimeout;
        }

        private void Start()
        {
            mEventComponent = GameEntry.GetComponentOrNull<EventComponent>();
            if (mEventComponent == null)
            {
                Log.Fatal("Event component is invalid.");
                return;
            }

            if (mInstanceRoot == null)
            {
                mInstanceRoot = new GameObject("Download Agent Instances").transform;
                mInstanceRoot.SetParent(gameObject.transform);
                mInstanceRoot.localScale = Vector3.one;
            }

            for (int i = 0; i < mDownloadAgentHelperCount; i++)
            {
                addDownloadAgentHelper(i);
            }
        }

        public STaskInfo GetDownloadInfo(int serialID)
        {
            return mDownloadManager.GetDownloadInfo(serialID);
        }

        public STaskInfo[] GetDownloadInfos(string tag)
        {
            return mDownloadManager.GetDownloadInfos(tag);
        }

        public void GetDownloadInfos(string tag, List<STaskInfo> results)
        {
            mDownloadManager.GetDownloadInfos(tag, results);
        }

        public STaskInfo[] GetAllDownloadInfos()
        {
            return mDownloadManager.GetAllDownloadInfos();
        }

        public void GetAllDownloadInfos(List<STaskInfo> results)
        {
            mDownloadManager.GetAllDownloadInfos(results);
        }

        public int AddDownload(string downloadPath, string downloadURI)
        {
            return AddDownload(downloadPath, downloadURI, null, DEFAULT_PRIORITY, null);
        }

        public int AddDownload(string downloadPath, string downloadURI, string tag)
        {
            return AddDownload(downloadPath, downloadURI, tag, DEFAULT_PRIORITY, null);
        }

        public int AddDownload(string downloadPath, string downloadURI, int priority)
        {
            return AddDownload(downloadPath, downloadURI, null, priority, null);
        }

        public int AddDownload(string downloadPath, string downloadURI, object userData)
        {
            return AddDownload(downloadPath, downloadURI, null, DEFAULT_PRIORITY, userData);
        }

        public int AddDownload(string downloadPath, string downloadURI, string tag, int priority)
        {
            return AddDownload(downloadPath, downloadURI, tag, priority, null);
        }

        public int AddDownload(string downloadPath, string downloadURI, string tag, object userData)
        {
            return AddDownload(downloadPath, downloadURI, tag, DEFAULT_PRIORITY, userData);
        }

        public int AddDownload(string downloadPath, string downloadURI, int priority, object userData)
        {
            return AddDownload(downloadPath, downloadURI, null, priority, userData);
        }

        public int AddDownload(string downloadPath, string downloadURI, string tag, int priority, object userData)
        {
            return mDownloadManager.AddDownload(downloadPath, downloadURI, tag, priority, userData);
        }

        public bool RemoveDownload(int serialID)
        {
            return mDownloadManager.RemoveDownload(serialID);
        }

        public int RemoveDownloads(string tag)
        {
            return mDownloadManager.RemoveDownloads(tag);
        }

        public int RemoveAllDownloads()
        {
            return mDownloadManager.RemoveAllDownloads();
        }

        private void addDownloadAgentHelper(int index)
        {
            DownloadAgentHelperBase downloadAgentHelper = Helper.CreateHelperOrNull(mDownloadAgentHelperTypeName, mCustomDownloadAgentHelper, index);
            if (downloadAgentHelper == null)
            {
                Log.Error("Can not create download agent helper.");
                return;
            }

            downloadAgentHelper.name = Utility.Text.Format("Download Agent Helper - {0}", index);
            Transform transform = downloadAgentHelper.transform;
            transform.SetParent(mInstanceRoot);
            transform.localScale = Vector3.one;

            mDownloadManager.AddDownloadAgentHelper(downloadAgentHelper);
        }

        private void onDownloadStart(object sender, GameFramework.Download.DownloadStartEventArgs e)
        {
            mEventComponent.Fire(this, DownloadStartEventArgs.Create(e));
        }

        private void onDownloadUpdate(object sender, GameFramework.Download.DownloadUpdateEventArgs e)
        {
            mEventComponent.Fire(this, DownloadUpdateEventArgs.Create(e));
        }

        private void onDownloadSuccess(object sender, GameFramework.Download.DownloadSuccessEventArgs e)
        {
            mEventComponent.Fire(this, DownloadSuccessEventArgs.Create(e));
        }

        private void onDownloadFailure(object sender, GameFramework.Download.DownloadFailureEventArgs e)
        {
            Log.Warning("Download failure, download serial id '{0}', download path '{1}', download uri '{2}', error message '{3}'.", e.SerialID, e.DownloadPath, e.DownloadURI, e.ErrorMessage);
            mEventComponent.Fire(this, DownloadFailureEventArgs.Create(e));
        }
    }
}
