using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        PaperSound effects;

        void InitSound() => effects=gameObject.AddComponent<PaperSound>();

        void SetQuiet(bool value)
        {
            quiet=value;
            PlayerPrefs.SetInt(PaperSound.QuietKey,quiet?1:0);
            if (quiet) effects.Stop();
            else Sound(Cue.Tap);
        }

        void Sound(Cue cue)
        {
            if (!quiet && effects) effects.Play(cue);
        }
    }
}
