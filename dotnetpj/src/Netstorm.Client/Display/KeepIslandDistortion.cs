using System.Buffers.Binary;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 21차 캠페인 적의 겉모습을 실행 중에 일그러뜨린다. 그림 파일을 새로 만들지 않는다.
namespace Netstorm.Client.Display;

/// <summary>적 하나를 이번 프레임에 그리는 모양이다.</summary>
/// <param name="ScaleX">가로 16.16 배율이다.</param>
/// <param name="ScaleY">세로 16.16 배율이다.</param>
/// <param name="HotspotX">TYPE의 가로 기준점이다. 배율을 바꿔도 이 점은 움직이지 않는다.</param>
/// <param name="HotspotY">TYPE의 세로 기준점(발밑)이다.</param>
/// <param name="Sway">기준점에서 센 가로 띠의 줄 번호를 받아 좌우로 밀 화소 수를 돌려준다.</param>
/// <param name="Colors">원래 색표(없으면 null)를 받아 섞은 색을 얹은 표를 돌려준다.</param>
/// <param name="Flat">크기와 흔들림 없이 색만 바꾸는지다.</param>
public sealed record KeepIslandShape(int ScaleX, int ScaleY, int HotspotX, int HotspotY, Func<int, int> Sway, Func<byte[]?, byte[]> Colors, bool Flat = false);

/// <summary>색 섞기, 크기, 세로 늘임, 물결치는 좌우 흔들림을 적마다 계산한다.</summary>
/// <remarks>사용법은 월드 그리기 장치에 연결하고, 팔레트가 바뀌면 <see cref="SetPalette"/>를, 매 프레임 그리기 직전에 <see cref="Invalidate"/>를 부르는 것이다.
/// 겉모습 자료는 assets/keep-your-island/stages.json의 tiers[].look이다. 배율 그리기가 향상된 표시 층에도 알려지므로 향상된 에셋에서도 같은 모양이다.
/// 본보기는 webpj의 render/keep-island-distortion.js다. 2026-12-29 DN 2.495(DN-KYIS-04)에서 추가했다.</remarks>
public sealed class KeepIslandDistortion
{
    /// <summary>물결 한 띠의 높이(화소)다.</summary>
    public const int Strip = 2;
    /// <summary>띠마다 어긋나는 위상이다.</summary>
    private const double WaveRow = 0.35;
    /// <summary>1초 동안 바뀌는 위상이다.</summary>
    private const double WaveSpeed = 5;
    /// <summary>변환 그리기가 투명으로 다루는 색 번호다.</summary>
    private const int Transparent = 255;
    /// <summary>16.16 배율의 1이다.</summary>
    private const int Unit = 0x10000;
    /// <summary>슬롯에서 화면 가로 위치다.</summary>
    private const int ScreenXAt = 22;
    /// <summary>슬롯에서 화면 세로 위치다.</summary>
    private const int ScreenYAt = 24;
    /// <summary>슬롯에서 프레임 번호의 위치다.</summary>
    private const int FrameAt = 36;

    /// <summary>현재 월드의 객체 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>TYPE 순서의 셰이프 머리다. 그림자 프레임의 자리를 찾는다.</summary>
    private readonly IReadOnlyList<SquidDisplayShape> _shapes;
    /// <summary>실제 그림 저장소다.</summary>
    private readonly ShapeDatabase _database;
    /// <summary>적의 겉모습 조회다. 적이 아니면 null을 돌려준다.</summary>
    private readonly Func<int, KeepIslandLook?> _look;
    /// <summary>현재 게임 시각(초)이다. 일시 정지하면 물결도 멈춘다.</summary>
    private readonly Func<double> _now;
    /// <summary>현재 논리 팔레트다. 아직 정하지 않았으면 null이다.</summary>
    private uint[]? _logical;
    /// <summary>겉모습마다 만든 섞은 색표다.</summary>
    private readonly Dictionary<KeepIslandLook, byte[]> _tints = [];
    /// <summary>겉모습과 소유자 색표를 합친 표다. 내용이 같은 색표는 하나로 쓴다.</summary>
    private readonly Dictionary<(KeepIslandLook, ulong), byte[]> _merged = [];
    /// <summary>지난 프레임에 그린 자리다.</summary>
    private readonly List<ScreenRect> _drawn = [];

