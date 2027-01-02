using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 시작 타이틀의 같은 표·번호·깊이와 실제 화면/시계 장치를 빌린다.
namespace Netstorm.Client;

/// <summary>cpppj/src/client/TitleBitmapLifetime.h의 전역 참조다. 일반 GIF 창의 저장소와 구별한다.</summary>
public sealed class TitleBitmapGlobals
{
    /// <summary>005c7c24의 같은 여덟 DWORD다. 반납 뒤에도 원래 토큰을 보존한다.</summary>
    public required Memory<uint> Bitmaps { get; init; }
    /// <summary>005c7c20의 현재 그림 번호다. 첫 Run이 -1을 쓴다.</summary>
    public required IntBox Current { get; init; }
    /// <summary>0054dc54의 현재 paint 깊이다. 예외에서 정상 감소를 합성하지 않는다.</summary>
    public required UIntBox PaintDepth { get; init; }
    /// <summary>매 사용 위치에서 읽는 현재 SCREENW다.</summary>
    public required Func<int> Width { get; init; }
    /// <summary>매 사용 위치에서 읽는 현재 SCREENH다.</summary>
    public required Func<int> Height { get; init; }
    /// <summary>0055b4d0의 같은 실제 프레임 게임 시각을 쓰는 장치다.</summary>
    public required Action<double> SetGameSeconds { get; init; }
}

/// <summary>원문의 같은 출력 치수 변수를 공유하는 GIF 적재다.</summary>
public delegate uint TitleBitmapLoad(string literal, ref int width, ref int height);

/// <summary>현재 raw 복사 인자다. 이미지 고유 치수로 stride나 source를 교정하지 않는다.</summary>
/// <param name="X">목적지 왼쪽이다.</param><param name="Y">목적지 위쪽이다.</param>
/// <param name="Bitmap">현재 표에서 읽은 실제 이미지 별칭이다.</param><param name="Stride">원문의 현재 행 폭이다.</param>
/// <param name="Source">오른쪽/아래가 배타적인 현재 원시 영역이다.</param>
public readonly record struct TitleBitmapCopy(int X, int Y, uint Bitmap, int Stride, ScreenRect Source);

/// <summary>도달한 효과만 요구하는 4ab3e0/4ab370/4ab2d0 장치다.</summary>
public sealed class TitleBitmapHooks
{
    /// <summary>435b30의 실제 메시지 처리다. 종료를 정상 State41로 바꾸지 않는다.</summary>
    public Action? Pump { get; init; }
    /// <summary>452f00(local,1)의 현재 입력 code다. release 처리는 실제 큐가 맡는다.</summary>
    public Func<uint>? Input { get; init; }
    /// <summary>460cd0의 정지 가능한 현재 게임 시각이다.</summary>
    public Func<double>? Game { get; init; }
    /// <summary>460d70의 매 호출 벽시각이다.</summary>
    public Func<double>? Wall { get; init; }
    /// <summary>4a14e0의 현재 화면 잠금이다.</summary>
    public Action? Lock { get; init; }
    /// <summary>4a1550의 현재 화면 잠금 반납이다.</summary>
    public Action? Unlock { get; init; }
    /// <summary>4a46d0의 현재 팔레트/화면 출력이다.</summary>
    public Action? Present { get; init; }
    /// <summary>4a16d0의 같은 화면 모드 flip이다.</summary>
    public Action? Flip { get; init; }
    /// <summary>현재 literal GIF를 읽고 같은 출력 치수를 쓰는 장치다.</summary>
    public TitleBitmapLoad? Load { get; init; }
    /// <summary>title00/06.col을 실제 clear1으로 적재하는 장치다.</summary>
    public Action<string>? Palette { get; init; }
    /// <summary>현재 잠긴 표면에 원시 인자를 복사한다.</summary>
    public Action<TitleBitmapCopy>? Copy { get; init; }
    /// <summary>현재 화면을 literal 색 번호로 채운다.</summary>
    public Action<ScreenRect, byte>? Fill { get; init; }
    /// <summary>같은 할당을 실제로 반납한다. 표를 0으로 쓰는 장치가 아니다.</summary>
    public Action<uint>? Release { get; init; }
    /// <summary>실행 앞의 현재 전체 viewport clip이다.</summary>
    public Action<ScreenRect>? Clip { get; init; }
    /// <summary>4a17c0의 현재 front 잠금이다.</summary>
    public Action? FrontLock { get; init; }
    /// <summary>4a17e0의 현재 front 잠금 반납이다.</summary>
    public Action? FrontUnlock { get; init; }
    /// <summary>현재 SCREEN stride를 그대로 받는 front 재출력이다.</summary>
    public Action<TitleBitmapCopy>? FrontCopy { get; init; }
}

/// <summary>cpppj/src/client/TitleBitmapLifetime.cpp의 순서·현재값 재조회·예외 접두를 보존한다.</summary>
public static class TitleBitmapLifetime
{
    /// <summary>현재 실행이 선택한 장치만 실제 도달 위치에서 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Title bitmap의 선택된 실제 장치 미연결");

