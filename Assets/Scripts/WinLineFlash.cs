using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// The pay line drawn across the centre row of the three reels. It sits at a low
    /// alpha while idle so the player can see where a win is counted, and flashes
    /// brightly for a moment after a winning spin.
    /// </summary>
    public class WinLineFlash : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Image drawn across the centre row, behind the cabinet front sprite.")]
        [SerializeField] private Image lineImage;

        [Header("Look")]
        [SerializeField, Range(0f, 1f)] private float idleAlpha = 0.25f;
        [SerializeField, Range(0f, 1f)] private float flashAlpha = 1f;

        [Header("Feel")]
        [Tooltip("Total length of the win flash in seconds.")]
        [SerializeField, Min(0.2f)] private float flashDuration = 1.2f;
        [Tooltip("How many times it blinks before settling back to the idle alpha.")]
        [SerializeField, Min(1)] private int blinks = 3;

        private Coroutine flashRoutine;
        private Color baseColor;

        private void Awake()
        {
            if (lineImage == null)
            {
                lineImage = GetComponent<Image>();
            }

            baseColor = lineImage.color;
            SetAlpha(idleAlpha);
        }

        /// <summary>Starts the win flash. Restarts cleanly if called again.</summary>
        public void Flash()
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }

            flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            float time = 0f;
            while (time < flashDuration)
            {
                time += Time.deltaTime;
                float phase = time / flashDuration * blinks;
                // Triangle wave: 0 -> 1 -> 0 for every blink, so it pulses evenly.
                float pulse = 1f - Mathf.Abs(2f * (phase - Mathf.Floor(phase)) - 1f);
                SetAlpha(Mathf.Lerp(idleAlpha, flashAlpha, pulse));
                yield return null;
            }

            SetAlpha(idleAlpha);
            flashRoutine = null;
        }

        private void SetAlpha(float alpha)
        {
            baseColor.a = alpha;
            lineImage.color = baseColor;
        }
    }
}
