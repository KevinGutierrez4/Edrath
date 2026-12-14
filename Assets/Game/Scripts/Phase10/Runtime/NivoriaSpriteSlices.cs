using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Nivoria
{
    // Generated sheets have uneven row spacing. Slice connected silhouettes, not guessed cells.
    // Source PNGs remain unchanged; all measurements use the imported runtime resolution.
    public static class NivoriaSpriteSlices
    {
        sealed class Sheet
        {
            public Texture2D Texture,Mask;
            public Color32[] Pixels;
            public RectInt[] Bodies;
            public float[] Heights;
            public int[] Labels, Ids;
        }
        static readonly Dictionary<string, Sheet> sheets = new Dictionary<string, Sheet>();
        static readonly Dictionary<string, Sprite[]> frames = new Dictionary<string, Sprite[]>();

        public static RectInt[] Measure(Color32[] pixels, int width, int height, int rows)=>Measure(pixels,width,height,rows,out _,out _);
        static RectInt[] Measure(Color32[] pixels, int width, int height, int rows,out int[] labels,out int[] ids)
        {
            if (pixels == null || pixels.Length != width * height || width <= 0 || height <= 0 || rows <= 0)
                throw new ArgumentException("Invalid silhouette atlas");
            var visited = new bool[pixels.Length];
            var map=new int[pixels.Length];int component=0;var bodyIds=new Dictionary<RectInt,int>();
            var queue = new int[pixels.Length];
            var bodies = new List<RectInt>();
            for (int start = 0; start < pixels.Length; start++)
            {
                if (visited[start] || pixels[start].a < 128) continue;
                int head = 0, tail = 1, left = width, bottom = height, right = 0, top = 0;
                queue[0] = start; visited[start] = true;component++;
                while (head < tail)
                {
                    int index = queue[head++], x = index % width, y = index / width;map[index]=component;
                    left = Math.Min(left, x); right = Math.Max(right, x);
                    bottom = Math.Min(bottom, y); top = Math.Max(top, y);
                    if (x > 0) Enqueue(index - 1);
                    if (x + 1 < width) Enqueue(index + 1);
                    if (y > 0) Enqueue(index - width);
                    if (y + 1 < height) Enqueue(index + width);
                }
                // Ignore isolated snow motes and almost-transparent matte residue.
                if (tail >= 300){var box=new RectInt(left,bottom,right-left+1,top-bottom+1);bodies.Add(box);bodyIds.Add(box,component);}
                void Enqueue(int index)
                {
                    if (visited[index] || pixels[index].a < 128) return;
                    visited[index] = true; queue[tail++] = index;
                }
            }
            if (bodies.Count != rows * 8)
                throw new InvalidOperationException($"Expected {rows * 8} separate silhouettes, found {bodies.Count}");
            // Top-down row order, then left-right views. No nominal grid boundary can cut a body.
            bodies.Sort((a, b) => b.yMax.CompareTo(a.yMax));
            for (int row = 0; row < rows; row++)
                bodies.Sort(row * 8, 8, Comparer<RectInt>.Create((a, b) => a.xMin.CompareTo(b.xMin)));
            labels=map;ids=new int[bodies.Count];for(int i=0;i<ids.Length;i++)ids[i]=bodyIds[bodies[i]];return bodies.ToArray();
        }

        public static Sprite Frame(string atlas, int rows, int row, int direction, float height, int referenceRow = -1)
        {
            if (row < 0 || row >= rows || height <= 0) throw new ArgumentOutOfRangeException(nameof(row));
            string key = atlas + ":" + rows + ":" + row + ":" + height + ":" + referenceRow;
            if (!frames.TryGetValue(key, out var views))
            {
                if (!sheets.TryGetValue(atlas, out var sheet))
                {
                    var texture = Resources.Load<Texture2D>("Nivoria/" + atlas);
                    if (texture == null) throw new InvalidOperationException("Nivoria atlas missing: " + atlas);
                    var sourcePixels = texture.GetPixels32();
                    var boxes=Measure(sourcePixels,texture.width,texture.height,rows,out var labels,out var ids);
                    sheet = new Sheet { Texture = texture, Mask=NivoriaSilhouetteMask.Build(labels,texture.width),Pixels = sourcePixels, Bodies = boxes, Labels=labels,Ids=ids,Heights = new float[rows] };
                    for (int r = 0; r < rows; r++)
                    {
                        var heights = new int[8];
                        for (int d = 0; d < 8; d++) heights[d] = sheet.Bodies[r * 8 + d].height;
                        Array.Sort(heights); sheet.Heights[r] = (heights[3] + heights[4]) * .5f;
                    }
                    sheets.Add(atlas, sheet);
                }
                views = new Sprite[8];
                float ppu = sheet.Heights[referenceRow < 0 ? row : referenceRow] / height;
                for (int d = 0; d < 8; d++)
                {
                    var ink = sheet.Bodies[row * 8 + d];
                    int left = Math.Max(0, ink.xMin - 1), bottom = Math.Max(0, ink.yMin - 1);
                    var rect = new Rect(left, bottom, Math.Min(sheet.Texture.width, ink.xMax + 1) - left,
                        Math.Min(sheet.Texture.height, ink.yMax + 1) - bottom);
                    // Anchor at the lower body's centre, not the midpoint of an extended weapon.
                    var pixels = sheet.Pixels; long sum = 0; int count = 0;
                    for (int y = ink.yMin; y < ink.yMin + Math.Max(2, ink.height / 8); y++)
                        for (int x = ink.xMin; x < ink.xMax; x++)
                            if (pixels[y * sheet.Texture.width + x].a >= 128) { sum += x; count++; }
                    float centre = count > 0 ? sum / (float)count + .5f : ink.center.x;
                    views[d] = Sprite.Create(sheet.Texture, rect, new Vector2((centre - left) / rect.width,
                        (ink.yMin - bottom) / rect.height), ppu, 0, SpriteMeshType.FullRect);
                    NivoriaSilhouetteMask.Register(views[d],sheet.Mask,sheet.Labels,sheet.Texture.width,sheet.Ids[row*8+d]);
                    views[d].name = atlas + "_" + row + "_" + d;
                }
                frames.Add(key, views);
            }
            return views[(direction % 8 + 8) % 8];
        }
    }
}
