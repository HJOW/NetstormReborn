// DrawWater 일반 명령의 원문 이름표를 같은 Client 상태에 연결한다.
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 DrawWaterCommandInput, DrawWaterHooks, RawDrawWater 형식이 있다.
namespace Netstorm.Client.Input;

// 일반 물결 배경 선택과 구별되는 원문의 진단 사각형 표시 명령이다.
public static class DrawWaterCommandInput
{
    /// <summary>00542760의 실제 명령이며 기본 메뉴 항목을 추가하지 않는다.</summary>
    /// <remarks>사용법은 이름 조회 때 비교한다. cpppj client/DrawWater.h와 같고 GameMenuCommands.DrawWaterCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint DrawWaterCommand = 0x0200001au;

    /// <summary>실제 원문 이름표의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>소문자로 바꾼 앞부분이다.</returns>
    /// <remarks>사용법은 이름 조회 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static string LowerHead(string name)
    {
        int end = name.IndexOf('\0');
        string head = end < 0 ? name : name.Substring(0, end);
        char[] lowered = new char[head.Length];
        // 명령 이름의 첫 부분을 ASCII 소문자로 바꾼다.
        for (int index = 0; index < head.Length; index++)
        {
            char value = head[index];
            lowered[index] = value is >= 'A' and <= 'Z' ? (char)(value + 32) : value;
        }

        return new(lowered);
    }

