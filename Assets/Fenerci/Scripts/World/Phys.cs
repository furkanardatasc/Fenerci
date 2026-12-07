using UnityEngine;

namespace Fenerci
{
    /// <summary>Oyun koordinatlarında dikdörtgen: piksel, y aşağı.</summary>
    public struct Box
    {
        public float x, y, w, h;
        public Box(float x, float y, float w, float h) { this.x = x; this.y = y; this.w = w; this.h = h; }
        public bool Overlaps(Box b) => x < b.x + b.w && x + w > b.x && y < b.y + b.h && y + h > b.y;
    }

    /// <summary>Fizik gövdesi. Konum sol üst köşe, oyun pikseli.</summary>
    public class Body
    {
        public float x, y, w, h, vx, vy;
        public float cx => x + w / 2f;
        public float cy => y + h / 2f;
        public Box Box => new Box(x, y, w, h);

        /// <summary>Oyun pikselinden Unity dünya konumuna (1 birim = 16 px, y yukarı).</summary>
        public static Vector3 ToWorld(float gx, float gy, float z = 0f) => new Vector3(gx / Art.PPU, -gy / Art.PPU, z);
    }

    /// <summary>
    /// Karo fiziği: eksen eksen AABB çözümü.
    /// '#' kaya, '%' kırılabilir kaya (katı), '=' tek yönlü platform, '~' çöken platform (tek yönlü),
    /// '^' diken, '.' boş.
    /// </summary>
    public static class Phys
    {
        public const int T = 16;
        public static Room Room;

        public static bool Solid(char c) => c == '#' || c == '%';
        public static bool OneWay(char c) => c == '=' || c == '~';
        public static bool Floor(char c) => Solid(c) || OneWay(c);

        public static char TileAt(int tx, int ty)
        {
            var r = Room;
            if (r == null || tx < 0 || ty < 0 || tx >= r.W || ty >= r.H) return '.';
            return r.G[ty][tx];
        }

        public struct MoveResult { public bool hx, ground, ceil; }

        public static MoveResult Move(Body b, float dt)
        {
            var res = new MoveResult();
            b.x += b.vx * dt;
            int y0 = Mathf.FloorToInt(b.y / T), y1 = Mathf.FloorToInt((b.y + b.h - 0.01f) / T);
            if (b.vx > 0)
            {
                int tx = Mathf.FloorToInt((b.x + b.w) / T);
                for (int ty = y0; ty <= y1; ty++) if (Solid(TileAt(tx, ty))) { b.x = tx * T - b.w; b.vx = 0; res.hx = true; break; }
            }
            else if (b.vx < 0)
            {
                int tx = Mathf.FloorToInt(b.x / T);
                for (int ty = y0; ty <= y1; ty++) if (Solid(TileAt(tx, ty))) { b.x = (tx + 1) * T; b.vx = 0; res.hx = true; break; }
            }

            float prevBottom = b.y + b.h;
            b.y += b.vy * dt;
            int x0 = Mathf.FloorToInt(b.x / T), x1 = Mathf.FloorToInt((b.x + b.w - 0.01f) / T);
            if (b.vy > 0)
            {
                int ty = Mathf.FloorToInt((b.y + b.h) / T);
                for (int tx = x0; tx <= x1; tx++)
                {
                    char c = TileAt(tx, ty);
                    if (Solid(c) || (OneWay(c) && prevBottom <= ty * T + 0.5f)) { b.y = ty * T - b.h; b.vy = 0; res.ground = true; break; }
                }
            }
            else if (b.vy < 0)
            {
                int ty = Mathf.FloorToInt(b.y / T);
                for (int tx = x0; tx <= x1; tx++) if (Solid(TileAt(tx, ty))) { b.y = (ty + 1) * T; b.vy = 0; res.ceil = true; break; }
            }
            return res;
        }

        public static bool HazardAt(Box box)
        {
            int x0 = Mathf.FloorToInt(box.x / T), x1 = Mathf.FloorToInt((box.x + box.w - 0.01f) / T);
            int y0 = Mathf.FloorToInt(box.y / T), y1 = Mathf.FloorToInt((box.y + box.h - 0.01f) / T);
            for (int ty = y0; ty <= y1; ty++)
                for (int tx = x0; tx <= x1; tx++)
                    if (TileAt(tx, ty) == '^' && box.Overlaps(new Box(tx * T + 2, ty * T + 6, T - 4, T - 6))) return true;
            return false;
        }
    }
}
