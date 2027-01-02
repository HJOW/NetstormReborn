using System.Buffers.Binary;
using System.Numerics;
using Netstorm.Client.Display;
using Netstorm.Core.Original;
using Netstorm.Three.Scene;

// 모델이 없는 객체와 전투 효과, 체력 막대를 원본 그림 그대로 3D 공간에 세우는 부분이다. 2027-01-02 TP-2에서 추가했다.
namespace Netstorm.Client.Host;

public sealed partial class WorldView3D : ISpriteSink
{
    /// <summary>모델이 없어 원본 그림으로 세울 객체다.</summary>
    /// <param name="Sid">객체 번호다.</param>
    /// <param name="Type">객체의 타입 번호다.</param>
    /// <param name="Anchor">발자국 한가운데의 3D 위치다.</param>
    /// <param name="Pixel">같은 점의 2D 월드 픽셀이다.</param>
    /// <param name="Modeled">모델이 있어 체력 막대 같은 표시만 그릴지다.</param>
    /// <param name="Flat">세우지 않고 바닥에 눕힐지다.</param>
    /// <param name="Frames">모델이 있어도 원본 그림으로 함께 그릴 앞쪽 그림의 수다.</param>
    private readonly record struct SpriteObject(int Sid, int Type, Vector3 Anchor, Vector2 Pixel, bool Modeled, bool Flat = false, int Frames = 0);

    /// <summary>그림 조각을 카메라 쪽으로 당기는 거리(칸)다. 화면 위치는 그대로이고 땅이나 모델에 파묻히지 않는다.</summary>
    private const float SpriteBias = 3, BarBias = 9;
    /// <summary>날아가는 발사체를 띄울 높이다.</summary>
    private const float ShotHeight = 1.1f;

    /// <summary>이번 프레임에 그림으로 세울 객체다.</summary>
    private readonly List<SpriteObject> _sprites = [];
    /// <summary>이번 프레임의 그림판에 이미 올린 그림이다.</summary>
    private readonly Dictionary<(IndexedImage Image, int Colors), (int X, int Y)> _packed = [];
    /// <summary>그림판의 다음 자리와 지금 줄의 높이다.</summary>
    private int _packX, _packY, _packRow;
    /// <summary>지금 그리는 객체다.</summary>
    private SpriteObject _current;
    /// <summary>원본 그리기가 쓰는 카메라와, 체력 표시 등에 쓰는 타입 번호다.</summary>
    private SpriteDrawState _spriteState = new();
    /// <summary>그림 조각의 오른쪽과 위쪽 방향이다.</summary>
    private Vector3 _spriteRight, _spriteUp;

