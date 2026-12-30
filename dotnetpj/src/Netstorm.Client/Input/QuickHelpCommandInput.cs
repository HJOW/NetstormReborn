// 원문 CreateHelpList의 같은 전용 Help·지역 BaseFile·TYPE 순회를 조립한다.
namespace Netstorm.Client.Input;

// 파일 출력에도 실제 QuickHelp 몸체와 공통 Gump 수명을 사용한다.
public static class QuickHelpCommandInput
{
    /// <summary>00542964의 실제 일반 입력 명령이다.</summary>
    /// <remarks>사용법은 이름 조회 때 비교한다. 기본 메뉴 항목을 추가하지 않는다. cpppj client/QuickHelpList.h와 같고 GameMenuCommands.CreateHelpListCommand와 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint CreateHelpListCommand = 0x0200009cu;

    /// <summary>원문 543068 단일 이름 비교의 첫 NUL 앞부분만 ASCII 소문자로 바꾼다.</summary>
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

    /// <summary>원문 543068의 단일 이름이며 입력 문자열의 첫 NUL까지만 비교한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>CreateHelpList 명령값이며 없으면 0xffffffff다.</returns>
    /// <remarks>사용법은 스크립트 이름 조회 때 호출한다. cpppj QuickHelpList.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static uint CreateHelpListScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return LowerHead(name) == "createhelplist" ? CreateHelpListCommand : 0xffffffffu;
    }

    /// <summary>원문이 도달한 경계만 검사하며 사용하지 않은 장치는 선행 요구하지 않는다.</summary>
    /// <param name="hook">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 실패를 빈 파일·정상 결과로 숨기지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static Action Need(Action? hook) => hook ?? throw new InvalidOperationException("CreateHelpList 실제 경계 미연결");

    /// <summary>Guide/Gump 뒤 일반 분배 위치에서 호출하며 정지·월드·편집 모드 관문을 추가하지 않는다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="create">실제 Help 목록 생성 부모다.</param>
    /// <returns>CreateHelpList 명령이면 참이고 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. cpppj QuickHelpList.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static bool DispatchCreateHelpList(InputEvent input, Action? create)
    {
        if ((input.Code & 0x03ffffffu) != CreateHelpListCommand)
        {
            return false;
        }

        if ((input.Code & InputCode.Release) == 0)
        {
            Need(create)();
        }

        return true;
    }

    /// <summary>원문이 도달한 실제 장치를 지연 검증한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="hook">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 각 단계 진입 때 호출한다. 선택한 경계만 필수로 요구한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T NeedHook<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("CreateHelpList 실제 경계 미연결");

    /// <summary>OpenHelp/지역 생성/열기/stream/순회/Close/Kill/Tell/소멸의 원문 순서다.</summary>
    /// <param name="context">실제 현재 TYPE 표와 디스크·공통 정리·알림 장치다.</param>
    /// <param name="window">같은 전용 부모의 열기·Show·공통 Kill 장치다.</param>
    /// <remarks>사용법은 생성 부모에서 호출한다. OpenHelp=0이면 파일·TYPE·출력·Tell을 전혀 요구하지 않는다. 원문의 초기화되지 않은 지역 물리를 장치 내용 대신 같은 주소의 소유권만 사용한다. cpppj QuickHelpList.cpp와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void CreateQuickHelpList(QuickHelpListContext context, QuickHelpListWindowHooks window)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(window);
        uint help = NeedHook(window.OpenEmpty)();
        if (help == 0)
        {
            return;
        }

        var storage = new byte[24];
        NeedHook(context.File.Construct)(storage);
        bool attached = false;
        try
        {
            NeedHook(context.File.Open)(storage, "NetStormPieceList.html", 1, 1);
            NeedHook(window.AttachStream)(help, bytes => NeedHook(context.File.Write)(storage, bytes, -1));
            attached = true;
            NeedHook(context.File.Write)(storage, "<html>", -1);
            uint type = 0;
            if (NeedHook(context.TypeCount)() > 0)
            {
                // 타입을 돌며 도움말 대상 플래그가 있는 타입의 주제를 목록에 넣는다.
                do
                {
                    if (NeedHook(context.Flags2)(type) != 0)
                    {
                        string topic = NeedHook(context.TypeName)(type);
                        int end = topic.IndexOf('\0');
                        if (end >= 0)
                        {
                            topic = topic.Substring(0, end);
                        }

                        if (topic.Length > 251)
                        {
                            throw new InvalidOperationException("CreateHelpList의 256BYTE 서식 범위");
                        }

                        topic += "Type";
                        NeedHook(window.Show)(help, type, topic);
                        NeedHook(context.File.Write)(storage, "<p>", -1);
                    }

                    NeedHook(context.Cleanup)();
                    type++;
                }
                while ((int)type < NeedHook(context.TypeCount)());
            }

            NeedHook(context.File.Write)(storage, "</html>", -1);
            NeedHook(window.DetachStream)(help);
            attached = false;
            NeedHook(context.File.Close)(storage);
            NeedHook(window.Kill)(help);
            NeedHook(context.Tell)("pieceDump");
        }
        catch
        {
            if (attached)
            {
                NeedHook(window.AbandonStream)(help);
            }

            NeedHook(context.File.Destruct)(storage);
            throw;
        }

        NeedHook(context.File.Destruct)(storage);
    }
}

