using Netstorm.Client.Display;
using Netstorm.Core.Rules;

// 실제 커서 리소스와 현재 화면 팔레트의 소프트웨어 캡처를 재사용한다.
namespace Netstorm.Client.Host;

/// <summary>커서 모양별 그림을 보관하고 화면 팔레트가 바뀌면 다시 캡처한다.</summary>
public sealed class SoftwareCursorCache
{
    /// <summary>현재 커서 모양의 원본 RT_CURSOR 바이트를 읽는 장치다.</summary>
    private readonly Func<GameCursor, byte[]> _load;
    /// <summary>현재 팔레트에서 만든 그림과 핫스팟이다.</summary>
    private readonly Dictionary<GameCursor, (IndexedImage Image, ScreenPoint Hotspot)> _images = [];
    /// <summary>그림을 만든 당시의 BGRX 색을 값으로 보존한다.</summary>
    private ScreenColor[]? _palette;

    /// <summary>실제 커서 리소스를 읽는 장치를 연결한다.</summary>
    /// <param name="load">커서 번호에 해당하는 리소스를 읽는다.</param>
    public SoftwareCursorCache(Func<GameCursor, byte[]> load) => _load = load ?? throw new ArgumentNullException(nameof(load));

    /// <summary>현재 색이 유지되면 같은 그림을 빌리고 달라지면 현재 모양부터 다시 만든다.</summary>
    /// <param name="cursor">현재 원본 커서 번호다.</param>
    /// <param name="palette">사용 시점의 화면 팔레트 256색이다.</param>
    /// <returns>현재 그림과 핫스팟이다.</returns>
    public (IndexedImage Image, ScreenPoint Hotspot) Get(GameCursor cursor, ReadOnlySpan<ScreenColor> palette)
    {
        _ = GameCursors.ImageResource(cursor);
        if (palette.Length != 256) throw new ArgumentException("소프트웨어 커서에 256색 팔레트가 필요합니다", nameof(palette));
        if (_palette is null || !palette.SequenceEqual(_palette)) { _palette = palette.ToArray(); _images.Clear(); }
        if (!_images.TryGetValue(cursor, out var captured))
        {
            byte[] bytes = _load(cursor) ?? throw new InvalidOperationException("소프트웨어 커서의 실제 리소스 없음");
            captured = WindowsSoftwareCursorCapture.Capture(bytes, palette); _images.Add(cursor, captured);
        }
        return captured;
    }
}
