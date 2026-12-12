//------------------------------------------------------------
// Game Framework (YamYamCoding Edition)
// Copyright © 2025 얌얌코딩
// Contains MIT-licensed code. See LICENSE.md.
// Homepage: https://www.yamyamcoding.com/
// Feedback: mailto:eazuooz@gmail.com
//------------------------------------------------------------


using GameFramework.Entity;
using UnityEngine;

namespace UnityGameFramework.Runtime
{
    public abstract class EntityHelperBase : MonoBehaviour, IEntityHelper
    {
        public abstract object InstantiateEntity(object entityAsset);

        public abstract IEntity CreateEntity(object entityInstance, IEntityGroup entityGroup, object userData);

        public abstract void ReleaseEntity(object entityAsset, object entityInstance);
    }
}
