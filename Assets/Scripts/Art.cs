using System.Collections.Generic;
using UnityEngine;

namespace FireRescue
{
    /// <summary>All pictures are made here, in code: sprites, the static backdrop and the animated set pieces.</summary>
    public static class Art
    {
        public const int W = 320;
        public const int H = 180;
        public const int Ground = 158;
        public const int BuildingX = 6;
        public const int BuildingW = 60;
        public const int BuildingTop = 26;
        public const int NetY = 150;

        public static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

        public static readonly Color32 White = C(245, 245, 245);
        public static readonly Color32 Yellow = C(255, 220, 70);
        public static readonly Color32 Orange = C(255, 140, 30);
        public static readonly Color32 Red = C(220, 50, 40);
        public static readonly Color32 Grey = C(150, 150, 165);
        public static readonly Color32 Dim = C(110, 110, 130);

        static readonly Color32[] Shirts =
        {
            C(60, 140, 230), C(230, 80, 160), C(90, 200, 90), C(240, 200, 60), C(170, 100, 230), C(240, 120, 60)
        };

        public static PixelSprite[][] JumperRot;   // [shirt][rotation 0..3]
        public static PixelSprite Firefighter;
        public static Color32[] Backdrop;
        public static readonly List<RectInt> Windows = new List<RectInt>();
        public static RectInt TopJumpWindow;
        public static RectInt LowJumpWindow;
        static readonly List<Vector3Int> stars = new List<Vector3Int>();

        public static void Init()
        {
            string[] jumper =
            {
                "s.......s",
                "s..kkk..s",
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
            JumperRot = new PixelSprite[Shirts.Length][];
            for (int i = 0; i < Shirts.Length; i++)
            {
                var pal = new Dictionary<char, Color32>
                {
                    ['s'] = C(240, 190, 150), ['k'] = C(70, 45, 30), ['c'] = Shirts[i],
                    ['p'] = C(50, 60, 110), ['b'] = C(30, 30, 30)
                };
                PixelSprite up = PixelSprite.FromRows(jumper, pal);
                PixelSprite r1 = up.RotateCW();
                PixelSprite r2 = r1.RotateCW();
                PixelSprite r3 = r2.RotateCW();
                JumperRot[i] = new[] { up, r1, r2, r3 };
            }

            string[] ff =
            {
                "..rRRRr..",
                ".rRRRRRRr",
                "..ssss...",
                "..sssk...",
                "..ssss...",
                "..DDDD...",
                ".DDDDDD..",
                ".DDDDDDD.",
                ".DDDDDDGG",
                ".YYYYYY..",
                ".DDDDDD..",
                ".DDDDDD..",
                "..PP.PP..",
                "..PP.PP..",
                "..PP.PP..",
                "..KK.KKK.",
            };
            Firefighter = PixelSprite.FromRows(ff, new Dictionary<char, Color32>
            {
                ['R'] = C(210, 40, 35), ['r'] = C(140, 20, 20), ['s'] = C(235, 185, 140), ['k'] = C(20, 20, 20),
                ['D'] = C(176, 132, 52), ['Y'] = C(235, 235, 90), ['G'] = C(70, 55, 40), ['P'] = C(120, 92, 40),
                ['K'] = C(25, 25, 25)
            });

            BuildBackdrop();
        }

        static void BuildBackdrop()
        {
            var cv = new PixelCanvas(W, H);
            var rng = new System.Random(1980);

            // Night sky, warmer toward the horizon and around the fire.
            for (int y = 0; y < Ground; y++)
            {
                float t = y / (float)Ground;
                Color32 c = Color32.Lerp(C(8, 10, 30), C(52, 24, 48), t * t);
                for (int x = 0; x < W; x++) cv.Set(x, y, c);
            }
            stars.Clear();
            for (int i = 0; i < 70; i++) stars.Add(new Vector3Int(rng.Next(70, W), rng.Next(2, 90), rng.Next(1000)));
            cv.Circle(262, 30, 9, C(235, 230, 200));
            cv.Circle(266, 27, 8, C(14, 14, 36), 0.9f);

            // Distant skyline.
            int sx = 70;
            while (sx < W)
            {
                int w = rng.Next(14, 30), h = rng.Next(26, 76);
                cv.Rect(sx, Ground - h, w, h, C(20, 18, 38));
                for (int wy = Ground - h + 4; wy < Ground - 6; wy += 6)
                    for (int wx = sx + 3; wx < sx + w - 3; wx += 5)
                        if (rng.NextDouble() < 0.22) cv.Rect(wx, wy, 2, 3, C(120, 110, 60));
                sx += w + rng.Next(1, 5);
            }

            // Fire glow over everything behind the building.
            for (int y = 0; y < Ground; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(36, 36)) / 170f;
                    float g = Mathf.Clamp01(1f - d);
                    g *= g;
                    cv.Add(x, y, (int)(90 * g), (int)(36 * g), (int)(6 * g));
                }

            // Sidewalk and street.
            cv.Rect(0, Ground, W, 7, C(78, 76, 86));
            cv.Rect(0, Ground, W, 1, C(110, 108, 120));
            cv.Rect(0, Ground + 7, W, H - Ground - 7, C(36, 36, 44));
            for (int x = 4; x < W; x += 22) cv.Rect(x, Ground + 19, 10, 1, C(200, 180, 80));

            // The burning building: bricks, ledge and windows.
            cv.Rect(BuildingX, BuildingTop, BuildingW, Ground - BuildingTop, C(120, 46, 34));
            for (int y = BuildingTop; y < Ground; y += 4)
            {
                cv.Rect(BuildingX, y, BuildingW, 1, C(86, 32, 26));
                int off = (y / 4) % 2 == 0 ? 0 : 4;
                for (int x = BuildingX + off; x < BuildingX + BuildingW; x += 8) cv.Rect(x, y, 1, 4, C(86, 32, 26));
            }
            cv.Rect(BuildingX - 2, BuildingTop - 2, BuildingW + 4, 3, C(70, 66, 70));
            cv.Rect(BuildingX + BuildingW, BuildingTop, 2, Ground - BuildingTop, C(70, 26, 22));

            Windows.Clear();
            int[] cols = { 12, 30, 47 };
            int[] rows = { 33, 57, 81, 105 };
            foreach (int r in rows)
                foreach (int c in cols)
                {
                    var rect = new RectInt(c, r, 13, 18);
                    Windows.Add(rect);
                    cv.Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2, C(60, 56, 60));
                    cv.Rect(rect.x - 1, rect.y + rect.height, rect.width + 2, 2, C(150, 146, 150));
                }
            TopJumpWindow = new RectInt(47, 33, 13, 18);
            LowJumpWindow = new RectInt(47, 81, 13, 18);
            // Front door.
            cv.Rect(26, Ground - 22, 16, 22, C(50, 30, 24));
            cv.Rect(28, Ground - 20, 12, 20, C(90, 56, 36));
            cv.Rect(37, Ground - 11, 2, 2, Yellow);

