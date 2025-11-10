using System;
using System.Collections.Generic;
using System.Linq;
using dungeon.Util;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace dungeon;

public class DungeonGenerator
{
    private Random rng;

    public readonly int RoomCount;
    public readonly int MinRoomSize;
    public readonly int MaxRoomSize;
    public readonly bool SquareRooms;
    public readonly int RoomSpawnRadius;

    public DungeonGenerator
    (
        int roomCount = 100,
        int minRoomSize = 20,
        int maxRoomSize = 30,
        bool squareRooms = false,
        int roomSpawnRadius = 5
    )
    {
        RoomCount = roomCount;
        MinRoomSize = minRoomSize;
        MaxRoomSize = maxRoomSize;
        SquareRooms = squareRooms;
        RoomSpawnRadius = roomSpawnRadius;
    }

    public Dungeon Generate(int? seed = null)
    {
        if (seed != null)
        {
            rng = new Random(seed.Value);
        }

        RectangleF[] rectangles = generateRectangles();
        RectangleF[] separated = separate(rectangles);

        var rooms = new Room[separated.Length];
        for (var i = 0; i < rooms.Length; i++)
        {
            rooms[i] = new Room(i, separated[i].Position, separated[i].Size);
        }

        return new Dungeon(rooms, []);
    }

    private static (Room[], RectangleF[]) splitMainRooms(RectangleF[] rectangles)
    {
        var rooms = new List<Room>();
        for (var i = 0; i < rectangles.Length; i++)
        {
            rooms.Add(new Room(i, rectangles[i].Position, rectangles[i].Size));
        }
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
        var rooms = new RectangleF[RoomCount];
        var gaussianRng = new GaussianRandom(rng, MinRoomSize, MaxRoomSize);
        for (var i = 0; i < RoomCount; i++)
        {
            Vector2 roomLocation = getRandomPointInCircle();
            SizeF roomSize = getRoomSize(gaussianRng);
            rooms[i] = new RectangleF(roomLocation, roomSize);
        }

        return rooms;
    }

    private SizeF getRoomSize(GaussianRandom gaussianRng)
    {
        int roomWidth = gaussianRng.Next();
        int roomHeight = SquareRooms ? roomWidth : gaussianRng.Next();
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