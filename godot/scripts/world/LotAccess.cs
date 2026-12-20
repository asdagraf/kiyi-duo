using System;
using Godot;

namespace AshesOfOrder;

// Keep the entrance clear as later lots and props are placed. Each path ends on a road.
internal sealed class LotAccess
{
    private const int Radius = 24, Side = 2 * Radius + 1;
    private readonly int[] queue = new int[Side * Side];
    private readonly int[] parent = new int[Side * Side];
    private static readonly Vector2I[] Steps = { Vector2I.Right, Vector2I.Left, Vector2I.Down, Vector2I.Up };
    internal bool Connect(County w, Building building, bool[] occupied)
    {
        var door = building.Door;
        if (occupied[w.Index(door.X, door.Y)]) return false;
        Array.Fill(parent, -1);
        const int start = Radius * (Side + 1);
        parent[start] = 4;
        queue[0] = start;
        int tail = 1;
        for (int head = 0; head < tail; head++)
        {
            int id = queue[head];
            var p = door + new Vector2I(id % Side - Radius, id / Side - Radius);
            int i = w.Index(p.X, p.Y);
            if (County.IsRoad(w.Tiles[i]))
            {
                bool drive = building.Type is House.Garage or House.Depot or House.Fire or House.Barn or House.Villa;
                while (id != start)
                {
                    int dir = parent[id];
                    p -= Steps[dir];
                    id -= Steps[dir].X + Steps[dir].Y * Side;
                    int inward = id == start ? (building.Mirror ? 1 : 3) : parent[id] ^ 1;
                    w.Paths[w.Index(p.X, p.Y)] |= (byte)((1 << dir) | (1 << inward) | (drive ? 16 : 0));
                }
                return true;
            }
            if (Math.Abs(p.X - door.X) == Radius || Math.Abs(p.Y - door.Y) == Radius) continue;
            for (int d = 0; d < 4; d++)
            {
                int dir = building.Mirror ? d : d ^ 2;
                int next = id + Steps[dir].X + Steps[dir].Y * Side;
                if (parent[next] != -1) continue;
                var q = p + Steps[dir];
                if (!w.Has(q.X, q.Y) || building.Lot.HasPoint(q)) continue;
                int j = w.Index(q.X, q.Y);
                if (w.Blocked[j] || occupied[j] && !County.IsRoad(w.Tiles[j])) continue;
                parent[next] = dir;
                queue[tail++] = next;
            }
        }
        return false;
    }

    internal static int Paving(byte mask, int a, int b)
    {
        int width = mask >= 16 ? 7 : 4;
        bool alongX = Math.Abs(b - 8) < width && (mask & (a >= 8 ? 1 : 2)) != 0;
        bool alongY = Math.Abs(a - 8) < width && (mask & (b >= 8 ? 4 : 8)) != 0;
        if (!alongX && !alongY) return -1;
        if (mask >= 16) return Math.Abs((alongX ? b : a) - 8) is 3 or 4 ? 0x82786b : 0x9d9280;
        return (alongX ? a : b) % 6 == 0 ? 0x8f8677 : 0xb9ae94;
    }
}
