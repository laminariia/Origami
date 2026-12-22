using Origami.Core.Dice;
using UnityEngine;

namespace Origami.Runtime.Dice
{
    public sealed partial class ChapterGame
    {
        Texture2D glyphs, grain;
        static readonly int GlyphRows=(System.Enum.GetValues(typeof(Item)).Length+7)/8;

        void MakePlates()
        {
            const int scale = 4, pitch = 24 * scale;
            glyphs = new Texture2D(pitch * 8, pitch * GlyphRows, TextureFormat.RGBA32, true);
            var pixels = new Color32[glyphs.width * glyphs.height];
            System.Array.Fill(pixels, (Color32)Fade(Cream,0));

            // Each edge toggles the ink to its right. Nested contours cut holes in the paper.
            void CutMark(Item item, params int[] xy)
            {
                Debug.Assert(xy.Length >= 6 && xy.Length % 2 == 0);
                int left = (int)item % 8 * pitch, top = ((int)item / 8 + 1) * pitch - 1;
                for (int i = 0, prev = xy.Length - 2; i < xy.Length; prev = i, i += 2)
                {
                    int x0 = xy[prev]*scale, y0 = xy[prev+1]*scale;
                    int x1 = xy[i]*scale, y1 = xy[i+1]*scale;
                    for (int y = Mathf.Min(y0,y1); y < Mathf.Max(y0,y1); y++)
                    {
                        int row = (top-y)*glyphs.width + left;
                        int start = Mathf.CeilToInt(x0 + (y+.5f-y0)*(x1-x0)/(y1-y0) - .5f);
                        for (int x = start; x < pitch; x++) pixels[row+x].a ^= 255;
                    }
                }
            }

            CutMark(Item.Hop,       4,9, 12,2, 20,9, 20,13, 12,6, 4,13);
            CutMark(Item.Hop,       4,17, 12,10, 20,17, 20,21, 12,14, 4,21);
            CutMark(Item.Tongue,    2,18, 8,11, 15,11, 18,8, 16,6, 13,6, 13,3, 18,3, 22,7, 22,10, 17,15, 10,15, 5,21);
            CutMark(Item.Spring,    12,2, 20,2, 13,10, 20,10, 5,22, 10,14, 4,14);
            CutMark(Item.Splash,    12,2, 16,8, 16,11, 12,15, 8,11, 8,8);
            CutMark(Item.Splash,    2,8, 6,10, 7,14, 4,14, 2,12);
            CutMark(Item.Splash,    22,8, 18,10, 17,14, 20,14, 22,12);
            CutMark(Item.Splash,    2,17, 8,16, 12,18, 16,16, 22,17, 17,20, 12,21, 7,20);
            CutMark(Item.Leap,      3,11, 12,2, 21,11, 15,10, 12,18, 9,10);
            CutMark(Item.Leap,      3,19, 21,19, 19,22, 5,22);

            CutMark(Item.Shell,     2,4, 11,7, 11,22, 4,17);
            CutMark(Item.Shell,     22,4, 13,7, 13,22, 20,17);
            CutMark(Item.Patch,     9,2, 15,2, 15,9, 22,9, 22,15, 15,15, 15,22, 9,22, 9,15, 2,15, 2,9, 9,9);
            CutMark(Item.Bash,      12,2, 21,5, 20,14, 17,19, 12,22, 7,19, 4,14, 3,5);
            CutMark(Item.Bash,      12,5, 12,19, 16,16, 18,8);
            CutMark(Item.Canopy,    2,12, 4,7, 8,4, 11,4, 12,2, 13,4, 16,4, 20,7, 22,12, 17,11, 14,12, 10,12, 7,11);
            CutMark(Item.Canopy,    11,12, 14,12, 14,19, 11,22, 7,22, 5,20, 5,17, 8,17, 8,19, 11,19);
            CutMark(Item.Current,   2,13, 5,7, 10,4, 16,4, 21,8, 15,8, 12,11, 17,13, 12,15, 6,12);
            CutMark(Item.Current,   2,15, 6,14, 12,17, 18,15, 22,15, 22,18, 18,18, 12,21, 6,18, 2,19);

            CutMark(Item.Fan,       2,3, 10,7, 12,13, 16,6, 23,2, 20,10, 15,14, 10,15, 5,21, 3,19, 6,14, 3,10, 9,12);
            CutMark(Item.Fan,       14,17, 22,12, 18,18, 11,21, 8,21);
            CutMark(Item.Tailwind,  2,8, 12,8, 14,6, 12,4, 10,5, 9,3, 14,2, 17,5, 17,8, 14,11, 2,11);
            CutMark(Item.Tailwind,  4,13, 19,13, 22,16, 22,19, 19,22, 15,22, 13,19, 15,18, 17,19, 19,18, 18,16, 4,16);
            CutMark(Item.Beak,      2,17, 6,7, 13,4, 22,10, 11,10);
            CutMark(Item.Beak,      9,17, 12,12, 21,12, 14,15);
            CutMark(Item.Beak,      8,8, 10,6, 12,8, 10,10);
            CutMark(Item.PaperCut,  3,20, 8,15, 6,13, 8,11, 14,17, 12,19, 10,17, 5,22);
            CutMark(Item.PaperCut,  10,10, 17,3, 22,2, 21,7, 14,14);
            CutMark(Item.PaperCut,  14,9, 20,4, 15,11);
            CutMark(Item.Flight,    2,8, 22,2, 16,22, 12,15, 19,5, 9,12);
            CutMark(Item.Flight,    8,14, 11,16, 8,20);

            CutMark(Item.Roar,      2,9, 7,9, 14,4, 14,20, 7,15, 2,15);
            CutMark(Item.Roar,      16,8, 20,4, 22,6, 18,10);
            CutMark(Item.Roar,      17,12, 22,11, 22,14, 17,14);
            CutMark(Item.Roar,      16,16, 18,15, 22,19, 20,21);
            CutMark(Item.Pride,     2,7, 8,11, 12,3, 16,11, 22,7, 19,16, 5,16);
            CutMark(Item.Pride,     5,18, 19,18, 19,21, 5,21);
            CutMark(Item.Claw,      3,20, 4,11, 11,3, 7,12);
            CutMark(Item.Claw,      8,22, 10,11, 17,2, 13,13);
            CutMark(Item.Claw,      15,21, 16,12, 22,5, 20,14);
            CutMark(Item.Mane,      12,2, 15,5, 20,4, 20,9, 23,12, 19,16, 19,20, 15,19, 12,23, 9,19, 5,20, 5,16, 1,12, 4,9, 4,4, 9,5);
            CutMark(Item.Mane,      7,10, 9,8, 15,8, 17,10, 15,15, 12,18, 9,15);
            CutMark(Item.Mane,      10,12, 14,12, 12,15);
            CutMark(Item.Dawn,      2,16, 7,16, 7,13, 10,10, 14,10, 17,13, 17,16, 22,16, 22,19, 2,19);
            CutMark(Item.Dawn,      10,3, 14,3, 13,8, 11,8);
            CutMark(Item.Dawn,      3,6, 8,9, 6,11, 2,9);
            CutMark(Item.Dawn,      21,6, 22,9, 18,11, 16,9);

            CutMark(Item.Pinwheel,  3,3, 14,3, 12,10);
            CutMark(Item.Pinwheel,  21,3, 21,14, 14,12);
            CutMark(Item.Pinwheel,  21,21, 10,21, 12,14);
            CutMark(Item.Pinwheel,  3,21, 3,10, 10,12);
            CutMark(Item.Pinwheel,  12,10, 14,12, 12,14, 10,12);
            CutMark(Item.Stitch,    3,21, 10,9, 16,3, 20,3, 21,7, 15,13);
            CutMark(Item.Stitch,    13,10, 17,5, 19,7, 14,11);
            CutMark(Item.Stitch,    14,15, 19,12, 22,15, 22,19, 18,22, 10,22, 9,20, 17,20, 20,18, 20,16, 18,15, 15,17);
            CutMark(Item.Pencil,    3,15, 14,4, 20,10, 9,21, 2,22);
            CutMark(Item.Pencil,    5,15, 9,19, 5,19);
            CutMark(Item.Pencil,    7,14, 14,7, 15,8, 8,15);
            CutMark(Item.Pencil,    16,3, 18,1, 20,1, 23,4, 23,6, 21,8);
            CutMark(Item.Scissors,  4,2, 8,4, 12,9, 16,4, 20,2, 19,6, 14,11, 16,14, 19,14, 22,17, 22,20, 20,22, 16,22, 13,19, 13,16, 12,14, 11,16, 11,19, 8,22, 4,22, 2,20, 2,17, 5,14, 8,14, 10,11, 5,6);
            CutMark(Item.Scissors,  4,18, 6,16, 8,16, 9,18, 7,20, 5,20);
            CutMark(Item.Scissors,  20,18, 18,16, 16,16, 15,18, 17,20, 19,20);
            CutMark(Item.Compass,   11,2, 13,2, 13,4, 16,6, 16,9, 21,22, 17,19, 12,10, 7,19, 3,22, 8,9, 8,6, 11,4);
            CutMark(Item.Compass,   10,7, 12,6, 14,7, 12,9);
            CutMark(Item.Compass,   10,15, 14,15, 15,17, 9,17);
            CutMark(Item.Bandage,   2,13, 13,2, 17,2, 22,7, 22,11, 11,22, 7,22, 2,17);
            CutMark(Item.Bandage,   7,13, 13,7, 17,11, 11,17);
            CutMark(Item.Bandage,   9,13, 13,9, 15,11, 11,15);
            CutMark(Item.Ink,       12,2, 19,12, 19,17, 15,21, 9,21, 5,17, 5,12);
            CutMark(Item.Ink,       8,12, 10,14, 10,16, 13,18, 9,18, 7,16);
            CutMark(Item.Foil,      10,3, 12,10, 19,12, 12,14, 10,21, 8,14, 1,12, 8,10);
            CutMark(Item.Foil,      18,1, 19,5, 23,6, 19,7, 18,10, 17,7, 14,6, 17,5);
            CutMark(Item.Foil,      18,15, 19,18, 22,19, 19,20, 18,23, 17,20, 14,19, 17,18);
            CutMark(Item.Stamp,     9,2, 15,2, 17,5, 14,10, 14,12, 19,12, 22,15, 22,17, 2,17, 2,15, 5,12, 10,12, 10,10, 7,5);
            CutMark(Item.Stamp,     3,19, 21,19, 21,22, 3,22);
            CutMark(Item.Ribbon,    2,5, 8,6, 12,10, 16,6, 22,5, 22,15, 16,14, 12,12, 8,14, 2,15);
            CutMark(Item.Ribbon,    5,8, 10,11, 5,12);
            CutMark(Item.Ribbon,    19,8, 14,11, 19,12);
            CutMark(Item.Ribbon,    9,15, 12,13, 15,15, 19,22, 15,20, 14,22, 12,17, 10,22, 9,20, 5,22);
            CutMark(Item.Star,      12,2, 15,9, 22,9, 17,14, 19,21, 12,17, 5,21, 7,14, 2,9, 9,9);
            CutMark(Item.Kite,      3,8, 11,2, 20,6, 14,17, 14,9, 18,7, 12,7, 11,4, 10,8, 5,8, 11,10, 12,17);
            CutMark(Item.Kite,      12,18, 15,17, 17,19, 21,17, 21,20, 17,22, 15,20, 11,21);

            CutMark(Item.Sweep,     2,16, 6,10, 10,8, 16,14, 14,18, 8,22, 6,20, 10,16, 5,19);
            CutMark(Item.Sweep,     11,7, 13,5, 15,7, 20,2, 22,4, 17,9, 19,11, 17,13);
            CutMark(Item.Dust,      2,13, 5,10, 8,10, 11,7, 15,7, 18,11, 21,12, 22,16, 19,19, 5,19, 2,17);
            CutMark(Item.Dust,      3,3, 7,3, 7,7, 3,7);
            CutMark(Item.Dust,      17,2, 20,2, 20,5, 17,5);
            CutMark(Item.Dust,      9,13, 13,10, 16,14, 12,13);
            CutMark(Item.Bite,      2,4, 22,4, 19,12, 15,7, 12,11, 9,7, 5,12);
            CutMark(Item.Bite,      3,14, 7,17, 10,13, 13,17, 17,13, 21,17, 19,21, 5,21);
            CutMark(Item.Clamp,     5,2, 9,2, 10,8, 17,2, 21,4, 14,12, 20,21, 16,22, 11,15, 8,22, 4,21, 8,12);
            CutMark(Item.Clamp,     9,11, 12,9, 14,12, 11,14);
            CutMark(Item.Rub,       2,14, 13,3, 17,3, 22,8, 22,11, 12,21, 8,21, 2,16);
            CutMark(Item.Rub,       6,14, 10,10, 16,16, 12,19, 9,19);
            CutMark(Item.Rub,       16,19, 22,19, 22,21, 14,21);
            CutMark(Item.Tape,      2,11, 5,5, 10,3, 15,4, 19,8, 19,14, 15,18, 8,18, 4,16);
            CutMark(Item.Tape,      7,10, 10,7, 13,8, 15,11, 12,14, 9,14, 7,12);
            CutMark(Item.Tape,      9,19, 19,17, 22,13, 22,19, 19,21, 9,22);
            CutMark(Item.Order,     8,2, 16,2, 14,14, 10,14);
            CutMark(Item.Order,     9,17, 12,15, 15,17, 15,20, 12,22, 9,20);
            CutMark(Item.Order,     2,5, 6,8, 6,12, 2,10);
            CutMark(Item.Order,     22,5, 18,8, 18,12, 22,10);
            CutMark(Item.Decree,    2,3, 18,3, 22,6, 22,9, 19,9, 19,18, 16,21, 5,21, 2,18, 2,15, 5,15, 5,6);
            CutMark(Item.Decree,    8,7, 16,7, 16,9, 8,9);
            CutMark(Item.Decree,    8,11, 14,11, 14,13, 8,13);
            CutMark(Item.Decree,    5,17, 15,17, 16,19, 6,19);

            CutMark(Item.Wrench,    2,17, 11,8, 11,5, 14,2, 19,2, 15,6, 18,9, 22,5, 22,10, 19,13, 16,13, 7,22, 4,22, 2,20);
            CutMark(Item.Wrench,    4,18, 6,16, 8,18, 6,20);
            CutMark(Item.Bolt,      4,7, 4,4, 7,2, 17,2, 20,4, 20,7);
            CutMark(Item.Bolt,      8,9, 16,9, 16,19, 13,22, 11,22, 8,19);
            CutMark(Item.Bolt,      8,13, 16,10, 16,12, 8,15);
            CutMark(Item.Bolt,      8,17, 16,14, 16,16, 8,19);
            CutMark(Item.WindUp,    2,6, 5,3, 9,3, 12,6, 15,3, 19,3, 22,6, 22,10, 19,13, 14,13, 14,18, 17,18, 17,21, 7,21, 7,18, 10,18, 10,13, 5,13, 2,10);
            CutMark(Item.WindUp,    5,7, 7,5, 10,8, 8,10, 5,10);
            CutMark(Item.WindUp,    19,7, 17,5, 14,8, 16,10, 19,10);
            CutMark(Item.SpareParts,2,9, 4,6, 7,6, 7,3, 17,3, 17,6, 20,6, 22,9, 22,12, 14,12, 14,10, 10,10, 10,12, 2,12);
            CutMark(Item.SpareParts,10,5, 14,5, 14,7, 10,7);
            CutMark(Item.SpareParts,3,14, 10,14, 10,16, 14,16, 14,14, 21,14, 21,21, 3,21);
            CutMark(Item.Flywheel,  2,8, 8,2, 16,2, 22,8, 22,16, 16,22, 8,22, 2,16);
            CutMark(Item.Flywheel,  6,8, 9,5, 15,5, 18,8, 14,10, 10,10);
            CutMark(Item.Flywheel,  5,11, 9,13, 11,16, 11,19, 9,19, 5,15);
            CutMark(Item.Flywheel,  19,11, 15,13, 13,16, 13,19, 15,19, 19,15);
            glyphs.filterMode = FilterMode.Trilinear;
            glyphs.SetPixels32(pixels);
            glyphs.Apply(true, true);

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
                new Rect((int)id%8/8f,(int)id/8/(float)GlyphRows,1f/8,1f/GlyphRows));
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
