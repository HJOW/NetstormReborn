using System.Numerics;
using Netstorm.Core.Original;
using Netstorm.Three.Scene;

// 섬과 다리를 현재 월드에 맞춰 다시 만드는 부분이다. 2027-01-02 TP-2에서 추가했다.
namespace Netstorm.Client.Host;

public sealed partial class WorldView3D
{
    /// <summary>붙어 있는 섬 하나의 메시들이다.</summary>
    /// <param name="Meshes">GPU 메시 번호다.</param>
    private sealed record Island(int[] Meshes);

    /// <summary>이번 프레임의 섬 칸과 다리 칸이다.</summary>
    private readonly Dictionary<(int X, int Y), LandCell> _land = [];
    /// <summary>이번 프레임의 다리 칸이다.</summary>
    private readonly Dictionary<(int X, int Y), BridgeCell> _bridges = [];
    /// <summary>놓기 전인 다리 칸이다.</summary>
    private readonly Dictionary<(int X, int Y), BridgeCell> _previewBridges = [];
    /// <summary>앞 프레임과 비교할 요약 값이다.</summary>
    private ulong _landKey, _bridgeKey, _builtLand = 1, _builtBridge = 1;
    /// <summary>섬 모양의 요약 값별 메시다. 모양이 같은 섬은 다시 만들지 않는다.</summary>
    private Dictionary<ulong, Island> _islands = [];
    /// <summary>다리 조각을 놓을 자리다.</summary>
    private List<(string Model, Matrix4x4 Place)> _bridgePlaces = [];
    /// <summary>미리보기 다리를 지금 놓을 수 있는지다.</summary>
    private bool _previewLegal;

    /// <summary>만들어 둔 지형을 모두 버린다.</summary>
    private void ResetTerrain()
    {
        // 섬마다 메시를 돌려준다
        foreach (Island island in _islands.Values) Release(island);
        _islands.Clear();
        _bridgePlaces.Clear();
        (_builtLand, _builtBridge) = (1, 1);
    }

    /// <summary>섬의 메시를 장치에 돌려준다.</summary>
    private void Release(Island island)
    {
        // 메시 번호마다 지운다
        foreach (int mesh in island.Meshes) _device?.ReleaseMesh(mesh);
    }

    /// <summary>이번 프레임의 지형을 모으기 시작한다.</summary>
    private void BeginTerrain()
    {
        _land.Clear(); _bridges.Clear(); _previewBridges.Clear();
        (_landKey, _bridgeKey) = (0, 0);
    }

    /// <summary>섬 칸 하나를 더한다. 번호 k인 칸은 k-1~k를 차지한다.</summary>
    private void AddLand(int x, int y, string theme)
    {
        if (!_land.TryAdd((x - 1, y - 1), new LandCell(theme == SampleMap.SupportTheme ? -1 : 0, theme))) return;
        _landKey += Mix((uint)x << 16 ^ (uint)y << 4 ^ theme[0]);
    }

    /// <summary>다리 칸 하나를 더한다.</summary>
    private void AddBridge(WorldReading reading, int x, int y, int type, int frame, bool preview)
    {
        RiftFrameCode code = Code(reading, type, frame);
        // 원본 표시 비트 0x40은 강화, 0x20은 금 감이다
        BridgeState state = (code.Flags & 0x40) != 0 ? BridgeState.Hard : (code.Flags & 0x20) != 0 ? BridgeState.Cracked : BridgeState.Normal;
        var cell = new BridgeCell(state, "LMNO".IndexOf((char)code.Side));
        if (preview) { _previewBridges[(x - 1, y - 1)] = cell; _previewLegal = reading.Legal; return; }
        if (_bridges.TryAdd((x - 1, y - 1), cell)) _bridgeKey += Mix((uint)x << 20 ^ (uint)y << 8 ^ (uint)state << 4 ^ (uint)(cell.Broken + 1));
    }

