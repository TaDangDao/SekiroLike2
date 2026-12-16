using UnityEngine;

namespace SekiroLike.Core
{
    // PooledObject lets a reusable prefab return itself without searching the scene for its pool.
    public class PooledObject : MonoBehaviour
    {
        public PrefabPool OwnerPool { get; set; }

        /// <summary>
        /// Returns this prefab instance to the pool that rented it.
        /// </summary>
        public void Release()
        {
            OwnerPool?.Return(gameObject);
        }
    }
}
