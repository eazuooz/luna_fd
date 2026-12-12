using System;
using System.Collections.Generic;
using GameFramework;
using GameFramework.Event;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace Luna.Gameplay
{
    /// <summary>Routes asynchronous native spawn results. It never runs or forwards game logic.</summary>
    public static class LunaSpawn
    {
        private sealed class Request
        {
            public LunaEntityData Data;
            public int Round;
            public bool bCancelled;
            public Action<EntityLogicBase> Shown;
            public Action<string> Failed;
        }
        private static readonly Dictionary<int, Request> mPending = new Dictionary<int, Request>();
        private static readonly Dictionary<GameObject, LunaEntityCatalog.Entry> catalog = new Dictionary<GameObject, LunaEntityCatalog.Entry>();
        private static EntityComponent mEntities;
        private static EventComponent mEvents;
        private static bool mbShuttingDown;
        public static int PendingCount => mPending.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            // Native module shutdown returns claimed data. Pending loads never handed
            // to an entity must also be returned when entering play without domain reload.
            foreach (KeyValuePair<int, Request> pair in mPending)
            {
                releaseUnclaimed(pair.Key, pair.Value);
            }

            mPending.Clear();
            catalog.Clear();
            mEntities = null;
            mEvents = null;
            mbShuttingDown = false;
        }
        internal static void BeginShutdown()
        {
            if (mbShuttingDown)
            {
                return;
            }

            mbShuttingDown = true;
            foreach (Request request in mPending.Values)
            {
                request.bCancelled = true;
            }

            if (mEvents != null)
            {
                if (mEvents.Check(ShowEntitySuccessEventArgs.EVENT_ID, onShown))
                {
                    mEvents.Unsubscribe(ShowEntitySuccessEventArgs.EVENT_ID, onShown);
                }

                if (mEvents.Check(ShowEntityFailureEventArgs.EVENT_ID, onFailed))
                {
                    mEvents.Unsubscribe(ShowEntityFailureEventArgs.EVENT_ID, onFailed);
                }
            }
            if (mEntities != null)
            {
                mEntities.HideAllLoadingEntities();
                mEntities.HideAllLoadedEntities();
            }
        }
        // Loading requests were cancelled before this call. Return only unclaimed
        // payloads before Core clears ReferencePool; native OnHide retains responsibility
        // for claimed payloads. Queued completion events no longer dispatch gameplay.
        internal static void FinishShutdown()
        {
            foreach (KeyValuePair<int, Request> pair in mPending)
            {
                releaseUnclaimed(pair.Key, pair.Value);
            }

            mPending.Clear();
            catalog.Clear();
            mEntities = null;
            mEvents = null;
        }
        internal static void NotifyHidden(int id)
        {
            // A logic can retire during OnShow, before the queued success event is dispatched.
            Request request;
            if (!mPending.TryGetValue(id, out request))
            {
                return;
            }

            mPending.Remove(id);
            if (!request.bCancelled)
            {
                try
                {
                    request.Failed?.Invoke("Entity retired before its spawn completion was observed.");
                }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        public static void Initialize()
        {
            if (mEntities != null)
            {
                return;
            }

            mbShuttingDown = false;
            mEntities = GameEntry.GetComponentOrNull<EntityComponent>();
            mEvents = GameEntry.GetComponentOrNull<EventComponent>();
            if (mEntities == null || mEvents == null)
            {
                throw new InvalidOperationException("Native Entity/Event components are missing.");
            }

            LunaEntityCatalog source = Resources.Load<LunaEntityCatalog>("Luna/EntityCatalog");
            if (source == null)
            {
                throw new InvalidOperationException("Luna entity catalog is missing.");
            }

            LunaResourcesProvider.Register(source);
            catalog.Clear();
            foreach (LunaEntityCatalog.Entry entry in source.Entries)
            {
                if (entry.Prefab == null || string.IsNullOrEmpty(entry.Address))
                {
                    throw new InvalidOperationException("Entity catalog contains an empty asset.");
                }

                catalog.Add(entry.Prefab, entry);
                if (!mEntities.HasEntityGroup(entry.Group))
                {
                    mEntities.AddEntityGroup(entry.Group, 60f, 256, 60f, 0);
                }
            }
            mEvents.Subscribe(ShowEntitySuccessEventArgs.EVENT_ID, onShown);
            mEvents.Subscribe(ShowEntityFailureEventArgs.EVENT_ID, onFailed);
        }

        public static int Show<T>(GameObject prefab, LunaEntityData data, Action<T> shown = null, Action<string> failed = null) where T : EntityLogicBase
        {
            if (data == null || data.ID <= 0 || data.bOwnedByEntity)
            {
                throw new ArgumentException("Spawn needs newly acquired, fully configured EntityData.");
            }

            int id = data.ID;
            if (mbShuttingDown)
            {
                ReferencePool.Release(data);
                return id;
            }
            LunaEntityCatalog.Entry entry;
            if (mEntities == null || prefab == null || !catalog.TryGetValue(prefab, out entry))
            {
                ReferencePool.Release(data);
                failed?.Invoke("Entity prefab is not registered: " + (prefab != null ? prefab.name : "null"));
                return id;
            }
            Type logicType = (((Type.GetType(entry.LogicType + ", Assembly-CSharp")) is { } coalescedValue1) ? (Type)coalescedValue1 : (Type)(Type.GetType(entry.LogicType)));
            if (logicType == null || !typeof(T).IsAssignableFrom(logicType))
            {
                ReferencePool.Release(data);
                throw new InvalidOperationException("Entity catalog logic does not match request: " + entry.LogicType);
            }
            Request initializedValue = new Request();
            initializedValue.Data = data;
            initializedValue.Round = data.RoundID;
            initializedValue.Shown = logic => shown?.Invoke((T)logic);
            initializedValue.Failed = failed;
            Request request = initializedValue;
            mPending.Add(id, request);
            try
            {
                mEntities.ShowEntity(id, logicType, entry.Address, entry.Group, data);
            }
            catch
            {
                mPending.Remove(id);
                releaseUnclaimed(id, request);
                throw;
            }
            return id;
        }

        public static T FindOrNull<T>(int id) where T : EntityLogicBase
        {
            if (id <= 0 || mEntities == null || !mEntities.HasEntity(id))
            {
                return null;
            }

            var logic = mEntities.GetEntityOrNull(id).Logic as T;
            return logic != null && logic.IsAvailable && !logic.IsHiding && logic.ID == id ? logic : null;
        }

        public static void Cancel(int id)
        {
            Request request;
            if (mPending.TryGetValue(id, out request))
            {
                request.bCancelled = true;
            }
            // Pending resource loads finish normally so their data has one explicit owner on every path.
            EntityLogicBase logic = FindOrNull<EntityLogicBase>(id);
            if (logic != null)
            {
                logic.SafeHide();
            }
        }

        public static void CancelRound(int roundID)
        {
            foreach (KeyValuePair<int, Request> pair in mPending)
            {
                if (pair.Value.Round == roundID)
                {
                    pair.Value.bCancelled = true;
                }
            }

            if (mEntities == null)
            {
                return;
            }

            foreach (Entity entity in mEntities.GetAllLoadedEntities())
            {
                if (entity.Logic is EntityLogicBase logic && logic.SpawnData != null && logic.SpawnData.RoundID == roundID)
                {
                    logic.SafeHide();
                }
            }
        }

        public static void CancelChildren(Transform parent)
        {
            if (parent == null)
            {
                return;
            }

            foreach (Request request in mPending.Values)
            {
                if (request.Data.Parent != null && (request.Data.Parent == parent || request.Data.Parent.IsChildOf(parent)))
                {
                    request.bCancelled = true;
                }
            }
        }

        private static void onShown(object sender, GameEventArgs args)
        {
            var result = (ShowEntitySuccessEventArgs)args;
            int id = result.Entity.ID;
            Request request;
            if (!mPending.TryGetValue(id, out request))
            {
                return;
            }

            mPending.Remove(id);
            var logic = result.Entity.Logic as EntityLogicBase;
            if (!string.IsNullOrEmpty(result.Entity.InitializationError))
            {
                string error = result.Entity.InitializationError;
                mEntities.HideEntity(result.Entity);
                releaseUnclaimed(id, request);
                if (!request.bCancelled)
                {
                    request.Failed?.Invoke(error);
                }

                return;
            }
            if (request.bCancelled || logic == null || logic.ID != id || !logic.IsAvailable || logic.IsHiding)
            {
                if (logic != null && logic.ID == id)
                {
                    logic.SafeHide();
                }

                releaseUnclaimed(id, request);
                return;
            }
            try
            {
                request.Shown?.Invoke(logic);
            }
            catch { logic.SafeHide(); throw; }
        }

        private static void onFailed(object sender, GameEventArgs args)
        {
            var result = (ShowEntityFailureEventArgs)args;
            Request request;
            if (!mPending.TryGetValue(result.EntityID, out request))
            {
                return;
            }

            mPending.Remove(result.EntityID);
            EntityLogicBase logic = FindOrNull<EntityLogicBase>(result.EntityID);
            if (logic != null)
            {
                logic.SafeHide();
            }

            releaseUnclaimed(result.EntityID, request);
            if (!request.bCancelled)
            {
                request.Failed?.Invoke(result.ErrorMessage);
            }
        }

        private static void releaseUnclaimed(int id, Request request)
        {
            if (request.Data.ID == id && !request.Data.bOwnedByEntity)
            {
                ReferencePool.Release(request.Data);
            }
        }
    }
}
