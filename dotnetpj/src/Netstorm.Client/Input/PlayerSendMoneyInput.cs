using System;
using System.Collections.Generic;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 PlayerSendMoneyHooks, PlayerSendMoneyInput 형식이 있다.
namespace Netstorm.Client.Input;

// 실제 10.78 참가자 하위의 송금 여섯 명령을 현재 SP·AI 지갑·로컬 송신에 연결한다.
public sealed class PlayerSendMoneyHooks
{
    /// <summary>현재 로컬 소유자 번호다.</summary>
    public Func<uint>? Local { get; init; }
    /// <summary>현재 로컬 참가자 확정 여부다.</summary>
    public Func<uint>? Known { get; init; }
    /// <summary>현재 편집 모드 DWORD다.</summary>
    public Func<uint>? Editor { get; init; }
    /// <summary>현재 미션 후처리 여부다.</summary>
    public Func<bool>? Mission { get; init; }
    /// <summary>현재 전체 진단 DWORD다.</summary>
    public Func<uint>? Checking { get; init; }
    /// <summary>현재 로컬 SP다.</summary>
    public Func<float>? Money { get; init; }
    /// <summary>현재 금액의 실제 지불 가능 여부다.</summary>
    public Func<float, bool>? CanAfford { get; init; }
    /// <summary>현재 Player+0x50 DWORD다.</summary>
    public Func<uint, uint>? Flags { get; init; }
    /// <summary>실제 차감과 지갑·표시 갱신이다. 인자는 cpp와 같은 비트 부정 float이다.</summary>
    public Action<float>? AddLocal { get; init; }
    /// <summary>현재 소유자 차감이다. 인자는 cpp와 같은 비트 부정 float이다.</summary>
    public Action<uint, float>? AddOwner { get; init; }
    /// <summary>실제 AI 지갑 가산이다.</summary>
    public Action<uint, int>? Wallet { get; init; }
    /// <summary>대상 9번의 실제 11바이트 송신이다.</summary>
    public Action<byte[]>? Send { get; init; }
    /// <summary>실제 원본 X 입력 창이다.</summary>
    public Action<uint>? NumberDialog { get; init; }
    /// <summary>실제 원본 asksend 확인 창이다.</summary>
    public Action<uint>? AskAll { get; init; }
    /// <summary>위치별 장치가 없는 독립 호출자의 기존 inSingle 진단이다.</summary>
    public Action? Assertion { get; init; }
    /// <summary>현재 원문 식·파일·줄을 받는 숫자 UI와 세 고정 Userinput 진단이다.</summary>
    public Action<string, string, uint>? AssertionAt { get; init; }
}

// 원본 일반 송금의 금액·AI 지갑·SP와 지갑을 같은 순서로 처리한다.
public static class PlayerSendMoneyInput
{
    /// <summary>원문 고정 300 송금 명령이다.</summary>
    /// <remarks>사용법은 송금 분배에서 고정 금액을 판정할 때 쓴다. cpppj SendMoneyInput.h와 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint SendFixed300Command = 0x02000120u;

    /// <summary>원문 고정 700 송금 명령이다.</summary>
    /// <remarks>사용법은 송금 분배에서 고정 금액을 판정할 때 쓴다. cpppj SendMoneyInput.h와 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint SendFixed700Command = 0x02000108u;

    /// <summary>원문 고정 1000 송금 명령이다.</summary>
    /// <remarks>사용법은 송금 분배에서 고정 금액을 판정할 때 쓴다. cpppj SendMoneyInput.h와 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint SendFixed1000Command = 0x020000ecu;

    /// <summary>원문 X 입력 송금 명령이다.</summary>
    /// <remarks>사용법은 송금 분배에서 숫자 창을 열 때 쓴다. cpppj SendMoneyInput.h와 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint SendCustomCommand = 0x02000100u;

    /// <summary>원문 All 묻기 송금 명령이다.</summary>
    /// <remarks>사용법은 송금 분배에서 asksend 확인 창을 열 때 쓴다. cpppj SendMoneyInput.h와 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint SendAskAllCommand = 0x0200012bu;

    /// <summary>원문 All 확정 송금 명령이다.</summary>
    /// <remarks>사용법은 송금 분배에서 전액 송금을 실행할 때 쓴다. cpppj SendMoneyInput.h와 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint SendConfirmAllCommand = 0x02000118u;

    /// <summary>도달한 실제 조회만 요구한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("송금 실제 장치 미연결");

