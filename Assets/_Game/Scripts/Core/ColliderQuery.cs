using System;
using UnityEngine;

namespace SekiroLike.Core
{
    // Each consumer owns its buffer. Retry a full query to avoid losing the nearest target.
    internal sealed class ColliderQuery
    {
        Collider[] buffer = new Collider[32];

        public ArraySegment<Collider> Sphere(Vector3 center, float radius, int mask)
        {
            while (true)
            {
                int count = Physics.OverlapSphereNonAlloc(center, radius, buffer, mask, QueryTriggerInteraction.Collide);
                if (count < buffer.Length) return new ArraySegment<Collider>(buffer, 0, count);
                Array.Resize(ref buffer, buffer.Length * 2);
            }
        }
    }
}