    /// <summary>잠금 뒤 표를 읽고 같은 raw 치수로 중앙 복사→잠금 반납→출력→flip을 수행한다.</summary>
    private static void Display(TitleBitmapGlobals globals, TitleBitmapHooks hooks, int width, int height, int index)
    {
        Need(hooks.Lock)();
        Need(hooks.Copy)(new(unchecked(globals.Width() / 2 - width / 2), unchecked(globals.Height() / 2 - height / 2), globals.Bitmaps.Span[index], width, new(0, 0, width, height)));
        Need(hooks.Unlock)(); Need(hooks.Present)(); Need(hooks.Flip)();
    }

    /// <summary>signed ms의 0.001 곱과 deadline→pump→input 순서를 유지한다. 입력이면 true다.</summary>
    public static bool Wait(int milliseconds, TitleBitmapHooks hooks)
    {
        double end = milliseconds * 0.001 + Need(hooks.Wall)();
        // 기한에 도달하면 메시지와 입력을 더 소비하지 않는다.
        for (;;) { if (end <= Need(hooks.Wall)()) return false; Need(hooks.Pump)(); if (Need(hooks.Input)() != 0) return true; }
    }

    /// <summary>같은 여덟 칸의 표시·대기·반납을 수행한다. 예외에서 이미지/깊이/번호를 되돌리지 않는다.</summary>
    public static void Run(TitleBitmapGlobals globals, TitleBitmapHooks hooks)
    {
        if (globals.Bitmaps.Length != 8) throw new ArgumentOutOfRangeException(nameof(globals), "Title bitmap의 실제8DWORD 계약");
        globals.Current.Value = -1; globals.PaintDepth.Value = unchecked(globals.PaintDepth.Value + 1);
        Need(hooks.Clip)(new(0, 0, globals.Width(), globals.Height())); Need(hooks.Pump)();
        bool interrupted = Need(hooks.Input)() != 0; int width = 0, height = 0;
        if (!interrupted)
        {
            globals.Bitmaps.Span[0] = Need(hooks.Load)("title0.gif", ref width, ref height);
            Need(hooks.Palette)("title00.col"); Display(globals, hooks, width, height, 0); globals.Current.Value = 0;
            globals.SetGameSeconds(Need(hooks.Game)()); double end = Need(hooks.Wall)() + 3.0;
            globals.Bitmaps.Span[6] = Need(hooks.Load)("title6.gif", ref width, ref height);
            globals.Bitmaps.Span[7] = Need(hooks.Load)("title7.gif", ref width, ref height);
            // 추가 두 파일을 적재한 시간도 첫 3초의 기한에 포함한다.
            for (;;) { if (end <= Need(hooks.Wall)()) break; Need(hooks.Pump)(); if (Need(hooks.Input)() != 0) { interrupted = true; break; } }
            if (!interrupted)
            {
                Need(hooks.Palette)("title06.col");
                if (globals.Bitmaps.Span[6] != 0) { globals.Current.Value = 6; Display(globals, hooks, width, height, 6); }
                interrupted = Wait(3000, hooks);
                if (!interrupted) { if (globals.Bitmaps.Span[7] != 0) { globals.Current.Value = 7; Display(globals, hooks, width, height, 7); } _ = Wait(3000, hooks); }
            }
        }
        int screenWidth = 0, screenHeight = 0;
        // 반납 callback 뒤 매 반복에서 현재 화면 크기를 읽고 표의 stale 토큰은 보존한다.
        for (int index = 0; index < globals.Bitmaps.Length; index++)
        {
            uint token = globals.Bitmaps.Span[index]; if (token != 0) Need(hooks.Release)(token);
            screenWidth = globals.Width(); screenHeight = globals.Height();
        }
        Need(hooks.Lock)(); Need(hooks.Fill)(new(0, 0, screenWidth, screenHeight), 0); Need(hooks.Unlock)(); Need(hooks.Present)(); Need(hooks.Flip)();
        globals.PaintDepth.Value = unchecked(globals.PaintDepth.Value - 1);
    }

    /// <summary>WM_PAINT의 원래 분기를 실행한다. 현재 번호/표/화면 크기는 front 잠금 뒤 다시 읽는다.</summary>
    public static void Redraw(TitleBitmapGlobals globals, TitleBitmapHooks hooks)
    {
        if (globals.Current.Value == -1)
        {
            int width = globals.Width(), height = globals.Height(); Need(hooks.Lock)(); Need(hooks.Fill)(new(0, 0, width, height), 0); Need(hooks.Unlock)(); Need(hooks.Present)(); return;
        }
        Need(hooks.FrontLock)(); int index = globals.Current.Value;
        if (index < 0 || index >= 8) throw new ArgumentOutOfRangeException(nameof(globals), "Title 현재bitmap표의 실제 범위");
        uint token = globals.Bitmaps.Span[index];
        if (token != 0) Need(hooks.FrontCopy)(new(0, 0, token, globals.Width(), new(0, 0, globals.Width(), globals.Height())));
        Need(hooks.FrontUnlock)();
    }

    /// <summary>4b3500의 실제 next42/next+8c0만 쓰며 나머지136BYTE를 보존한다.</summary>
    public static void Request(Memory<byte> next)
    {
        if (next.Length != 144) throw new ArgumentOutOfRangeException(nameof(next), "Title 예약의 실제144BYTE 계약");
        BinaryPrimitives.WriteUInt32LittleEndian(next.Span, 42); BinaryPrimitives.WriteUInt32LittleEndian(next.Span[140..], 0);
    }
}