    /// <summary>실제 원문 이름표의 ASCII 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>DrawWater 명령값이며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint DrawWaterScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return LowerHead(name) == "drawwater" ? DrawWaterCommand : 0xffffffffu;
    }

    /// <summary>원문은 현재 비영 전체 DWORD를 0으로 만들며 redraw 저장소가 flag 저장소보다 먼저다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="enabled">현재 진단 표시 DWORD이며 호출자가 보관한다.</param>
    /// <param name="worldRedraw">같은 월드 다시 그리기 DWORD이며 호출자가 보관한다.</param>
    /// <returns>DrawWater 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchDrawWater(InputEvent input, ref uint enabled, ref uint worldRedraw)
    {
        if ((input.Code & 0x03ffffffu) != DrawWaterCommand)
        {
            return false;
        }

        if ((input.Code & InputCode.Release) != 0)
        {
            return true;
        }

        uint next = enabled == 0 ? 1u : 0u;
        worldRedraw = 1;
        enabled = next;
        return true;
    }

    /// <summary>signed overflow 없이 원문 하위 DWORD를 유지한다.</summary>
    /// <param name="value">더할 signed 값이다.</param>
    /// <param name="delta">더할 DWORD 감김 값이다.</param>
    /// <returns>감김 합이다.</returns>
    /// <remarks>사용법은 투영 좌표·오른쪽/아래 계산 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static int Add(int value, uint delta) => unchecked((int)(unchecked((uint)value) + delta));

    /// <summary>투영 좌표·반크기 빼기다.</summary>
    /// <param name="value">뺄 signed 값이다.</param>
    /// <param name="delta">뺄 signed 값이다.</param>
    /// <returns>감김 차이다.</returns>
    /// <remarks>사용법은 표시 사각형 계산 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static int Sub(int value, int delta) => unchecked((int)(unchecked((uint)value) - unchecked((uint)delta)));

    /// <summary>원문 divide trap을 정상 가시영역으로 숨기지 않는다.</summary>
    /// <param name="value">나눌 값이다.</param>
    /// <param name="denominator">나눌 분모다.</param>
    /// <returns>signed 몫이다.</returns>
    /// <remarks>사용법은 가시영역 계산 때 호출한다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static int Divide(int value, int denominator)
    {
        if (denominator == 0 || (value == int.MinValue && denominator == -1))
        {
            throw new DivideByZeroException("DrawWater의 원문 viewport IDIV 예외");
        }

        return value / denominator;
    }

    /// <summary>41d770/41d7a0의 두 float 저장 및 최종 ftol이다.</summary>
    /// <param name="value">바꿀 정수 좌표다.</param>
    /// <param name="upper">오른쪽·아래면 참이다.</param>
    /// <returns>절삭한 정수 좌표다.</returns>
    /// <remarks>사용법은 finder 영역 계산 때 호출한다. 큰 정수의 선행 float32 반올림도 보존한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static int FinderCoordinate(int value, bool upper)
    {
        float first = (float)value;
        float snapped = (float)RawCameraView.FtolLow((double)first + (upper ? (double)BitConverter.UInt32BitsToSingle(0x3f7fff58u) : 0.0));
        return RawCameraView.FtolLow(snapped);
    }

    /// <summary>ftol은 분수 원점을 절삭한 값이며 오른쪽/아래는 원문 signed 나눗셈 후 DWORD로 더한다.</summary>
    /// <param name="renderer">현재 Renderer view다.</param>
    /// <param name="width">전체 화면 폭이다.</param>
    /// <param name="height">전체 화면 높이다.</param>
    /// <returns>현재 가시영역이다.</returns>
    /// <remarks>사용법은 표시 진입 때 읽는다. snapshot 대신 현재 Renderer view와 전체 화면 폭·높이를 읽는다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static ScreenRect DrawWaterVisibleArea(RawCameraViewState renderer, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        int top = RawCameraView.FtolLow(BitConverter.UInt32BitsToSingle(renderer.WorldBits[1]));
        int bottom = Add(top, unchecked((uint)Divide(height, renderer.CellPixels[1])));
        int left = RawCameraView.FtolLow(BitConverter.UInt32BitsToSingle(renderer.WorldBits[0]));
        return new ScreenRect(left, top, Add(left, unchecked((uint)Divide(width, renderer.CellPixels[0]))), bottom);
    }

    /// <summary>큰 정수의 선행 float32 반올림도 보존하며 finder의 현재 보드 제한은 기존 Begin이 수행한다.</summary>
    /// <param name="visible">현재 가시영역이다.</param>
    /// <returns>finder 탐색 영역이다.</returns>
    /// <remarks>사용법은 표시 진입 때 호출한다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static SquidSearchArea DrawWaterFinderArea(ScreenRect visible) => new(FinderCoordinate(visible.Left, false), FinderCoordinate(visible.Top, false), FinderCoordinate(visible.Right, true), FinderCoordinate(visible.Bottom, true));

    /// <summary>원문 wrapper와 같은 상단/하단/왼쪽/오른쪽 순서이며 뒤 선이 같은 모서리를 다시 쓴다.</summary>
    /// <param name="point">투영한 화면점이다.</param>
    /// <param name="cellPixels">현재 칸 크기다.</param>
    /// <returns>세 겹 사각형 좌표다.</returns>
    /// <remarks>사용법은 이동 진단 표시 때 호출한다. 434970의 do-while 세 번 반복을 좌표 계산만으로 옮긴다. 감김은 부호 없는 DWORD 연산으로 정의된 동작으로 보존한다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static ScreenRect[] PathMarkerRectangles((int X, int Y) point, (int X, int Y) cellPixels)
    {
        // 음수도 비트 그대로 부호 없는 값으로 바꾼다.
        static uint Bits(int value) => unchecked((uint)value);
        // 부호 없는 값을 비트 그대로 부호 있는 정수로 바꾼다.
        static int Wrap(uint value) => unchecked((int)value);
        int right = point.X, bottom = point.Y, left = Wrap(Bits(point.X) - Bits(cellPixels.X)), top = Wrap(Bits(point.Y) - Bits(cellPixels.Y));
        var result = new ScreenRect[3];
        // 한 픽셀씩 안쪽으로 좁힌 사각형 세 개를 만든다.
        for (int index = 0; index < result.Length; index++)
        {
            bottom = Wrap(Bits(bottom) - 1u);
            right = Wrap(Bits(right) - 1u);
            top = Wrap(Bits(top) + 1u);
            left = Wrap(Bits(left) + 1u);
            result[index] = new ScreenRect(left, top, right, bottom);
        }

        return result;
    }

    /// <summary>원문 4a2270의 네 선을 기존 실제 VFX로 그린다.</summary>
    /// <param name="pixels">그릴 바이트 이미지다.</param>
    /// <param name="pitch">한 줄 바이트 수다.</param>
    /// <param name="height">이미지 높이다.</param>
    /// <param name="fullClip">전체 clip이다.</param>
    /// <param name="rectangle">그릴 사각형이다.</param>
    /// <param name="color">그릴 색이다.</param>
    /// <remarks>사용법은 표시 진입 때 호출한다. right/bottom -1을 감김으로 보존하고 역전/0폭을 임의 생략하지 않는다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void DrawWaterRectangle(Span<byte> pixels, int pitch, int height, ScreenRect fullClip, ScreenRect rectangle, uint color)
    {
        int right = Add(rectangle.Right, 0xffffffffu), bottom = Add(rectangle.Bottom, 0xffffffffu);
        VfxLine.DrawVfxLine(pixels, pitch, height, fullClip, new ScreenPoint(rectangle.Left, rectangle.Top), new ScreenPoint(right, rectangle.Top), color);
        VfxLine.DrawVfxLine(pixels, pitch, height, fullClip, new ScreenPoint(rectangle.Left, bottom), new ScreenPoint(right, bottom), color);
        VfxLine.DrawVfxLine(pixels, pitch, height, fullClip, new ScreenPoint(rectangle.Left, rectangle.Top), new ScreenPoint(rectangle.Left, bottom), color);
        VfxLine.DrawVfxLine(pixels, pitch, height, fullClip, new ScreenPoint(right, rectangle.Top), new ScreenPoint(right, bottom), color);
    }

    /// <summary>정렬되지 않은 실제 pool+0e/+12의 float다.</summary>
    /// <param name="slot">현재 물리 슬롯이다.</param>
    /// <param name="at">읽을 오프셋이다.</param>
    /// <returns>현재 float 비트다.</returns>
    /// <remarks>사용법은 후보 투영 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    internal static float Coordinate(ReadOnlySpan<byte> slot, int at)
    {
        uint value = 0;
        // 슬롯의 4바이트를 리틀 엔디언으로 합친다.
        for (int i = 0; i < 4; i++)
        {
            value |= (uint)slot[at + i] << (8 * i);
        }

        return BitConverter.UInt32BitsToSingle(value);
    }
}

