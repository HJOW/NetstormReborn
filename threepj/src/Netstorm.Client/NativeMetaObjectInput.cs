using System.Globalization;
using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 메타 객체 메뉴와 좌석 입력의 원문 4789b0/479390 본체를 처리한다.
namespace Netstorm.Client;

// 메타 객체 입력이 같은 CS와 현재 로컬 참가자 번호를 빌리는 실제 전역이다. 2026-12-07 H-1f3a3c에서 추가됐다.
public sealed class NativeMetaObjectInputGlobals
{
    /// <summary>같은 실제 CS와 투영·전투·참가자 기록이다. 호출 동안만 빌린다.</summary>
    /// <remarks>사용법은 객체 메뉴 본체에 현재 CS를 전달할 때 설정한다. 원문 `NativeMetaObjectInputGlobals::challenge`와 같다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public required ClientChallengeGlobals Challenge { get; init; }

    /// <summary>현재 실제 로컬 참가자 번호다. 원문 00540c70의 현재 소유자다.</summary>
    /// <remarks>사용법은 좌석·설명 분기에서 현재 참가자 기록을 조회할 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public required uint LocalOwner { get; init; }
}

// 메타 객체 입력이 도달한 위치에서만 요구하는 실제 하위 장치다. 2026-12-07 H-1f3a3c에서 추가됐다.
public sealed class NativeMetaObjectInputHooks
{
    /// <summary>참가자 메뉴를 현재 QA 참가자와 같은 실제 controlled 공장에 연다. 원문 4785f0이다.</summary>
    /// <remarks>사용법은 전투 섬이 아닐 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, ScreenPoint>? PlayerMenu { get; init; }

    /// <summary>현재 fancy controlled 메뉴를 생성한다. 원문 477ae0이다.</summary>
    /// <remarks>사용법은 오른쪽 메뉴·영역 메뉴 시작 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? Begin { get; init; }

    /// <summary>현재 객체 TYPE의 49af80 이름·언어 좁은 바이트 결과다.</summary>
    /// <remarks>사용법은 오른쪽 제목 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<string>? TypeName { get; init; }

    /// <summary>실제 제목이며 입력에 원문 개행이 포함된다. 원문 77ee0이다.</summary>
    /// <remarks>사용법은 개행 포함 제목을 전달할 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string>? Title { get; init; }

    /// <summary>54db38의 현재 캐시이며 NULL과 빈 문자열을 구별한다.</summary>
    /// <remarks>사용법은 도움말 행 작성 전후로 조회한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<string?>? HelpWord { get; init; }

    /// <summary>현재 원문 주소 식별자의 명령 DWORD다.</summary>
    /// <remarks>사용법은 0x542754/0x542ac0/0x5428a4/0x542a94 조회 때 호출한다. 미등록은 명시 실패한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, uint>? Command { get; init; }

    /// <summary>77cb0의 포함·활성1·강제0 행이다.</summary>
    /// <remarks>사용법은 도움말·설명·하강 행 작성 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string, uint, uint>? Item { get; init; }

    /// <summary>현재 CS+전투*124+101의 문자열 주소를 번역 전에 계산한다.</summary>
    /// <remarks>사용법은 설명 변경 행의 고리 표식 인자로 쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, uint>? DescriptionParameter { get; init; }

    /// <summary>현재 표시 바이트로 변환한 번역이다.</summary>
    /// <remarks>사용법은 변경 설명·영역 제목·하강 라벨 조회 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<string, string>? Translate { get; init; }

    /// <summary>현재 메뉴를 실제 객체와 원문 좌표에 부착하고 스택을 반납한다. 원문 75cf0이다.</summary>
    /// <remarks>사용법은 메뉴 완성 뒤 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, ScreenPoint>? Reference { get; init; }

    /// <summary>현재 snapshot의 역투영이다. 원문 497220이며 frame0 검사보다 먼저 호출한다.</summary>
    /// <remarks>사용법은 좌석 열·행 계산 전에 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<float, float, ScreenPoint>? Project { get; init; }

