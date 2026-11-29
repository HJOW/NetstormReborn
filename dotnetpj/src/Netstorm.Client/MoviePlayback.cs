using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 영상 해제 장치와 원문 입력·팔레트·idle 순서를 분리한다.
namespace Netstorm.Client;

/// <summary>같은 MovieGump의 현재 DWORD·BGR0 팔레트·내부 원시 사각형이다.</summary>
public sealed class MoviePlaybackState
{
    /// <summary>종료 뒤 현재 값이 비영이면 실제 Kill을 요청한다.</summary>
    public uint AutoKill;
    /// <summary>게임/갱신 정지 두 깊이를 함께 빌리는 옵션이다.</summary>
    public uint Freeze;
    /// <summary>원문 로그가 복귀해야1이 되는 새 팔레트 대기다.</summary>
    public uint PalettePending;
    /// <summary>영상이 해제한 현재 RGB를 변환한 원문256색 BGR0다.</summary>
    public readonly ScreenColor[] Palette = new ScreenColor[256];
    /// <summary>원래 해상도의 Gump 내부 영상 사각형이다.</summary>
    public ScreenRect Image;
}
/// <summary>현재 디코더/트리/Renderer를 원문 위치마다 읽는 실제 장치다.</summary>
public sealed class MoviePlaybackHooks
{
    /// <summary>현재 마지막 프레임 판정이다.</summary>
    public Func<bool>? AtEnd { get; init; }
    /// <summary>현재 SDK/PCM 시계의 대기 판정이다.</summary>
    public Func<bool>? Wait { get; init; }
    /// <summary>현재 해제 프레임의 팔레트 변경이다.</summary>
    public Func<bool>? PaletteChanged { get; init; }
    /// <summary>현재 실제 RGB768BYTE다.</summary>
    public Func<ReadOnlyMemory<byte>>? Palette { get; init; }
    /// <summary>현재 프레임의 실제 픽셀/PCM 공개다.</summary>
    public Action? DoFrame { get; init; }
    /// <summary>다음 압축 프레임 준비다.</summary>
    public Action? NextFrame { get; init; }
    /// <summary>실제 영상 종료/화면·정지 복원이다.</summary>
    public Action? End { get; init; }
    /// <summary>같은 공통 트리의 지연 삭제 요청이다.</summary>
    public Action? Kill { get; init; }
    /// <summary>팔레트 복사 뒤 pending 쓰기 전 진단이다.</summary>
    public Action? PaletteLog { get; init; }
    /// <summary>현재 부모 누적 위치다.</summary>
    public Func<ScreenPoint>? Origin { get; init; }
    /// <summary>다음 실제 dirty 사각형이며 끝이면null이다.</summary>
    public Func<ScreenRect?>? NextRect { get; init; }
    /// <summary>원래 사각형과 flags4를 같은 Renderer에 전달한다.</summary>
    public Action<ScreenRect, uint>? Invalidate { get; init; }
    /// <summary>잘못된 옵션 번호의 로그다. 상태를 바꾸지 않는다.</summary>
    public Action<uint>? InvalidOption { get; init; }
}
/// <summary>MoviePlayback.cpp의 옵션·입력·현재값 재조회·부분효과를 보존한다.</summary>
public static class MoviePlayback
{
    /// <summary>도달한 실제 장치만 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("MovieGump의 선택된 실제 장치 미연결");
    /// <summary>원문 옵션1/2를0/1로 정규화하고 다른 번호는 진단만 실행한다.</summary>
    public static void SetOption(MoviePlaybackState state, uint option, uint value, MoviePlaybackHooks hooks)
    {
        if (option == 1) state.AutoKill = value != 0 ? 1u : 0;
        else if (option == 2) state.Freeze = value != 0 ? 1u : 0;
        else Need(hooks.InvalidOption)(option);
    }
    /// <summary>ESC/Space 누름과 원문 마스크의 두 마우스 버튼만 종료한다.</summary>
    public static uint Handle(MoviePlaybackState state, uint input, MoviePlaybackHooks hooks)
    {
        uint code = input & 0x03ffffff; bool pointer = code is 0x10000 or 0x20000;
        bool key = (input & 0x02000000) == 0 && code is 0x1b or 0x20;
        if (!pointer && !key) return 0;
        Need(hooks.End)(); if (state.AutoKill != 0) Need(hooks.Kill)(); return 1;
    }
    /// <summary>실제 RGB256색 전체를 BGR0로 복사하고 진단 정상 복귀 뒤에만 pending을 쓴다.</summary>
    public static void UpdatePalette(MoviePlaybackState state, ReadOnlySpan<byte> rgb, MoviePlaybackHooks hooks)
    {
        if (rgb.Length != 768) throw new ArgumentException("영상의 실제 RGB768BYTE 필요", nameof(rgb));
        // 모든 색과 예약BYTE를 원문 순서로 새로 작성한다.
        for (int index = 0; index < 256; index++) state.Palette[index] = new(rgb[index * 3 + 2], rgb[index * 3 + 1], rgb[index * 3], 0);
        Need(hooks.PaletteLog)(); state.PalettePending = 1;
    }
    /// <summary>한 idle에 최대 한 프레임을 공개하며 예외 뒤 dirty/palette/종료 효과를 되돌리지 않는다.</summary>
    public static void Idle(MoviePlaybackState state, UIntBox dirtyOverride, MoviePlaybackHooks hooks)
    {
        if (!Need(hooks.AtEnd)())
        {
            if (Need(hooks.Wait)()) return;
            if (Need(hooks.PaletteChanged)()) UpdatePalette(state, Need(hooks.Palette)().Span, hooks);
            Need(hooks.DoFrame)(); ScreenPoint origin = Need(hooks.Origin)(); dirtyOverride.Value = 1;
            // 현재 디코더의 모든 사각형을 소비하며 각 callback 뒤 내부 위치를 다시 읽는다.
            while (Need(hooks.NextRect)() is { } rect)
            {
                int x = unchecked(state.Image.Left + origin.X), y = unchecked(state.Image.Top + origin.Y);
                Need(hooks.Invalidate)(new(unchecked(rect.Left + x), unchecked(rect.Top + y), unchecked(rect.Right + x), unchecked(rect.Bottom + y)), 4);
            }
            dirtyOverride.Value = 0;
            if (!Need(hooks.AtEnd)()) { Need(hooks.NextFrame)(); return; }
        }
        Need(hooks.End)(); if (state.AutoKill != 0) Need(hooks.Kill)();
    }
}
