using System.Collections.Generic;
using MonoGame.Extended;

namespace dungeon.Data;

public readonly struct Dungeon(Room[] rooms, RectangleF[] corridors, List<Triangle> triangulation, Edge[] mst)
{
    public Room[] Rooms { get; } = rooms;
    public RectangleF[] Corridors { get; } = corridors;

    public List<Triangle> Triangulation { get; } = triangulation;
    public Edge[] Mst { get; } = mst;
}