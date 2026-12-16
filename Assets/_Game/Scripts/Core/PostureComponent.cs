using System;
using UnityEngine;

namespace SekiroLike.Core
{
    // PostureComponent tracks guard pressure and raises an event when posture is broken.
    public class PostureComponent : MonoBehaviour
    {
        [Min(1f)] public float maxPosture = 100f;
        [Min(0f)] public float recoveryRate = 5f;
        [Min(0f)] public float recoveryDelay = 5f;

        public event Action<float, float> OnPostureChanged;
        public event Action OnPostureBroken;

        public float CurrentPosture { get; private set; }
        public float Normalized => maxPosture <= 0f ? 0f : CurrentPosture / maxPosture;

        float lastDamageTime;
        bool isBroken;

        void Update()
        {
            // Update handles passive posture recovery only; attacks and parries call AddPostureDamage directly.
            // Posture only bleeds down after the combatant has avoided posture damage for the configured delay.
            if (isBroken || CurrentPosture <= 0f || Time.time < lastDamageTime + recoveryDelay)
            {
                return;
            }

            CurrentPosture = Mathf.Max(0f, CurrentPosture - recoveryRate * Time.deltaTime);
            // recoveryRate is units per second, so multiplying by deltaTime makes recovery frame-rate independent.
            OnPostureChanged?.Invoke(CurrentPosture, maxPosture);
        }

        public void AddPostureDamage(float amount)
        {
            // amount is added to CurrentPosture and clamped to maxPosture; values <= 0 are ignored.
            // Any incoming posture pressure refreshes the recovery delay before the bar can drain again.
            if (isBroken || amount <= 0f)
            {
                return;
            }

            lastDamageTime = Time.time;
            CurrentPosture = Mathf.Min(maxPosture, CurrentPosture + amount);
            // Mathf.Min prevents overflow above maxPosture, keeping Normalized at or below 1.
            OnPostureChanged?.Invoke(CurrentPosture, maxPosture);

            if (CurrentPosture >= maxPosture)
            {
                isBroken = true;
                Debug.Log($"{name} posture broken.");
                OnPostureBroken?.Invoke();
            }
        }

        public void RecoverPosture(float amount)
        {
            // amount subtracts from CurrentPosture immediately; this is used by consumable items and recovery rewards.
            if (isBroken || amount <= 0f)
            {
                return;
            }

            CurrentPosture = Mathf.Max(0f, CurrentPosture - amount);
            OnPostureChanged?.Invoke(CurrentPosture, maxPosture);
        }

        public void ResetPosture()
        {
            // ResetPosture clears both the broken flag and visible bar after a true recovery point.
            // ResetPosture is reserved for true posture-break recovery or missed deathblow windows.
            isBroken = false;
            CurrentPosture = 0f;
            OnPostureChanged?.Invoke(CurrentPosture, maxPosture);
        }
    }
}
