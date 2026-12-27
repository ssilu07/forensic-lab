using UnityEngine;

namespace ForensicLab.UI
{
    /// <summary>
    /// Generates crisp procedural textures and 9-sliced gaming UI sprites at runtime
    /// (Luminol stain masks, fingerprint ridges, raised 3D tactile buttons, glassmorphic panels).
    /// </summary>
    public static class ProceduralUITextures
    {
        private static Sprite _raisedButtonSprite;
        private static Sprite _glassCyanPanelSprite;
        private static Sprite _glassAmberPanelSprite;
        private static Sprite _pillBadgeSprite;

        public static Sprite GetRaisedButtonSprite()
        {
            if (_raisedButtonSprite != null) return _raisedButtonSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float radius = 26f;
            float lipHeight = 7f;
            Vector2 halfSize = new Vector2(size * 0.5f - 4f, size * 0.5f - 4f);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedRectSDF(new Vector2(x + 0.5f, y + 0.5f) - center, halfSize, radius);
                    if (dist > 2.0f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Outer soft drop-shadow
                    if (dist > 0f)
                    {
                        float shadowAlpha = Mathf.Clamp01(1f - dist / 2.0f) * 0.42f;
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, shadowAlpha));
                        continue;
                    }

                    float v = (float)y / size; // 0 = bottom, 1 = top
                    float edgeDist = -dist; // distance inward from edge

                    // Base neutral white-to-light-gray vertical gradient so Image.color tints cleanly
                    float bodyShade = Mathf.Lerp(0.86f, 1.0f, Mathf.SmoothStep(0.12f, 0.92f, v));

                    // Thick 3D extruded bottom lip
                    if (y < 4f + lipHeight)
                    {
                        float lipFactor = Mathf.Clamp01((y - 4f) / lipHeight);
                        bodyShade = Mathf.Lerp(0.52f, 0.62f, lipFactor);
                    }
                    else if (y < 4f + lipHeight + 2.5f)
                    {
                        // Subtle bright crease right above the 3D bottom lip
                        bodyShade = 1.0f;
                    }
                    else if (v > 0.56f)
                    {
                        // Top glossy specular highlight band
                        float gloss = Mathf.SmoothStep(0.56f, 0.92f, v);
                        bodyShade = Mathf.Lerp(bodyShade, 1.18f, gloss * 0.55f);
                    }

                    // Crisp bright top rim & subtle inner border bevel
                    if (edgeDist < 2.2f && v > 0.30f)
                    {
                        bodyShade = Mathf.Max(bodyShade, 1.12f);
                    }