    /// <summary>그림으로 세울 객체를 모두 원본 그리기에 넘겨 그림 조각을 받는다. <see cref="Build"/> 뒤에 부른다.</summary>
    /// <param name="renderer">원본 객체 그리기다.</param>
    /// <param name="state">원본 그리기의 상태다.</param>
    /// <param name="stride">객체 하나의 토큰 간격이다.</param>
    /// <param name="pool">객체 저장소다.</param>
    public void AddSprites(SpriteWorldRenderer renderer, SpriteDrawState state, uint stride, RawSidPool pool)
    {
        _spriteState = state;
        renderer.Sink = this;
        // 원본은 클립 밖도 부를 수 있으므로 작은 버퍼를 넘긴다. 실제 픽셀은 이 버퍼에 쓰이지 않는다
        foreach (SpriteObject item in _sprites)
        {
            _current = item;
            ReadOnlySpan<byte> raw = pool.Slot(item.Sid);
            renderer.Draw(new RenderCollectionEntry(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), (uint)item.Sid * stride, 0, 0, 0), _scratch, 16, 16, new ScreenRect(0, 0, 16, 16));
        }
        renderer.Sink = null;
    }

    /// <summary>원본 그리기에 넘기는 빈 버퍼다.</summary>
    private readonly byte[] _scratch = new byte[256];

    /// <summary>그림 조각을 모으기 시작한다.</summary>
    private void BeginSprites()
    {
        _sprites.Clear();
        _packed.Clear();
        (_packX, _packY, _packRow) = (0, 0, 0);
        Matrix4x4 view = Camera.View;
        _spriteRight = new Vector3(view.M11, view.M21, view.M31);
        _spriteUp = new Vector3(view.M12, view.M22, view.M32);
    }

    /// <summary>그림판에서 빈 자리를 얻는다.</summary>
    /// <param name="width">너비다.</param>
    /// <param name="height">높이다.</param>
    /// <returns>왼쪽 위 자리다. 가득 찼으면 null이다.</returns>
    private (int X, int Y)? Reserve(int width, int height)
    {
        if (width <= 0 || height <= 0 || width > SceneFrame.AtlasSize) return null;
        if (_packX + width > SceneFrame.AtlasSize) (_packX, _packY, _packRow) = (0, _packY + _packRow, 0);
        if (_packY + height > SceneFrame.AtlasSize) return null;
        var place = (_packX, _packY);
        (_packX, _packRow) = (_packX + width, Math.Max(_packRow, height));
        Frame.AtlasRows = Math.Max(Frame.AtlasRows, _packY + height);
        return place;
    }

    /// <summary>모퉁이 네 개로 사각형 하나를 더한다.</summary>
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, (int X, int Y, int Width, int Height) source, uint color, float bias)
    {
        // 카메라 쪽으로 당긴다. 시선 위에서 움직이므로 화면 위치는 그대로다
        Vector3 eye = Frame.CameraPosition;
        float pull = 1 - bias / MathF.Max(bias * 2, Vector3.Distance(eye, a));
        (a, b, c, d) = (eye + (a - eye) * pull, eye + (b - eye) * pull, eye + (c - eye) * pull, eye + (d - eye) * pull);
        // 오른쪽·아래 끝이 옆 그림의 첫 점으로 넘어가지 않게 조금 줄인다
        float left = source.X, top = source.Y, right = source.X + source.Width - 0.01f, bottom = source.Y + source.Height - 0.01f;
        var list = Frame.Billboards;
        list.Add(new(a, left, top, color)); list.Add(new(b, right, top, color)); list.Add(new(c, left, bottom, color));
        list.Add(new(b, right, top, color)); list.Add(new(d, right, bottom, color)); list.Add(new(c, left, bottom, color));
    }

    /// <summary>기준점에서 픽셀만큼 떨어진 사각형을 카메라를 바라보게 세운다.</summary>
    private void Stand(Vector3 anchor, float left, float top, float right, float bottom, (int X, int Y, int Width, int Height) source, uint color, float bias)
    {
        // 16픽셀이 한 칸이다
        Vector3 Corner(float x, float y) => anchor + _spriteRight * (x / 16) - _spriteUp * (y / 16);
        Quad(Corner(left, top), Corner(right, top), Corner(left, bottom), Corner(right, bottom), source, color, bias);
    }

    /// <inheritdoc/>
    void ISpriteSink.Image(IndexedImage image, ShapeFrame frame, SpriteShapeRequest request, byte[]? colors)
    {
        SpriteDrawState state = _spriteState;
        bool mark = request.Type == state.StatusType || request.Type == state.AbstractStatusType || request.Type == state.CostType || request.Type == state.MarkerType || Array.IndexOf(state.TimerTypes, request.Type) >= 0;
        bool extra = _current.Modeled && request.Type == _current.Type && request.Frame < _current.Frames;
        if (request.Mode == SpriteShapeMode.Shadow || (_current.Modeled && !extra && (!mark || request.Type == _current.Type))) return;
        int tone = 0;
        // 색 대응표가 다르면 다른 그림으로 친다
        if (colors is not null) { var hash = new HashCode(); hash.AddBytes(colors); tone = hash.ToHashCode(); }
        if (!_packed.TryGetValue((image, tone), out var place))
        {
            if (Reserve(image.Width, image.Height) is not { } free) return;
            byte[] atlas = Frame.Atlas;
            // 비치는 점은 투명 번호로, 나머지는 대응표를 거쳐 옮긴다
            for (int y = 0; y < image.Height; y++)
            {
                int to = (free.Y + y) * SceneFrame.AtlasSize + free.X;
                // 한 줄의 점을 차례로 옮긴다
                for (int x = 0; x < image.Width; x++, to++)
                {
                    int from = y * image.Width + x;
                    atlas[to] = image.Opacity[from] == 0 ? SceneFrame.AtlasKey : colors is null ? image.Indices[from] : colors[image.Indices[from]];
                }
            }
            _packed[(image, tone)] = place = free;
        }
        float scaleX = request.Scaled ? request.ScaleX / 65536f : 1, scaleY = request.Scaled ? request.ScaleY / 65536f : 1;
        float left = request.Position.X + state.CameraX + frame.Rect.Left * scaleX - _current.Pixel.X, top = request.Position.Y + state.CameraY + frame.Rect.Top * scaleY - _current.Pixel.Y;
        if (_current.Flat)
        {
            // 원본이 바닥에 그린 표시는 같은 월드 픽셀 자리에 눕힌다
            Vector3 Ground(float x, float y) => new((_current.Pixel.X + x) / 16, 0.05f, (_current.Pixel.Y + y) / 11);
            float right = left + image.Width * scaleX, bottom = top + image.Height * scaleY;
            Quad(Ground(left, top), Ground(right, top), Ground(left, bottom), Ground(right, bottom), (place.X, place.Y, image.Width, image.Height), 0, 0.15f);
            return;
        }
        Stand(_current.Anchor, left, top, left + image.Width * scaleX, top + image.Height * scaleY, (place.X, place.Y, image.Width, image.Height), 0, mark ? BarBias : extra ? 0.05f : SpriteBias);
    }

    /// <inheritdoc/>
    void ISpriteSink.Line(ScreenPoint first, ScreenPoint last, uint color) { } // 선택 모서리 대신 지면의 고리를 쓴다

    /// <inheritdoc/>
    void ISpriteSink.Fill(ScreenRect rect, uint color)
    {
        float x = _spriteState.CameraX - _current.Pixel.X, y = _spriteState.CameraY - _current.Pixel.Y;
        _fillOrder += 0.02f;
        Stand(_current.Anchor, rect.Left + x, rect.Top + y, rect.Right + x, rect.Bottom + y, default, (color & 255) + 1, BarBias + _fillOrder);
    }

    /// <summary>같은 자리에 겹쳐 그리는 막대가 그린 순서대로 앞에 오게 하는 값이다.</summary>
    private float _fillOrder;

    /// <summary>미리 그려 둔 효과 하나를 더한다.</summary>
    /// <param name="parent">효과가 붙은 객체다.</param>
    /// <param name="left">효과의 왼쪽 월드 픽셀이다.</param>
    /// <param name="top">효과의 위쪽 월드 픽셀이다.</param>
    /// <param name="width">너비다.</param>
    /// <param name="height">높이다.</param>
    /// <param name="pixels">효과를 그린 8비트 화면이다. 왼쪽 위부터 쓴다.</param>
    /// <param name="pitch">화면 한 줄의 바이트 수다.</param>
    /// <param name="key">비어 있는 점의 번호다.</param>
    /// <param name="beam">두 점을 잇는 광선이면 참이다. 지면과 나란히 눕혀 끝점이 상대에게 닿게 한다.</param>
    /// <param name="lift">효과를 띄울 높이다.</param>
    public void AddEffect(ReadOnlySpan<byte> parent, int left, int top, int width, int height, ReadOnlySpan<byte> pixels, int pitch, byte key, bool beam, float lift)
    {
        int right = -1, low = -1, first = width, high = height;
        // 실제로 그려진 범위만 그림판에 올린다
        for (int y = 0; y < height; y++)
        {
            ReadOnlySpan<byte> row = pixels.Slice(y * pitch, width);
            int from = row.IndexOfAnyExcept(key);
            if (from < 0) continue;
            (first, right) = (Math.Min(first, from), Math.Max(right, row.LastIndexOfAnyExcept(key)));
            (high, low) = (Math.Min(high, y), y);
        }
        if (right < 0) return;
        (width, height, left, top) = (right - first + 1, low - high + 1, left + first, top + high);
        if (Reserve(width, height) is not { } place) return;
        // 줄마다 옮긴다. 비어 있는 번호와 그림판의 투명 번호는 같다
        for (int y = 0; y < height; y++) pixels.Slice((high + y) * pitch + first, width).CopyTo(Frame.Atlas.AsSpan((place.Y + y) * SceneFrame.AtlasSize + place.X));
        var source = (place.X, place.Y, width, height);
        if (beam)
        {
            Vector3 Ground(float x, float y) => new(x / 16, lift, y / 11);
            Quad(Ground(left, top), Ground(left + width, top), Ground(left, top + height), Ground(left + width, top + height), source, 0, SpriteBias);
            return;
        }
        float px = BinaryPrimitives.ReadSingleLittleEndian(parent[14..]), py = BinaryPrimitives.ReadSingleLittleEndian(parent[18..]);
        Stand(new Vector3(px, lift, py), left - px * 16, top - py * 11, left + width - px * 16, top + height - py * 11, source, 0, SpriteBias);
    }

    /// <summary>효과가 카메라에 보일 만한 곳인지다.</summary>
    /// <param name="x">월드 가로 픽셀이다.</param>
    /// <param name="y">월드 세로 픽셀이다.</param>
    public bool Near(float x, float y)
    {
        Vector4 clip = Vector4.Transform(new Vector4(x / 16, 0, y / 11, 1), Frame.View * Frame.Projection);
        return clip.W > 0 && MathF.Abs(clip.X) < clip.W * 1.4f && MathF.Abs(clip.Y) < clip.W * 1.4f;
    }
}
