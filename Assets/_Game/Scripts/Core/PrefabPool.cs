using System.Collections.Generic;
using UnityEngine;

namespace SekiroLike.Core
{
    // PrefabPool reuses prefab instances so repeated units, projectiles, and VFX do not allocate during gameplay.
    public class PrefabPool : MonoBehaviour
    {
        public GameObject prefab;
        [Min(0)] public int initialSize = 8;
        public bool allowGrowth;

        readonly List<GameObject> instances = new List<GameObject>();
        // Fixed pools retain their configured gameplay limit even before the first rental.
        public int Capacity => Mathf.Max(initialSize, instances.Count);

        /// <summary>
        /// Returns an inactive prefab instance positioned for immediate use, or null when a fixed pool is exhausted.
        /// </summary>
        public GameObject Rent(Vector3 position, Quaternion rotation)
        {
            for (int i = 0; i < instances.Count; i++)
            {
                GameObject candidate = instances[i];
                if (candidate == null)
                {
                    instances.RemoveAt(i--);
                    continue;
                }
                if (!candidate.activeSelf)
                {
                    Activate(candidate, position, rotation);
                    return candidate;
                }
            }

            if (prefab == null || (!allowGrowth && instances.Count >= initialSize))
            {
                return null;
            }

            GameObject created = CreateInstance();
            Activate(created, position, rotation);
            return created;
        }

        /// <summary>
        /// Deactivates an instance and reparents it to the pool for later reuse.
        /// </summary>
        public void Return(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            instance.SetActive(false);
            instance.transform.SetParent(transform, false);
        }

        // Allocate at most one instance per call, never increase the configured pool limit.
        internal void WarmOne(int requested)
        {
            if (prefab && instances.Count < Mathf.Min(initialSize, requested)) CreateInstance();
        }

        GameObject CreateInstance()
        {
            GameObject instance = Instantiate(prefab, transform);
            instance.name = prefab.name + "_Pooled";
            PooledObject pooledObject = instance.GetComponent<PooledObject>();
            if (pooledObject == null)
            {
                pooledObject = instance.AddComponent<PooledObject>();
            }

            pooledObject.OwnerPool = this;
            instance.SetActive(false);
            instances.Add(instance);
            return instance;
        }

        void Activate(GameObject instance, Vector3 position, Quaternion rotation)
        {
            PooledObject pooledObject = instance.GetComponent<PooledObject>();
            if (pooledObject != null)
            {
                pooledObject.OwnerPool = this;
            }

            instance.transform.SetParent(null, false);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);
        }
    }

}