    /// <summary>현재 TYPE과 frame0의 원문 frameCheck 뒤 너비·높이·핫스팟X·Y다.</summary>
    /// <remarks>사용법은 좌석 셀 계산 때 호출한다. 배열은 정확 4원소다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, int[]>? FrameZero { get; init; }

    /// <summary>원문 cf960의 실제 Tell QueryLeaveJoinChalBattle이다.</summary>
    /// <remarks>사용법은 남의 전투 좌석을 고를 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string>? Query { get; init; }

    /// <summary>현재 입력 FIFO에 5428a4/0/포장값을 예약한다.</summary>
    /// <remarks>사용법은 자기 좌석·빈 전투 좌석을 고를 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, uint, uint>? Queue { get; init; }

    /// <summary>Metadisplay.cpp 복귀형 실제 진단이다.</summary>
    /// <remarks>사용법은 도움말 NULL 복귀 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string, string, uint>? Assertion { get; init; }
}

/// <summary>cpppj/src/client/NativeMetaObjectInput.cpp의 메타 명령 경계다.</summary>
public static class NativeMetaObjectInput
{
    /// <summary>원문 00540b88의 단일 읽기 전용 좌석표며 가운데는 좌석이 없다.</summary>
    /// <remarks>사용법은 열+행*3 인덱스로 좌석을 조회할 때 읽는다. 원문과 같은 순서다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static readonly uint[] Seats = [4, 1, 7, 2, 0xffffffffu, 3, 6, 0, 5];

    /// <summary>10.78 원본 주소에 해당하는 네 명령 DWORD를 반환한다.</summary>
    /// <param name="address">보호 실행 파일의 원본 명령 주소다.</param>
    /// <returns>등록된 명령이 없으면 null이다.</returns>
    public static uint? CommandValue(uint address) => address switch
    {
        0x542754u => 0x02000017u,
        0x542ac0u => 0x020000f3u,
        0x5428a4u => 0x0200006bu,
        0x542a94u => 0x020000e8u,
        _ => null,
    };

    /// <summary>영역 하강 명령만 소비하고 누를 때 현재 부호 있는 영역 번호를 확인 창에 전달한다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="tell">같은 현재 UI의 확인 창 장치다.</param>
    /// <returns>영역 하강 명령이면 참이다.</returns>
    public static bool DispatchZoneRequest(InputEvent input, Action<string>? tell)
    {
        if ((input.Code & 0x03ffffffu) != 0x020000e8u) return false;
        if ((input.Code & InputCode.Release) == 0)
            (tell ?? throw new InvalidOperationException("메타 영역 확인의 실제 Tell 장치 미연결"))(
                "QueryDecendToChalLevel(" + input.Y.ToString(CultureInfo.InvariantCulture) + ")");
        return true;
    }

    /// <summary>도달한 실제 장치만 요구한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="callback">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 각 분기에서 실제 효과를 내기 직전에 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("메타 객체 입력의 실제 장치 미연결");

    /// <summary>현재 물리에서 선택한 폭만 낮은 바이트부터 조립한다.</summary>
    /// <param name="bytes">현재 실제 객체·기록 물리다.</param>
    /// <param name="at">읽을 바이트 오프셋이다.</param>
    /// <param name="width">읽을 바이트 폭이다.</param>
    /// <returns>같은 필드의 DWORD 값이다.</returns>
    /// <remarks>사용법은 원문 Read의 모든 필드 조회에 쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static uint Read(ReadOnlySpan<byte> bytes, int at, int width = 4)
    {
        // 범위를 먼저 확인한 뒤 낮은 바이트부터 조립한다.
        if (at < 0 || width < 0 || at > bytes.Length || width > bytes.Length - at) throw new ArgumentOutOfRangeException(nameof(bytes), "메타 객체 입력의 현재 필드 물리 범위");
        uint value = 0;
        // 선택한 폭만 순서대로 더한다.
        for (int i = 0; i < width; i++) value |= (uint)bytes[at + i] << (8 * i);
        return value;
    }

    /// <summary>원문 부호 있는 DWORD 해석이다.</summary>
    /// <param name="value">해석할 DWORD다.</param>
    /// <returns>같은 비트의 부호 있는 값이다.</returns>
    /// <remarks>사용법은 전투 기록 비교 때 쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static int Signed(uint value) => unchecked((int)value);

