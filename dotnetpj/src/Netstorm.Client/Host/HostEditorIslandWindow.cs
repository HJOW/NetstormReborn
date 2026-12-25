using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 편집기 "Place New Islands" 창이다. 왼쪽 지도, 아래 후보 섬, 끌어다 놓기와 Done 단추를 가진다.
// 근거: cpppj src/client/EditorIslandLayout.cpp, EditorIslandDrag.cpp, RawMenuEditorIsland.inc다. 2026-12-19 2.326에서 추가했다.
// 원문과 다른 점: 후보 목록이 작아 고르기 어려워 화면에 여유가 있으면 창 높이를 412보다 늘린다.
namespace Netstorm.Client.Host;

/// <summary>창의 장식 부모 노드다. 배경과 모서리는 공통 장식 출력기가 그린다.</summary>
public sealed class EditorIslandFrameNode : GumpDecorationNode;

/// <summary>지도·후보·끌고 있는 섬을 그리는 화면 전체 크기의 노드다.</summary>
public sealed class EditorIslandCanvasNode : GumpCreateNode;

/// <summary>창이 쓰는 세션 동작이다. 모두 같은 Game이 공급한다.</summary>
public sealed class HostEditorIslandDevices
{
    /// <summary>현재 편집 지도를 14×14 미리보기와 그 비트맵으로 만든다. 영역 표가 없으면 null이다.</summary>
    public required Func<(ChunkMap Map, TerrainBitmapImage Image)?> Map { get; init; }
    /// <summary>후보 21행(6바이트씩)의 비활성 행을 채운다.</summary>
    public required Action<byte[]> Seed { get; init; }
    /// <summary>후보 한 행의 섬 비트맵을 만든다.</summary>
    public required Func<byte[], TerrainBitmapImage> Choice { get; init; }
    /// <summary>미리보기 지도에 놓을 수 있는지 판정한다.</summary>
    public required Func<ChunkMap, byte[], bool> CanPlace { get; init; }
    /// <summary>실제 월드에 섬을 만든다. 놓을 수 없으면 거짓이다.</summary>
    public required Func<ChunkMap, byte[], bool> Drop { get; init; }
    /// <summary>안내 본문 섹션을 돌려준다.</summary>
    public required Func<string> Help { get; init; }
    /// <summary>번역 함수다.</summary>
    public required Func<string, string> Translate { get; init; }
    /// <summary>현재 포인터 좌표를 읽는다.</summary>
    public required Func<ScreenPoint> Pointer { get; init; }
    /// <summary>화면 갱신을 요청한다.</summary>
    public required Action Changed { get; init; }
}

/// <summary>편집기 섬 추가 창의 생성·입력·출력·반납을 맡는다.</summary>
public sealed class HostEditorIslandWindow : IDisposable
{
    /// <summary>창 폭(원문 432)이다.</summary>
    private const int Width = 432;
    /// <summary>창의 원문 높이 하한과 확장 상한이다.</summary>
    private const int MinimumHeight = 412, MaximumHeight = 600;
    /// <summary>지도 비트맵의 한 변(14청크×16)이다.</summary>
    private const int MapPixels = 224;
    /// <summary>후보 목록의 열 수(원문 4)다.</summary>
    private const int Columns = 4;

    /// <summary>현재 메뉴와 같은 노드 저장소다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>장식·제목·본문·돌 단추를 만드는 공통 장치다.</summary>
    private readonly HostMainMenu _menu;
    /// <summary>본문 마크업 장치다.</summary>
    private readonly HostHtmlText _text;
    /// <summary>현재 화면이다.</summary>
    private readonly Screen _screen;
    /// <summary>세션 동작이다.</summary>
    private readonly HostEditorIslandDevices _devices;
    /// <summary>출력 등록 번호다.</summary>
    private readonly uint _drawing;
    /// <summary>후보 21행이다.</summary>
    private readonly byte[] _choices = new byte[HostSession.EditorIslandChoiceCount * 6];
    /// <summary>후보 비트맵(오른쪽·아래 여백 제거)이다.</summary>
    private readonly TerrainBitmapImage[] _images = new TerrainBitmapImage[HostSession.EditorIslandChoiceCount];
    /// <summary>현재 미리보기다.</summary>
    private (ChunkMap Map, TerrainBitmapImage Image)? _map;
    /// <summary>창 부모·제목·본문·Done·그림·지도 배경 노드 토큰이다.</summary>
    private uint _root, _title, _help, _done, _canvas, _sky;
    /// <summary>끌고 있는 후보 번호다. 없으면 -1이다.</summary>
    private int _drag = -1;
    /// <summary>창 왼쪽 위와 높이다.</summary>
    private int _left, _top, _height;
    /// <summary>반납 여부다.</summary>
    private bool _disposed;

