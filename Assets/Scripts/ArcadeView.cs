using System.Collections.Generic;
using UnityEngine;

namespace FireRescue
{
    /// <summary>Arcade mode's pictures: the cast (made in code, with varied skin, hair and clothes), the crew and trampoline, arcs and shadows.</summary>
    public static class ArcadeView
    {
        static readonly Dictionary<Kind, PixelSprite[]> Cast = new Dictionary<Kind, PixelSprite[]>();
        static PixelSprite[][] parrots; // [colour][wing frame]

        static Color32 C(int r, int g, int b) => Art.C(r, g, b);

        static readonly Color32[] Skins = { C(240, 196, 156), C(214, 160, 118), C(168, 112, 74), C(112, 72, 46) };
        static readonly Color32[] Hairs = { C(70, 45, 30), C(25, 22, 22), C(232, 200, 100), C(190, 80, 40), C(170, 170, 178) };
        static readonly Color32[] Clothes =
        {
            C(60, 140, 230), C(230, 80, 160), C(90, 200, 90), C(240, 200, 60), C(170, 100, 230), C(240, 120, 60)
        };
        static readonly Color32[] Trousers = { C(50, 60, 110), C(70, 70, 76), C(96, 70, 44) };

        static readonly string[] Man =
        {
            "s.......s",
            "s..hhh..s",
            ".s.sss.s.",
            ".s.sss.s.",
            "..ccccc..",
            "...ccc...",
            "...ccc...",
            "...ppp...",
            "..pp.pp..",
            "..p...p..",
            ".pp...pp.",
            ".bb...bb.",
        };

        static readonly string[] Woman =
        {
            "s.......s",
            "s..hhh..s",
            ".shssshs.",
            ".shssshs.",
            "..hccch..",
            "...ccc...",
            "..ddddd..",
            ".ddddddd.",
            "ddddddddd",
            "...s.s...",
            "...s.s...",
            "..bb.bb..",
        };

        static readonly string[] BigMan =
        {
            "s...........s",
            "s....hhh....s",
            ".s...sss...s.",
            "..s.sssss.s..",
            "...ccccccc...",
            "..ccccccccc..",
            "..ccccccccc..",
            "..ccccccccc..",
            "...ppppppp...",
            "...ppp.ppp...",
            "...pp...pp...",
            "..bbb...bbb..",
        };

        static readonly string[] BigWoman =
        {
            "s...........s",
            "s...hhhhh...s",
            ".s..hsssh..s.",
            "..s.hsssh.s..",
            "...hcccccch..",
            "..ccccccccc..",
            "..ddddddddd..",
            ".ddddddddddd.",
            ".ddddddddddd.",
            "ddddddddddddd",
            "....ss.ss....",
            "...bbb.bbb...",
        };

        static readonly string[] Baby =
        {
            "..hh...",
            ".sssss.",
            ".sksks.",
            ".sssss.",
            "s.www.s",
            ".wwwww.",
            ".s...s.",
        };

        static readonly string[] Dog =
        {
            "........ee..",
            ".......oooo.",
            "o......oookn",
            ".oooooooooo.",
            ".oooooooo...",
            ".o.o....o.o.",
            ".o.o....o.o.",
        };

        static readonly string[] Cat =
        {
            "t......o.o.",
            "t......ooo.",
            ".t.....oyo.",
            "..ooooooo..",
            "..ooooooo..",
            "..o.o..o.o.",
        };

        static readonly string[] ParrotUp =
        {
            ".b....rr.",
            ".bb..rrky",
            "..bggggr.",
            "...gggg..",
            "..tt.....",
            ".tt......",
        };

        static readonly string[] ParrotDown =
        {
            "......rr.",
            ".....rrky",
            "..gggggr.",
            "..bgggg..",
            ".tbb.....",
            "tt.b.....",
        };