    /// <summary>ADD·LEA의 하위 DWORD 감김이다.</summary>
    /// <param name="left">더할 값이다.</param>
    /// <param name="right">더할 값이다.</param>
    /// <returns>감긴 합이다.</returns>
    /// <remarks>사용법은 좌석 셀 계산 때 쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static int Add(int left, int right) => unchecked(left + right);

    /// <summary>SUB의 하위 DWORD 감김이다.</summary>
    /// <param name="left">뺄 값이다.</param>
    /// <param name="right">뺄 값이다.</param>
    /// <returns>감긴 차다.</returns>
    /// <remarks>사용법은 좌석 셀 계산 때 쓴다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static int Sub(int left, int right) => unchecked(left - right);

    /// <summary>원문 signed IDIV 뒤 0/1/2 분기다. 좌표를 먼저 clamp하지 않는다.</summary>
    /// <param name="hotspot">현재 frame0의 핫스팟이다.</param>
    /// <param name="mouse">현재 실제 마우스 좌표다.</param>
    /// <param name="origin">현재 투영 원점이다.</param>
    /// <param name="extent">현재 frame0의 너비·높이다.</param>
    /// <returns>0·1·2 중 하나다.</returns>
    /// <remarks>사용법은 좌석 열·행 계산 때 쓴다. 0 제수와 최소값/-1은 원문 IDIV와 같이 거부한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static int Cell(int hotspot, int mouse, int origin, int extent)
    {
        int value = unchecked((int)(unchecked((uint)Sub(Add(hotspot, mouse), origin)) * 3u));
        if (extent == 0 || (value == int.MinValue && extent == -1)) throw new DivideByZeroException("메타 좌석 원문 IDIV 오류");
        int index = value / extent;
        if (index < 0) return 0;
        if (index > 1) return 2;
        return index;
    }

    /// <summary>원문 256바이트 snprintf의 정수·문자열 치환과 출력 한도를 적용한다.</summary>
    /// <param name="pattern">현재 번역의 실제 서식이다.</param>
    /// <param name="integers">순서대로 소비할 정수 인자다.</param>
    /// <param name="text">문자열 인자이며 없으면 null이다.</param>
    /// <returns>255바이트 이하의 결과다.</returns>
    /// <remarks>사용법은 영역 제목·통계·번호 서식 때 쓴다. 지원하지 않는 서식은 명시 실패한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static string FormatPattern(string pattern, int[] integers, string? text)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(integers);
        var output = new System.Text.StringBuilder();
        int used = 0;
        // 원문 서식 바이트만 순서대로 해석하며 인자 문자열은 다시 해석하지 않는다.
        for (int at = 0; at < pattern.Length; at++)
        {
            if (pattern[at] != '%')
            {
                output.Append(pattern[at]);
                continue;
            }

            at++;
            if (at >= pattern.Length) throw new ArgumentException("메타 객체 서식의 실제 % 꼬리 부족", nameof(pattern));
            if (pattern[at] == '%')
            {
                output.Append('%');
                continue;
            }

            if (pattern[at] == 'd')
            {
                if (used >= integers.Length) throw new ArgumentException("메타 객체 서식의 실제 정수 인자 부족", nameof(pattern));
                output.Append(integers[used++].ToString(CultureInfo.InvariantCulture));
                continue;
            }

            if (pattern[at] == 's')
            {
                if (text is null || used != integers.Length) throw new ArgumentException("메타 객체 서식의 실제 문자열 인자 계약 오류", nameof(pattern));
                output.Append(text);
                text = string.Empty;
                continue;
            }

            throw new ArgumentException("메타 객체 단일 정수·문자열 외 CRT 서식 미연결", nameof(pattern));
        }

