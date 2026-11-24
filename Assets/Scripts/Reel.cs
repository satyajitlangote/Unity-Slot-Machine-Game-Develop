using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// One vertical reel. A fixed pool of 5 Image objects is recycled while an
    /// "offset" value scrolls through a circular strip of symbols. This gives an
    /// endless, gap-free spin with very few objects.
    ///
    /// Hierarchy needed in the scene:
    ///   ReelN (this script)
    ///     Window  (RectTransform + RectMask2D)  <- assign to symbolContainer
    ///
    /// Row 0 is the CENTER row (the pay line). Rows -2,-1 are above, +1,+2 below.
    /// </summary>
    public class Reel : MonoBehaviour
    {
        private const int RowsEachSide = 2;
        private const float BounceBase = 3f; // initial slope helper for EaseOutBack

        [Header("Setup")]
        [SerializeField] private RectTransform symbolContainer;
        [Tooltip("Order of symbols on the strip. Repeat symbols to make the strip longer and more natural.")]
        [SerializeField] private List<SymbolData> strip = new List<SymbolData>();

        [Header("Layout (pixels)")]
        [SerializeField] private float symbolSize = 96f;
        [SerializeField] private float windowHeight = 214f;

        [Header("Feel")]
        [Tooltip("Symbols per second while spinning.")]
        [SerializeField] private float spinSpeed = 16f;
        [Tooltip("Minimum symbols the reel travels while slowing down.")]
        [SerializeField] private float minStopTravel = 6f;
        [Tooltip("Small bounce at the end. 0 = none, 0.4 = subtle.")]
        [SerializeField, Range(0f, 1.2f)] private float bounceStrength = 0.4f;
        [Tooltip("Shortest time a stop may take. Guards against an instant snap on tiny travels.")]
        [SerializeField, Min(0.1f)] private float minStopDuration = 0.6f;
        [Tooltip("Longest time a stop may take. Must stay high enough that the deceleration can start at the spin speed.")]
        [SerializeField, Min(0.5f)] private float maxStopDuration = 3f;

        private Image[] rowImages;
        private float offset;          // current scroll position, in symbols
        private bool isSpinning;
        private bool isStopping;

        public bool IsSpinning => isSpinning;

        private void Awake()
        {
            BuildRows();
            Refresh();
        }

        /// <summary>Creates the pooled Image rows once.</summary>
        private void BuildRows()
        {
            int count = RowsEachSide * 2 + 1;
            rowImages = new Image[count];

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Row" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(symbolContainer, false);

                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f); // top-center of window
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(symbolSize, symbolSize);

                var image = go.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                rowImages[i] = image;
            }
        }

        public void StartSpin()
        {
            if (isSpinning)
            {
                return;
            }

            isSpinning = true;
            isStopping = false;
        }

        /// <summary>Slows the reel down and lands it with <paramref name="target"/> on the center row.</summary>
        public void StopOn(SymbolData target, Action onStopped)
        {
            if (isStopping)
            {
                return; // already on its way out; the running routine fires the callback
            }

            if (!isSpinning)
            {
                // Never swallow the callback: the controller waits for every reel to
                // report a stop, so a silent return would stall the whole spin.
                onStopped?.Invoke();
                return;
            }

            isStopping = true;
            StartCoroutine(StopRoutine(target, onStopped));
        }

        private void Update()
        {
            // Constant-speed spin phase. Offset DEcreases so symbols travel downward.
            if (isSpinning && !isStopping)
            {
                offset -= spinSpeed * Time.deltaTime;
                Refresh();
            }
        }

        private IEnumerator StopRoutine(SymbolData target, Action onStopped)
        {
            int targetIndex = PickStripIndexOf(target);
            float start = offset;
            float end = ComputeFinalOffset(start, targetIndex);

            // Match the slow-down start speed to the spin speed so there is no visible "jerk".
            // The formula alone already lands inside [minStopDuration, maxStopDuration] for an
            // 8-symbol strip, so the clamps only ever guard against degenerate values.
            float distance = start - end;
            float duration = Mathf.Clamp(
                distance * (BounceBase + bounceStrength) / spinSpeed,
                minStopDuration,
                maxStopDuration);

            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / duration);
                offset = Mathf.LerpUnclamped(start, end, EaseOutBack(k, bounceStrength));
                Refresh();
                yield return null;
            }

            offset = end; // snap exactly onto the symbol
            Refresh();
            isSpinning = false;
            isStopping = false;
            if (onStopped != null)
            {
                onStopped.Invoke();
            }
        }

        /// <summary>
        /// Finds an integer offset that (a) is at least minStopTravel behind the current offset
        /// and (b) puts strip[targetIndex] on the center row.
        /// </summary>
        private float ComputeFinalOffset(float start, int targetIndex)
        {
            int length = strip.Count;
            int wraps = Mathf.FloorToInt((start - minStopTravel - targetIndex) / length);
            return targetIndex + wraps * length;
        }

        /// <summary>Visual only: if a symbol appears several times on the strip, pick one at random.</summary>
        private int PickStripIndexOf(SymbolData target)
        {
            var matches = new List<int>();
            for (int i = 0; i < strip.Count; i++)
            {
                if (strip[i] == target)
                {
                    matches.Add(i);
                }
            }

            if (matches.Count == 0)
            {
                Debug.LogError("Reel '" + name + "': symbol '" + target.DisplayName + "' is not on the strip.", this);
                return 0;
            }

            return matches[UnityEngine.Random.Range(0, matches.Count)];
        }

        /// <summary>Positions and re-skins the pooled rows for the current offset.</summary>
        private void Refresh()
        {
            int baseIndex = Mathf.FloorToInt(offset);
            float fraction = offset - baseIndex;

            for (int i = 0; i < rowImages.Length; i++)
            {
                int row = i - RowsEachSide; // -2 .. +2
                rowImages[i].sprite = strip[Mod(baseIndex + row, strip.Count)].Sprite;

                float y = -windowHeight * 0.5f - (row - fraction) * symbolSize;
                ((RectTransform)rowImages[i].transform).anchoredPosition = new Vector2(0f, y);
            }
        }

        private static int Mod(int value, int length)
        {
            return ((value % length) + length) % length; // safe for negative numbers
        }

        /// <summary>Ease-out with a small overshoot ("settling" feel). strength 0 = plain ease-out cubic.</summary>
        private static float EaseOutBack(float x, float strength)
        {
            float c1 = strength;
            float c3 = c1 + 1f;
            float p = x - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }
    }
}
