using System;
using System.Collections.Generic;
using UnityEngine;

namespace FireRescue
{
    /// <summary>A CPU framebuffer (y grows downward) uploaded to a point-filtered texture each frame.</summary>
    public sealed class PixelCanvas
    {
        public readonly int W;
        public readonly int H;
        public readonly Color32[] Px;
        public readonly Texture2D Tex;

        public PixelCanvas(int w, int h)
        {
            W = w;
            H = h;
            Px = new Color32[w * h];
            Tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "FireRescueFrame"
            };
        }

        public int Idx(int x, int y) => (H - 1 - y) * W + x;

        public void Set(int x, int y, Color32 c)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
            Px[Idx(x, y)] = c;
        }

        public void Blend(int x, int y, Color32 c, float a)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H || a <= 0f) return;
            if (a >= 1f) { Px[Idx(x, y)] = c; return; }
            int i = Idx(x, y);
            Color32 d = Px[i];
            if (d.a == 255)
            {
                Px[i] = new Color32(
                    (byte)(d.r + (c.r - d.r) * a),
                    (byte)(d.g + (c.g - d.g) * a),
                    (byte)(d.b + (c.b - d.b) * a),
                    255);
                return;
            }
            // A see-through canvas (Modern mode's overlay): paint "over" what little is there.
            float da = d.a / 255f * (1f - a), oa = a + da;
            Px[i] = new Color32(
                (byte)((c.r * a + d.r * da) / oa),
                (byte)((c.g * a + d.g * da) / oa),
                (byte)((c.b * a + d.b * da) / oa),
                (byte)(oa * 255f));
        }

        public void Clear() => Array.Clear(Px, 0, Px.Length);

        public void Add(int x, int y, int r, int g, int b)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
            int i = Idx(x, y);
            Color32 d = Px[i];
            Px[i] = new Color32((byte)Mathf.Min(255, d.r + r), (byte)Mathf.Min(255, d.g + g), (byte)Mathf.Min(255, d.b + b), 255);
        }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            int x0 = Mathf.Max(0, x), y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(W, x + w), y1 = Mathf.Min(H, y + h);
            for (int yy = y0; yy < y1; yy++)
            {
                int row = (H - 1 - yy) * W;
                for (int xx = x0; xx < x1; xx++) Px[row + xx] = c;
            }
        }

        public void RectBlend(int x, int y, int w, int h, Color32 c, float a)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    Blend(xx, yy, c, a);
        }

        public void Circle(int cx, int cy, int r, Color32 c, float a = 1f)
        {
            int r2 = r * r + r;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= r2) Blend(cx + dx, cy + dy, c, a);
        }

        public void CopyFrom(Color32[] src) => Array.Copy(src, Px, Px.Length);

        public void Upload()
        {
            Tex.SetPixels32(Px);
            Tex.Apply(false);
        }

        public void Sprite(PixelSprite s, int x, int y, bool flipX = false, float alpha = 1f)
        {
            for (int sy = 0; sy < s.H; sy++)
                for (int sx = 0; sx < s.W; sx++)
                {
                    Color32 c = s.Px[sy * s.W + (flipX ? s.W - 1 - sx : sx)];
                    if (c.a == 0) continue;
                    Blend(x + sx, y + sy, c, alpha);
                }
        }

        public void SpriteCentered(PixelSprite s, float cx, float cy, bool flipX = false, float alpha = 1f)
            => Sprite(s, Mathf.RoundToInt(cx - s.W / 2f), Mathf.RoundToInt(cy - s.H / 2f), flipX, alpha);

        /// <summary>
        /// Draws a sprite centred on (cx, cy), turned by angle (radians, clockwise on screen) and then squashed or
        /// stretched along the screen axes by sx and sy, by mapping each screen pixel back into the sprite.
        /// </summary>
        public void SpriteXform(PixelSprite s, float cx, float cy, float angle, float sx = 1f, float sy = 1f, float alpha = 1f)
        {
            float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
            float hw = s.W / 2f, hh = s.H / 2f;
            int r = Mathf.CeilToInt(Mathf.Sqrt(hw * hw + hh * hh) * Mathf.Max(sx, sy)) + 1;
            int icx = Mathf.RoundToInt(cx), icy = Mathf.RoundToInt(cy);
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    float ox = (icx + dx + 0.5f - cx) / sx, oy = (icy + dy + 0.5f - cy) / sy;
                    float u = ox * ca + oy * sa + hw, v = -ox * sa + oy * ca + hh;
                    int iu = Mathf.FloorToInt(u), iv = Mathf.FloorToInt(v);
                    if ((uint)iu >= (uint)s.W || (uint)iv >= (uint)s.H) continue;
                    Color32 c = s.Px[iv * s.W + iu];
                    if (c.a == 0) continue;
                    Blend(icx + dx, icy + dy, c, alpha);
                }
        }

        public int TextWidth(string text, int scale = 1) => text.Length * 6 * scale - scale;

        public void Text(string text, int x, int y, Color32 c, int scale = 1, bool shadow = true, float alpha = 1f)
        {
            if (shadow) TextRaw(text, x + scale, y + scale, new Color32(0, 0, 0, 255), scale, alpha * 0.8f);
            TextRaw(text, x, y, c, scale, alpha);
        }

        public void TextCentered(string text, int cx, int y, Color32 c, int scale = 1, bool shadow = true, float alpha = 1f)
            => Text(text, cx - TextWidth(text, scale) / 2, y, c, scale, shadow, alpha);

        void TextRaw(string text, int x, int y, Color32 c, int scale, float alpha)
        {
            int pen = x;
            foreach (char ch in text.ToUpperInvariant())
            {
                bool[] g = PixelFont.Glyph(ch);
                if (g != null)
                {
                    for (int gy = 0; gy < 7; gy++)
                        for (int gx = 0; gx < 5; gx++)
                            if (g[gy * 5 + gx])
                                for (int a = 0; a < scale; a++)
                                    for (int b = 0; b < scale; b++)
                                        Blend(pen + gx * scale + a, y + gy * scale + b, c, alpha);
                }
                pen += 6 * scale;
            }
        }
    }

    /// <summary>A small bitmap built from rows of palette characters; '.' is transparent.</summary>
    public sealed class PixelSprite
    {
        public readonly int W;
        public readonly int H;
        public readonly Color32[] Px;

        public PixelSprite(int w, int h, Color32[] px)
        {
            W = w;
            H = h;
            Px = px;
        }

        public static PixelSprite FromRows(string[] rows, Dictionary<char, Color32> palette)
        {
            int w = 0;
            foreach (string r in rows) w = Mathf.Max(w, r.Length);
            int h = rows.Length;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (palette.TryGetValue(rows[y][x], out Color32 c))
                        px[y * w + x] = c;
            return new PixelSprite(w, h, px);
        }

        /// <summary>Rotated a quarter turn clockwise.</summary>
        public PixelSprite RotateCW()
        {
            var px = new Color32[W * H];
            int nw = H, nh = W;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    px[x * nw + (nw - 1 - y)] = Px[y * W + x];
            return new PixelSprite(nw, nh, px);
        }
    }

    public static class PixelFont
    {
        static readonly Dictionary<char, bool[]> Glyphs = new Dictionary<char, bool[]>();

        static PixelFont()
        {
            Def('A', ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#");
            Def('B', "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####.");
            Def('C', ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###.");
            Def('D', "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####.");
            Def('E', "#####", "#....", "#....", "####.", "#....", "#....", "#####");
            Def('F', "#####", "#....", "#....", "####.", "#....", "#....", "#....");
            Def('G', ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####");
            Def('H', "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#");
            Def('I', ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###.");
            Def('J', "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##..");
            Def('K', "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#");
            Def('L', "#....", "#....", "#....", "#....", "#....", "#....", "#####");
            Def('M', "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#");
            Def('N', "#...#", "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#");
            Def('O', ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.");
            Def('P', "####.", "#...#", "#...#", "####.", "#....", "#....", "#....");
            Def('Q', ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#");
            Def('R', "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#");
            Def('S', ".####", "#....", "#....", ".###.", "....#", "....#", "####.");
            Def('T', "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#..");
            Def('U', "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###.");
            Def('V', "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#..");
            Def('W', "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#.");
            Def('X', "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#");
            Def('Y', "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#..");
            Def('Z', "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####");
            Def('0', ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###.");
            Def('1', "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###.");
            Def('2', ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####");
            Def('3', "####.", "....#", "....#", ".###.", "....#", "....#", "####.");
            Def('4', "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#.");
            Def('5', "#####", "#....", "####.", "....#", "....#", "#...#", ".###.");
            Def('6', ".###.", "#....", "#....", "####.", "#...#", "#...#", ".###.");
            Def('7', "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#...");
            Def('8', ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###.");
            Def('9', ".###.", "#...#", "#...#", ".####", "....#", "....#", ".###.");
            Def(':', ".....", "..#..", "..#..", ".....", "..#..", "..#..", ".....");
            Def('!', "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#..");
            Def('-', ".....", ".....", ".....", ".###.", ".....", ".....", ".....");
            Def('.', ".....", ".....", ".....", ".....", ".....", ".##..", ".##..");
            Def(',', ".....", ".....", ".....", ".....", ".##..", "..#..", ".#...");
            Def('/', "....#", "....#", "...#.", "..#..", ".#...", "#....", "#....");
            Def('?', ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#..");
            Def('\'', "..#..", "..#..", ".#...", ".....", ".....", ".....", ".....");
            Def('+', ".....", "..#..", "..#..", "#####", "..#..", "..#..", ".....");
            Def('<', "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#.");
            Def('>', ".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#...");
        }

        static void Def(char c, params string[] rows)
        {
            var g = new bool[35];
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 5; x++)
                    g[y * 5 + x] = rows[y][x] == '#';
            Glyphs[c] = g;
        }

        public static bool[] Glyph(char c) => Glyphs.TryGetValue(c, out bool[] g) ? g : null;
    }
}
