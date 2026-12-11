using UnityEngine;

public static class MapTextureGenerator
{
    public static Texture2D Generate(int size, MapGenerator map)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Color paper = new Color(0.86f, 0.80f, 0.65f);
        Color grid = new Color(0.7f, 0.65f, 0.5f, 0.3f);
        Color border = new Color(0.35f, 0.25f, 0.15f);
        Color port = new Color(0.55f, 0.15f, 0.1f);
        Color route = new Color(0.3f, 0.4f, 0.6f, 0.5f);

        var pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = paper;

        // Сетка каждые 32 пикселя
        for (int x = 0; x < size; x += 32)
            for (int y = 0; y < size; y++)
                pixels[y * size + x] = grid;
        for (int y = 0; y < size; y += 32)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = grid;

        float mapRadius = map.MapRadius;
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float scale = (size * 0.5f) / mapRadius;

        // Граница
        var borderPts = map.BorderPoints;
        if (borderPts != null)
        {
            for (int i = 0; i < borderPts.Count; i++)
            {
                Vector3 a = borderPts[i];
                Vector3 b = borderPts[(i + 1) % borderPts.Count];
                Vector2 pa = WorldToTex(a, center, scale);
                Vector2 pb = WorldToTex(b, center, scale);
                DrawLine(pixels, size, pa, pb, border, 2);
            }
        }

        // Порты
        foreach (var p in map.Ports)
        {
            Vector2 pp = WorldToTex(p, center, scale);
            DrawCircle(pixels, size, pp, 6, port);
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Vector2 WorldToTex(Vector3 world, Vector2 center, float scale)
    {
        return center + new Vector2(world.x, world.z) * scale;
    }

    private static void DrawLine(Color[] pixels, int size, Vector2 a, Vector2 b, Color c, int thickness)
    {
        int steps = Mathf.CeilToInt(Vector2.Distance(a, b));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
            for (int dx = -thickness; dx <= thickness; dx++)
                for (int dy = -thickness; dy <= thickness; dy++)
                {
                    int x = Mathf.RoundToInt(p.x) + dx;
                    int y = Mathf.RoundToInt(p.y) + dy;
                    if (x >= 0 && x < size && y >= 0 && y < size)
                        pixels[y * size + x] = c;
                }
        }
    }

    private static void DrawCircle(Color[] pixels, int size, Vector2 center, int radius, Color c)
    {
        for (int dx = -radius; dx <= radius; dx++)
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (dx * dx + dy * dy > radius * radius) continue;
                int x = Mathf.RoundToInt(center.x) + dx;
                int y = Mathf.RoundToInt(center.y) + dy;
                if (x >= 0 && x < size && y >= 0 && y < size)
                    pixels[y * size + x] = c;
            }
    }
}