    /// <summary>메뉴·HTML 이름표에서 확인한 여섯 명령만 허용한다.</summary>
    /// <param name="code">판정할 입력 코드다.</param>
    /// <returns>송금 명령이면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 꼬리에서 분배 전에 분류할 때 호출한다. 뗌·명령 비트는 호출자가 가린다.</remarks>
    public static bool IsSendMoneyCommand(uint code)
    {
        uint masked = code & 0x03ffffffu;
        return masked is SendFixed300Command or SendFixed700Command or SendFixed1000Command
            or SendCustomCommand or SendAskAllCommand or SendConfirmAllCommand;
    }

    /// <summary>원문 이름표의 확인 버튼 연결을 복원한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <returns>같은 명령 ID며 미등록은 0xffffffff다.</returns>
    /// <remarks>사용법은 asksend 확인 창의 Yes·고정 단추 이름을 같은 입력 큐 코드로 바꿀 때 호출한다. 숫자 메뉴와 같은 코드를 기존 입력 큐로 보낸다. cpppj SendMoneyInput.cpp와 같다.</remarks>
    public static uint SendMoneyScriptCode(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string lowered = string.Concat(name.Select(c => c is >= 'A' and <= 'Z' ? (char)(c + 32) : c));
        return lowered switch
        {
            "send300bucks" => SendFixed300Command,
            "send700bucks" => SendFixed700Command,
            "sendbucks" => SendFixed1000Command,
            "sendxbucks" => SendCustomCommand,
            "sendallbucks2" => SendAskAllCommand,
            "sendallbucks" => SendConfirmAllCommand,
            _ => 0xffffffffu,
        };
    }

    /// <summary>원본 _ftol의 64비트 절삭 뒤 하위 DWORD를 쓴다.</summary>
    /// <param name="value">자를 실수 SP다.</param>
    /// <returns>불확정 정수의 하위 DWORD는 0이다.</returns>
    /// <remarks>사용법은 전액 송금의 현재 SP를 정수로 바꿀 때 호출한다. cpppj SendMoneyInput.cpp와 같다.</remarks>
    public static int Amount(float value)
    {
        double exact = value;
        if (!double.IsFinite(exact) || exact >= 9223372036854775808.0 || exact < -9223372036854775808.0) return 0;
        return unchecked((int)unchecked((uint)unchecked((long)exact)));
    }

    /// <summary>원문 CRT atol처럼 앞의 공백류를 건너뛰고 부호와 십진수를 읽는다.</summary>
    /// <param name="text">자를 본문이다.</param>
    /// <returns>읽을 숫자가 없으면 0이고 넘침은 감긴다.</returns>
    /// <remarks>사용법은 숫자 창의 확인 본문을 정수로 바꿀 때 호출한다. 같은 규칙의 Assets.ConfigNumbers와 달리 Client층에서 독립 유지한다.</remarks>
    private static int ParseLong(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        int position = 0;
        // 문자열 앞의 공백과 제어 공백 문자를 건너뛴다.
        while (position < text.Length && (text[position] == ' ' || text[position] is >= '\t' and <= '\r')) position++;
        bool negative = false;
        if (position < text.Length && text[position] is '-' or '+') negative = text[position++] == '-';
        uint total = 0;
        // 이어지는 숫자를 누적해 32비트로 감기는 정수를 만든다.
        for (; position < text.Length && text[position] is >= '0' and <= '9'; position++)
            total = unchecked(total * 10u + (uint)(text[position] - '0'));
        return unchecked((int)(negative ? 0u - total : total));
    }

