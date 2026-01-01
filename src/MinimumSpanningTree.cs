using System.Collections.Generic;
using dungeon.Data;
using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace dungeon;

public static class Mst
{
    public static Edge[] Construct(List<Vector2> nodeCenters, List<Triangle> tris)
    {
        int vertexCount = nodeCenters.Count;
        var graph = new float[vertexCount, vertexCount];

        foreach (Triangle tri in tris)
        {
            float distAb = Vector2.DistanceSquared(nodeCenters[tri.A], nodeCenters[tri.B]);
            graph[tri.A, tri.B] = distAb;
            graph[tri.B, tri.A] = distAb;

            float distBc = Vector2.DistanceSquared(nodeCenters[tri.B], nodeCenters[tri.C]);
            graph[tri.B, tri.C] = distBc;
            graph[tri.C, tri.B] = distBc;

            float distCa = Vector2.DistanceSquared(nodeCenters[tri.C], nodeCenters[tri.A]);
            graph[tri.C, tri.A] = distCa;
            graph[tri.A, tri.C] = distCa;
        }

        var mstIndices = new int[vertexCount];
        var key = new float[vertexCount];
        var mstSet = new bool[vertexCount];

        for (var i = 0; i < vertexCount; i++)
        {
            key[i] = int.MaxValue;
            mstSet[i] = false;
        }

        key[0] = 0;
        mstIndices[0] = -1;

        for (var count = 0; count < vertexCount - 1; count++)
        {
            int u = minKey(key, mstSet);
            mstSet[u] = true;

            for (var v = 0; v < vertexCount; v++)
            {
                if (!mstSet[v] && graph[u, v] != 0 && graph[u, v] < key[v])
                {
                    mstIndices[v] = u;
                    key[v] = graph[u, v];
                }
            }
        }

        var mst = new Edge[vertexCount - 1];
        for (var i = 1; i < mstIndices.Length; i++)
        {
            mst[i - 1] = new Edge(mstIndices[i], i);
        }

        return mst;
    }

    private static int minKey(float[] key, bool[] mstSet)
    {
        var min = float.MaxValue;
        int minIndex = -1;

        for (var v = 0; v < mstSet.Length; v++)
        {
            if (!mstSet[v] && key[v] < min)
            {
                min = key[v];
                minIndex = v;
            }
        }

        return minIndex;
    }
}