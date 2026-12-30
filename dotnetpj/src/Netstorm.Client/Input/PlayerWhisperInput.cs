using System;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 PlayerWhisperInput 형식이 있다.
namespace Netstorm.Client.Input;

// 실제 10.78 참가자 하위의 귓속말 토글을 현재 채팅 창에 연결한다.
public static class PlayerWhisperInput
{
    /// <summary>원문 귓속말 추가 명령이다.</summary>
    /// <remarks>사용법은 귓속말 토글 분배에서 수신자 접두 추가를 판정할 때 쓴다. cpppj RawPlayerMenu.h의 whisper[0]과 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint WhisperCommand = 0x02000027u;

    /// <summary>원문 귓속말 해제 명령이다.</summary>
    /// <remarks>사용법은 귓속말 토글 분배에서 수신자 접두 제거를 판정할 때 쓴다. cpppj RawPlayerMenu.h의 whisper[1]과 같고 2026-12-15 R6-G5a1c에서 추가했다.</remarks>
    public const uint UnwhisperCommand = 0x02000101u;

    /// <summary>귓속말 토글 두 명령인지 판정한다.</summary>
    /// <param name="code">판정할 입력 코드다.</param>
    /// <returns>귓속말 추가·해제 명령이면 참이다.</returns>
    /// <remarks>사용법은 일반 입력 꼬리에서 분배 전에 분류할 때 호출한다. 뗌·명령 비트는 호출자가 가린다.</remarks>
    public static bool IsPlayerWhisperCommand(uint code)
    {
        uint masked = code & 0x03ffffffu;
        return masked is WhisperCommand or UnwhisperCommand;
    }

    /// <summary>귓속말 토글 입력을 현재 채팅 창의 실제 추가·제거 갈래에 전달한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다. Y가 대상 구독자다.</param>
    /// <param name="bubble">실제 Chat 창의 같은 식별자 조회·접두 갱신이다. (명령, 구독자)를 받아 소비 여부를 돌려준다.</param>
    /// <returns>귓속말 명령이면 참이다.</returns>
    /// <remarks>사용법은 같은 실제 Game 결선이 채팅 공장을 빌려 호출한다. 뗌은 소비만 하며 실제 창을 읽지 않는다.</remarks>
    public static bool Dispatch(InputEvent input, Func<uint, uint, bool> bubble)
    {
        ArgumentNullException.ThrowIfNull(bubble);
        uint code = input.Code & 0x03ffffffu;
        if (code is not (WhisperCommand or UnwhisperCommand)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        return bubble(code, unchecked((uint)input.Y));
    }
}