            Backdrop = (Color32[])cv.Px.Clone();
        }

        public static void Stars(PixelCanvas cv, float t)
        {
            foreach (Vector3Int s in stars)
            {
                float tw = 0.45f + 0.55f * Mathf.Sin(t * 2.3f + s.z);
                cv.Blend(s.x, s.y, C(230, 230, 255), tw * 0.9f);
            }
        }

        static Color32 FlameColor(float f)
        {
            // f: 0 = base (hottest) .. 1 = tip
            if (f < 0.35f) return Color32.Lerp(C(255, 250, 200), Yellow, f / 0.35f);
            if (f < 0.7f) return Color32.Lerp(Yellow, Orange, (f - 0.35f) / 0.35f);
            return Color32.Lerp(Orange, Red, (f - 0.7f) / 0.3f);
        }

        public static void Flames(PixelCanvas cv, float t)
        {
            for (int x = BuildingX - 2; x < BuildingX + BuildingW + 2; x++)
            {
                float h = 6f + 12f * Mathf.PerlinNoise(x * 0.12f, t * 2.2f) + 5f * Mathf.PerlinNoise(x * 0.33f + 7f, t * 4.1f);
                int hi = Mathf.RoundToInt(h);
                for (int k = 0; k < hi; k++)
                {
                    float f = k / h;
                    cv.Blend(x, BuildingTop - 2 - k, FlameColor(f), 1f - f * 0.6f);
                }
            }
        }