                    float c = Mathf.Clamp01(bodyShade);
                    float alpha = Mathf.Clamp01(-dist * 1.4f);
                    tex.SetPixel(x, y, new Color(c, c, c, alpha));
                }
            }

            tex.Apply();
            _raisedButtonSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                200f, // twice the detail, so corners and lip stay slim
                0,
                SpriteMeshType.FullRect,
                new Vector4(32f, 36f, 32f, 32f));
            return _raisedButtonSprite;
        }

        public static Sprite GetGlassPanelSprite(bool amberAccent = false)
        {
            if (!amberAccent && _glassCyanPanelSprite != null) return _glassCyanPanelSprite;
            if (amberAccent && _glassAmberPanelSprite != null) return _glassAmberPanelSprite;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float radius = 22f;
            Vector2 halfSize = new Vector2(size * 0.5f - 4f, size * 0.5f - 4f);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            Color glowTint = amberAccent ? new Color(1.0f, 0.82f, 0.25f, 1f) : new Color(0.20f, 0.95f, 1.0f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedRectSDF(new Vector2(x + 0.5f, y + 0.5f) - center, halfSize, radius);
                    if (dist > 3.5f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Soft outer glow/shadow
                    if (dist > 0f)
                    {
                        float glowA = Mathf.Clamp01(1f - dist / 3.5f) * 0.28f;
                        tex.SetPixel(x, y, new Color(glowTint.r, glowTint.g, glowTint.b, glowA));
                        continue;
                    }

                    float v = (float)y / size;
                    float edgeDist = -dist;

                    // Neutral white-tinted glass interior so Image.color controls dark glass fill
                    float glassVal = Mathf.Lerp(0.86f, 1.0f, v);
                    Color px = new Color(glassVal, glassVal, glassVal, 1f);

                    // Glowing inner border (2.5px crisp rim + 4px soft inner glow)
                    if (edgeDist < 2.2f)
                    {
                        px = Color.Lerp(px, glowTint, 0.72f);
                    }
                    else if (edgeDist < 6.0f)
                    {
                        float t = 1f - (edgeDist - 2.2f) / 3.8f;
                        px = Color.Lerp(px, glowTint, t * 0.22f);
                    }

                    px.a = Mathf.Clamp01(-dist * 1.4f);
                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            Sprite sp = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                200f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(28f, 28f, 28f, 28f));

            if (amberAccent) _glassAmberPanelSprite = sp;
            else _glassCyanPanelSprite = sp;
            return sp;
        }

        public static Sprite GetPillBadgeSprite()
        {
            if (_pillBadgeSprite != null) return _pillBadgeSprite;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float radius = 26f;
            Vector2 halfSize = new Vector2(size * 0.5f - 2f, size * 0.5f - 2f);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = RoundedRectSDF(new Vector2(x + 0.5f, y + 0.5f) - center, halfSize, radius);
                    if (dist > 1.5f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float v = (float)y / size;
                    float shade = Mathf.Lerp(0.84f, 1.0f, v);
                    float a = Mathf.Clamp01(1f - dist);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, a));
                }
            }

            tex.Apply();
            _pillBadgeSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(26f, 26f, 26f, 26f));
            return _pillBadgeSprite;
        }

        private static float RoundedRectSDF(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - radius;
        }

        public static Texture2D CreateBloodTrailMask(int width = 256, int height = 256)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color clear = new Color(0, 0, 0, 0);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float v = (float)y / height;

                    // Sinuous splatter + footprint-like blobs
                    float centerPath = 0.5f + 0.14f * Mathf.Sin(v * 9.0f);
                    float dist = Mathf.Abs(u - centerPath);
                    float drop1 = Vector2.Distance(new Vector2(u, v), new Vector2(0.38f, 0.28f));
                    float drop2 = Vector2.Distance(new Vector2(u, v), new Vector2(0.62f, 0.72f));
                    float drop3 = Vector2.Distance(new Vector2(u, v), new Vector2(0.45f, 0.52f));

                    float alpha = 0f;
                    if (dist < 0.08f) alpha = Mathf.Max(alpha, 1f - dist / 0.08f);
                    if (drop1 < 0.10f) alpha = Mathf.Max(alpha, 1f - drop1 / 0.10f);
                    if (drop2 < 0.09f) alpha = Mathf.Max(alpha, 1f - drop2 / 0.09f);
                    if (drop3 < 0.12f) alpha = Mathf.Max(alpha, 1f - drop3 / 0.12f);

                    tex.SetPixel(x, y, alpha > 0.05f ? new Color(1f, 1f, 1f, Mathf.Clamp01(alpha * 1.4f)) : clear);
                }
            }
            tex.Apply();
            return tex;
        }

        public static Texture2D CreateFingerprintTexture(int size = 256)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x / (float)size) * 2f - 1f;
                    float v = (y / (float)size) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u * 1.3f + v * v * 0.85f);
                    if (r > 0.88f)
                    {
                        tex.SetPixel(x, y, new Color(0, 0, 0, 0));
                        continue;
                    }

                    float angle = Mathf.Atan2(v, u);
                    float ridges = Mathf.Sin((r * 36f) + Mathf.Sin(angle * 2f) * 1.4f);
                    float alpha = ridges > 0.1f ? (1f - r) * 0.9f : 0.05f;
                    tex.SetPixel(x, y, new Color(0.85f, 0.92f, 1f, Mathf.Clamp01(alpha)));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
