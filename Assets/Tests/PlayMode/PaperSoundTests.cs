using System.Reflection;
using NUnit.Framework;
using Origami.Runtime;
using Origami.Runtime.Dice;
using UnityEngine;

public class PaperSoundTests
{
    [Test]
    public void ChapterMuteGatesWorkshopFoldsAndStopsExistingClips()
    {
        const string key = "Origami.Dice.Quiet";
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        bool hadSetting = PlayerPrefs.HasKey(key);
        int previous = PlayerPrefs.GetInt(key);
        var chapter = new GameObject("Silent chapter");
        var desk = new GameObject("Test desk");
        try
        {
            // Avoid display initialization and save loading. Use the real workshop audio component.
            chapter.SetActive(false);
            var game = chapter.AddComponent<ChapterGame>();
            var controller = desk.AddComponent<FoldController>();
            var sound = desk.GetComponent(typeof(FoldController).Assembly.GetType("Origami.Runtime.PaperSound"));
            Assert.IsNotNull(sound);
            typeof(ChapterGame).GetField("effects", flags).SetValue(game, sound);
            var setQuiet = typeof(ChapterGame).GetMethod("SetQuiet", flags);
            var clips = (AudioClip[])sound.GetType().GetField("clips", flags).GetValue(sound);

            setQuiet.Invoke(game, new object[] { true });
            Assert.AreEqual(1, PlayerPrefs.GetInt(key));
            controller.Toggle();
            Assert.IsFalse(System.Array.Exists(clips, clip => clip != null));

            setQuiet.Invoke(game, new object[] { false });
            Assert.AreEqual(0, PlayerPrefs.GetInt(key));
            controller.Toggle();
            Assert.IsTrue(System.Array.Exists(clips, clip => clip && clip.name == "Unfold"));
            setQuiet.Invoke(game, new object[] { true });
            Assert.IsFalse(desk.GetComponent<AudioSource>().isPlaying);
        }
        finally
        {
            if (hadSetting) PlayerPrefs.SetInt(key, previous);
            else PlayerPrefs.DeleteKey(key);
            desk.SetActive(false);
            Object.Destroy(desk);
            Object.Destroy(chapter);
        }
    }
}
