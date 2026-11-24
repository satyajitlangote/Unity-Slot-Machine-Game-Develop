using UnityEngine;

namespace SlotGame
{
    /// <summary>Tiny sound wrapper. All clips are optional, so the game runs fine without sounds.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioClip spinClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winClip;
        [SerializeField] private AudioClip loseClip;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
        }

        public void PlaySpin() { Play(spinClip); }
        public void PlayReelStop() { Play(reelStopClip); }
        public void PlayWin() { Play(winClip); }
        public void PlayLose() { Play(loseClip); }

        private void Play(AudioClip clip)
        {
            if (clip != null)
            {
                source.PlayOneShot(clip);
            }
        }
    }
}
