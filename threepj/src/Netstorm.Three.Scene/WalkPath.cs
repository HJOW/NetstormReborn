using System.Numerics;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>섬과 다리 위의 가장 짧은 길을 찾는다. 샘플의 사제 이동에 쓰며 원본 이동 규칙은 아니다.</summary>
public static class WalkPath
{
    /// <summary>여덟 방향의 이웃이다. 곧은 방향이 먼저다.</summary>
    private static readonly (int X, int Y)[] Steps = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];

    /// <summary>출발점에서 도착점까지 지날 칸 가운데를 늘어놓는다. 길이 없으면 빈 목록이다.</summary>
    /// <param name="walkable">지날 수 있는 칸인지 답하는 함수다.</param>
    /// <param name="from">출발 좌표다.</param>
    /// <param name="to">도착 좌표다.</param>
    public static IReadOnlyList<Vector3> Find(Func<int, int, bool> walkable, Vector3 from, Vector3 to)
    {
        (int X, int Y) start = ((int)MathF.Floor(from.X), (int)MathF.Floor(from.Z)), goal = ((int)MathF.Floor(to.X), (int)MathF.Floor(to.Z));
        if (!walkable(goal.X, goal.Y)) return [];
        var came = new Dictionary<(int X, int Y), (int X, int Y)> { [start] = start };
        var cost = new Dictionary<(int X, int Y), float> { [start] = 0 };
        var open = new PriorityQueue<(int X, int Y), float>([(start, 0f)]);
        // 가장 가까워 보이는 칸부터 넓혀 간다(A*)
        while (open.TryDequeue(out var cell, out _) && cell != goal)
        {
            // 이웃 여덟 칸을 본다
            foreach (var (dx, dy) in Steps)
            {
                (int X, int Y) next = (cell.X + dx, cell.Y + dy);
                // 대각선은 양옆이 모두 땅일 때만 지나 모서리를 허공으로 건너지 않게 한다
                if (!walkable(next.X, next.Y) || (dx != 0 && dy != 0 && !(walkable(cell.X + dx, cell.Y) && walkable(cell.X, cell.Y + dy)))) continue;
                float total = cost[cell] + (dx != 0 && dy != 0 ? 1.4142f : 1);
                if (cost.TryGetValue(next, out float old) && old <= total) continue;
                cost[next] = total;
                came[next] = cell;
                open.Enqueue(next, total + Vector2.Distance(new Vector2(next.X, next.Y), new Vector2(goal.X, goal.Y)));
            }
        }
        if (!came.ContainsKey(goal)) return [];
        var path = new List<Vector3>();
        // 도착점에서 거꾸로 따라온다
        for (var cell = goal; cell != start; cell = came[cell]) path.Add(new Vector3(cell.X + 0.5f, 0, cell.Y + 0.5f));
        path.Reverse();
        return path;
    }
}
