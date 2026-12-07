using UnityEngine;

namespace Fenerci
{
    /// <summary>Çizim sırası katmanları (büyük olan üstte).</summary>
    public static class Layer
    {
        public const int Sky = -200, Far = -150, Fog = -140, Mid = -120;
        public const int Tiles = 0, Props = 5, Enemies = 10, Player = 20, Slash = 25, Particles = 30;
        public const int Dark = 50, Glow = 55, Motes = 56, Vignette = 60, Fade = 70;
    }

    public static class Gfx
    {
        public static SpriteRenderer Spr(Transform parent, Sprite sprite, Color color, int order, string name = "spr")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Oyun pikseli cinsinden dikdörtgen (sol üst köşe + boyut).</summary>
        public static SpriteRenderer Rect(Transform parent, float x, float y, float w, float h, Color color, int order, string name = "rect")
        {
            var sr = Spr(parent, Art.PixelTL, color, order, name);
            sr.transform.localPosition = Body.ToWorld(x, y);
            sr.transform.localScale = new Vector3(w, h, 1f);
            return sr;
        }

        public static SpriteRenderer GlowAt(Transform parent, float x, float y, float radius, Color color, string name = "glow")
        {
            var sr = Spr(parent, Art.Glow, color, Layer.Glow, name);
            sr.transform.localPosition = Body.ToWorld(x, y);
            sr.transform.localScale = new Vector3(radius, radius, 1f);
            return sr;
        }

        public static Color A(Color c, float a) { c.a = a; return c; }
    }
}