        public static void Init()
        {
            Cast.Clear();
            Cast[Kind.Man] = People(Man);
            Cast[Kind.Woman] = People(Woman);
            Cast[Kind.BigMan] = People(BigMan);
            Cast[Kind.BigWoman] = People(BigWoman);
            Cast[Kind.Baby] = People(Baby);

            Color32[] fur = { C(150, 96, 50), C(40, 36, 36), C(220, 180, 110) };
            var dogs = new PixelSprite[fur.Length];
            for (int i = 0; i < fur.Length; i++)
                dogs[i] = PixelSprite.FromRows(Dog, new Dictionary<char, Color32>
                {
                    ['o'] = fur[i], ['e'] = i == 2 ? C(150, 100, 50) : C(30, 20, 15), ['k'] = C(10, 10, 10), ['n'] = C(20, 20, 20)
                });
            Cast[Kind.Dog] = dogs;

            Color32[] cats = { C(240, 140, 50), C(150, 150, 160), C(34, 32, 40) };
            var catSprites = new PixelSprite[cats.Length];
            for (int i = 0; i < cats.Length; i++)
                catSprites[i] = PixelSprite.FromRows(Cat, new Dictionary<char, Color32>
                {
                    ['o'] = cats[i], ['t'] = cats[i], ['y'] = C(250, 220, 60)
                });
            Cast[Kind.Cat] = catSprites;

            Color32[] body = { C(70, 200, 90), C(60, 150, 230), C(250, 200, 50) };
            Color32[] head = { C(230, 50, 40), C(250, 220, 60), C(60, 150, 230) };
            parrots = new PixelSprite[body.Length][];
            for (int i = 0; i < body.Length; i++)
            {
                var pal = new Dictionary<char, Color32>
                {
                    ['g'] = body[i], ['r'] = head[i], ['b'] = C(40, 80, 200), ['t'] = C(40, 80, 200), ['k'] = C(10, 10, 10), ['y'] = C(250, 230, 160)
                };
                parrots[i] = new[] { PixelSprite.FromRows(ParrotUp, pal), PixelSprite.FromRows(ParrotDown, pal) };
            }
        }

        /// <summary>24 looks: every skin tone with every clothes colour, the hair and trousers varied across them.</summary>
        static PixelSprite[] People(string[] rows)
        {
            var list = new PixelSprite[Skins.Length * Clothes.Length];
            for (int i = 0; i < list.Length; i++)
            {
                Color32 clothes = Clothes[i / Skins.Length];
                list[i] = PixelSprite.FromRows(rows, new Dictionary<char, Color32>
                {
                    ['s'] = Skins[i % Skins.Length], ['h'] = Hairs[(i * 3) % Hairs.Length], ['c'] = clothes, ['d'] = clothes,
                    ['p'] = Trousers[i % Trousers.Length], ['b'] = C(30, 30, 30), ['w'] = C(245, 245, 245), ['k'] = C(30, 20, 20)
                });
            }
            return list;
        }

        public static PixelSprite SpriteOf(Body b, float time)
        {
            if (b.Kind == Kind.Parrot)
            {
                PixelSprite[] frames = parrots[b.Variant % parrots.Length];
                bool flap = b.Phase == BodyPhase.Flying ? Mathf.Repeat(time * 8f, 1f) < 0.5f : Mathf.Repeat(time * 2f, 1f) < 0.15f;
                return frames[flap ? 0 : 1];
            }
            PixelSprite[] set = Cast[b.Kind];
            return set[b.Variant % set.Length];
        }

        // ---- drawing -------------------------------------------------------------------

