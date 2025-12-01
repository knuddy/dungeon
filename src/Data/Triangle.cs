using System;

namespace dungeon.Data;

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
