using System.Collections.Generic;
using UnityEngine;

namespace ForensicLab.UI
{
    public enum UIIcon
    {
        Back, Flashlight, UV, Spray, Camera, Laser, Bag, Book, SoundOn, SoundOff, Lock, Play, Star, Check,
        Scene, Lab, Suspect, Board, Hint, Reset, Strip, Flame, Dna, Drop, Clock, Fingerprint
    }

    /// <summary>Fonts and icons shared by every screen. The icons are drawn in code, so they need no image files.</summary>
    public static class UITheme
    {
        private static Font _regular, _medium, _bold;

        public static Font Regular => LoadFont(ref _regular, "Regular");
        public static Font Medium => LoadFont(ref _medium, "Medium");
        public static Font Bold => LoadFont(ref _bold, "Bold");

        private static Font LoadFont(ref Font cache, string weight)
        {
            if (cache == null) cache = Resources.Load<Font>("Fonts/RobotoCondensed-" + weight);
            if (cache == null) cache = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return cache;
        }

        /// <summary>Photo of the case's main room, made by the editor menu ForensicLab/Bake Case Card Art. Null if there is none.</summary>
        public static Texture2D CaseArt(string caseId) => Resources.Load<Texture2D>("CaseArt/" + caseId);

        private static Sprite _fadeUp;

