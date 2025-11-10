using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace dungeon;

public struct Room(int uid, Vector2 center, SizeF dimensions)
{
    public int Uid { get; init; } = uid;
    public Vector2 Center = center;
    public SizeF Dimensions = dimensions;
}