    /// <summary>같은 월드의 자료를 빌린다.</summary>
    /// <param name="pool">객체 풀이다.</param><param name="types">TYPE 표다.</param><param name="shapes">셰이프 머리다.</param>
    /// <param name="database">그림 저장소다.</param><param name="look">겉모습 조회다.</param><param name="now">게임 시각이다.</param>
    public KeepIslandDistortion(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<SquidDisplayShape> shapes,
        ShapeDatabase database, Func<int, KeepIslandLook?> look, Func<double> now)
    {
        _pool = pool ?? throw new ArgumentNullException(nameof(pool)); _types = types ?? throw new ArgumentNullException(nameof(types));
        _shapes = shapes ?? throw new ArgumentNullException(nameof(shapes)); _database = database ?? throw new ArgumentNullException(nameof(database));
        _look = look ?? throw new ArgumentNullException(nameof(look)); _now = now ?? throw new ArgumentNullException(nameof(now));
    }

    /// <summary>모든 색 번호를 색조 쪽으로 섞은 뒤 가장 가까운 색 번호로 바꾸는 표를 만든다.</summary>
    /// <param name="logical">256색 논리 팔레트다.</param>
    /// <param name="look">색조와 섞는 비율이다.</param>
    /// <returns>투명 번호가 되는 색은 원래 번호를 남긴 표다.</returns>
    public static byte[] TintMap(ReadOnlySpan<uint> logical, KeepIslandLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var map = new byte[256];
        // 색 번호마다 세 성분을 섞어 같은 팔레트에서 다시 찾는다.
        for (int index = 0; index < map.Length; index++)
        {
            uint color = logical[index];
            // 색의 한 채널을 지정 색과 Mix 비율로 섞은 값을 돌려준다.
            int Blend(int channel, int shift) => Round((color >> shift & 255) * (1 - look.Mix) + channel * look.Mix);
            uint found = PaletteSearch.FindPaletteColor(logical, Blend(look.Red, 0), Blend(look.Green, 8), Blend(look.Blue, 16));
            map[index] = index == Transparent || found == Transparent ? (byte)index : (byte)found;
        }
        return map;
    }

    /// <summary>화면 팔레트가 바뀌었으면 섞은 색표를 새로 만들게 한다. 같은 배열이면 아무 일도 하지 않는다.</summary>
    /// <param name="logical">현재 논리 팔레트다.</param>
    public void SetPalette(uint[]? logical)
    {
        if (ReferenceEquals(logical, _logical)) return;
        _logical = logical; _tints.Clear(); _merged.Clear();
    }

    /// <summary>이 객체의 이번 프레임 모양이다. 적이 아니거나 팔레트가 없으면 null이다.</summary>
    /// <param name="sid">객체 번호다.</param>
    public KeepIslandShape? Of(int sid)
    {
        if (_logical is null || _look(sid) is not { } look) return null;
        OriginalTypeRecord record = _types[_pool.Slot(sid)[10]]; double phase = _now() * WaveSpeed + sid;
        return new(Round(look.Scale * Unit), Round(look.Scale * look.Stretch * Unit), record.HotspotX, record.HotspotY,
            row => Round(look.Wobble * Math.Sin(phase + row * WaveRow)), colors => Colors(look, colors), look.Flat);
    }

    /// <summary>원래 상자보다 넘칠 수 있는 화소 수다. 적이 아니면 0이다. 수집기가 일부만 겹친 다시 그리기에서도 적을 빠뜨리지 않게 한다.</summary>
    /// <param name="sid">객체 번호다.</param>
    public int Margin(int sid)
    {
        if (_look(sid) is not { Flat: false } look) return 0;
        ScreenRect rect = Bounds(sid, look, 0, 0); return Math.Max(rect.Right - rect.Left, rect.Bottom - rect.Top);
    }

