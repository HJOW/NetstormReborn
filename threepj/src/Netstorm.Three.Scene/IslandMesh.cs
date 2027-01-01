using System.Numerics;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다.
namespace Netstorm.Three.Scene;

/// <summary>원본 섬 칸에서 공중에 뜬 섬의 윗면과 바위 밑면을 만든다. Build를 부르면 된다.</summary>
public sealed class IslandMesh
{
    /// <summary>한 칸을 가로세로로 나누는 수다. 가장자리를 둥글게 만들려고 둔다.</summary>
    public const int Split = 2;
    /// <summary>가장자리를 이웃 평균으로 다듬는 횟수다.</summary>
    private const int SmoothPasses = 4;
    /// <summary>윗면 그림 한 장이 덮는 칸 수다.</summary>
    public const float TextureCells = 12;

    /// <summary>지면 이름별 윗면이다.</summary>
    public Dictionary<string, MeshData> Tops { get; } = [];
    /// <summary>모든 섬의 옆면과 밑면 바위다.</summary>
    public MeshData Rock { get; } = new();

    /// <summary>나눈 칸에서 지면을 찾는 표다.</summary>
    private readonly Dictionary<(int X, int Y), LandCell> _cells = [];
    /// <summary>가장자리를 다듬은 격자점 위치다.</summary>
    private readonly Dictionary<(int X, int Y), Vector2> _points = [];
    /// <summary>격자점에서 물가까지의 걸음 수다. 가장자리는 0이다.</summary>
    private readonly Dictionary<(int X, int Y), int> _distance = [];

    /// <summary>섬 칸 표로 모든 섬의 메시를 만든다.</summary>
    /// <param name="land">칸 좌표별 지면이다.</param>
    public static IslandMesh Build(IReadOnlyDictionary<(int X, int Y), LandCell> land)
    {
        var mesh = new IslandMesh();
        // 한 칸을 잘게 나눠 등록한다
        foreach (var (cell, ground) in land)
        {
            // 나눈 칸을 번호 순서로 채운다
            for (int i = 0; i < Split * Split; i++) mesh._cells[(cell.X * Split + i % Split, cell.Y * Split + i / Split)] = ground;
        }
        mesh.PlacePoints();
        mesh.MeasureDistance();
        mesh.BuildTops();
        mesh.BuildRock();
        return mesh;
    }

    /// <summary>나눈 칸이 섬인지 본다.</summary>
    /// <param name="x">나눈 칸의 가로 번호다.</param>
    /// <param name="y">나눈 칸의 세로 번호다.</param>
    private bool Has(int x, int y) => _cells.ContainsKey((x, y));

    /// <summary>격자점이 가장자리인지 본다. 둘레 네 칸 가운데 빈 칸이 있으면 가장자리다.</summary>
    /// <param name="p">격자점 번호다.</param>
    private bool IsEdge((int X, int Y) p) => !(Has(p.X, p.Y) && Has(p.X - 1, p.Y) && Has(p.X, p.Y - 1) && Has(p.X - 1, p.Y - 1));

    /// <summary>섬 바깥선을 이루는 변을 (시작, 끝, 바깥 방향)으로 늘어놓는다.</summary>
    private IEnumerable<((int X, int Y) A, (int X, int Y) B, Vector3 Out)> Edges()
    {
        // 칸마다 이웃이 빈 쪽의 변만 내놓는다
        foreach (var (x, y) in _cells.Keys)
        {
            if (!Has(x, y - 1)) yield return ((x, y), (x + 1, y), -Vector3.UnitZ);
            if (!Has(x, y + 1)) yield return ((x, y + 1), (x + 1, y + 1), Vector3.UnitZ);
            if (!Has(x - 1, y)) yield return ((x, y), (x, y + 1), -Vector3.UnitX);
            if (!Has(x + 1, y)) yield return ((x + 1, y), (x + 1, y + 1), Vector3.UnitX);
        }
    }

    /// <summary>격자점을 놓고 가장자리의 계단 모양을 둥글게 다듬는다.</summary>
    private void PlacePoints()
    {
        // 모든 칸의 네 모서리를 제자리에 놓는다
        foreach (var (x, y) in _cells.Keys)
        {
            // 모서리 네 개를 번호로 돈다
            for (int i = 0; i < 4; i++) _points[(x + i % 2, y + i / 2)] = new Vector2(x + i % 2, y + i / 2) / Split;
        }
        var links = new Dictionary<(int X, int Y), List<(int X, int Y)>>();
        // 바깥선에서 이웃한 점끼리 잇는다
        foreach (var (a, b, _) in Edges())
        {
            Link(a, b);
            Link(b, a);
        }
        // 바깥선의 점을 이웃 평균 쪽으로 반씩 옮긴다
        for (int pass = 0; pass < SmoothPasses; pass++)
        {
            var moved = links.ToDictionary(item => item.Key, item => Vector2.Lerp(_points[item.Key], item.Value.Aggregate(Vector2.Zero, (sum, p) => sum + _points[p]) / item.Value.Count, 0.5f));
            // 한 번에 계산한 값을 한꺼번에 적용한다
            foreach (var (point, value) in moved) _points[point] = value;
        }

        // 바깥선 이웃 목록에 한 방향을 더한다
        void Link((int X, int Y) from, (int X, int Y) to)
        {
            if (!links.TryGetValue(from, out var list)) links[from] = list = [];
            list.Add(to);
        }
    }

