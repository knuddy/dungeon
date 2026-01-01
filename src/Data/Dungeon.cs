using System.Collections.Generic;
using MonoGame.Extended;

namespace dungeon.Data;

public readonly struct Dungeon(RectangleF[] rooms, RectangleF[] corridors, List<Triangle> triangulation, Edge[] mst)
{
    public RectangleF[] Rooms { get; } = rooms;
    public RectangleF[] Corridors { get; } = corridors;

    public List<Triangle> Triangulation { get; } = triangulation;
    public Edge[] Mst { get; } = mst;
}