        public static void WindowFires(PixelCanvas cv, float t, bool lowWindowInUse, bool classicJumpWindows = true)
        {
            for (int i = 0; i < Windows.Count; i++)
            {
                RectInt r = Windows[i];
                bool jump = classicJumpWindows && (r.Equals(TopJumpWindow) || (lowWindowInUse && r.Equals(LowJumpWindow)));
                cv.Rect(r.x, r.y, r.width, r.height, jump ? C(70, 30, 20) : C(40, 14, 12));
                for (int x = 0; x < r.width; x++)
                {
                    float n = Mathf.PerlinNoise((r.x + x) * 0.25f, t * 3f + i * 1.7f);
                    float h = (jump ? 0.35f : 0.45f + 0.5f * Mathf.PerlinNoise(i * 3.1f, t * 0.4f)) * r.height * (0.5f + n);
                    for (int k = 0; k < h && k < r.height; k++)
                    {
                        float f = k / Mathf.Max(1f, h);
                        cv.Blend(r.x + x, r.y + r.height - 1 - k, FlameColor(f), 0.95f - f * 0.4f);
                    }
                }
                // Glass glint and a frame cross.
                cv.Rect(r.x + r.width / 2, r.y, 1, r.height, C(60, 56, 60));
                cv.Blend(r.x + 1, r.y + 1, White, 0.4f);
            }
        }

        public static void Ambulance(PixelCanvas cv, float t, float doorFlash)
        {
            Color32 body = C(236, 236, 242), shade = C(190, 190, 205), stripe = C(210, 40, 40);
            int x = 270, y = 116;
            // Open rear door swung toward the street.
            cv.Rect(x - 7, y + 3, 7, 28, shade);
            cv.Rect(x - 6, y + 5, 5, 8, C(120, 170, 210));
            // Box and cab.
            cv.Rect(x, y, 32, 34, body);
            cv.Rect(x + 32, y + 10, 14, 24, body);
            cv.Rect(x + 34, y + 12, 9, 8, C(120, 170, 210));
            cv.Rect(x + 44, y + 26, 3, 4, Yellow);
            cv.Rect(x, y + 22, 46, 3, stripe);
            cv.Rect(x, y + 32, 47, 2, shade);
            // Six-armed medical star.
            Color32 blue = C(40, 90, 200);
            for (int arm = 0; arm < 3; arm++)
            {
                float ang = arm * Mathf.PI / 3f + Mathf.PI / 2f;
                for (float r = -7f; r <= 7f; r += 0.5f)
                {
                    int px = x + 16 + Mathf.RoundToInt(Mathf.Cos(ang) * r), py = y + 12 + Mathf.RoundToInt(Mathf.Sin(ang) * r);
                    cv.Rect(px - 1, py - 1, 3, 3, blue);
                }
            }
            cv.Rect(x + 16, y + 7, 1, 10, White);
            // Open doorway.
            Color32 inside = Color32.Lerp(C(40, 40, 50), C(255, 255, 210), doorFlash);
            cv.Rect(x, y + 4, 5, 28, inside);
            // Wheels.
            foreach (int wx in new[] { x + 10, x + 37 })
            {
                cv.Circle(wx, y + 35, 5, C(20, 20, 22));
                cv.Circle(wx, y + 35, 2, C(150, 150, 160));
            }
            // Light bar.
            bool phase = Mathf.Repeat(t * 3f, 1f) < 0.5f;
            Color32 a = phase ? C(255, 40, 40) : C(90, 20, 20), b = phase ? C(40, 70, 120) : C(60, 120, 255);
            cv.Rect(x + 8, y - 3, 7, 3, a);
            cv.Rect(x + 17, y - 3, 7, 3, b);
            cv.Circle(x + 11, y - 2, 6, phase ? C(255, 40, 40) : C(60, 120, 255), 0.18f);
            cv.Circle(x + 20, y - 2, 6, phase ? C(60, 120, 255) : C(255, 40, 40), 0.10f);
        }

        public static void Crew(PixelCanvas cv, float cx, float sag)
        {
            int c = Mathf.RoundToInt(cx);
            int top = Ground - 16;
            cv.Sprite(Firefighter, c - 25, top);
            cv.Sprite(Firefighter, c + 16, top, flipX: true);
            int dip = sag > 0f ? 2 : 0;
            for (int x = c - 16; x <= c + 16; x++)
            {
                float u = (x - c) / 16f;
                int y = NetY + Mathf.RoundToInt(dip * (1f - u * u));
                cv.Set(x, y, C(230, 230, 230));
                cv.Set(x, y + 1, ((x + (int)(sag * 60)) & 1) == 0 ? C(200, 40, 40) : C(240, 240, 240));
            }
            cv.Rect(c - 17, NetY, 1, 2, C(60, 60, 60));
            cv.Rect(c + 17, NetY, 1, 2, C(60, 60, 60));
        }
    }
}