    /// <summary>가장자리에서 안쪽으로 번져 가며 걸음 수를 잰다.</summary>
    private void MeasureDistance()
    {
        var queue = new Queue<(int X, int Y)>(_points.Keys.Where(IsEdge));
        // 출발점은 모두 0이다
        foreach (var point in queue) _distance[point] = 0;
        // 가까운 점부터 차례로 번진다
        while (queue.TryDequeue(out var point))
        {
            // 상하좌우 네 이웃을 본다
            foreach (var next in new[] { (point.X + 1, point.Y), (point.X - 1, point.Y), (point.X, point.Y + 1), (point.X, point.Y - 1) })
            {
                if (_points.ContainsKey(next) && _distance.TryAdd(next, _distance[point] + 1)) queue.Enqueue(next);
            }
        }
    }

    /// <summary>지면 이름별로 평평한 윗면을 만든다. 가장자리는 흙빛으로 어둡게 한다.</summary>
    private void BuildTops()
    {
        // 지면 이름마다 메시를 따로 둔다
        foreach (var group in _cells.GroupBy(cell => cell.Value.Theme))
        {
            MeshData mesh = Tops[group.Key] = new MeshData();
            var numbers = new Dictionary<(int X, int Y), int>();
            // 칸마다 삼각형 두 개를 놓는다
            foreach (var ((x, y), _) in group)
            {
                int a = Top((x, y)), b = Top((x + 1, y)), c = Top((x + 1, y + 1)), d = Top((x, y + 1));
                mesh.Triangle(a, b, c, Vector3.UnitY);
                mesh.Triangle(a, c, d, Vector3.UnitY);
            }

            // 격자점의 윗면 정점을 한 번만 만든다
            int Top((int X, int Y) p)
            {
                if (numbers.TryGetValue(p, out int number)) return number;
                Vector2 place = _points[p];
                float inside = Math.Clamp(_distance[p] / 3f + (Noise.Smooth(place.X, place.Y, 5) - 0.5f) * 0.5f, 0, 1);
                Vector3 color = Vector3.Lerp(new Vector3(0.78f, 0.55f, 0.36f), Vector3.One, _distance[p] == 0 ? 0 : inside);
                mesh.Vertices.Add(new MeshVertex(new Vector3(place.X, 0, place.Y), Vector3.UnitY, place / TextureCells, color));
                return numbers[p] = mesh.Vertices.Count - 1;
            }
        }
    }

    /// <summary>격자점 아래 바위의 깊이다. 안쪽일수록 깊고 고드름처럼 튀어나온 곳이 있다.</summary>
    /// <param name="p">격자점 번호다.</param>
    private float Depth((int X, int Y) p)
    {
        Vector2 place = _points[p];
        float spike = MathF.Pow(Noise.Smooth(place.X * 1.3f, place.Y * 1.3f, 11), 3) * 3.2f;
        return 1.1f + MathF.Min(_distance[p] / (float)Split, 5) * 0.55f + spike + Noise.Smooth(place.X * 0.4f, place.Y * 0.4f, 12);
    }

    /// <summary>옆면 띠와 아래로 처진 밑면을 만든다.</summary>
    private void BuildRock()
    {
        var bottoms = new Dictionary<(int X, int Y), int>();
        var rims = new Dictionary<(int X, int Y), int>();
        var bulges = new Dictionary<(int X, int Y), int>();
        // 밑면은 윗면과 같은 칸을 깊이만큼 내려 뒤집은 것이다
        foreach (var (x, y) in _cells.Keys)
        {
            int a = Bottom((x, y)), b = Bottom((x + 1, y)), c = Bottom((x + 1, y + 1)), d = Bottom((x, y + 1));
            Rock.Triangle(a, b, c, -Vector3.UnitY);
            Rock.Triangle(a, c, d, -Vector3.UnitY);
        }
        // 바깥선의 변마다 윗선-중간-밑면을 잇는 사각형 두 개를 놓는다
        foreach (var (a, b, outward) in Edges())
        {
            Quad(Rim(a), Rim(b), Bulge(b), Bulge(a), outward);
            Quad(Bulge(a), Bulge(b), Bottom(b), Bottom(a), outward);
        }
        Rock.SmoothNormals();

        // 사각형을 삼각형 두 개로 나눈다
        void Quad(int a, int b, int c, int d, Vector3 outward)
        {
            Rock.Triangle(a, b, c, outward);
            Rock.Triangle(a, c, d, outward);
        }

        // 윗면과 맞닿는 선의 정점이다
        int Rim((int X, int Y) p) => Point(rims, p, 0, new Vector3(0.95f, 0.66f, 0.40f));

        // 옆면 중간의 살짝 울퉁불퉁한 정점이다
        int Bulge((int X, int Y) p) => Point(bulges, p, 0.45f + Noise.Hash(p.X, p.Y, 3) * 0.3f, new Vector3(0.66f, 0.42f, 0.25f));

        // 밑면 정점이다. 깊을수록 어둡다
        int Bottom((int X, int Y) p)
        {
            float depth = Depth(p);
            return Point(bottoms, p, depth, Vector3.Lerp(new Vector3(0.52f, 0.32f, 0.19f), new Vector3(0.20f, 0.12f, 0.09f), Math.Clamp((depth - 1) / 4, 0, 1)));
        }

        // 표에 없을 때만 정점을 만들고 번호를 돌려준다
        int Point(Dictionary<(int X, int Y), int> table, (int X, int Y) p, float depth, Vector3 color)
        {
            if (table.TryGetValue(p, out int number)) return number;
            Vector2 place = _points[p];
            Rock.Vertices.Add(new MeshVertex(new Vector3(place.X, -depth, place.Y), Vector3.UnitY, new Vector2(place.X + place.Y, depth + place.Y - place.X) / 4, color));
            return table[p] = Rock.Vertices.Count - 1;
        }
    }
}
