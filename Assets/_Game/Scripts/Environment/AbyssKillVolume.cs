using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Environment
{
    // AbyssKillVolume kills combatants that fall into a bottomless gap.
    public class AbyssKillVolume : MonoBehaviour
    {
        public string warningName = "Abyss";

        void OnTriggerEnter(Collider other)
        {
            // OnTriggerEnter looks up HealthComponent through the collider parent and kills the actor immediately.
            HealthComponent health = other.GetComponentInParent<HealthComponent>();
            if (health == null || health.IsDead)
            {
                return;
            }

            Debug.Log($"{other.name} fell into {warningName}.");
            health.Kill();
        }
    }
}
