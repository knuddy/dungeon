using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace dungeon.Data;

public readonly struct Room(int uid, Vector2 center, SizeF dimensions)
{
    public int Uid { get; init; } = uid;
    public readonly Vector2 Center = center;
    public readonly SizeF Dimensions = dimensions;
}