        /// <summary>Opaque at the bottom, clear at the top.</summary>
        public static Sprite FadeUp
        {
            get
            {
                if (_fadeUp != null) return _fadeUp;
                var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++) tex.SetPixel(0, y, new Color(1f, 1f, 1f, Mathf.Pow(1f - y / 63f, 1.4f)));
                tex.Apply();
                return _fadeUp = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f));
            }
        }

        // ---------------------------------------------------------------- icons

        private static readonly Dictionary<UIIcon, Sprite> Icons = new Dictionary<UIIcon, Sprite>();

        public static Sprite Icon(UIIcon icon)
        {
            if (Icons.TryGetValue(icon, out var sprite) && sprite != null) return sprite;
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    float a = Mathf.Clamp01(0.5f - Distance(icon, p) * size * 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(pixels);
            tex.Apply();
            return Icons[icon] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        // Signed distances in a square from -1 to 1. Negative is inside the shape.
        private static Vector2 V(float x, float y) => new Vector2(x, y);
        private static float Dot(Vector2 p, float x, float y, float r) => (p - V(x, y)).magnitude - r;
        private static float Ring(Vector2 p, float x, float y, float r, float w) => Mathf.Abs((p - V(x, y)).magnitude - r) - w;
        private static float Line(Vector2 p, float ax, float ay, float bx, float by, float r)
        {
            Vector2 a = V(ax, ay), ab = V(bx, by) - a;
            return (p - a - ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)).magnitude - r;
        }
        private static float Box(Vector2 p, float x, float y, float hx, float hy, float round)
        {
            var q = V(Mathf.Abs(p.x - x) - hx + round, Mathf.Abs(p.y - y) - hy + round);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + V(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - round;
        }
        private static float Poly(Vector2 p, params float[] xy)
        {
            int n = xy.Length / 2;
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ax = xy[i * 2], ay = xy[i * 2 + 1], bx = xy[j * 2], by = xy[j * 2 + 1];
                d = Mathf.Min(d, Line(p, ax, ay, bx, by, 0f));
                if ((ay > p.y) != (by > p.y) && p.x < (bx - ax) * (p.y - ay) / (by - ay) + ax) inside = !inside;
            }
            return inside ? -d : d;
        }
        private static float Any(params float[] d) => Mathf.Min(d);
        private static float Cut(float d, params float[] holes) => Mathf.Max(d, -Mathf.Min(holes));

        private static float Distance(UIIcon icon, Vector2 p)
        {
            switch (icon)
            {
                case UIIcon.Back:
                    return Any(Line(p, -.6f, 0, .65f, 0, .12f), Line(p, -.6f, 0, -.08f, .52f, .12f), Line(p, -.6f, 0, -.08f, -.52f, .12f));
                case UIIcon.Flashlight:
                {
                    const float c = 0.7071f;
                    var q = V(p.x * c + p.y * c, -p.x * c + p.y * c) + V(.08f, 0);
                    return Any(Box(q, -.42f, 0, .44f, .18f, .06f), Poly(q, .06f, .18f, .36f, .38f, .36f, -.38f, .06f, -.18f),
                        Line(q, .56f, 0, .86f, 0, .055f), Line(q, .54f, .28f, .78f, .44f, .055f), Line(q, .54f, -.28f, .78f, -.44f, .055f));
                }
                case UIIcon.UV:
                {
                    float d = Box(p, 0, 0, .7f, .2f, .16f);
                    for (int i = -1; i <= 1; i++)
                        d = Any(d, Line(p, i * .42f, .42f, i * .58f, .72f, .06f), Line(p, i * .42f, -.42f, i * .58f, -.72f, .06f));
                    return d;
                }
                case UIIcon.Spray:
                    return Any(Box(p, .15f, -.32f, .36f, .5f, .12f), Box(p, .15f, .28f, .13f, .16f, .02f), Box(p, .08f, .54f, .32f, .14f, .05f),
                        Dot(p, -.46f, .54f, .075f), Dot(p, -.7f, .74f, .065f), Dot(p, -.72f, .5f, .065f), Dot(p, -.7f, .26f, .065f));
                case UIIcon.Camera:
                    return Any(Cut(Any(Box(p, 0, -.1f, .8f, .52f, .14f), Box(p, 0, .42f, .28f, .16f, .06f)), Dot(p, 0, -.1f, .36f)), Dot(p, 0, -.1f, .22f));
                case UIIcon.Laser:
                    return Any(Dot(p, -.62f, -.5f, .2f), Line(p, -.62f, -.5f, .34f, .26f, .06f), Ring(p, .46f, .36f, .3f, .07f), Dot(p, .46f, .36f, .1f));
                case UIIcon.Bag:
                    return Any(Cut(Box(p, 0, -.18f, .58f, .58f, .1f), Line(p, -.26f, .12f, .26f, .12f, .05f), Line(p, -.26f, -.14f, .26f, -.14f, .05f)),
                        Mathf.Max(Ring(p, 0, .4f, .27f, .07f), .3f - p.y));
                case UIIcon.Book:
                    return Cut(Box(p, 0, 0, .58f, .74f, .1f), Line(p, -.34f, -.9f, -.34f, .9f, .035f), Line(p, -.08f, .34f, .34f, .34f, .055f), Line(p, -.08f, .08f, .34f, .08f, .055f));
                case UIIcon.SoundOn:
                case UIIcon.SoundOff:
                {
                    float speaker = Poly(p, -.8f, -.22f, -.8f, .22f, -.5f, .22f, -.1f, .58f, -.1f, -.58f, -.5f, -.22f);
                    return icon == UIIcon.SoundOff
                        ? Any(speaker, Line(p, .22f, .26f, .74f, -.26f, .08f), Line(p, .22f, -.26f, .74f, .26f, .08f))
                        : Any(speaker, Mathf.Max(Any(Ring(p, -.1f, 0, .4f, .07f), Ring(p, -.1f, 0, .74f, .07f)), Mathf.Abs(p.y) * .9f - p.x));
                }
                case UIIcon.Lock:
                    return Any(Cut(Box(p, 0, -.26f, .56f, .46f, .12f), Dot(p, 0, -.18f, .12f), Line(p, 0, -.18f, 0, -.42f, .055f)),
                        Mathf.Max(Ring(p, 0, .3f, .33f, .09f), .1f - p.y));
                case UIIcon.Play:
                    return Poly(p, -.42f, -.66f, -.42f, .66f, .68f, 0) - .05f;
                case UIIcon.Star:
                {
                    var xy = new float[20];
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.PI * (0.5f + i / 5f), r = i % 2 == 0 ? .82f : .36f;
                        xy[i * 2] = Mathf.Cos(a) * r;
                        xy[i * 2 + 1] = Mathf.Sin(a) * r;
                    }
                    return Poly(p, xy) - .04f;
                }
                case UIIcon.Check:
                    return Any(Line(p, -.6f, -.02f, -.18f, -.44f, .13f), Line(p, -.18f, -.44f, .62f, .46f, .13f));
                case UIIcon.Scene:
                    return Any(Ring(p, -.16f, .16f, .46f, .1f), Line(p, .24f, -.24f, .68f, -.68f, .14f));
                case UIIcon.Lab:
                    return Any(Cut(Poly(p, -.18f, .66f, .18f, .66f, .18f, .16f, .6f, -.62f, -.6f, -.62f, -.18f, .16f) - .08f, Dot(p, -.14f, -.38f, .11f), Dot(p, .17f, -.16f, .08f)),
                        Box(p, 0, .76f, .34f, .09f, .05f));
                case UIIcon.Suspect:
                    return Any(Dot(p, 0, .36f, .34f), Mathf.Max(Dot(p, 0, -.78f, .68f), -.72f - p.y));
                case UIIcon.Board:
                    return Any(Dot(p, -.54f, .46f, .24f), Dot(p, .54f, .46f, .24f), Dot(p, 0, -.5f, .26f),
                        Line(p, -.54f, .46f, .54f, .46f, .06f), Line(p, -.54f, .46f, 0, -.5f, .06f), Line(p, .54f, .46f, 0, -.5f, .06f));
                case UIIcon.Hint:
                    return Any(Dot(p, 0, .24f, .48f), Box(p, 0, -.32f, .22f, .16f, .04f), Line(p, -.17f, -.62f, .17f, -.62f, .07f));
                case UIIcon.Reset:
                    return Any(Mathf.Max(Ring(p, 0, 0, .56f, .1f), -Box(p, .5f, .36f, .36f, .32f, 0)), Poly(p, .16f, .78f, .16f, .26f, .62f, .5f));
                case UIIcon.Strip:
                    return Cut(Box(p, 0, 0, .4f, .8f, .08f), Line(p, -.18f, .44f, .18f, .44f, .07f), Line(p, -.18f, .1f, .18f, .1f, .07f), Line(p, -.18f, -.46f, .18f, -.46f, .07f));
                case UIIcon.Drop:
                    return Any(Dot(p, 0, -.24f, .5f), Poly(p, 0, .84f, -.45f, -.02f, .45f, -.02f));
                case UIIcon.Flame:
                    return Cut(Any(Dot(p, 0, -.24f, .54f), Poly(p, .1f, .88f, -.53f, -.14f, .5f, -.02f)), Dot(p, 0, -.42f, .2f), Poly(p, 0, .06f, -.18f, -.34f, .18f, -.34f));
                case UIIcon.Dna:
                {
                    float d = float.MaxValue;
                    for (int i = 0; i < 16; i++)
                    {
                        float y0 = -.8f + i * .1f, y1 = y0 + .1f;
                        float x0 = Mathf.Sin(y0 * 3.9f) * .42f, x1 = Mathf.Sin(y1 * 3.9f) * .42f;
                        d = Any(d, Line(p, x0, y0, x1, y1, .09f), Line(p, -x0, y0, -x1, y1, .09f));
                        if (i % 4 == 0 && i > 0) d = Any(d, Line(p, x0 * .9f, y0, -x0 * .9f, y0, .05f));
                    }
                    return d;
                }
                case UIIcon.Clock:
                    return Any(Ring(p, 0, 0, .68f, .1f), Line(p, 0, 0, 0, .38f, .08f), Line(p, 0, 0, .28f, -.14f, .08f));
                case UIIcon.Fingerprint:
                {
                    float d = Line(p, 0, .06f, 0, -.5f, .06f);
                    for (int i = 1; i <= 3; i++)
                    {
                        float r = i * .22f, foot = -.62f + i * .06f;
                        d = Any(d, Mathf.Max(Ring(p, 0, .06f, r, .06f), .06f - p.y), Line(p, -r, .06f, -r, foot, .06f), Line(p, r, .06f, r, foot, .06f));
                    }
                    return d;
                }
            }
            return 1f;
        }
    }
}
