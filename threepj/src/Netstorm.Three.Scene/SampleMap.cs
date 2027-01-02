using System.Numerics;
using Netstorm.Assets;

// 3D 장면의 지도·지형·모델·카메라 계산을 담는 네임스페이스다. 2027-01-02 threepj 샘플에서 추가했다.
namespace Netstorm.Three.Scene;

/// <summary>섬 칸 하나다.</summary>
/// <param name="Region">지역 번호. 작은 받침은 -1이다.</param>
/// <param name="Theme">지면 원소 이름(sun·rain·wind·thunder) 또는 받침을 뜻하는 rock이다.</param>
public readonly record struct LandCell(int Region, string Theme);

/// <summary>지도에 놓인 객체 하나다. 좌표 1은 원본 지도 한 칸이고 X는 오른쪽, Z는 화면 아래쪽이다.</summary>
/// <param name="Type">원본 타입 이름이다(예: sunArcher).</param>
/// <param name="Name">화면에 보일 한국어 이름이다.</param>
/// <param name="Owner">소유 플레이어 번호. 0은 중립이다.</param>
/// <param name="Center">발자국 가운데의 좌표다. Y는 지면 높이 0이다.</param>
/// <param name="FootX">발자국 가로 칸 수다.</param>
/// <param name="FootY">발자국 세로 칸 수다.</param>
/// <param name="Extra">원본 지도에는 없고 샘플을 위해 더한 객체면 참이다.</param>
public sealed record SceneObject(string Type, string Name, int Owner, Vector3 Center, int FootX, int FootY, bool Extra);

/// <summary>원본 지도 하나를 3D 장면이 쓰기 쉬운 모양으로 바꾼다. Load로 만든다.</summary>
public sealed class SampleMap
{
    /// <summary>이름을 표시할 언어다.</summary>
    private const string Language = "korean";

    /// <summary>작은 받침의 지면 이름이다.</summary>
    public const string SupportTheme = "rock";

    /// <summary>
    /// 1-1 지도에 없는 모델의 시범 위치다. (타입, 발자국 오른쪽 아래 칸)이며 모두 플레이어 섬 위다. 썬 캐논·훨리베이스·레인 제네레이터·골렘은 1-1에서 플레이어가 만들 수 있는 유닛이다.
    /// </summary>
    private static readonly (string Type, int X, int Y)[] Extras =
    [
        ("thunderVortex", 110, 107), ("dais", 121, 115), ("rainFactory", 121, 137), ("thunderCannon", 99, 110), ("rainBlocker", 117, 107),
        ("sunFactory", 92, 109), ("windFactory", 90, 124), ("thunderFactory", 119, 126),
        ("sunAviary", 122, 101), ("sunCannon", 125, 104), ("rainBattery", 101, 101), ("thunderBattery", 114, 119), ("sunFence", 121, 119),
        ("sunWalker", 97, 105), ("nugget", 116, 103),
    ];
    /// <summary>
    /// 1-1 지도에 없는 다리 상태를 보여 주는 시범 다리의 첫 칸이다. 플레이어 섬의 동쪽 끝에서 오른쪽으로 뻗는다.
    /// </summary>
    private static readonly (int X, int Y) ExtraBridge = (127, 103);
    /// <summary>시범 다리의 칸이다. 강화된 칸 셋, 금 간 칸 셋, 동쪽이 부러진 끝 하나다.</summary>
    private static readonly BridgeCell[] ExtraCells =
    [
        new(BridgeState.Hard), new(BridgeState.Hard), new(BridgeState.Hard),
        new(BridgeState.Cracked), new(BridgeState.Cracked), new(BridgeState.Cracked), new(BridgeState.Normal, 1),
    ];
    /// <summary>부러진 끝 그림의 글자를 북·동·남·서 순서로 늘어놓은 것이다(원본 bridge.type의 L~O).</summary>
    private const string BrokenLetters = "LMNO";

    /// <summary>칸 좌표에서 섬 칸을 찾는 표다.</summary>
    public IReadOnlyDictionary<(int X, int Y), LandCell> Land { get; }

    /// <summary>다리가 놓인 칸과 그 상태다.</summary>
    public IReadOnlyDictionary<(int X, int Y), BridgeCell> Bridges { get; }

    /// <summary>다리와 지면을 뺀 나머지 객체다.</summary>
    public IReadOnlyList<SceneObject> Objects { get; }

    /// <summary>계산이 끝난 지도 내용을 묶는다.</summary>
    /// <param name="land">섬 칸 표다.</param>
    /// <param name="bridges">다리 칸이다.</param>
    /// <param name="objects">객체 목록이다.</param>
    public SampleMap(IReadOnlyDictionary<(int X, int Y), LandCell> land, IReadOnlyDictionary<(int X, int Y), BridgeCell> bridges, IReadOnlyList<SceneObject> objects)
    {
        Land = land;
        Bridges = bridges;
        Objects = objects;
    }

