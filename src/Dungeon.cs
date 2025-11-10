using System;
using MonoGame.Extended;

namespace dungeon;

public class Dungeon
{
    public Room[] Rooms { get; private set; }
    public RectangleF[] Corridors { get; private set; }

    public Dungeon(Room[] rooms, RectangleF[] corridors)
    {
        Rooms = rooms;
        Corridors = corridors;
    }
}