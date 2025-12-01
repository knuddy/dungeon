namespace dungeon.Data;

public readonly struct Edge(int a, int b)
{
    public readonly int A = a;
    public readonly int B = b;

    public bool Equals(Edge other)
    {
        return (A == other.A && B == other.B) || (A == other.B && B == other.A);
    }
}