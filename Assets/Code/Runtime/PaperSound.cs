using System;
using UnityEngine;

namespace Origami.Runtime
{
    sealed class PaperSound : MonoBehaviour
    {
        internal const string QuietKey = "Origami.Dice.Quiet";
        static readonly int Count = Enum.GetValues(typeof(Cue)).Length;
        readonly AudioClip[] clips = new AudioClip[Count * PaperFoley.Variants];
        readonly int[] next = new int[Count], played = new int[Count];
        AudioSource speaker;

        void Awake()
        {
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
        }

        internal void Play(Cue cue)
        {
            int id = (int)cue;
            if (!isActiveAndEnabled || PlayerPrefs.GetInt(QuietKey, 0) != 0) return;
            // Group moves may apply the same effect to several figures on one frame.
            if (played[id] == Time.frameCount + 1) return;
            played[id] = Time.frameCount + 1;
            int variant = next[id];
            next[id] = (variant + 1) % PaperFoley.Variants;
            int index = id * PaperFoley.Variants + variant;
            if (!clips[index])
            {
                var samples = PaperFoley.Render(cue, variant);
                var clip = AudioClip.Create(cue.ToString(), samples.Length, 1, PaperFoley.Rate, false);
                clip.SetData(samples, 0);
                clips[index] = clip;
            }
            speaker.PlayOneShot(clips[index]);
        }

        internal void Stop() => speaker.Stop();

        void OnDestroy()
        {
            foreach (var clip in clips) if (clip) Destroy(clip);
        }
    }
}