/// <summary>원문의 지역 24BYTE 주소를 장치의 같은 파일 소유권에 연결한다.</summary>
public sealed class QuickHelpListFileHooks
{
    /// <summary>41a5a0/41a680/41b410의 같은 지역 파일이다.</summary>
    /// <remarks>사용법은 생성·명시 Close·소멸 때 각각 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<byte[]>? Construct { get; init; }

    /// <summary>전체 41b4c0(name,1,1)이며 성공을 반환값으로 대신하지 않는다.</summary>
    /// <remarks>사용법은 생성 뒤 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<byte[], string, uint, uint>? Open { get; init; }

    /// <summary>41a910의 바이트 길이와 offset=-1이다.</summary>
    /// <remarks>사용법은 열기·머리·행·꼬리 때 호출한다. 짧은 쓰기를 재시도하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<byte[], string, int>? Write { get; init; }

    /// <summary>같은 지역 파일의 명시 Close다.</summary>
    /// <remarks>사용법은 정상 종료 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<byte[]>? Close { get; init; }

    /// <summary>원문 SEH 소멸의 호스트 대응이다.</summary>
    /// <remarks>사용법은 정상·예외 종료 때 호출하며 기존 쓰기·등록·Show를 롤백하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<byte[]>? Destruct { get; init; }
}

/// <summary>실제 현재 TYPE 표와 디스크/공통 정리·알림을 동기 호출 동안 빌린다.</summary>
public sealed class QuickHelpListContext
{
    /// <summary>원문 지역 파일을 같은 실제 VFS/CRT 장치에 연결한다.</summary>
    /// <remarks>사용법은 파일 단계마다 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public QuickHelpListFileHooks File { get; init; } = new();

    /// <summary>00541348을 초기 관문과 매 정리 뒤에 다시 읽는다.</summary>
    /// <remarks>사용법은 순회 진입·계속 조건 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<int>? TypeCount { get; init; }

    /// <summary>첫 49a840의 +ec만 읽는다.</summary>
    /// <remarks>사용법은 각 TYPE마다 읽는다. 비제로는 비트 종류와 무관하게 포함한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, uint>? Flags2 { get; init; }

    /// <summary>포함된 TYPE의 두 번째 49a840+4이며 첫 NUL 뒤는 서식화하지 않는다.</summary>
    /// <remarks>사용법은 포함된 TYPE마다 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint, string>? TypeName { get; init; }

    /// <summary>모든 TYPE 뒤 4662b0이며 제외된 TYPE에도 호출한다.</summary>
    /// <remarks>사용법은 각 TYPE마다 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action? Cleanup { get; init; }

    /// <summary>성공 시 Kill 뒤의 실제 pieceDump 섹션을 표시한다.</summary>
    /// <remarks>사용법은 정상 종료 끝에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<string>? Tell { get; init; }
}

/// <summary>같은 전용 부모의 열기와 Show·공통 Kill만 공급한다.</summary>
public sealed class QuickHelpListWindowHooks
{
    /// <summary>4c62a0의 비 null 빈 주제·mode0·learn0을 기존 빈 주제 계약으로 요청한다.</summary>
    /// <remarks>사용법은 진입 때 읽는다. 0이면 파일·TYPE·출력·Tell을 전혀 요구하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Func<uint>? OpenEmpty { get; init; }

    /// <summary>현재 +bc에 살아 있는 지역 파일의 동기 writer를 설치한다.</summary>
    /// <remarks>사용법은 열기 뒤 호출한다. 파서가 같은 살아 있는 지역 파일에 즉시 기록한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, Action<string>>? AttachStream { get; init; }

    /// <summary>정상 종료의 +bc=0이며 Close보다 먼저다.</summary>
    /// <remarks>사용법은 꼬리 쓰기 뒤 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? DetachStream { get; init; }

    /// <summary>호스트 예외에서 callback만 반납한다.</summary>
    /// <remarks>사용법은 예외 때 호출하며 원문의 남은 +bc 토큰은 지우지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? AbandonStream { get; init; }

    /// <summary>4c5970을 직접 호출한다.</summary>
    /// <remarks>사용법은 포함된 TYPE마다 호출하며 요청 이력·추가 번역을 만들지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint, uint, string>? Show { get; init; }

    /// <summary>같은 실제 466480의 지연 삭제다.</summary>
    /// <remarks>사용법은 정상 종료 때 호출한다. 즉시 정리로 바꾸지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public Action<uint>? Kill { get; init; }
}
