using SekiroLike.Core;
using UnityEngine;

namespace SekiroLike.Environment
{
    // BossProgressionGate blocks a route until every assigned boss has died.
    public class BossProgressionGate : MonoBehaviour
    {
        public string gateName = "Progression Gate";
        public Combatant[] requiredBosses;
        public Collider[] gateColliders;
        public Renderer[] gateRenderers;
        public bool opened;

        void Awake()
        {
            // Awake fills collider and renderer arrays from this object when the builder did not assign them.
            if (gateColliders == null || gateColliders.Length == 0)
            {
                gateColliders = GetComponentsInChildren<Collider>();
            }

            if (gateRenderers == null || gateRenderers.Length == 0)
            {
                gateRenderers = GetComponentsInChildren<Renderer>();
            }
        }

        void Update()
        {
            // Update checks boss death state and opens once all required encounters have been cleared.
            if (opened || !AllBossesDead())
            {
                return;
            }

            OpenGate();
        }

        bool AllBossesDead()
        {
            // AllBossesDead returns false while any assigned boss is alive or missing.
            if (requiredBosses == null || requiredBosses.Length == 0)
            {
                return true;
            }

            foreach (Combatant boss in requiredBosses)
            {
                if (boss == null || !boss.IsDead)
                {
                    return false;
                }
            }

            return true;
        }

        void OpenGate()
        {
            // OpenGate disables colliders and renderers so the route becomes physically passable.
            opened = true;
            foreach (Collider gateCollider in gateColliders)
            {
                if (gateCollider != null)
                {
                    gateCollider.enabled = false;
                }
            }

            foreach (Renderer gateRenderer in gateRenderers)
            {
                if (gateRenderer != null)
                {
                    gateRenderer.enabled = false;
                }
            }

            Debug.Log(gateName + " opened.");
        }
    }
}