    /// <summary>창이 열려 있으면 참이다.</summary>
    public bool IsOpen => _root != 0;

    /// <summary>섬을 끌고 있으면 참이다. 호스트는 그동안 화면을 계속 갱신한다.</summary>
    public bool IsDragging => _drag >= 0;

    /// <summary>같은 메뉴 트리와 화면 장치를 연결한다.</summary>
    public HostEditorIslandWindow(HostMainMenu menu, HostHtmlText text, Screen screen, HostEditorIslandDevices devices)
    {
        ArgumentNullException.ThrowIfNull(menu); ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(devices);
        _menu = menu; _tree = menu.Tree; _text = text; _screen = screen; _devices = devices;
        _drawing = _tree.ExternalDrawing.RegisterExternalGumps(new()
        {
            Owns = token => token != 0 && token == _canvas,
            Draw = (_, target, _, _) => Draw(target),
        });
    }

    /// <summary>창을 화면 가운데에 만들고 지도와 후보를 채운다. 이미 열려 있으면 아무것도 하지 않는다.</summary>
    public void Open()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_root != 0) return;
        _height = Math.Clamp(_screen.Height - 48, MinimumHeight, MaximumHeight);
        _left = Math.Max(0, (_screen.Width - Width) / 2);
        _top = Math.Max(0, (_screen.Height - _height) / 2);
        var palette = _screen.Colors();
        var attach = _tree.TreeHooks.Attach ?? throw new InvalidOperationException("섬 추가 창의 실제 부착 미연결");
        uint parent = _tree.Create.Entries[0];
        _tree.WithNodeOwner(this, () =>
        {
            _root = _tree.AllocateNode(new EditorIslandFrameNode());
            _menu.Decoration.Construct(_root, Width, _height);
            attach(_root, _left, _top, parent, 0);

            _title = _tree.AllocateNode(new TextGumpNode());
            _text.Single.Construct(_title, Width - 32, 22, 0, 0);
            byte[] label = Encoding.Latin1.GetBytes(_devices.Translate("Place New Islands\n").TrimEnd('\n'));
            _text.Single.AppendText(_title, label, [2, 3, palette.Basic[7], 0, 0, 0, 1, 1], label.Length);
            _text.Single.Fit(_title);
            attach(_title, (Width - (int)_tree.Node(_title)!.Width) / 2, 16, _root, 0);

            _help = _tree.AllocateNode(new ScrollingTextGumpNode());
            _text.Widgets.Construct(_help, Width - (MapPixels + 32) - 40, _height - 100, 0, palette.Basic[7]);
            _text.Parser.Parse(_help, Encoding.Latin1.GetBytes(Markup(_devices.Help())));
            attach(_help, MapPixels + 32 + 24, 48, _root, 0);

            // 지도 뒤의 하늘 무늬 배경이다. 지도 그림보다 상하좌우 16픽셀 크다(원문 배경 127). 2026-12-25 DN 2.464
            _sky = _tree.AllocateNode(new GumpBackgroundNode());
            _tree.Backgrounds.Construct(_sky, MapPixels + 32, MapPixels + 32, 0x03e40000, 1, _menu.SkyBackgroundType, 0);
            attach(_sky, 16, 48, _root, 0);

            _done = _tree.AllocateNode(new StoneButtonGumpNode());
            _tree.Stones.Construct(_done, 70, 18, Encoding.Latin1.GetBytes(_devices.Translate("Done") + '\0'), palette.Named[9].Index);
            _tree.Stones.FitToText(_done);
            attach(_done, (Width - (int)_tree.Node(_done)!.Width) / 2, _height - 34, _root, 0);

            _canvas = _tree.AllocateNode(new EditorIslandCanvasNode());
            _tree.Factory.Construct(_canvas, 0, _screen.Width, _screen.Height, 1);
            attach(_canvas, 0, 0, parent, 0);
            return 0;
        });
        // 창 부모는 다른 덱보다 앞에, 그림 노드는 창 자식보다 앞에 둔다.
        _tree.Tree.AddDepth(_root, unchecked(0u - 80u - _tree.Node(_root)!.Depth));
        _tree.Tree.AddDepth(_canvas, unchecked(0u - 100u - _tree.Node(_canvas)!.Depth));
        _drag = -1;
        _devices.Seed(_choices);
        // 후보 21행의 그림은 창을 열 때 한 번 만든다.
        for (int index = 0; index < HostSession.EditorIslandChoiceCount; index++)
            _images[index] = Crop(_devices.Choice(_choices[(index * 6)..(index * 6 + 6)]));
        _map = _devices.Map();
        _devices.Changed();
    }

    /// <summary>창과 자식을 반납한다.</summary>
    public void Close()
    {
        if (_root == 0) return;
        // 소유한 노드를 공통 지연 삭제로 반납한다.
        foreach (uint token in new[] { _canvas, _done, _sky, _help, _title, _root })
            if (token != 0 && _tree.Node(token) is { } node && (node.Flags & 0x10000) == 0) _tree.Lifetime.Kill(token);
        _tree.Lifetime.Cleanup();
        _root = _title = _help = _done = _canvas = _sky = 0; _drag = -1; _map = null;
        _devices.Changed();
    }

    /// <summary>창이 열려 있는 동안 모든 입력을 받는다. 닫혀 있으면 거짓이다.</summary>
    /// <remarks>원문 창은 모달이라 뒤의 덱·월드가 입력을 받지 않는다.</remarks>
    public bool Handle(InputEvent input)
    {
        if (_root == 0) return false;
        uint code = input.Code & 0x03ffffffu;
        bool release = (input.Code & InputCode.Release) != 0;
        if (code == 27 && !release) { Close(); return true; }
        if (release) return code is InputCode.LeftButton or InputCode.RightButton;
        if (code == InputCode.RightButton) { _drag = -1; _devices.Changed(); return true; }
        if (code != InputCode.LeftButton) return code is < 0x02000000 or >= 0x03000000;

        int x = input.X, y = input.Y;
        if (_tree.Node(_done) is not null && Contains(_tree.Collection.Bounds(_done), x, y)) { Close(); return true; }
        ScreenRect list = ListBounds();
        if (_drag >= 0)
        {
            if (Contains(list, x, y)) _drag = -1; // 후보 목록을 다시 누르면 취소한다.
            else if (Contains(MapBounds(), x, y)) Drop(x, y);
        }
        else if (Contains(list, x, y))
        {
            int index = (y - list.Top) / CellHeight() * Columns + (x - list.Left) / ((list.Right - list.Left) / Columns);
            if (index >= 0 && index < HostSession.EditorIslandChoiceCount) _drag = index;
        }

        _devices.Changed();
        return true;
    }

    /// <summary>출력 등록까지 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        Close();
        _tree.ExternalDrawing.UnregisterExternalGumps(_drawing);
        _disposed = true;
    }

    /// <summary>끌고 있는 섬을 지도 위치에 놓는다.</summary>
    private void Drop(int x, int y)
    {
        if (_map is not { } map) return;
        (bool inside, byte[] record) = RecordAt(x, y);
        if (!inside || !_devices.CanPlace(map.Map, record)) return;
        if (!_devices.Drop(map.Map, record)) return;
        _drag = -1;
        _map = _devices.Map();
    }

    /// <summary>포인터 위치에 해당하는 청크 좌표를 넣은 기록을 만든다. 원문처럼 그림 중심을 기준으로 한다.</summary>
    private (bool Inside, byte[] Record) RecordAt(int x, int y)
    {
        ScreenRect bounds = MapBounds();
        TerrainBitmapImage image = _images[_drag];
        int chunkX = ((int)(x - image.Width * 0.5) - bounds.Left) / 16, chunkY = ((int)(y - image.Height * 0.5) - bounds.Top) / 16;
        byte[] record = _choices[(_drag * 6)..(_drag * 6 + 6)];
        if (chunkX is < 0 or >= HostSession.EditorIslandMapSide || chunkY is < 0 or >= HostSession.EditorIslandMapSide) return (false, record);
        record[2] = (byte)((chunkY << 4) | (chunkX & 15));
        return (true, record);
    }

    /// <summary>지도 비트맵의 화면 사각형이다.</summary>
    private ScreenRect MapBounds() => new(_left + 32, _top + 64, _left + 32 + MapPixels, _top + 64 + MapPixels);

    /// <summary>후보 목록의 화면 사각형이다.</summary>
    private ScreenRect ListBounds() => new(_left + 16, _top + 64 + MapPixels + 24, _left + 16 + MapPixels + 32, _top + _height - 44);

    /// <summary>후보 한 칸의 높이다.</summary>
    private int CellHeight()
    {
        ScreenRect list = ListBounds();
        int rows = (HostSession.EditorIslandChoiceCount + Columns - 1) / Columns;
        return Math.Max(1, (list.Bottom - list.Top) / rows);
    }

    /// <summary>지도·후보·끌고 있는 섬을 그린다.</summary>
    private void Draw(GumpPixelTarget target)
    {
        var palette = _screen.Colors();
        ScreenRect map = MapBounds(), list = ListBounds();
        if (_map is { } current) Blit(target, current.Image, map.Left, map.Top, MapPixels, MapPixels);
        target.Fill(list, palette.Basic[0], true);
        int cellWidth = (list.Right - list.Left) / Columns, cellHeight = CellHeight();
        // 후보를 4열로 늘어놓고 칸보다 큰 그림은 비율을 지켜 줄인다.
        for (int index = 0; index < HostSession.EditorIslandChoiceCount; index++)
        {
            int cellX = list.Left + index % Columns * cellWidth, cellY = list.Top + index / Columns * cellHeight;
            TerrainBitmapImage image = _images[index];
            double scale = Math.Min(1.0, Math.Min((double)(cellWidth - 4) / image.Width, (double)(cellHeight - 4) / image.Height));
            int width = Math.Max(1, (int)(image.Width * scale)), height = Math.Max(1, (int)(image.Height * scale));
            if (index == _drag) target.Fill(new(cellX, cellY, cellX + cellWidth, cellY + cellHeight), palette.Basic[2], true);
            Blit(target, image, cellX + (cellWidth - width) / 2, cellY + (cellHeight - height) / 2, width, height);
        }

        if (_drag < 0) return;
        ScreenPoint pointer = _devices.Pointer();
        TerrainBitmapImage held = _images[_drag];
        int heldX = pointer.X - held.Width / 2, heldY = pointer.Y - held.Height / 2;
        bool placeable = false;
        if (Contains(map, pointer.X, pointer.Y) && _map is { } preview)
        {
            (bool inside, byte[] record) = RecordAt(pointer.X, pointer.Y);
            if (inside && _devices.CanPlace(preview.Map, record))
            {
                placeable = true;
                heldX = map.Left + (record[2] & 15) * 16; heldY = map.Top + (record[2] >> 4) * 16;
            }
        }

        // 놓을 수 없는 자리는 원문의 비활성 색 대신 체크 무늬로 흐리게 보인다.
        Blit(target, held, heldX, heldY, held.Width, held.Height, checker: !placeable);
    }

    /// <summary>안내 섹션을 다른 대화창과 같은 HTML 변환기로 글자 명령 본문으로 바꾼다. 문단 표시와 굵기 명령이 살아 있다.</summary>
    /// <remarks>2026-12-25 DN 2.464에서 바꿨다. 전에는 마크업을 지워 둘째 문단이 보이지 않고 글자가 굵었다.</remarks>
    private static string Markup(string body) => new HtmlTextParser(new HtmlTextParserState(), new HtmlTextParserGlobals { ExtendedText = true }, new HtmlTextParserHooks()).Parse(body);

    /// <summary>팔레트 비트맵을 투명색 0을 빼고 원하는 크기로 옮긴다.</summary>
    private static void Blit(GumpPixelTarget target, TerrainBitmapImage image, int x, int y, int width, int height, bool checker = false)
    {
        // 목적 픽셀마다 가까운 원본 픽셀을 고르고, 같은 색이 이어지는 구간을 한 번에 채운다.
        for (int row = 0; row < height; row++)
        {
            int source = row * image.Height / height * image.Width, start = 0;
            // 행의 색 구간을 왼쪽부터 처리한다.
            while (start < width)
            {
                byte color = image.Pixels[source + start * image.Width / width];
                int end = start + 1;
                // 같은 색이 이어지는 오른쪽 끝을 찾는다.
                while (end < width && image.Pixels[source + end * image.Width / width] == color) end++;
                if (color != 0) target.Fill(new(x + start, y + row, x + end, y + row + 1), color, checker);
                start = end;
            }
        }
    }

    /// <summary>오른쪽·아래의 투명 여백을 잘라 낸다. 왼쪽·위쪽은 원문처럼 남긴다.</summary>
    private static TerrainBitmapImage Crop(TerrainBitmapImage image)
    {
        int lastX = 0, lastY = 0;
        // 마지막으로 색이 있는 열과 행을 찾는다.
        for (int y = 0; y < image.Height; y++)
        {
            // 한 행의 모든 열을 본다.
            for (int x = 0; x < image.Width; x++)
                if (image.Pixels[y * image.Width + x] != 0) { lastX = Math.Max(lastX, x); lastY = y; }
        }

        var pixels = new byte[(lastX + 1) * (lastY + 1)];
        // 남는 영역만 행 단위로 복사한다.
        for (int y = 0; y <= lastY; y++) Array.Copy(image.Pixels, y * image.Width, pixels, y * (lastX + 1), lastX + 1);
        return new(lastX + 1, lastY + 1, pixels);
    }

    /// <summary>오른쪽·아래를 뺀 사각형 안인지 판정한다.</summary>
    private static bool Contains(ScreenRect rect, int x, int y) => x >= rect.Left && x < rect.Right && y >= rect.Top && y < rect.Bottom;
}