/// <summary>실제 화면의 clip/외곽선/전체 viewport 출력만 장치에 위임한다.</summary>
public sealed class DrawWaterHooks
{
    /// <summary>004a1580은 각 객체의 초기 0폭·비대칭 사각형을 그대로 쓴다.</summary>
    /// <remarks>사용법은 후보마다 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<ScreenRect>? Clip { get; init; }

    /// <summary>004a2270의 네 선·임시 전체 clip·잠금과 복구다.</summary>
    /// <remarks>사용법은 후보마다 세 번 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<ScreenRect, uint>? Rectangle { get; init; }

    /// <summary>004a46d0의 전체 viewport 즉시 출력 및 현재 clip 복구다.</summary>
    /// <remarks>사용법은 순회 끝에서 한 번 호출한다. 후보가 0개여도 flag가 비영이면 실행한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? Present { get; init; }
}

/// <summary>실제 Pool/Hash/TYPE를 복제하지 않고 같은 현재 네 단계 영역 finder를 빌린다.</summary>
public sealed class RawDrawWater
{
    /// <summary>동일한 실제 객체·내용물 풀이다.</summary>
    /// <remarks>사용법은 영역 탐색 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly RawSidPool _pool;

    /// <summary>같은 장기 해시다.</summary>
    /// <remarks>사용법은 영역 탐색 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly RawSquidHash _hash;

    /// <summary>기존 finder가 현재 TYPE 발자국을 매 후보에서 다시 읽는다.</summary>
    /// <remarks>사용법은 영역 탐색 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>도달한 실제 화면 효과만 요구한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="value">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. flag 0·미선택 효과는 선행 요구하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("DrawWater 현재 화면 효과 미연결");

    /// <summary>현재 실제 저장소를 빌리며 게임/해시 상태를 생성하지 않는다.</summary>
    /// <param name="pool">동일한 실제 객체·내용물 풀이다.</param>
    /// <param name="hash">같은 장기 해시다.</param>
    /// <param name="types">현재 TYPE 표다.</param>
    /// <remarks>사용법은 표시 진입 전에 한 번 연결한다. 생성 자체는 순회·표시·상태 변경을 하지 않는다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public RawDrawWater(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentNullException.ThrowIfNull(types);
        _pool = pool; _hash = hash; _types = types;
    }

    /// <summary>전용 객체 bounds/지식/상태 필터를 추가하지 않고 실제 영역 탐색의 모든 현재 후보를 표시한다.</summary>
    /// <param name="renderer">현재 Renderer view다.</param>
    /// <param name="snapshot">현재 snapshot이다.</param>
    /// <param name="width">전체 화면 폭이다.</param>
    /// <param name="height">전체 화면 높이다.</param>
    /// <param name="enabled">현재 표시 DWORD다.</param>
    /// <param name="color">현재 색이다.</param>
    /// <param name="hooks">실제 화면 장치다.</param>
    /// <remarks>사용법은 표시 진입 때 호출한다. 원문 current의 다음 체인을 미리 저장하는 같은 네 단계 finder이며 free/dead/void를 새로 거르지 않는다. cpppj DrawWater.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public void Draw(RawCameraViewState renderer, RawCameraViewState snapshot, int width, int height, uint enabled, uint color, DrawWaterHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(hooks);
        if (enabled == 0)
        {
            return;
        }

        var finder = new RawSquidFinder(_pool, _hash, _types);
        SquidSearchArea area = DrawWaterCommandInput.DrawWaterFinderArea(DrawWaterCommandInput.DrawWaterVisibleArea(renderer, width, height));
        // 보이는 영역의 객체를 탐색해 화면 좌표로 옮겨 표시한다.
        for (int sid = finder.Begin(area, 0); sid != 0; sid = finder.Next())
        {
            ReadOnlySpan<byte> slot = _pool.Slot(sid);
            ScreenPoint point = RawCameraView.Project(snapshot, DrawWaterCommandInput.Coordinate(slot, 14), DrawWaterCommandInput.Coordinate(slot, 18));
            int halfX = snapshot.CellPixels[0] / 2, halfY = snapshot.CellPixels[1] / 2;
            var rectangle = new ScreenRect(unchecked(point.X - halfX), unchecked(point.Y - halfY), unchecked(point.X - halfX), unchecked(point.X - halfX));
            Need(hooks.Clip)(rectangle);
            // 사각형을 한 픽셀씩 넓혀 가며 세 겹의 테두리를 그린다.
            for (uint index = 0; index < 3; index++)
            {
                Need(hooks.Rectangle)(rectangle, color);
                rectangle = new ScreenRect(unchecked(rectangle.Left - 1), unchecked(rectangle.Top - 1), unchecked(rectangle.Right + 1), unchecked(rectangle.Bottom + 1));
            }
        }

        Need(hooks.Present)();
    }
}
