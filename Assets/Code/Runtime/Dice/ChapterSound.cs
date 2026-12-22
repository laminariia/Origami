using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        PaperSound effects;
        const string MusicOffKey="Origami.Dice.MusicOff";
        AudioSource music;

        void InitSound()
        {
            effects=gameObject.AddComponent<PaperSound>();
            music=gameObject.AddComponent<AudioSource>();
            music.clip=Resources.Load<AudioClip>("PaperSong");
            music.loop=true;
            music.volume=.42f;
            music.mute=PlayerPrefs.GetInt(MusicOffKey,0)!=0;
            music.playOnAwake=false;
        }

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
