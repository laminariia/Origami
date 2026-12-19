using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        Texture2D glyphs, grain;

        // Seven rows per linocut. The same plate prints the large card and its miniature.
        void MakePlates()
        {
            const int pitch = 9;
            glyphs = new Texture2D(pitch * 8, pitch * 5, TextureFormat.RGBA32, false);
            var pixels = new Color32[glyphs.width * glyphs.height];
            void CutMark(Item item, params byte[] rows)
            {
                int x = (int)item % 8 * pitch + 1, y = (int)item / 8 * pitch + 7;
                for (int j = 0; j < 7; j++)
                    for (int i = 0; i < 7; i++)
                        if ((rows[j] & (64 >> i)) != 0)
                            pixels[(y-j)*glyphs.width+x+i] = Cream;
            }
            CutMark(Item.Hop,      8,28,54,8,28,54,99);
            CutMark(Item.Tongue,   0,15,17,57,77,64,96);
            CutMark(Item.Spring,   14,24,48,126,12,24,112);
            CutMark(Item.Splash,   8,42,93,8,54,65,0);
            CutMark(Item.Leap,     8,28,62,8,8,8,127);
            CutMark(Item.Shell,    62,127,107,65,99,54,28);
            CutMark(Item.Patch,    8,28,28,127,28,28,8);
            CutMark(Item.Bash,     12,30,51,97,51,30,12);
            CutMark(Item.Canopy,   8,62,127,85,8,40,24);
            CutMark(Item.Current,  0,49,74,4,49,74,4);
            CutMark(Item.Fan,      8,42,107,107,62,28,8);
            CutMark(Item.Tailwind, 6,9,126,0,60,2,12);
            CutMark(Item.Beak,     1,7,30,124,56,16,0);
            CutMark(Item.PaperCut, 1,3,39,30,12,26,48);
            CutMark(Item.Flight,   65,34,20,8,65,34,20);
            CutMark(Item.Roar,     18,19,113,114,113,19,18);
            CutMark(Item.Pride,    34,119,127,127,62,28,8);
            CutMark(Item.Claw,     21,21,42,42,84,84,0);
            CutMark(Item.Mane,     42,20,99,73,99,20,42);
            CutMark(Item.Dawn,     8,73,34,28,62,0,127);
            CutMark(Item.Pinwheel, 48,51,46,8,58,102,6);
            CutMark(Item.Stitch,   65,34,8,20,8,34,65);
            CutMark(Item.Pencil,   3,7,14,28,56,48,64);
            CutMark(Item.Scissors, 65,34,20,8,54,73,54);
            CutMark(Item.Compass,  8,28,20,34,42,65,0);
            CutMark(Item.Bandage,  0,62,107,119,107,62,0);
            CutMark(Item.Ink,      8,8,28,62,95,63,30);
            CutMark(Item.Foil,     1,34,119,34,9,28,8);
            CutMark(Item.Stamp,    28,28,8,62,127,0,127);
            CutMark(Item.Ribbon,   54,73,73,62,28,34,65);
            CutMark(Item.Star,     8,28,127,62,62,54,65);
            CutMark(Item.Kite,     8,28,62,28,8,4,8);
            CutMark(Item.Sweep,    1,2,4,28,62,117,96);
            CutMark(Item.Dust,     1,8,32,68,17,8,64);
            CutMark(Item.Bite,     127,85,34,0,34,85,127);
            CutMark(Item.Clamp,    65,34,20,8,20,34,34);
            CutMark(Item.Rub,      6,15,31,62,76,56,127);
            CutMark(Item.Tape,     28,62,107,107,62,31,0);
            CutMark(Item.Order,    8,73,107,127,62,0,62);
            CutMark(Item.Decree,   63,34,62,34,62,34,126);
            glyphs.SetPixels32(pixels);
            glyphs.Apply(false, true);

            grain = new Texture2D(128,128,TextureFormat.RGBA32,true);
            var pulp = new Color32[128*128];
            var random = new System.Random(821);
            for (int i = 0; i < pulp.Length; i++)
            {
                int tint = random.Next(20);
                pulp[i] = tint < 10 ? new Color32(93,42,18,(byte)tint) :
                    new Color32(255,251,219,(byte)(tint-10));
            }
            grain.SetPixels32(pulp);
            grain.Apply(true, true);
        }

        void Glyph(Rect r, Item id)
        {
            GUI.DrawTextureWithTexCoords(r, glyphs,
                new Rect((int)id%8/8f,(int)id/8/5f,1f/8,1f/5));
        }

        void Fibres(Rect r)
        {
            GUI.DrawTextureWithTexCoords(r,grain,new Rect(0,0,r.width/178,r.height/178));
        }

        static void Pivot(Vector2 point, float angle, float scale=1)
        {
            GUI.matrix = GUI.matrix * Matrix4x4.TRS(point,Quaternion.Euler(0,0,angle),
                new Vector3(scale,scale,1)) * Matrix4x4.Translate(-point);
        }
    }
}
