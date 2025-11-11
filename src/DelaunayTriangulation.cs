using System;
using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;

namespace dungeon;

public readonly struct Edge(int a, int b)
{
    public readonly int A = a;
    public readonly int B = b;

    public bool Equals(Edge other)
    {
        return (A == other.A && B == other.B) || (A == other.B && B == other.A);
    }
}

public readonly struct Triangle(int a, int b, int c)
{
    public readonly int A = a;
    public readonly int B = b;
    public readonly int C = c;

    public int this[int i]
    {
        get
        {
            return i switch
            {
                0 => A,
                1 => B,
                2 => C,
                _ => throw new ArgumentOutOfRangeException(nameof(i), i, null)
            };
        }
    }
}

public static class DelaunayTriangulation
{
    private static bool isPointInCircumcircleOfTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float ax = b.X - a.X;
        float ay = b.Y - a.Y;
        float bx = c.X - a.X;
        float by = c.Y - a.Y;
        float m = b.X * b.X - a.X * a.X + b.Y * b.Y - a.Y * a.Y;
        float u = c.X * c.X - a.X * a.X + c.Y * c.Y - a.Y * a.Y;
        float s = 1.0f / (2.0f * (ax * by - ay * bx));
        float cx = ((c.Y - a.Y) * m + (a.Y - b.Y) * u) * s;
        float cy = ((a.X - c.X) * m + (b.X - a.X) * u) * s;
        float dx = a.X - cx;
        float dy = a.Y - cy;
        float radius = dx * dx + dy * dy;
        float distance = (cx - p.X) * (cx - p.X) + (cy - p.Y) * (cy - p.Y);
        return (distance - radius) <= 0.00001f; // removed square root
    }

    public static List<Triangle> Triangulate(List<Vector2> pointList)
    {
        // pointList is a set of coordinates defining the points to be triangulated
        List<Triangle> triangulation = [];

        var minX = 1e9f;
        var minY = 1e9f;
        var maxX = 1e-9f;
        var maxY = 1e-9f;

        foreach (Vector2 p in pointList)
        {
            minX = MathF.Min(minX, p.X);
            maxX = MathF.Max(maxX, p.X);
            minY = MathF.Min(minY, p.Y);
            maxY = MathF.Max(maxY, p.Y);
        }
        
        float dMax = MathF.Max(maxX - minX, maxY - minY);
        float xMid = (minX + maxX) * 0.5f;
        float yMid = (minY + maxY) * 0.5f;
        var p1 = new Vector2(xMid - 20f * dMax, yMid - dMax);
        var p2 = new Vector2(xMid, yMid + 20f * dMax);
        var p3 = new Vector2(xMid + 20f * dMax, yMid - dMax);

        // Add super triangles points to the pointList
        pointList.Add(p1);
        pointList.Add(p2);
        pointList.Add(p3);

        int superTriA = pointList.Count - 3;
        int superTriB = pointList.Count - 2;
        int superTriC = pointList.Count - 1;
        
        // Add super triangle
        triangulation.Add(new Triangle(superTriA, superTriB, superTriC));
         
        for (var i = 0; i < pointList.Count; i++)
        {
            Vector2 point = pointList[i];
            
            List<Triangle> badTriangles = triangulation
                .Where(t => isPointInCircumcircleOfTriangle(point, pointList[t.A], pointList[t.B], pointList[t.C])).ToList();

            List<Edge> polygon = [];
            for (var j = 0; j < badTriangles.Count; j++)
            {
                // find the boundary of the polygonal hole
                Triangle t = badTriangles[j];
                for (var k = 0; k < 3; k++)
                {
                    Edge edge = new(t[k], t[(k + 1) % 3]);
                    List<Edge> current = [];

                    for (var m = 0; m < badTriangles.Count; m++)
                    {
                        if (m == j)
                        {
                            continue;
                        }

                        Triangle tr = badTriangles[m];
                        for (var q = 0; q < 3; q++)
                        {
                            current.Add(new Edge(tr[q], tr[(q + 1) % 3]));
                        }
                    }

                    bool contains = current.Any(currentItem => currentItem.Equals(edge));
                    if (!contains)
                    {
                        polygon.Add(edge);
                    }
                }
            }

            foreach (Triangle t in badTriangles)
            {
                // remove them from the data structure
                for (int m = triangulation.Count - 1; m > -1; m--)
                {
                    if (triangulation[m].A == t.A && triangulation[m].B == t.B && triangulation[m].C == t.C)
                    {
                        triangulation.RemoveAt(m);
                    }
                }
            }

            triangulation.AddRange(polygon.Select(edge => new Triangle(i, edge.A, edge.B)));
        }

        for (int i = triangulation.Count - 1; i > -1; i--)
        {
            Triangle t = triangulation[i];
            // Check if any vertex index is one of the super-triangle indices
            if (t.A == superTriA || t.A == superTriB || t.A == superTriC ||
                t.B == superTriA || t.B == superTriB || t.B == superTriC ||
                t.C == superTriA || t.C == superTriB || t.C == superTriC)
            {
                triangulation.RemoveAt(i);
            }
        }

        return triangulation;
    }
}