        /// <summary>With sprites off (Modern mode, whose cast are meshes) only the shadows, trails and dizzy stars are drawn (the crew and trampoline are meshes too).</summary>
        public static void Draw(PixelCanvas cv, ArcadeSim m, float time, bool sprites = true)
        {
            // In the windows: pop in, then wave until it is their turn.
            foreach (Body b in m.Bodies)
            {
                if (b.Phase != BodyPhase.Waiting || !sprites) continue;
                float tau = m.SimTime - b.T0;
                float a = Mathf.Clamp01(tau / 0.2f);
                float bob = Mathf.Repeat(time * 3f + b.Window, 1f) < 0.5f ? 0f : 1f;
                float lean = tau > ArcadeSim.Wait - 0.25f ? 0.25f : 0f; // crouch to jump
                cv.SpriteXform(SpriteOf(b, time), b.Pos.x, b.Pos.y + bob, lean, 1f, 1f, a);
            }

            // Shadows on the street, smaller and fainter the higher they are: where they will come down.
            foreach (Body b in m.Bodies)
            {
                if (b.Phase != BodyPhase.Air && b.Phase != BodyPhase.ToAmbulance && b.Phase != BodyPhase.Contact) continue;
                float h = Mathf.Max(0f, Art.Ground - b.Pos.y);
                int w = Mathf.RoundToInt(Mathf.Clamp(11f - h * 0.07f, 3f, 11f));
                float alpha = Mathf.Clamp(0.42f - h * 0.0025f, 0.12f, 0.42f);
                cv.RectBlend(Mathf.RoundToInt(b.Pos.x - w / 2f), Art.Ground + 1, w, 2, C(0, 0, 0), alpha);
            }

            if (sprites) DrawCrew(cv, m, time);

            foreach (Body b in m.Bodies)
            {
                if (b.Phase == BodyPhase.Waiting) continue;
                PixelSprite s = SpriteOf(b, time);

                // A fading trail of where it has just been: the arc made visible.
                for (int i = 1; i < b.TrailCount; i++)
                {
                    Vector2 p = b.Trail[i];
                    cv.Blend(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Art.White, 0.28f * (1f - i / (float)b.Trail.Length));
                }

                if (b.Phase == BodyPhase.Fallen)
                {
                    bool blink = b.FallenTimer < 0.4f && Mathf.Repeat(time * 10f, 1f) < 0.5f;
                    if (!blink && sprites) cv.SpriteXform(s, b.Pos.x, b.Pos.y, b.Angle);
                    for (int k = 0; k < 3; k++)
                    {
                        float a = time * 6f + k * 2.1f;
                        cv.Set(Mathf.RoundToInt(b.Pos.x + Mathf.Cos(a) * 6f), Mathf.RoundToInt(b.Pos.y - 8 + Mathf.Sin(a) * 2f), Art.Yellow);
                    }
                    continue;
                }
                if (!sprites) continue;
                float flip = b.Kind == Kind.Parrot ? 0f : b.Angle;
                cv.SpriteXform(s, b.Pos.x, b.Pos.y, flip, b.SquashX, b.SquashY);
            }
        }

        static void DrawCrew(PixelCanvas cv, ArcadeSim m, float time)
        {
            int c = Mathf.RoundToInt(m.NetX);
            bool walking = Mathf.Abs(m.NetVel) > 1f;
            int step = walking && Mathf.Repeat(time * 10f, 1f) < 0.5f ? 1 : 0;
            int brace = m.Dip > 4f ? 1 : 0;                       // the crew sinks a little under a heavy landing
            int top = Art.Ground - 16 + brace;
            cv.Sprite(Art.Firefighter, c - 25, top - step);
            cv.Sprite(Art.Firefighter, c + 16, top - (1 - step) * (walking ? 1 : 0), flipX: true);

            // The trampoline: pinned at both ends, pushed down (or springing up) around where it was hit.
            float dipX = m.DipX, dip = m.Dip;
            for (int x = c - 16; x <= c + 16; x++)
            {
                float dx = x - (c + dipX);
                float span = dx < 0f ? dipX + 16f : 16f - dipX;
                float f = Mathf.Clamp01(1f - Mathf.Abs(dx) / Mathf.Max(1f, span));
                int y = Art.NetY + Mathf.RoundToInt(dip * f * f * (3f - 2f * f));
                cv.Set(x, y, C(230, 230, 230));
                cv.Set(x, y + 1, ((x + c) & 1) == 0 ? C(200, 40, 40) : C(240, 240, 240));
            }
            cv.Rect(c - 17, Art.NetY, 1, 2, C(60, 60, 60));
            cv.Rect(c + 17, Art.NetY, 1, 2, C(60, 60, 60));
        }
    }
}
