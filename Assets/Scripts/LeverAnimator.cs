using System.Collections;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Plays a short "pull the lever" motion. Purely visual: it never decides anything,
    /// it just reacts when <see cref="Pull"/> is called by the spin flow.
    /// The RectTransform pivot must sit on the lever base so the handle swings around it.
    /// </summary>
    public class LeverAnimator : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("The lever handle image. Its pivot should be at the base of the rod.")]
        [SerializeField] private RectTransform leverHandle;

        [Header("Feel (degrees / seconds)")]
        [Tooltip("How far the handle swings out before returning.")]
        [SerializeField, Range(0f, 60f)] private float pullAngle = 20f;
        [SerializeField, Min(0.05f)] private float pullDuration = 0.18f;
        [SerializeField, Min(0.05f)] private float returnDuration = 0.45f;

        private Quaternion restRotation;
        private Coroutine pullRoutine;

        private void Awake()
        {
            if (leverHandle == null)
            {
                leverHandle = transform as RectTransform;
            }

            restRotation = leverHandle.localRotation;
        }

        /// <summary>Snaps the handle out and eases it back. Safe to call during a spin.</summary>
        public void Pull()
        {
            if (pullRoutine != null)
            {
                StopCoroutine(pullRoutine);
            }

            pullRoutine = StartCoroutine(PullRoutine());
        }

        private IEnumerator PullRoutine()
        {
            // Negative Z = clockwise = the ball swings down and away from the cabinet.
            Quaternion pulledRotation = restRotation * Quaternion.Euler(0f, 0f, -pullAngle);

            float time = 0f;
            while (time < pullDuration)
            {
                time += Time.deltaTime;
                float k = EaseOutCubic(Mathf.Clamp01(time / pullDuration));
                leverHandle.localRotation = Quaternion.LerpUnclamped(restRotation, pulledRotation, k);
                yield return null;
            }

            time = 0f;
            while (time < returnDuration)
            {
                time += Time.deltaTime;
                float k = EaseInOutCubic(Mathf.Clamp01(time / returnDuration));
                leverHandle.localRotation = Quaternion.LerpUnclamped(pulledRotation, restRotation, k);
                yield return null;
            }

            leverHandle.localRotation = restRotation;
            pullRoutine = null;
        }

        private static float EaseOutCubic(float x)
        {
            float inverted = 1f - x;
            return 1f - inverted * inverted * inverted;
        }

        private static float EaseInOutCubic(float x)
        {
            return x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) * 0.5f;
        }
    }
}
