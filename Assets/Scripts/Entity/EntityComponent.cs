//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework;
using GameFramework.Entity;
using GameFramework.ObjectPool;
using GameFramework.Resource;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Game Framework/Entity")]
    public sealed partial class EntityComponent : GameFrameworkComponent
    {
        private const int DEFAULT_PRIORITY = 0;

        private IEntityManager mEntityManager = null;
        private EventComponent mEventComponent = null;

        private readonly List<IEntity> mInternalEntityResults = new List<IEntity>();

        [UnityEngine.Serialization.FormerlySerializedAs("mEnableShowEntityUpdateEvent")]
        [SerializeField]
        private bool mbEnableShowEntityUpdateEvent = false;

        [UnityEngine.Serialization.FormerlySerializedAs("mEnableShowEntityDependencyAssetEvent")]
        [SerializeField]
        private bool mbEnableShowEntityDependencyAssetEvent = false;

        [SerializeField]
        private Transform mInstanceRoot = null;

        [SerializeField]
        private string mEntityHelperTypeName = "UnityGameFramework.Runtime.DefaultEntityHelper";

        [SerializeField]
        private EntityHelperBase mCustomEntityHelper = null;

        [SerializeField]
        private string mEntityGroupHelperTypeName = "UnityGameFramework.Runtime.DefaultEntityGroupHelper";

        [SerializeField]
        private EntityGroupHelperBase mCustomEntityGroupHelper = null;

        [SerializeField]
        private EntityGroup[] mEntityGroups = null;

        public int EntityCount
        {
            get
            {
                return mEntityManager.EntityCount;
            }
        }

        public int EntityGroupCount
        {
            get
            {
                return mEntityManager.EntityGroupCount;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            mEntityManager = GameFrameworkEntry.GetModule<IEntityManager>();
            if (mEntityManager == null)
            {
                Log.Fatal("Entity manager is invalid.");
                return;
            }

            mEntityManager.ShowEntitySuccess += onShowEntitySuccess;
            mEntityManager.ShowEntityFailure += onShowEntityFailure;

            if (mbEnableShowEntityUpdateEvent)
            {
                mEntityManager.ShowEntityUpdate += onShowEntityUpdate;
            }

            if (mbEnableShowEntityDependencyAssetEvent)
            {
                mEntityManager.ShowEntityDependencyAsset += onShowEntityDependencyAsset;
            }

            mEntityManager.HideEntityComplete += onHideEntityComplete;
        }

        private void Start()
        {
            BaseComponent baseComponent = GameEntry.GetComponentOrNull<BaseComponent>();
            if (baseComponent == null)
            {
                Log.Fatal("Base component is invalid.");
                return;
            }

            mEventComponent = GameEntry.GetComponentOrNull<EventComponent>();
            if (mEventComponent == null)
            {
                Log.Fatal("Event component is invalid.");
                return;
            }

            mEntityManager.SetResourceManager(GameEntry.GetComponentOrNull<ResourceComponent>().ResourceManager);

            mEntityManager.SetObjectPoolManager(GameFrameworkEntry.GetModule<IObjectPoolManager>());

            EntityHelperBase entityHelper = Helper.CreateHelperOrNull(mEntityHelperTypeName, mCustomEntityHelper);
            if (entityHelper == null)
            {
                Log.Error("Can not create entity helper.");
                return;
            }

            entityHelper.name = "Entity Helper";
            Transform transform = entityHelper.transform;
            transform.SetParent(this.transform);
            transform.localScale = Vector3.one;

            mEntityManager.SetEntityHelper(entityHelper);

            if (mInstanceRoot == null)
            {
                mInstanceRoot = new GameObject("Entity Instances").transform;
                mInstanceRoot.SetParent(gameObject.transform);
                mInstanceRoot.localScale = Vector3.one;
            }

            for (int i = 0; i < mEntityGroups.Length; i++)
            {
                if (!AddEntityGroup(mEntityGroups[i].Name, mEntityGroups[i].InstanceAutoReleaseInterval, mEntityGroups[i].InstanceCapacity, mEntityGroups[i].InstanceExpireTime, mEntityGroups[i].InstancePriority))
                {
                    Log.Warning("Add entity group '{0}' failure.", mEntityGroups[i].Name);
                    continue;
                }
            }
        }

        public bool HasEntityGroup(string entityGroupName)
        {
            return mEntityManager.HasEntityGroup(entityGroupName);
        }

        public IEntityGroup GetEntityGroupOrNull(string entityGroupName)
        {
            return mEntityManager.GetEntityGroupOrNull(entityGroupName);
        }

        public IEntityGroup[] GetAllEntityGroups()
        {
            return mEntityManager.GetAllEntityGroups();
        }

        public void GetAllEntityGroups(List<IEntityGroup> results)
        {
            mEntityManager.GetAllEntityGroups(results);
        }

        public bool AddEntityGroup(string entityGroupName, float instanceAutoReleaseInterval, int instanceCapacity, float instanceExpireTime, int instancePriority)
        {
            if (mEntityManager.HasEntityGroup(entityGroupName))
            {
                return false;
            }

            EntityGroupHelperBase entityGroupHelper = Helper.CreateHelperOrNull(mEntityGroupHelperTypeName, mCustomEntityGroupHelper, EntityGroupCount);
            if (entityGroupHelper == null)
            {
                Log.Error("Can not create entity group helper.");
                return false;
            }

            entityGroupHelper.name = Utility.Text.Format("Entity Group - {0}", entityGroupName);
            Transform transform = entityGroupHelper.transform;
            transform.SetParent(mInstanceRoot);
            transform.localScale = Vector3.one;

            return mEntityManager.AddEntityGroup(entityGroupName, instanceAutoReleaseInterval, instanceCapacity, instanceExpireTime, instancePriority, entityGroupHelper);
        }

        public bool HasEntity(int entityID)
        {
            return mEntityManager.HasEntity(entityID);
        }

        public bool HasEntity(string entityAssetName)
        {
            return mEntityManager.HasEntity(entityAssetName);
        }

        public Entity GetEntityOrNull(int entityID)
        {
            return (Entity)mEntityManager.GetEntityOrNull(entityID);
        }

        public Entity GetEntityOrNull(string entityAssetName)
        {
            return (Entity)mEntityManager.GetEntityOrNull(entityAssetName);
        }

        public Entity[] GetEntities(string entityAssetName)
        {
            IEntity[] entities = mEntityManager.GetEntities(entityAssetName);
            Entity[] entityImpls = new Entity[entities.Length];
            for (int i = 0; i < entities.Length; i++)
            {
                entityImpls[i] = (Entity)entities[i];
            }

            return entityImpls;
        }

        public void GetEntities(string entityAssetName, List<Entity> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            mEntityManager.GetEntities(entityAssetName, mInternalEntityResults);
            foreach (IEntity entity in mInternalEntityResults)
            {
                results.Add((Entity)entity);
            }
        }

        public Entity[] GetAllLoadedEntities()
        {
            IEntity[] entities = mEntityManager.GetAllLoadedEntities();
            Entity[] entityImpls = new Entity[entities.Length];
            for (int i = 0; i < entities.Length; i++)
            {
                entityImpls[i] = (Entity)entities[i];
            }

            return entityImpls;
        }

        public void GetAllLoadedEntities(List<Entity> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            mEntityManager.GetAllLoadedEntities(mInternalEntityResults);
            foreach (IEntity entity in mInternalEntityResults)
            {
                results.Add((Entity)entity);
            }
        }

        public int[] GetAllLoadingEntityIds()
        {
            return mEntityManager.GetAllLoadingEntityIds();
        }

        public void GetAllLoadingEntityIds(List<int> results)
        {
            mEntityManager.GetAllLoadingEntityIds(results);
        }

        public bool IsLoadingEntity(int entityID)
        {
            return mEntityManager.IsLoadingEntity(entityID);
        }

        public bool IsValidEntity(Entity entity)
        {
            return mEntityManager.IsValidEntity(entity);
        }

        public void ShowEntity<T>(int entityID, string entityAssetName, string entityGroupName) where T : EntityLogic
        {
            ShowEntity(entityID, typeof(T), entityAssetName, entityGroupName, DEFAULT_PRIORITY, null);
        }

        public void ShowEntity(int entityID, Type entityLogicType, string entityAssetName, string entityGroupName)
        {
            ShowEntity(entityID, entityLogicType, entityAssetName, entityGroupName, DEFAULT_PRIORITY, null);
        }

        public void ShowEntity<T>(int entityID, string entityAssetName, string entityGroupName, int priority) where T : EntityLogic
        {
            ShowEntity(entityID, typeof(T), entityAssetName, entityGroupName, priority, null);
        }

        public void ShowEntity(int entityID, Type entityLogicType, string entityAssetName, string entityGroupName, int priority)
        {
            ShowEntity(entityID, entityLogicType, entityAssetName, entityGroupName, priority, null);
        }

        public void ShowEntity<T>(int entityID, string entityAssetName, string entityGroupName, object userData) where T : EntityLogic
        {
            ShowEntity(entityID, typeof(T), entityAssetName, entityGroupName, DEFAULT_PRIORITY, userData);
        }

        public void ShowEntity(int entityID, Type entityLogicType, string entityAssetName, string entityGroupName, object userData)
        {
            ShowEntity(entityID, entityLogicType, entityAssetName, entityGroupName, DEFAULT_PRIORITY, userData);
        }

        public void ShowEntity<T>(int entityID, string entityAssetName, string entityGroupName, int priority, object userData) where T : EntityLogic
        {
            ShowEntity(entityID, typeof(T), entityAssetName, entityGroupName, priority, userData);
        }

        public void ShowEntity(int entityID, Type entityLogicType, string entityAssetName, string entityGroupName, int priority, object userData)
        {
            if (entityLogicType == null)
            {
                Log.Error("Entity type is invalid.");
                return;
            }

            mEntityManager.ShowEntity(entityID, entityAssetName, entityGroupName, priority, ShowEntityInfo.Create(entityLogicType, userData));
        }

        public void HideEntity(int entityID)
        {
            mEntityManager.HideEntity(entityID);
        }

        public void HideEntity(int entityID, object userData)
        {
            mEntityManager.HideEntity(entityID, userData);
        }

        public void HideEntity(Entity entity)
        {
            mEntityManager.HideEntity(entity);
        }

        public void HideEntity(Entity entity, object userData)
        {
            mEntityManager.HideEntity(entity, userData);
        }

        public void HideAllLoadedEntities()
        {
            mEntityManager.HideAllLoadedEntities();
        }

        public void HideAllLoadedEntities(object userData)
        {
            mEntityManager.HideAllLoadedEntities(userData);
        }

        public void HideAllLoadingEntities()
        {
            mEntityManager.HideAllLoadingEntities();
        }

        public Entity GetParentEntity(int childEntityID)
        {
            return (Entity)mEntityManager.GetParentEntity(childEntityID);
        }

        public Entity GetParentEntity(Entity childEntity)
        {
            return (Entity)mEntityManager.GetParentEntity(childEntity);
        }

        public int GetChildEntityCount(int parentEntityID)
        {
            return mEntityManager.GetChildEntityCount(parentEntityID);
        }

        public Entity GetChildEntity(int parentEntityID)
        {
            return (Entity)mEntityManager.GetChildEntity(parentEntityID);
        }

        public Entity GetChildEntity(IEntity parentEntity)
        {
            return (Entity)mEntityManager.GetChildEntity(parentEntity);
        }

        public Entity[] GetChildEntities(int parentEntityID)
        {
            IEntity[] entities = mEntityManager.GetChildEntities(parentEntityID);
            Entity[] entityImpls = new Entity[entities.Length];
            for (int i = 0; i < entities.Length; i++)
            {
                entityImpls[i] = (Entity)entities[i];
            }

            return entityImpls;
        }

        public void GetChildEntities(int parentEntityID, List<IEntity> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            mEntityManager.GetChildEntities(parentEntityID, mInternalEntityResults);
            foreach (IEntity entity in mInternalEntityResults)
            {
                results.Add((Entity)entity);
            }
        }

        public Entity[] GetChildEntities(Entity parentEntity)
        {
            IEntity[] entities = mEntityManager.GetChildEntities(parentEntity);
            Entity[] entityImpls = new Entity[entities.Length];
            for (int i = 0; i < entities.Length; i++)
            {
                entityImpls[i] = (Entity)entities[i];
            }

            return entityImpls;
        }

        public void GetChildEntities(IEntity parentEntity, List<IEntity> results)
        {
            if (results == null)
            {
                Log.Error("Results is invalid.");
                return;
            }

            results.Clear();
            mEntityManager.GetChildEntities(parentEntity, mInternalEntityResults);
            foreach (IEntity entity in mInternalEntityResults)
            {
                results.Add((Entity)entity);
            }
        }

        public void AttachEntity(int childEntityID, int parentEntityID)
        {
            AttachEntity(GetEntityOrNull(childEntityID), GetEntityOrNull(parentEntityID), string.Empty, null);
        }

        public void AttachEntity(int childEntityID, Entity parentEntity)
        {
            AttachEntity(GetEntityOrNull(childEntityID), parentEntity, string.Empty, null);
        }

        public void AttachEntity(Entity childEntity, int parentEntityID)
        {
            AttachEntity(childEntity, GetEntityOrNull(parentEntityID), string.Empty, null);
        }

        public void AttachEntity(Entity childEntity, Entity parentEntity)
        {
            AttachEntity(childEntity, parentEntity, string.Empty, null);
        }

        public void AttachEntity(int childEntityID, int parentEntityID, string parentTransformPath)
        {
            AttachEntity(GetEntityOrNull(childEntityID), GetEntityOrNull(parentEntityID), parentTransformPath, null);
        }

        public void AttachEntity(int childEntityID, Entity parentEntity, string parentTransformPath)
        {
            AttachEntity(GetEntityOrNull(childEntityID), parentEntity, parentTransformPath, null);
        }

        public void AttachEntity(Entity childEntity, int parentEntityID, string parentTransformPath)
        {
            AttachEntity(childEntity, GetEntityOrNull(parentEntityID), parentTransformPath, null);
        }

        public void AttachEntity(Entity childEntity, Entity parentEntity, string parentTransformPath)
        {
            AttachEntity(childEntity, parentEntity, parentTransformPath, null);
        }

        public void AttachEntity(int childEntityID, int parentEntityID, Transform parentTransform)
        {
            AttachEntity(GetEntityOrNull(childEntityID), GetEntityOrNull(parentEntityID), parentTransform, null);
        }

        public void AttachEntity(int childEntityID, Entity parentEntity, Transform parentTransform)
        {
            AttachEntity(GetEntityOrNull(childEntityID), parentEntity, parentTransform, null);
        }

        public void AttachEntity(Entity childEntity, int parentEntityID, Transform parentTransform)
        {
            AttachEntity(childEntity, GetEntityOrNull(parentEntityID), parentTransform, null);
        }

        public void AttachEntity(Entity childEntity, Entity parentEntity, Transform parentTransform)
        {
            AttachEntity(childEntity, parentEntity, parentTransform, null);
        }

        public void AttachEntity(int childEntityID, int parentEntityID, object userData)
        {
            AttachEntity(GetEntityOrNull(childEntityID), GetEntityOrNull(parentEntityID), string.Empty, userData);
        }

        public void AttachEntity(int childEntityID, Entity parentEntity, object userData)
        {
            AttachEntity(GetEntityOrNull(childEntityID), parentEntity, string.Empty, userData);
        }

        public void AttachEntity(Entity childEntity, int parentEntityID, object userData)
        {
            AttachEntity(childEntity, GetEntityOrNull(parentEntityID), string.Empty, userData);
        }

        public void AttachEntity(Entity childEntity, Entity parentEntity, object userData)
        {
            AttachEntity(childEntity, parentEntity, string.Empty, userData);
        }

        public void AttachEntity(int childEntityID, int parentEntityID, string parentTransformPath, object userData)
        {
            AttachEntity(GetEntityOrNull(childEntityID), GetEntityOrNull(parentEntityID), parentTransformPath, userData);
        }

        public void AttachEntity(int childEntityID, Entity parentEntity, string parentTransformPath, object userData)
        {
            AttachEntity(GetEntityOrNull(childEntityID), parentEntity, parentTransformPath, userData);
        }

        public void AttachEntity(Entity childEntity, int parentEntityID, string parentTransformPath, object userData)
        {
            AttachEntity(childEntity, GetEntityOrNull(parentEntityID), parentTransformPath, userData);
        }

        public void AttachEntity(Entity childEntity, Entity parentEntity, string parentTransformPath, object userData)
        {
            if (childEntity == null)
            {
                Log.Warning("Child entity is invalid.");
                return;
            }

            if (parentEntity == null)
            {
                Log.Warning("Parent entity is invalid.");
                return;
            }

            Transform parentTransform = null;
            if (string.IsNullOrEmpty(parentTransformPath))
            {
                parentTransform = parentEntity.Logic.CachedTransform;
            }
            else
            {
                parentTransform = parentEntity.Logic.CachedTransform.Find(parentTransformPath);
                if (parentTransform == null)
                {
                    Log.Warning("Can not find transform path '{0}' from parent entity '{1}'.", parentTransformPath, parentEntity.Logic.Name);
                    parentTransform = parentEntity.Logic.CachedTransform;
                }
            }

            AttachEntity(childEntity, parentEntity, parentTransform, userData);
        }

        public void AttachEntity(int childEntityID, int parentEntityID, Transform parentTransform, object userData)
        {
            AttachEntity(GetEntityOrNull(childEntityID), GetEntityOrNull(parentEntityID), parentTransform, userData);
        }

        public void AttachEntity(int childEntityID, Entity parentEntity, Transform parentTransform, object userData)
        {
            AttachEntity(GetEntityOrNull(childEntityID), parentEntity, parentTransform, userData);
        }

        public void AttachEntity(Entity childEntity, int parentEntityID, Transform parentTransform, object userData)
        {
            AttachEntity(childEntity, GetEntityOrNull(parentEntityID), parentTransform, userData);
        }

        public void AttachEntity(Entity childEntity, Entity parentEntity, Transform parentTransform, object userData)
        {
            if (childEntity == null)
            {
                Log.Warning("Child entity is invalid.");
                return;
            }

            if (parentEntity == null)
            {
                Log.Warning("Parent entity is invalid.");
                return;
            }

            if (parentTransform == null)
            {
                parentTransform = parentEntity.Logic.CachedTransform;
            }

            mEntityManager.AttachEntity(childEntity, parentEntity, AttachEntityInfo.Create(parentTransform, userData));
        }

        public void DetachEntity(int childEntityID)
        {
            mEntityManager.DetachEntity(childEntityID);
        }

        public void DetachEntity(int childEntityID, object userData)
        {
            mEntityManager.DetachEntity(childEntityID, userData);
        }

        public void DetachEntity(Entity childEntity)
        {
            mEntityManager.DetachEntity(childEntity);
        }

        public void DetachEntity(Entity childEntity, object userData)
        {
            mEntityManager.DetachEntity(childEntity, userData);
        }

        public void DetachChildEntities(int parentEntityID)
        {
            mEntityManager.DetachChildEntities(parentEntityID);
        }

        public void DetachChildEntities(int parentEntityID, object userData)
        {
            mEntityManager.DetachChildEntities(parentEntityID, userData);
        }

        public void DetachChildEntities(Entity parentEntity)
        {
            mEntityManager.DetachChildEntities(parentEntity);
        }

        public void DetachChildEntities(Entity parentEntity, object userData)
        {
            mEntityManager.DetachChildEntities(parentEntity, userData);
        }

        public void SetEntityInstanceLocked(Entity entity, bool bLocked)
        {
            if (entity == null)
            {
                Log.Warning("Entity is invalid.");
                return;
            }

            IEntityGroup entityGroup = entity.EntityGroup;
            if (entityGroup == null)
            {
                Log.Warning("Entity group is invalid.");
                return;
            }

            entityGroup.SetEntityInstanceLocked(entity.gameObject, bLocked);
        }

        public void SetInstancePriority(Entity entity, int priority)
        {
            if (entity == null)
            {
                Log.Warning("Entity is invalid.");
                return;
            }

            IEntityGroup entityGroup = entity.EntityGroup;
            if (entityGroup == null)
            {
                Log.Warning("Entity group is invalid.");
                return;
            }

            entityGroup.SetEntityInstancePriority(entity.gameObject, priority);
        }

        private void onShowEntitySuccess(object sender, GameFramework.Entity.ShowEntitySuccessEventArgs e)
        {
            mEventComponent.Fire(this, ShowEntitySuccessEventArgs.Create(e));
        }

        private void onShowEntityFailure(object sender, GameFramework.Entity.ShowEntityFailureEventArgs e)
        {
            Log.Warning("Show entity failure, entity id '{0}', asset name '{1}', entity group name '{2}', error message '{3}'.", e.EntityID, e.EntityAssetName, e.EntityGroupName, e.ErrorMessage);
            mEventComponent.Fire(this, ShowEntityFailureEventArgs.Create(e));
        }

        private void onShowEntityUpdate(object sender, GameFramework.Entity.ShowEntityUpdateEventArgs e)
        {
            mEventComponent.Fire(this, ShowEntityUpdateEventArgs.Create(e));
        }

        private void onShowEntityDependencyAsset(object sender, GameFramework.Entity.ShowEntityDependencyAssetEventArgs e)
        {
            mEventComponent.Fire(this, ShowEntityDependencyAssetEventArgs.Create(e));
        }

        private void onHideEntityComplete(object sender, GameFramework.Entity.HideEntityCompleteEventArgs e)
        {
            mEventComponent.Fire(this, HideEntityCompleteEventArgs.Create(e));
        }
    }
}