    /// <summary>모은 지형이 달라졌으면 달라진 섬만 다시 만든다.</summary>
    private void EndTerrain()
    {
        if (_landKey != _builtLand)
        {
            var kept = new Dictionary<ulong, Island>();
            // 붙어 있는 칸끼리 나눠 섬마다 요약 값을 비교한다
            foreach (Dictionary<(int X, int Y), LandCell> cells in Connected())
            {
                ulong key = cells.Aggregate(0UL, (sum, cell) => sum + Mix((uint)cell.Key.X << 16 ^ (uint)cell.Key.Y << 4 ^ cell.Value.Theme[0]));
                if (!_islands.Remove(key, out Island? island)) island = BuildIsland(cells);
                kept[key] = island;
            }
            // 사라졌거나 모양이 바뀐 섬을 돌려준다
            foreach (Island gone in _islands.Values) Release(gone);
            _islands = kept;
        }
        if (_landKey != _builtLand || _bridgeKey != _builtBridge) _bridgePlaces = BridgeLayout.Build(_bridges, (x, y) => _land.ContainsKey((x, y)) || _bridges.ContainsKey((x, y)));
        (_builtLand, _builtBridge) = (_landKey, _bridgeKey);
    }

    /// <summary>상하좌우로 붙은 섬 칸끼리 묶는다.</summary>
    private List<Dictionary<(int X, int Y), LandCell>> Connected()
    {
        var groups = new List<Dictionary<(int X, int Y), LandCell>>();
        var left = new HashSet<(int X, int Y)>(_land.Keys);
        var open = new Stack<(int X, int Y)>();
        // 남은 칸에서 하나씩 골라 번져 나간다
        foreach (var start in _land.Keys)
        {
            if (!left.Remove(start)) continue;
            var group = new Dictionary<(int X, int Y), LandCell>();
            open.Push(start);
            // 이웃이 더 없을 때까지 모은다
            while (open.TryPop(out var at))
            {
                group[at] = _land[at];
                // 네 이웃을 본다
                foreach (var next in new[] { (at.X + 1, at.Y), (at.X - 1, at.Y), (at.X, at.Y + 1), (at.X, at.Y - 1) }) if (left.Remove(next)) open.Push(next);
            }
            groups.Add(group);
        }
        return groups;
    }

    /// <summary>섬 하나의 메시를 만들어 올린다.</summary>
    private Island BuildIsland(Dictionary<(int X, int Y), LandCell> cells)
    {
        if (_device is null) return new Island([]);
        IslandMesh mesh = IslandMesh.Build(cells);
        return new Island([.. mesh.Tops.Select(top => _device.UploadMesh(top.Value, Models.Grounds[top.Key])), _device.UploadMesh(mesh.Rock, Models.Grounds["cliff"])]);
    }

    /// <summary>섬과 다리를 장면에 더한다.</summary>
    private void DrawTerrain()
    {
        // 섬의 정점은 이미 월드 좌표다
        foreach (Island island in _islands.Values) foreach (int mesh in island.Meshes) Add(mesh, Matrix4x4.Identity, SceneDrawFlags.None);
        // 다리 조각을 자리마다 놓는다. 긴 전투에서는 천 개가 넘으므로 화면 밖은 뺀다
        foreach (var (model, place) in _bridgePlaces) if (Near(place.M41 * 16, place.M43 * 11)) Add(Models.Bridges[model], place, SceneDrawFlags.None);
        if (_previewBridges.Count == 0) return;
        Vector4 tint = _previewLegal ? new Vector4(0.6f, 1.25f, 0.65f, 0) : new Vector4(1.4f, 0.4f, 0.35f, 0);
        // 미리보기는 이미 놓인 다리 위에 살짝 띄운다
        foreach (var (model, place) in BridgeLayout.Build(_previewBridges, (x, y) => _land.ContainsKey((x, y)) || _bridges.ContainsKey((x, y)) || _previewBridges.ContainsKey((x, y))))
        {
            Add(Models.Bridges[model], place * Matrix4x4.CreateTranslation(0, 0.10f, 0), SceneDrawFlags.Ghost | SceneDrawFlags.NoShadow, tint);
        }
    }

    /// <summary>값을 고루 흩뜨린다. 더한 순서와 상관없는 요약 값을 만들 때 쓴다.</summary>
    private static ulong Mix(uint value)
    {
        ulong mixed = value * 0x9E3779B97F4A7C15UL;
        mixed = (mixed ^ mixed >> 30) * 0xBF58476D1CE4E5B9UL;
        mixed = (mixed ^ mixed >> 27) * 0x94D049BB133111EBUL;
        return mixed ^ mixed >> 31;
    }
}
