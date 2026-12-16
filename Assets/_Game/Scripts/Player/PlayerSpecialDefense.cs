using SekiroLike.Core;
using SekiroLike.UI;
using UnityEngine;

namespace SekiroLike.Player
{
    // PlayerSpecialDefense owns counters that are not normal block, parry, or deflect checks.
    [RequireComponent(typeof(Combatant))]
    public class PlayerSpecialDefense : MonoBehaviour
    {
        public float lightningReversalHealthDamage = 42f;
        public float lightningReversalPostureDamage = 70f;
        public float lightningReversalStagger = 1.2f;

        Combatant combatant;
        Combatant lightningSource;
        int lightningToken;
        float lightningExpiresAt;
        bool lightningResolved;

        public bool IsLightningThreatActive => lightningSource != null && !lightningResolved && Time.time <= lightningExpiresAt;

        void Awake()
        {
            // Awake caches the player combatant used when reflecting lightning damage back to the source.
            // The player combatant is needed so reflected lightning cannot damage allies or dead actors.
            combatant = GetComponent<Combatant>();
        }

        public int BeginLightningThreat(Combatant source, float counterWindow, bool showHint = true)
        {
            // source is the boss casting lightning; counterWindow is the seconds before the delayed hit resolves.
            // Each lightning attack receives a token so late boss routines cannot apply stale damage.
            lightningSource = source;
            lightningToken++;
            lightningResolved = false;
            lightningExpiresAt = Time.time + Mathf.Max(0.1f, counterWindow);
            // The minimum window avoids instant expiration if a pattern is tuned to zero by mistake.
            if (showHint) TutorialPopupSystem.Instance?.ShowWarning("LIGHTNING: jump, then attack before landing to reverse it.", counterWindow);
            return lightningToken;
        }

        public bool IsLightningResolved(int token)
        {
            // token identifies the boss attack instance; mismatched tokens mean that old attack is no longer active.
            // Boss AI uses this to decide whether the delayed lightning hit should still land.
            return token != lightningToken || lightningResolved;
        }

        public bool TryLightningReversal(bool isAirborne)
        {
            // isAirborne is supplied by PlayerMovement; the reversal requires attacking before landing.
            // Lightning reversal only succeeds while the player is in the air, matching the Sekiro-like counter rule.
            if (!IsLightningThreatActive || !isAirborne || lightningSource == null || lightningSource.IsDead)
            {
                return false;
            }

            lightningResolved = true;
            lightningSource.Health?.TakeDamage(lightningReversalHealthDamage);
            lightningSource.Posture?.AddPostureDamage(lightningReversalPostureDamage);
            lightningSource.TriggerStagger(lightningReversalStagger);
            lightningSource.GetComponent<CharacterAnimatorBridge>()?.PlayStagger(0.55f);
            TutorialPopupSystem.Instance?.Show("Lightning Reversal", "You caught the storm mid-air and sent it back into its master.", 3.5f, "lightning_reversal_success", false, true);
            return true;
        }

        public void ClearLightningThreat(int token)
        {
            // token is checked so a finishing old lightning routine cannot clear a newer warning.
            // Clearing by token prevents an old attack from erasing a newer lightning warning.
            if (token != lightningToken)
            {
                return;
            }

            lightningResolved = true;
            lightningSource = null;
        }
    }
}
