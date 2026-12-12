//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------

using GameFramework.Resource;
using System;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Framework/Resource")]
    public sealed class ResourceComponent : GameFrameworkComponent
    {
        private IResourceManager mResourceManager = null;

        [SerializeField]
        private float mMinUnloadUnusedAssetsInterval = 60f;

        [SerializeField]
        private float mMaxUnloadUnusedAssetsInterval = 300f;

        private float mLastUnloadUnusedAssetsOperationElapseSeconds = 0f;
        private bool mbForceUnloadUnusedAssets = false;
        private bool mbPreorderUnloadUnusedAssets = false;
        private bool mbPerformGCCollect = false;
        private AsyncOperation mAsyncOperation = null;

        /// <summary>
        /// 다른 컴포넌트들이 IResourceManager를 주입받을 때 사용합니다.
        /// </summary>
        public IResourceManager ResourceManager => mResourceManager;

        public bool IsShuttingDown => mResourceManager is ResourceManager manager && manager.IsShuttingDown;
        public bool IsShutdown => mResourceManager is ResourceManager manager && manager.IsShutdown;
        public int LoadedHandleCount => mResourceManager is ResourceManager manager ? manager.LoadedHandleCount : 0;
        public int PendingLoadCount => mResourceManager is ResourceManager manager ? manager.PendingLoadCount : 0;
        public int PendingUnloadCount => mResourceManager is ResourceManager manager ? manager.PendingUnloadCount : 0;

        public void BeginShutdown() => (mResourceManager as ResourceManager)?.BeginShutdown();

        // Native pools must release Entity/UI/Sound assets before this adapter is stopped.
        public void Shutdown() => (mResourceManager as ResourceManager)?.Shutdown();

        // Debugger 호환용 (Addressables 모드에서는 의미 없음)
        public string ApplicableGameVersion => string.Empty;
        public int InternalResourceVersion => 0;

        protected override void Awake()
        {
            base.Awake();
            mResourceManager = new ResourceManager();
        }

        private void Start()
        {
            mResourceManager.InitResources(onInitResourcesComplete);
        }

        private void Update()
        {
            if (IsShuttingDown)
            {
                return;
            }

            mLastUnloadUnusedAssetsOperationElapseSeconds += Time.unscaledDeltaTime;
            if (mAsyncOperation == null &&
                (mbForceUnloadUnusedAssets ||
                 mLastUnloadUnusedAssetsOperationElapseSeconds >= mMaxUnloadUnusedAssetsInterval ||
                 mbPreorderUnloadUnusedAssets && mLastUnloadUnusedAssetsOperationElapseSeconds >= mMinUnloadUnusedAssetsInterval))
            {
                Log.Info("Unload unused assets...");
                mbForceUnloadUnusedAssets = false;
                mbPreorderUnloadUnusedAssets = false;
                mLastUnloadUnusedAssetsOperationElapseSeconds = 0f;
                mAsyncOperation = Resources.UnloadUnusedAssets();
            }

            if (mAsyncOperation != null && mAsyncOperation.isDone)
            {
                mAsyncOperation = null;
                if (mbPerformGCCollect)
                {
                    Log.Info("GC.Collect...");
                    mbPerformGCCollect = false;
                    GC.Collect();
                }
            }
        }

        private void OnDestroy()
        {
            // Fallback for forced Editor stop / destruction without the application's
            // staged shutdown. The Addressables adapter is not a registered Core module.
            GameFramework.GameFrameworkEntry.Shutdown();
            Shutdown();
        }

        private void onInitResourcesComplete()
        {
            Log.Info("Addressables resource manager initialized.");
        }

        // ─── 공개 API (기존과 동일한 인터페이스 유지) ───

        public EHasAssetResult HasAsset(string assetName) =>
            mResourceManager.HasAsset(assetName);

        public void InitResources(InitResourcesCompleteCallback initResourcesCompleteCallback) =>
            mResourceManager.InitResources(initResourcesCompleteCallback);

        public void LoadAsset(string assetName, LoadAssetCallbacks loadAssetCallbacks) =>
            mResourceManager.LoadAsset(assetName, loadAssetCallbacks);

        public void LoadAsset(string assetName, Type assetType, LoadAssetCallbacks loadAssetCallbacks) =>
            mResourceManager.LoadAsset(assetName, assetType, loadAssetCallbacks);

        public void LoadAsset(string assetName, int priority, LoadAssetCallbacks loadAssetCallbacks) =>
            mResourceManager.LoadAsset(assetName, priority, loadAssetCallbacks);

        public void LoadAsset(string assetName, LoadAssetCallbacks loadAssetCallbacks, object userData) =>
            mResourceManager.LoadAsset(assetName, loadAssetCallbacks, userData);

        public void LoadAsset(string assetName, Type assetType, int priority, LoadAssetCallbacks loadAssetCallbacks) =>
            mResourceManager.LoadAsset(assetName, assetType, priority, loadAssetCallbacks);

        public void LoadAsset(string assetName, Type assetType, LoadAssetCallbacks loadAssetCallbacks, object userData) =>
            mResourceManager.LoadAsset(assetName, assetType, loadAssetCallbacks, userData);

        public void LoadAsset(string assetName, int priority, LoadAssetCallbacks loadAssetCallbacks, object userData) =>
            mResourceManager.LoadAsset(assetName, priority, loadAssetCallbacks, userData);

        public void LoadAsset(string assetName, Type assetType, int priority, LoadAssetCallbacks loadAssetCallbacks, object userData) =>
            mResourceManager.LoadAsset(assetName, assetType, priority, loadAssetCallbacks, userData);

        public void UnloadAsset(object asset) =>
            mResourceManager.UnloadAsset(asset);

        public void LoadScene(string sceneAssetName, LoadSceneCallbacks loadSceneCallbacks) =>
            mResourceManager.LoadScene(sceneAssetName, loadSceneCallbacks);

        public void LoadScene(string sceneAssetName, int priority, LoadSceneCallbacks loadSceneCallbacks) =>
            mResourceManager.LoadScene(sceneAssetName, priority, loadSceneCallbacks);

        public void LoadScene(string sceneAssetName, LoadSceneCallbacks loadSceneCallbacks, object userData) =>
            mResourceManager.LoadScene(sceneAssetName, loadSceneCallbacks, userData);

        public void LoadScene(string sceneAssetName, int priority, LoadSceneCallbacks loadSceneCallbacks, object userData) =>
            mResourceManager.LoadScene(sceneAssetName, priority, loadSceneCallbacks, userData);

        public void UnloadScene(string sceneAssetName, UnloadSceneCallbacks unloadSceneCallbacks) =>
            mResourceManager.UnloadScene(sceneAssetName, unloadSceneCallbacks);

        public void UnloadScene(string sceneAssetName, UnloadSceneCallbacks unloadSceneCallbacks, object userData) =>
            mResourceManager.UnloadScene(sceneAssetName, unloadSceneCallbacks, userData);

        public void UnloadUnusedAssets(bool bPerformGCCollect)
        {
            mbPreorderUnloadUnusedAssets = true;
            if (bPerformGCCollect)
            {
                mbPerformGCCollect = true;
            }
        }

        public void ForceUnloadUnusedAssets(bool bPerformGCCollect)
        {
            mbForceUnloadUnusedAssets = true;
            if (bPerformGCCollect)
            {
                mbPerformGCCollect = true;
            }
        }
    }
}