    /// <summary>지난 프레임에 그린 자리와 이번에 그릴 자리를 모두 다시 그리게 한다.</summary>
    /// <param name="send">화면 사각형을 받는 렌더러다.</param>
    /// <param name="cameraX">카메라의 가로 픽셀이다.</param>
    /// <param name="cameraY">카메라의 세로 픽셀이다.</param>
    /// <param name="enemies">살아 있는 적이다.</param>
    public void Invalidate(Action<ScreenRect> send, int cameraX, int cameraY, IEnumerable<int> enemies)
    {
        ArgumentNullException.ThrowIfNull(send); ArgumentNullException.ThrowIfNull(enemies);
        // 적이 떠난 자리에 잔상이 남지 않게 지난 자리를 먼저 보낸다.
        foreach (ScreenRect rect in _drawn) send(rect);
        _drawn.Clear();
        // 서 있는 적도 물결 때문에 모양이 바뀌므로 매번 보낸다.
        foreach (int sid in enemies)
        {
            if (_look(sid) is not { } look) continue;
            ScreenRect rect = Bounds(sid, look, cameraX, cameraY); _drawn.Add(rect); send(rect);
        }
    }

    /// <summary>본체와 그림자 프레임을 배율과 흔들림만큼 넓힌 화면 사각형이다.</summary>
    private ScreenRect Bounds(int sid, KeepIslandLook look, int cameraX, int cameraY)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid); int type = raw[10]; OriginalTypeRecord record = _types[type];
        int x = BinaryPrimitives.ReadInt16LittleEndian(raw[ScreenXAt..]) - cameraX, y = BinaryPrimitives.ReadInt16LittleEndian(raw[ScreenYAt..]) - cameraY;
        int frame = (int)BinaryPrimitives.ReadUInt32LittleEndian(raw[FrameAt..]), sway = (int)Math.Ceiling(look.Wobble) + 1;
        IReadOnlyList<ShapeFrame> frames = _database.Blocks()[type - RiftTypeTable.FirstAssetTypeNumber].Frames;
        double wide = look.Scale, tall = look.Scale * look.Stretch; int left = x, top = y, right = x + 1, bottom = y + 1;
        // 본체와 있으면 그림자 층의 프레임을 합친다.
        foreach (int index in (ReadOnlySpan<int>)[frame, frame + _shapes[type].FrameCount])
        {
            if ((uint)index >= (uint)frames.Count || frames[index].IsSpecial()) continue;
            var rect = frames[index].Rect;
            left = Math.Min(left, (int)Math.Floor(x + (rect.Left - record.HotspotX) * wide) - sway); right = Math.Max(right, (int)Math.Ceiling(x + (rect.Right + 1 - record.HotspotX) * wide) + sway + 1);
            top = Math.Min(top, (int)Math.Floor(y + (rect.Top - record.HotspotY) * tall) - 1); bottom = Math.Max(bottom, (int)Math.Ceiling(y + (rect.Bottom + 1 - record.HotspotY) * tall) + 2);
        }
        return new(left, top, right, bottom);
    }

    /// <summary>섞은 색표를 원래 색표 뒤에 이어 붙인 표다. 같은 입력은 한 번만 만든다.</summary>
    private byte[] Colors(KeepIslandLook look, byte[]? colors)
    {
        if (!_tints.TryGetValue(look, out byte[]? tint)) _tints[look] = tint = TintMap(_logical, look);
        if (colors is null) return tint;
        // 소유자 색 배열은 그릴 때마다 같은 자리에 덮어쓰므로 참조가 아니라 내용으로 구별한다.
        ulong key = 14695981039346656037;
        // 256바이트를 차례로 섞은 값이 표의 열쇠다.
        foreach (byte value in colors) key = unchecked((key ^ value) * 1099511628211);
        if (_merged.TryGetValue((look, key), out byte[]? merged)) return merged;
        merged = new byte[256];
        // 소유자 색으로 바꾼 번호를 섞은 색으로 한 번 더 바꾼다.
        for (int index = 0; index < merged.Length; index++) merged[index] = tint[colors[index]];
        return _merged[(look, key)] = merged;
    }

    /// <summary>웹과 같은 반올림(0.5는 위로)이다.</summary>
    private static int Round(double value) => (int)Math.Floor(value + 0.5);
}