        if (used != integers.Length || (text is not null && text.Length != 0)) throw new ArgumentException("메타 객체 서식의 실제 인자 소비 불일치", nameof(pattern));
        string result = output.ToString();
        if (result.Length >= 256) throw new ArgumentOutOfRangeException(nameof(pattern), "메타 객체 원문 256바이트 서식 범위 초과");
        return result;
    }

    /// <summary>영역 기록의 설명 C문자열에서 첫 NUL 앞만 읽는다.</summary>
    /// <param name="record">현재 144바이트 영역 기록이다.</param>
    /// <returns>같은 기록의 설명 문자열이다.</returns>
    /// <remarks>사용법은 영역 메뉴 설명 행 작성 때 쓴다. 임의 절단·빈 설명 대체를 하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static string ZoneDescription(ReadOnlySpan<byte> record)
    {
        if (record.Length < 144) throw new ArgumentOutOfRangeException(nameof(record), "메타 영역 기록의 실제 144바이트 부족");
        ReadOnlySpan<byte> text = record.Slice(0x5c);
        int length = 0;
        // 실제 남은 기록에서 첫 NUL까지만 검색한다.
        while (length < text.Length && text[length] != 0) length++;
        if (length >= text.Length) throw new ArgumentOutOfRangeException(nameof(record), "메타 영역 설명의 실제 NUL 없음");
        char[] chars = new char[length];
        // 표시 문자열은 원문과 같은 Latin1 바이트를 담는다.
        for (int i = 0; i < length; i++) chars[i] = (char)text[i];
        return new string(chars);
    }

    /// <summary>원문 4789b0 전체이며 원문이 반환하는 0/1을 유지한다. 실제 picking·caller는 별도다.</summary>
    /// <param name="sid">현재 실제 객체 SID다.</param>
    /// <param name="object">현재 실제 객체 슬롯 물리다.</param>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="globals">같은 CS와 현재 로컬 참가자 번호다.</param>
    /// <param name="hooks">도달한 실제 효과만 해당 원문 위치에서 요구한다.</param>
    /// <returns>배율이 맞으면 참이며 메뉴 없이 입력만 예약해도 참이다.</returns>
    /// <remarks>사용법은 메타 포인터가 객체를 골랐을 때 호출한다. 선택·통신 성공을 합성하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐고 1.634의 명령 경계 뒤 본체다.</remarks>
    public static bool InputNativeMetaObject(uint sid, ReadOnlySpan<byte> @object, InputEvent input, NativeMetaObjectInputGlobals globals, NativeMetaObjectInputHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        uint fixedScale = ((Read(@object, 0x1a) & 0x3fffu) << 16) + Read(@object, 8, 2);
        if (fixedScale != 0 && fixedScale != 0x10000u) return false;
        if (Read(@object, 10, 1) != globals.Challenge.BattleType)
        {
            Need(hooks.PlayerMenu)(Read(@object, 0xc, 2), new ScreenPoint(input.X, input.Y));
            return true;
        }

        if ((input.Code & 0x03ffffffu) == InputCode.RightButton)
        {
            Need(hooks.Begin)();
            string title = Need(hooks.TypeName)() + "\n";
            if (title.Length >= 256) throw new ArgumentOutOfRangeException(nameof(hooks), "원문 메타 제목의 256바이트 물리 범위");
            Need(hooks.Title)(title);
            if (Need(hooks.HelpWord)() is null) Need(hooks.Assertion)("helpWord", ".\\Metadisplay.cpp", 0x1fe);
            uint type = Read(@object, 10, 1);
            uint helpCommand = Need(hooks.Command)(0x542754u);
            string? help = Need(hooks.HelpWord)();
            if (help is null) throw new InvalidOperationException("메타 제목 진단 복귀 뒤 Native NULL helpWord 접근");
            Need(hooks.Item)(help, helpCommand, type);
            Memory<byte> own = globals.Challenge.Participant(globals.LocalOwner);
            uint battle = Read(own.Span, 0xa4);
            if (battle != 0 && battle == Read(@object, 0xc, 2) && (Read(own.Span, 0x64, 1) & 4u) != 0)
            {
                uint parameter = Need(hooks.DescriptionParameter)(battle);
                string text = Need(hooks.Translate)("Change Description...");
                Need(hooks.Item)(text, Need(hooks.Command)(0x542ac0u), parameter);
            }

            Need(hooks.Reference)(sid, new ScreenPoint(input.X, input.Y));
            return true;
        }

        float worldX = BitConverter.UInt32BitsToSingle(Read(@object, 0xe));
        float worldY = BitConverter.UInt32BitsToSingle(Read(@object, 0x12));
        ScreenPoint point = Need(hooks.Project)(worldX, worldY);
        int[] frame = Need(hooks.FrameZero)(Read(@object, 10, 1));
        if (frame.Length != 4) throw new ArgumentOutOfRangeException(nameof(hooks), "메타 입력 frame0의 실제 4원소 부족");
        int column = Cell(frame[2], input.X, point.X, frame[0]);
        int row = Cell(frame[3], input.Y, point.Y, frame[1]);
        uint seat = Seats[column + row * 3];
        if (seat != 0xffffffffu)
        {
            uint battle = Read(@object, 0xc, 2);
            Memory<byte> record = globals.Challenge.Battle(battle);
            int minimum = Signed(Read(record.Span, 0x18));
            int maximum = Signed(Read(record.Span, 0x1c));
            uint taken = Read(record.Span, 0x38 + unchecked((int)seat) * 4);
            if (minimum < 79 && maximum > 77 && taken == 0)
            {
                uint ownBattle = Read(globals.Challenge.Participant(globals.LocalOwner).Span, 0xa4);
                uint parameter = (battle << 8) | seat;
                if (ownBattle != 0 && ownBattle != battle)
                {
                    Need(hooks.Query)("QueryLeaveJoinChalBattle(" + parameter.ToString(CultureInfo.InvariantCulture) + ")");
                    return true;
                }

                Need(hooks.Queue)(Need(hooks.Command)(0x5428a4u), 0, parameter);
            }
        }

        return true;
    }

    /// <summary>원문 479390의 같은 배율 관문·영역 제목·하강·도움말·객체 부착이다.</summary>
    /// <param name="sid">현재 실제 객체 SID다.</param>
    /// <param name="object">현재 실제 객체 슬롯 물리다.</param>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="zones">현재 51개 영역 기록이다.</param>
    /// <param name="hooks">도달한 실제 효과만 해당 원문 위치에서 요구한다.</param>
    /// <returns>배율이 맞으면 참이다.</returns>
    /// <remarks>사용법은 원격 영역 표식을 골랐을 때 호출한다. 번역·제목 작성 뒤 같은 기록의 현재 번호를 다시 읽는다. 2026-12-07 H-1f3a3c에서 추가됐고 1.634의 명령 경계 뒤 본체다.</remarks>
    public static bool InputNativeMetaZoneObject(uint sid, ReadOnlySpan<byte> @object, InputEvent input, ReadOnlyMemory<byte> zones, NativeMetaObjectInputHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint fixedScale = ((Read(@object, 0x1a) & 0x3fffu) << 16) + Read(@object, 8, 2);
        if (fixedScale != 0 && fixedScale != 0x10000u) return false;
        Need(hooks.Begin)();
        uint offset = Read(@object, 0xc, 2) * 144u;
        if (offset > (uint)zones.Length || 144 > zones.Length - (int)offset) throw new ArgumentOutOfRangeException(nameof(zones), "메타 영역 메뉴의 실제 51기록 물리 범위");
        ReadOnlySpan<byte> region = zones.Span.Slice((int)offset, 144);
        string pattern = Need(hooks.Translate)("Challenge Area (id %d)\n");
        string title = FormatPattern(pattern, [Signed(Read(region, 0))], null);
        Need(hooks.Title)(title);
        string label = Need(hooks.Translate)("Decend to this Level");
        uint command = Need(hooks.Command)(0x542a94u);
        Need(hooks.Item)(label, command, Read(region, 0));
        if (Need(hooks.HelpWord)() is null) Need(hooks.Assertion)("helpWord", ".\\Metadisplay.cpp", 0x390);
        uint type = Read(@object, 10, 1);
        uint helpCommand = Need(hooks.Command)(0x542754u);
        string? help = Need(hooks.HelpWord)();
        if (help is null) throw new InvalidOperationException("메타 영역 진단 복귀 뒤 Native NULL helpWord 접근");
        Need(hooks.Item)(help, helpCommand, type);
        Need(hooks.Reference)(sid, new ScreenPoint(input.X, input.Y));
        return true;
    }
}
