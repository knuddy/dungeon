using System.Collections.Generic;
using MonoGame.Extended;

namespace dungeon;

public class Dungeon(Room[] rooms, RectangleF[] corridors, List<Triangle> triangulation)
{
    public Room[] Rooms { get; } = rooms;
    public RectangleF[] Corridors { get; } = corridors;

    public List<Triangle> Triangulation { get; } = triangulation;
}