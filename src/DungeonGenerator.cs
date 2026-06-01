using System;
using System.Collections.Generic;
using System.Linq;
using dungeon.Data;
using dungeon.Util;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace dungeon;

public class DungeonGenerator(
    int roomCount = 100,
    int minRoomWidth = 20,
    int maxRoomWidth = 30,
    float roomWidthMeanThresholdMultiplier = 1.10f,
    int minRoomHeight = 20,
    int maxRoomHeight = 30,
    float roomHeightMeanThresholdMultiplier = 1.10f,
    int roomSpawnRadius = 5,
    bool squareRooms = false
)
{
    public const int MIN_OVERLAP_THRESHOLD = 5;

    private Random rng;

    public readonly int RoomSpawnRadius = roomSpawnRadius;

    public Dungeon Generate(int? seed = null)
    {
        if (seed != null)
        {
            rng = new Random(seed.Value);
        }

        RectangleF[] rectangles = generateRectangles();
        RectangleF[] separated = separateRectangles(rectangles);

        (List<RectangleF> rooms, List<RectangleF> remainder) = splitOffMainRooms(separated);

        List<Triangle> triangulation = DelaunayTriangulation.Triangulate(rooms.Select(room => room.Center).ToList());
        Edge[] mst = Mst.Construct(rooms.Select(room => room.Center).ToList(), triangulation);

        List<RectangleF> corridors = determineCorridors(remainder, rooms, mst);

        return new Dungeon(rooms.ToArray(), corridors.ToArray(), triangulation, mst);
    }

    private static List<RectangleF> determineCorridors(List<RectangleF> remainder, List<RectangleF> rooms, Edge[] mst)
    {
        var corridors = new List<RectangleF>();

        void ProcessOverlap(RectangleF overlap)
        {
            List<RectangleF> found = remainder.Where(rect => overlap.Intersects(rect)).ToList();
            foreach (RectangleF rect in found)
            {
                corridors.Add(rect);
                remainder.Remove(rect);
            }
        }

        foreach (Edge edge in mst)
        {
            RectangleF a = rooms[edge.A];
            RectangleF b = rooms[edge.B];

            // Horizontal Overlap (Vertical Corridor)
            if (Collisions.RangesOverlap(a.Left, a.Right, b.Left, b.Right))
            {
                (float overlapStart, float overlapEnd) = Collisions.CalculateRangeOverlap(a.Left, a.Right, b.Left, b.Right);
                float top = a.Y < b.Y ? a.Bottom : b.Bottom;
                float bottom = a.Y < b.Y ? b.Top : a.Top;

                ProcessOverlap(new RectangleF(
                    overlapStart,
                    top,
                    MathF.Abs(overlapEnd - overlapStart),
                    MathF.Abs(bottom - top)
                ));
            }
            // Vertical Overlap (Horizontal Corridor)
            else if (Collisions.RangesOverlap(a.Top, a.Bottom, b.Top, b.Bottom))
            {
                (float overlapStart, float overlapEnd) = Collisions.CalculateRangeOverlap(a.Top, a.Bottom, b.Top, b.Bottom);
                float left = a.X < b.X ? a.Right : b.Right;
                float right = a.X < b.X ? b.Left : a.Left;

                ProcessOverlap(new RectangleF(
                    left,
                    overlapStart,
                    MathF.Abs(right - left),
                    MathF.Abs(overlapEnd - overlapStart)
                ));
            }
            // No Overlap (L-Shaped Corridor)
            else
            {
                if (a.X < b.X)
                {
                    if (a.Y < b.Y)
                    {
                        ProcessOverlap(new RectangleF(a.Left, a.Bottom, a.Width, MathF.Abs(b.Bottom - a.Bottom)));
                    }
                    else
                    {
                        ProcessOverlap(new RectangleF(a.Left, b.Top, a.Width, MathF.Abs(b.Top - a.Top)));
                    }

                    ProcessOverlap(new RectangleF(a.Right, b.Top, MathF.Abs(b.Left - a.Right), b.Height));
                }
                else
                {
                    if (a.Y < b.Y)
                    {
                        ProcessOverlap(new RectangleF(a.Left, a.Bottom, a.Width, MathF.Abs(b.Bottom - a.Bottom)));
                    }
                    else
                    {
                        ProcessOverlap(new RectangleF(a.Left, b.Top, a.Width, MathF.Abs(b.Top - a.Top)));
                    }

                    ProcessOverlap(new RectangleF(b.Right, b.Top, MathF.Abs(a.Left - b.Right), b.Height));
                }
            }
        }


        return corridors;
    }

    private (List<RectangleF>, List<RectangleF>) splitOffMainRooms(RectangleF[] rectangles)
    {
        float acceptableWidth = rectangles.Sum(r => r.Width) / rectangles.Length * roomWidthMeanThresholdMultiplier;
        float acceptableHeight = rectangles.Sum(r => r.Height) / rectangles.Length * roomHeightMeanThresholdMultiplier;

        var rooms = new List<RectangleF>();
        var remaining = new List<RectangleF>();

        for (var i = 0; i < rectangles.Length; i++)
        {
            if (rectangles[i].Size.Width > acceptableWidth && rectangles[i].Size.Height > acceptableHeight)
            {
                rooms.Add(rectangles[i]);
            }
            else
            {
                remaining.Add(rectangles[i]);
            }
        }

        return (rooms, remaining);
    }

    private static RectangleF[] separateRectangles(RectangleF[] rectangles, int minSpacing = 0)
    {
        var separated = new RectangleF[rectangles.Length];
        rectangles.CopyTo(separated, 0);

        float rectPadding = minSpacing / 2f;

        // Increase bounds to ensure minSpacing
        for (var i = 0; i < separated.Length; i++)
        {
            separated[i].Inflate(rectPadding, rectPadding);
        }

        bool finished;

        const float STEP_SIZE = 0.05f;

        do
        {
            finished = true;

            for (var i = 0; i < separated.Length; i++)
            {
                RectangleF current = separated[i];
                Vector2 center = current.Center;
                Vector2 velocity = Vector2.Zero;

                for (var j = 0; j < separated.Length; j++)
                {
                    RectangleF other = separated[j];

                    if (i == j || !current.Intersects(other))
                    {
                        continue;
                    }

                    Vector2 difference = center - other.Center;
                    if (difference.LengthSquared() > 0)
                    {
                        velocity += Vector2.Normalize(difference);
                    }
                }

                if (velocity.LengthSquared() > 0)
                {
                    finished = false;
                    current.Position += Vector2.Normalize(velocity) * STEP_SIZE;
                    separated[i] = current;
                }
            }
        } while (!finished);

        // Remove added spacing
        for (var i = 0; i < separated.Length; i++)
        {
            separated[i].Inflate(-rectPadding, -rectPadding);
        }

        return separated;
    }

    private static RectangleF[] separate(RectangleF[] rectangles, int minSpacing = 0)
    {
        List<RectangleF> separated = rectangles.ToList();
        separated.ForEach(r => r.Inflate(minSpacing, minSpacing));
        var workList = new List<RectangleF>(separated.Count);

        // Fill worklist with most intersected -> least intersected 
        while (separated.Count != 0)
        {
            separated = separated.OrderByDescending(r => countIntersects(separated.IndexOf(r), separated)).ToList();
            workList.Add(separated[0]);
            separated.RemoveAt(0);
        }

        while (workList.Count > 0)
        {
            RectangleF current = workList[0];
            workList.RemoveAt(0);

            Vector2 geometryCenter = getGeometryCenter(separated);
            Vector2 center = current.Center;
            Vector2 movementVector = center - geometryCenter;

            if (movementVector.Length() < 0.01)
            {
                movementVector = Vector2.One;
            }

            float len = movementVector.Length();
            if (len > 0)
            {
                movementVector /= len;
            }


            var i = 1;
            while (countIntersects(current, separated) != 0)
            {
                // (int)Math.Pow(-1, i) alternates between -1 and 1
                int moveFactor = (int)Math.Pow(-1, i) * i * 1;
                current.Position = Vector2.Floor(movementVector * moveFactor - center / 2);
                i++;
            }

            separated.Add(current);
        }

        separated.ForEach(r => r.Inflate(-minSpacing, -minSpacing));
        return separated.ToArray();
    }

    private static Vector2 getGeometryCenter(List<RectangleF> rectangles)
    {
        if (rectangles.Count == 0) return Vector2.Zero;

        Vector2 total = Vector2.Zero;

        foreach (Vector2 center in rectangles.Select(rect => rect.Center))
        {
            total += center;
        }

        return total / rectangles.Count;
    }

    private static int countIntersects(RectangleF c, List<RectangleF> rectangles)
    {
        return rectangles.Count(r => c.Intersects(r));
    }

    private static int countIntersects(int i, List<RectangleF> rectangles)
    {
        return rectangles.Where((r, j) => i != j && rectangles[i].Intersects(r)).Count();
    }

    private RectangleF[] generateRectangles()
    {
        var rooms = new RectangleF[roomCount];
        var gaussianRng = new GaussianRandom(rng);
        for (var i = 0; i < roomCount; i++)
        {
            Vector2 roomLocation = getRandomPointInCircle();
            SizeF roomSize = getRoomSize(gaussianRng);
            rooms[i] = new RectangleF(roomLocation, roomSize);
        }

        return rooms;
    }

    private SizeF getRoomSize(GaussianRandom gaussianRng)
    {
        int roomWidth = gaussianRng.Next(minRoomWidth, maxRoomWidth);
        int roomHeight = squareRooms ? roomWidth : gaussianRng.Next(minRoomHeight, maxRoomHeight);
        var roomSize = new SizeF(roomWidth, roomHeight);
        return roomSize;
    }

    private Vector2 getRandomPointInCircle()
    {
        double a = rng.NextDouble() * 2 * Math.PI;
        double r = RoomSpawnRadius * Math.Sqrt(rng.NextDouble());
        return new Vector2((float)(r * Math.Cos(a)), (float)(r * Math.Sin(a)));
    }
}