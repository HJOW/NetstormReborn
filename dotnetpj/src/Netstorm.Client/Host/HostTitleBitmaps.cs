using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Core.Original;
using IndexedImage = Netstorm.Client.Display.IndexedImage;

// 일반 GIF 창과 구별한 타이틀의 실제 이미지·화면·반납 수명을 소유한다.
namespace Netstorm.Client.Host;

/// <summary>동기 타이틀이 실제 Host에서 빌리는 메시지·입력·시계·창 출력이다.</summary>
public sealed class TitleBitmapHostDevices
{
    /// <summary>같은 창의 실제 메시지 처리이며 종료는 제어 예외로 전달한다.</summary>
    public required Action Pump { get; init; }
    /// <summary>같은 실제 큐의 Pop(true).code다.</summary>
    public required Func<uint> Input { get; init; }
    /// <summary>정지 가능한 같은 게임 시각이다.</summary>
    public required Func<double> Game { get; init; }
    /// <summary>같은 실제 벽시각이다. 별도 시계를 전진시키지 않는다.</summary>
    public required Func<double> Wall { get; init; }
    /// <summary>같은 FrameTime.game에 현재 게임 시각을 쓴다.</summary>
    public required Action<double> SetGameSeconds { get; init; }
    /// <summary>논리 화면 업로드 뒤 같은 GPU 창을 실제로 표시한다.</summary>
    public required Action Display { get; init; }
}