    /// <summary>같은 고정·All·X의 플래그 분기를 공유한다.</summary>
    /// <param name="target">송금 대상 소유자다.</param>
    /// <param name="amount">보낼 정수 금액이다.</param>
    /// <param name="diagnose">참이면 단일 진단을 확인한다.</param>
    /// <param name="hooks">현재 SP·지갑·송신 장치다.</param>
    /// <param name="source">진단에 적는 원문 파일 이름이다.</param>
    /// <param name="line">진단에 적는 원문 줄 번호다.</param>
    /// <remarks>사용법은 고정·X 확정·All 확정이 같은 경제 효과를 낼 때 호출한다. 원문에 없는 All의 inSingle 진단은 넣지 않는다. cpppj SendMoneyInput.cpp와 같다.</remarks>
    public static void Transfer(uint target, int amount, bool diagnose, PlayerSendMoneyHooks hooks, string source, uint line)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint flags = Need(hooks.Flags)(target);
        // 원본 DWORD 부정 뒤 signed 필드다. 비트를 그대로 두는 부정이 아니라 정수 변환 뒤 float이다.
        float negative = unchecked((int)(0u - unchecked((uint)amount)));
        if ((flags & 0x20u) != 0)
        {
            if (diagnose && Need(hooks.Checking)() != 0 && !Need(hooks.Mission)())
            {
                if (hooks.AssertionAt is not null) hooks.AssertionAt("inSingle", source, line);
                else Need(hooks.Assertion)();
            }

            Need(hooks.AddLocal)(negative);
            Need(hooks.Wallet)(target, amount);
        }
        else if ((flags & 1u) != 0)
        {
            Need(hooks.AddOwner)(Need(hooks.Local)(), negative);
            // 0040af90 초기 헤더와 실제 송금 kind0이다.
            byte[] packet = [1, 0x6c, 11, 0, unchecked((byte)target), unchecked((byte)Need(hooks.Local)()), 0, 0, 0, 0, 0];
            // 원본 비정렬 signed 금액을 낮은 BYTE부터 쓴다.
            uint value = unchecked((uint)amount);
            // 송금액을 낮은 바이트부터 패킷의 7번 위치에 쓴다.
            for (int index = 0; index < 4; index++) packet[7 + index] = unchecked((byte)(value >> (8 * index)));
            Need(hooks.Send)(packet);
        }
    }

    /// <summary>원본 일반 입력의 공통 release 관문과 고정·X·All 명령을 실행한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다. Y가 대상 소유자다.</param>
    /// <param name="hooks">현재 SP·지갑·송신·창 장치다.</param>
    /// <returns>송금 명령이면 참이다.</returns>
    /// <remarks>사용법은 같은 실제 Game 결선이 세션 경제를 빌려 호출한다. 원문 일반 입력의 뗌 관문은 현재 월드·하위 장치 조회보다 먼저다. cpppj SendMoneyInput.cpp·UberGump.cpp 1707행과 같다.</remarks>
    public static bool Dispatch(InputEvent input, PlayerSendMoneyHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint code = input.Code & 0x03ffffffu;
        if (!IsSendMoneyCommand(code)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        uint target = unchecked((uint)input.Y);
        if (code == SendCustomCommand) { Need(hooks.NumberDialog)(target); return true; }
        if (code == SendAskAllCommand) { Need(hooks.AskAll)(target); return true; }
        if (code == SendConfirmAllCommand)
        {
            if (Need(hooks.CanAfford)(Need(hooks.Money)())) Transfer(target, Amount(Need(hooks.Money)()), false, hooks, "", 0);
            return true;
        }

        int amount = code == SendFixed300Command ? 300 : code == SendFixed700Command ? 700 : 1000;
        // 원문 고정300·700·1000의 서로 다른 Userinput.cpp 진단줄이다.
        string source = ".\\Userinput.cpp";
        uint line = code == SendFixed300Command ? 0x913u : code == SendFixed700Command ? 0x8e9u : 0x8c2u;
        if (Need(hooks.CanAfford)(amount)) Transfer(target, amount, true, hooks, source, line);
        return true;
    }

    /// <summary>004c9350은 자금 판정 뒤 현재 대상을 저장하고 진단 뒤에도 그 대상을 사용한다.</summary>
    /// <param name="target">송금 대상 소유자다.</param>
    /// <param name="text">숫자 창의 확인 본문이다. 첫 LF 앞까지만 읽는다.</param>
    /// <param name="hooks">현재 SP·지갑·송신 장치다.</param>
    /// <returns>잘못된 금액도 1로 닫는다.</returns>
    /// <remarks>사용법은 숫자 창의 확인이 같은 세션 경제를 빌려 호출한다. 원본 CopyText·첫LF·NUL 뒤 _atol 의미를 같은 CRT 파서로 유지한다. cpppj SendMoneyInput.cpp와 같다.</remarks>
    public static uint ConfirmSendMoney(uint target, string text, PlayerSendMoneyHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(hooks);
        int newline = text.IndexOf('\n');
        int amount = ParseLong(newline < 0 ? text : text[..newline]);
        if (amount > 0)
        {
            float visible = Need(hooks.Known)() != 0 ? Need(hooks.Money)() : 0.0f;
            if ((float)amount <= visible && Need(hooks.CanAfford)((float)amount)) Transfer(target, amount, true, hooks, ".\\Ui.cpp", 0x61c);
        }

        return 1;
    }
}