    /// <summary>걸어서 지날 수 있는 칸인지 본다. 섬과 다리가 해당한다.</summary>
    /// <param name="x">가로 칸이다.</param>
    /// <param name="y">세로 칸이다.</param>
    public bool IsWalkable(int x, int y) => Land.ContainsKey((x, y)) || Bridges.ContainsKey((x, y));

    /// <summary>게임 데이터 폴더에서 지도를 읽고 시범 객체를 더한다.</summary>
    /// <param name="dataDirectory">netstorm.tarc가 있는 폴더다.</param>
    /// <param name="mapName">지도 이름이다. 1-1은 thewarbegins다.</param>
    public static SampleMap Load(string dataDirectory, string mapName = "thewarbegins")
    {
        var resources = new GameResources(GameFileSystem.Open(dataDirectory), "english");
        TypeCatalog catalog = resources.LoadTypes();
        var map = new FortMap(resources.LoadFort(mapName, catalog));
        var terrain = new FortTerrainPreview(map, catalog.Find("isle")!.Definition);
        var themes = terrain.Tiles.GroupBy(tile => tile.Region).ToDictionary(group => group.Key, group => group.First().Theme);
        var land = terrain.IslandCells.ToDictionary(cell => (cell.X, cell.Y), cell => new LandCell(cell.Region, themes[cell.Region]));
        // 작은 받침은 기준점이 오른쪽 아래인 3×3칸이다
        foreach (FortIslandSupport support in terrain.Supports)
        {
            // 받침 한 개의 아홉 칸을 채운다
            for (int i = 0; i < FortIslandSupports.Size * FortIslandSupports.Size; i++)
            {
                land.TryAdd((support.X - i % FortIslandSupports.Size, support.Y - i / FortIslandSupports.Size), new LandCell(-1, SupportTheme));
            }
        }
        var bridges = new Dictionary<(int X, int Y), BridgeCell>();
        var objects = new List<SceneObject>();
        // 저장된 객체를 다리와 나머지로 가른다. noIsland는 위에서 받침으로 처리했다
        foreach (FortMapObject item in map.Objects)
        {
            string type = item.Object.Type.Name;
            if (type.Equals("bridge", StringComparison.OrdinalIgnoreCase)) bridges[(item.X, item.Y)] = ReadBridge(item.Object);
            else if (!type.Equals("noIsland", StringComparison.OrdinalIgnoreCase)) objects.Add(Create(item.Object.Type, item.X, item.Y, item.Object.LoadOwner, false));
        }
        // 시범 다리를 한 칸씩 놓는다
        for (int i = 0; i < ExtraCells.Length; i++) bridges.Add((ExtraBridge.X + i, ExtraBridge.Y), ExtraCells[i]);
        // 1-1에 없는 모델을 플레이어(1번) 것으로 놓는다
        foreach (var (type, x, y) in Extras) objects.Add(Create(catalog.Find(type)!, x, y, 1, true));
        return new SampleMap(land, bridges, objects);
    }

    /// <summary>저장된 다리 그림 번호에서 상태와 부러진 방향을 읽는다.</summary>
    /// <param name="item">지도에 저장된 다리 객체다.</param>
    public static BridgeCell ReadBridge(FortObject item)
    {
        Cluster cluster = item.Type.Definition.Clusters[item.BridgeShape ?? 0];
        BridgeState state = cluster.Flags.Contains("hard", StringComparer.OrdinalIgnoreCase) ? BridgeState.Hard
            : cluster.Flags.Contains("cracked", StringComparer.OrdinalIgnoreCase) ? BridgeState.Cracked : BridgeState.Normal;
        return new BridgeCell(state, BrokenLetters.IndexOf(cluster.Name[0]));
    }

    /// <summary>원본 타입의 발자국으로 가운데 좌표를 구해 객체를 만든다.</summary>
    /// <param name="type">원본 타입이다.</param>
    /// <param name="x">발자국 오른쪽 아래 칸의 가로 번호다.</param>
    /// <param name="y">발자국 오른쪽 아래 칸의 세로 번호다.</param>
    /// <param name="owner">소유 플레이어 번호다.</param>
    /// <param name="extra">시범으로 더한 객체인지다.</param>
    private static SceneObject Create(TypeInfo type, int x, int y, int owner, bool extra)
    {
        int width = Math.Max(1, type.Definition.GetInt("foot_x") ?? 1), depth = Math.Max(1, type.Definition.GetInt("foot_y") ?? 1);
        return new SceneObject(type.Name, GameUnitNames.ForType(type, Language), owner, new Vector3(x + 1 - width / 2f, 0, y + 1 - depth / 2f), width, depth, extra);
    }
}