/// <summary>cpppj/src/client/ClientTitleBitmaps.cpp의 여덟 칸·실제 픽셀과 Screen 장치 접합이다.</summary>
public sealed class HostTitleBitmaps : IDisposable
{
    /// <summary>같은 Client의 실제 화면이다.</summary>
    private readonly Screen _screen;
    /// <summary>같은 정적 문자열의 파일명 고리다.</summary>
    private readonly RawFileName _names;
    /// <summary>현재 FILE/치수/Decode 수명을 가진 실제 이미지 적재다.</summary>
    private readonly BackgroundGifImageLoad _load;
    /// <summary>현재 FILE 팔레트의 실제 clear1 적재다.</summary>
    private readonly Action<string, uint> _palette;
    /// <summary>Host의 실제 메시지/시계/출력 장치다.</summary>
    private readonly TitleBitmapHostDevices _devices;
    /// <summary>BSS0의 같은 여덟 원문 토큰이며 free 뒤 지우지 않는다.</summary>
    private readonly uint[] _bitmaps = new uint[8];
    /// <summary>같은 현재 그림 번호다.</summary>
    private readonly IntBox _current = new();
    /// <summary>같은 paint 선택 깊이다.</summary>
    private readonly UIntBox _paintDepth = new();
    /// <summary>생존한 실제 독립 이미지 할당만 보관한다.</summary>
    private readonly Dictionary<uint, IndexedImage> _images = [];
    /// <summary>CPP와 같은 실제 이미지 주소 별칭 시작값이다.</summary>
    private uint _next = 0x73000000;
    /// <summary>Game 반납 뒤 새 사용을 거부한다.</summary>
    private bool _disposed;
    /// <summary>현재 paint 깊이의 비영만 읽는다.</summary>
    public bool Active => _paintDepth.Value != 0;
    /// <summary>관측은 할당·대기·반납을 하지 않는다.</summary>
    public int ImageCount => _images.Count;
    /// <summary>원문 현재 번호이며 정상 반납 뒤에도 마지막 값을 보존한다.</summary>
    public int Current => _current.Value;
    /// <summary>현재 실제 여덟 토큰을 읽기만 한다.</summary>
    public ReadOnlyMemory<uint> Bitmaps => _bitmaps;
    /// <summary>같은 실제 paint가 정상 출력까지 완료된 관측 횟수다. 실행 여부를 대신하는 플래그가 아니다.</summary>
    public uint Redraws { get; private set; }
    /// <summary>장치만 빌리며 파일·표시·입력을 앞당기지 않는다.</summary>
    public HostTitleBitmaps(Screen screen, RawFileName names, BackgroundGifImageLoad load, Action<string, uint> palette, TitleBitmapHostDevices devices)
    {
        _screen = screen ?? throw new ArgumentNullException(nameof(screen)); _names = names ?? throw new ArgumentNullException(nameof(names));
        _load = load ?? throw new ArgumentNullException(nameof(load)); _palette = palette ?? throw new ArgumentNullException(nameof(palette)); _devices = devices ?? throw new ArgumentNullException(nameof(devices));
    }
    /// <summary>같은 실제 번호·깊이·화면 크기·프레임 쓰기 참조다.</summary>
    private TitleBitmapGlobals Globals() => new() { Bitmaps = _bitmaps, Current = _current, PaintDepth = _paintDepth, Width = () => _screen.Width, Height = () => _screen.Height, SetGameSeconds = _devices.SetGameSeconds };
    /// <summary>성공 적재 뒤에만 이미지 토큰을 할당하고 원래 출력 치수 쓰기를 보존한다.</summary>
    private uint Load(string literal, ref int width, ref int height)
    {
        IndexedImage image = _load(TitleBitmapFiles.FormatPath(_names, literal), ref width, ref height);
        if (_next == 0x73ffffff) throw new OverflowException("Title bitmap 실제주소별칭소진");
        uint token = _next++; _images.Add(token, image); return token;
    }
    /// <summary>원문 raw stride/영역을 복사하며 큰 창 front의 할당 밖 읽기만 같은 완성 화면 재출력으로 연결한다.</summary>
    private void Copy(TitleBitmapCopy copy, bool front)
    {
        IndexedImage image = _images[copy.Bitmap];
        if (front && copy.X == 0 && copy.Y == 0 && copy.Stride == _screen.Width && copy.Source == new ScreenRect(0, 0, _screen.Width, _screen.Height)
            && (ulong)_screen.Width * (ulong)_screen.Height > (ulong)image.Indices.Length)
        {
            // CPP의 현대 DIB 경계와 같다. 그림 밖 힙을 padding하거나 중앙 배치를 다시 합성하지 않는다.
            _screen.Update(new(0, 0, _screen.Width, _screen.Height)); _devices.Display(); return;
        }
        if (front) _screen.Lock();
        try
        {
            _screen.BlitBuffer(copy.X, copy.Y, image.Indices, copy.Stride, copy.Source);
            // 「향상된 에셋」이 켜져 있으면 같은 그림의 두 배 그림을 함께 표시한다. 2026-12-25 DN-ENH-3
            if (_screen.Enhanced.Enabled && _screen.Enhanced.PictureOf(image.Indices) is { } picture)
                _screen.EnhancePicture(picture, copy.X - copy.Source.Left, copy.Y - copy.Source.Top, image.Width, image.Height,
                    new(copy.X, copy.Y, copy.X + copy.Source.Right - copy.Source.Left, copy.Y + copy.Source.Bottom - copy.Source.Top));
        }
        catch { if (front) _screen.Unlock(); throw; }
        if (front) { _screen.Unlock(); _screen.Update(new(0, 0, _screen.Width, _screen.Height)); _devices.Display(); }
    }
    /// <summary>같은 clip을 보존해 전체 논리 화면과 실제 창을 출력한다.</summary>
    private void Present()
    {
        ScreenRect clip = _screen.Clip; _screen.Update(new(0, 0, _screen.Width, _screen.Height));
        _screen.SetClip(clip.Left, clip.Top, clip.Right, clip.Bottom); _devices.Display();
    }
    /// <summary>현행 Screen은 창/호환 전체화면이다. 미복원 독점 flipping을 빈 성공으로 처리하지 않는다.</summary>
    private void Flip() { if ((_screen.Flags & ScreenMode.Flipping) != 0) throw new InvalidOperationException("Title DirectDraw flip 장치 미복원"); }
    /// <summary>도달 위치에서 같은 실제 장치를 실행한다.</summary>
    private TitleBitmapHooks Hooks() => new()
    {
        Pump = _devices.Pump, Input = _devices.Input, Game = _devices.Game, Wall = _devices.Wall,
        Clip = rect => _screen.SetClip(rect.Left, rect.Top, rect.Right, rect.Bottom), Lock = () => _screen.Lock(), Unlock = _screen.Unlock,
        Present = Present, Flip = Flip, Load = Load, Palette = literal => _palette(TitleBitmapFiles.FormatPath(_names, literal), 1),
        Copy = copy => Copy(copy, false), Fill = _screen.FillRect,
        Release = token => { if (!_images.Remove(token)) throw new InvalidOperationException("Title 같은 이미지 할당 반납 누락"); },
        FrontLock = () => { if ((_screen.Flags & 3) == 3) _screen.Lock(); }, FrontUnlock = () => { if ((_screen.Flags & 3) == 3) _screen.Unlock(); }, FrontCopy = copy => Copy(copy, true),
    };
    /// <summary>큰 부모를 실행하며 예외를 정상 반납/paint 깊이 감소로 바꾸지 않는다.</summary>
    public void Run() { ObjectDisposedException.ThrowIf(_disposed, this); TitleBitmapLifetime.Run(Globals(), Hooks()); }
    /// <summary>같은 bitmap owner로 현재 paint를 재출력한다.</summary>
    public void Redraw() { ObjectDisposedException.ThrowIf(_disposed, this); TitleBitmapLifetime.Redraw(Globals(), Hooks()); Redraws = unchecked(Redraws + 1); }
    /// <summary>Game 종료에서 남은 실제 이미지 할당만 반납하며 원문의 전역 값을 고치지 않는다.</summary>
    public void Dispose() { if (_disposed) return; _images.Clear(); _disposed = true; }
}
