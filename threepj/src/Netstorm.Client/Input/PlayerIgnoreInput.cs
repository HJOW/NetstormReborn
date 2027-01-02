// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 PlayerIgnoreInput 형식이 있다.
namespace Netstorm.Client.Input;

// 실제 10.78 참가자 하위의 채팅 무시 토글을 현재 무시 목록에 연결한다.
public static class PlayerIgnoreInput
{
    /// <summary>원문 무시 시작 명령이다.</summary>
    /// <remarks>사용법은 무시 토글 분배에서 현재 구독자 추가를 판정할 때 쓴다. cpppj RawPlayerMenu.h의 ignore[0]과 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint IgnoreCommand = 0x020000eeu;

    /// <summary>원문 무시 해제 명령이다.</summary>
    /// <remarks>사용법은 무시 토글 분배에서 현재 구독자 제거를 판정할 때 쓴다. cpppj RawPlayerMenu.h의 ignore[1]과 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint UnignoreCommand = 0x020000efu;

    /// <summary>무시 토글 두 명령인지 판정한다.</summary>
    /// <param name="code">판정할 입력 코드다.</param>
    /// <returns>무시 추가·해제 명령이면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 꼬리에서 분배 전에 분류할 때 호출한다. 뗌·명령 비트는 호출자가 가린다.</remarks>
    public static bool IsPlayerIgnoreCommand(uint code)
    {
        uint masked = code & 0x03ffffffu;
        return masked is IgnoreCommand or UnignoreCommand;
    }

    /// <summary>무시 토글 입력을 같은 장기 무시 목록에 반영한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다. Y가 대상 구독자다.</param>
    /// <param name="ignored">원문 0042e300 수신 필터·0042e390 조회가 읽는 같은 장기 목록이다.</param>
    /// <returns>무시 명령이면 참이다.</returns>
    /// <remarks>사용법은 같은 실제 Game 결선이 목록을 빌려 호출한다. 뗌은 소비만 하며, 같은 구독자의 중복 추가·없는 제거는 조용히 둔다(원문 목록 선형 탐색과 같은 결과).</remarks>
    public static bool Dispatch(InputEvent input, List<uint> ignored)
    {
        ArgumentNullException.ThrowIfNull(ignored);
        uint code = input.Code & 0x03ffffffu;
        if (code is not (IgnoreCommand or UnignoreCommand)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        uint subscriber = unchecked((uint)input.Y);
        if (code == IgnoreCommand)
        {
            if (!ignored.Contains(subscriber)) ignored.Add(subscriber);
        }
        else
        {
            _ = ignored.Remove(subscriber);
        }

        return true;
    }
}
