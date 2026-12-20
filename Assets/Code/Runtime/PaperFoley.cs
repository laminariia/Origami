using System;

namespace Origami.Runtime
{
    enum Cue
    {
        Tap, Roll, Socket, Hit, Guard, Victory,
        Select, Inspect, Target, Clear, Pick, Drop, Reject, Reroll, Card, Charge, Cut, Stamp,
        Block, Partial, Heal, Status, Spend, Fall, Defeat, Level, Buy, Coins, Equip, Page, Fold,
        Unfold, Jump, Land, Finish, Sticker, Pencil, Marker, Erase
    }

    static class PaperFoley
    {
        public const int Rate = 24000, Variants = 3;
        const int Ms = Rate / 1000;

        public static float[] Render(Cue cue, int variant)
        {
            var random = new Random(733 + (int)cue * 17 + variant);
            double tuning = 1 + .037 * (variant - 1);
            var pcm = new float[Ms * 720];
            int end = 0;
            double level = .017;

            // Layer positions and decay times are in milliseconds.
            void Ring(int at, double hz, int decay, double gain, int attack = 1, double bend = 0)
            {
                double step = 2 * Math.PI * hz * tuning / Rate, phase = 0;
                double release = Math.Exp(-1.0 / (Ms * decay));
                int start = Ms * at, stop = Math.Min(pcm.Length, start + Ms * decay * 6);
                for (int i = start; i < stop; i++)
                {
                    double t = (i - start) / (double)Ms;
                    pcm[i] += (float)(gain * Math.Min(1, t / attack) * Math.Sin(phase));
                    gain *= release;
                    phase += step * (1 + bend * Math.Min(1, t / decay));
                }
                end = Math.Max(end, stop);
            }

            void Rustle(int at, int length, double gain, double brightness = .62, int attack = 1)
            {
                double low = 0, mid = 0, grain = 1;
                int start = at * Ms, stop = start + length * Ms;
                for (int i = start; i < stop; i++)
                {
                    low += brightness * (random.NextDouble() * 2 - 1 - low);
                    mid += brightness * .25 * (low - mid);
                    if ((i - start) % (Ms * 3) == 0) grain = .35 + random.NextDouble();
                    double t = (i - start) / (double)Ms;
                    double fade = Math.Min(1, (length - t) / (length - attack));
                    pcm[i] += (float)(gain * (low - mid) * grain * Math.Min(1, t / attack) * fade * fade);
                }
                end = Math.Max(end, stop);
            }

            void Knock(int at, double hz, double gain)
            {
                Rustle(at, 11, gain, .84);
                Ring(at, hz, 11, .56 * gain);
                Ring(at, hz * 2.71, 6, .32 * gain);
                Ring(at + 1, 202, 15, .26 * gain);
            }

            void Crease(int at, int length, double gain)
            {
                Rustle(at, length, gain, .39, length / 3);
                for (int i = 0; i < length / 5; i++)
                {
                    int contact = at + random.Next(length - 12);
                    Rustle(contact, random.Next(4, 12), gain * random.NextDouble(), .76);
                    Ring(contact, random.Next(680, 1690), 3, gain * .14);
                }
            }

            void Coin(int at, double hz)
            {
                Rustle(at, 11, .38, .95);
                Ring(at, hz, 44, .29);
                Ring(at, hz * 2.46, 22, .1);
                Ring(at, hz * 3.31, 16, .08);
            }

            void Chime(int at, double hz)
            {
                Ring(at, hz, 68, .34, 6);
                Ring(at, hz * 2, 34, .12, 3);
                Ring(at, hz * 4.1, 21, .03);
            }

            void Slap(int at)
            {
                Rustle(at, 45, 1.5, .76);
                Rustle(at + 7, 42, .8, .35);
                Crease(at + 17, 78, .36);
                Ring(at, 228, 22, .58, 2, -.37);
                Ring(at, 468, 9, .38, 1, -.28);
            }

            void Catch()
            {
                Rustle(0, 60, .6, .3);
                Ring(0, 329, 38, .56, 2, .17);
                Ring(1, 837, 22, .34);
                Ring(3, 2014, 17, .15);
            }

            switch (cue)
            {
                case Cue.Select: Rustle(0, 98, .45, .49, 18); Knock(20, 625, .45); break;
                case Cue.Inspect: Rustle(0, 110, .46, .42, 27); Ring(22, 784, 27, .16, 5); break;
                case Cue.Target: Knock(0, 1000, .6); Knock(43, 1490, .51); break;
                case Cue.Clear: Rustle(0, 67, .39); Ring(0, 606, 16, .19, 1, -.33); break;
                case Cue.Pick: Knock(0, 802, .5); Ring(3, 880, 15, .2, 1, .32); break;
                case Cue.Drop: Knock(0, 492, .6); break;
                case Cue.Socket: Knock(0, 585, .7); Knock(26, 402, .4); break;
                case Cue.Card: Rustle(0, 95, .7, .58, 12); Knock(18, 322, .6); break;
                case Cue.Cut:
                    level = .033;
                    Rustle(0, 62, .68, .84, 19);
                    Ring(0, 2540, 16, .09, 3, -.22);
                    Rustle(31, 18, 1.32, .94);
                    Ring(31, 1632, 20, .37);
                    Ring(31, 3757, 15, .25);
                    Ring(32, 5200, 10, .15);
                    Knock(135, 695, .72);
                    Knock(195, 514, .67);
                    break;
                case Cue.Hit: level = .039; Slap(0); break;
                case Cue.Block: level = .034; Catch(); break;
                case Cue.Partial: level = .04; Catch(); Slap(30); break;
                case Cue.Guard:
                    level = .029;
                    Crease(0, 118, .57);
                    Ring(0, 220, 70, .34, 32, .7);
                    Knock(81, 480, .5); Knock(102, 372, .62);
                    break;
                case Cue.Heal:
                    level = .029;
                    Crease(0, 158, .36);
                    Rustle(56, 172, .38, .44, 49);
                    Ring(0, 523, 78, .23, 24); Ring(96, 784, 77, .23, 20);
                    break;
                case Cue.Roll:
                    level = .026;
                    Rustle(0, 214, .51, .28, 19);
                    for (int i = 0; i < 8; i++)
                    {
                        int at = i * (17 + 3 * i) + random.Next(15);
                        double gain = 1 - .084 * i;
                        Knock(at, random.Next(360, 595), gain);
                        Rustle(at, 24, .81 * gain, .73);
                    }
                    break;
                case Cue.Reroll:
                    Knock(0, 770, .8); Knock(70, 650, .6); Knock(113, 458, .42);
                    break;
                case Cue.Tap: level = .011; Knock(0, 823, .45); break;
                case Cue.Reject:
                    Rustle(0, 99, .66, .3, 10);
                    Ring(0, 290, 22, .43, 3, -.35); Ring(72, 196, 24, .38);
                    break;
                case Cue.Charge:
                    Knock(0, 435, .38); Ring(16, 392, 48, .29, 6, .34);
                    break;
                case Cue.Stamp:
                    level = .029;
                    Rustle(0, 45, .68, .4, 13);
                    Knock(25, 295, .88); Ring(25, 134, 27, .7, 2, -.22);
                    Knock(140, 595, .59);
                    break;
                case Cue.Status:
                    level = .018;
                    Crease(36, 72, .45); Ring(68, 986, 22, .39, 3, .26);
                    break;
                case Cue.Spend:
                    level = .014;
                    Rustle(54, 70, .46, .67, 8); Ring(58, 942, 22, .34, 2, -.45);
                    break;
                case Cue.Fall:
                    level = .023;
                    Crease(56, 213, .78); Rustle(147, 130, .76, .23, 24);
                    Ring(82, 214, 58, .36, 8, -.49);
                    break;
                case Cue.Defeat:
                    level = .029;
                    Crease(0, 289, .54); Chime(15, 392); Chime(165, 311); Chime(300, 196);
                    break;
                case Cue.Victory:
                    level = .034;
                    Crease(0, 132, .44); Chime(0, 392); Chime(90, 523); Chime(180, 659);
                    Chime(285, 784); Chime(285, 1046);
                    break;
                case Cue.Level:
                    level = .031;
                    Crease(0, 160, .42); Chime(36, 659); Chime(95, 784); Chime(184, 1318);
                    break;
                case Cue.Buy:
                    level = .029;
                    Coin(0, 1400); Coin(65, 1072); Crease(98, 167, .4);
                    break;
                case Cue.Coins: level = .022; Coin(0, 1072); Coin(76, 1400); break;
                case Cue.Equip: Rustle(0, 95, .63, .49, 18); Knock(67, 411, .78); break;
                case Cue.Page: Rustle(0, 184, .65, .35, 57); Crease(60, 110, .28); break;
                case Cue.Fold: level = .021; Crease(0, 185, .54); Rustle(123, 51, .65, .73, 4); break;
                case Cue.Unfold: Rustle(0, 72, .5); Crease(22, 185, .54); break;
                case Cue.Jump:
                    Crease(0, 114, .58); Ring(107, 267, 41, .32, 4, .9); Rustle(114, 82, .64, .3);
                    break;
                case Cue.Land: Knock(0, 264, .6); Rustle(5, 65, .51, .34); Knock(66, 355, .2); break;
                case Cue.Finish:
                    level = .029;
                    Crease(0, 165, .62); Chime(18, 523); Chime(124, 784); Chime(240, 1046);
                    break;
                case Cue.Sticker: Rustle(0, 72, .6, .85, 15); Knock(51, 465, .55); break;
                case Cue.Pencil: level = .008; Rustle(0, 138, .36, .86, 45); break;
                case Cue.Marker:
                    level = .009;
                    Rustle(0, 148, .56, .42, 42); Ring(0, 925, 36, .04, 17, -.23);
                    break;
                case Cue.Erase: level = .009; Rustle(0, 95, .4, .2, 22); Rustle(62, 93, .41, .22, 28); break;
                default: throw new ArgumentOutOfRangeException(nameof(cue));
            }

            Array.Resize(ref pcm, end);
            double peak = 0, energy = 0;
            for (int i = 0; i < end; i++)
            {
                pcm[i] *= Math.Min(1, (end - 1 - i) / (4f * Ms));
                peak = Math.Max(peak, Math.Abs(pcm[i]));
                energy += pcm[i] * pcm[i];
            }
            double scale = Math.Min(.34 / peak, level * Math.Sqrt(.4 * Rate / energy));
            for (int i = 0; i < end; i++) pcm[i] *= (float)scale;
            return pcm;
        }
    }
}
