using System.Buffers.Binary;
using Netstorm.Client.Input;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 EditorSaveGoMain 형식이 있다.
namespace Netstorm.Client;

/// <summary>
/// Editor의 SaveGoMain 일반 입력(0x020000cb)을 같은 현재 next DWORD와 실제 현재 지도 저장 경계에 연결한다.
/// </summary>
/// <remarks>
/// 사용법은 공통 Gump의 편집 명령 처리 위치에서 <see cref="Dispatch"/>를 호출하는 것이다.
/// 뗌(Release)은 효과 없이 소비하고, y가 0인 누름은 저장 없이 next3을, y가 비영인 누름은
/// 현재 지도 저장이 정상 복귀한 뒤에만 next3을 예약한다. 저장 실패는 next를 바꾸지 않는다.
/// 근거: cpppj/src/client/EditorSaveGoMain.cpp. 2026-12-05 1.798에서 H-1f4c 메뉴 복귀 선행으로 추가했다.
/// </remarks>
public static class EditorSaveGoMain
{
    /// <summary>보호 PE 00542a20이 쓰는 실제 SaveGoMain 명령 ID다.</summary>
    public const uint Command = 0x020000cb;

    /// <summary>현재 일반 입력이 SaveGoMain이면 같은 next와 저장 경계로 원문 순서를 실행한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <param name="next">같은 Client State의 next 144BYTE다. 첫 DWORD만 쓴다.</param>
    /// <param name="saveCurrent">현재 지도를 저장하는 실제 경계다. y가 0이면 호출하지 않는다.</param>
    /// <returns>SaveGoMain 입력을 소비하면 참이다. 다른 명령이면 거짓이다.</returns>
    /// <exception cref="InvalidOperationException">y가 비영인데 실제 저장 경계가 없을 때다.</exception>
    /// <remarks>2026-12-05 1.798에서 추가했다. 근거: cpppj/src/client/EditorSaveGoMain.cpp의 DispatchEditorSaveGoMain.</remarks>
    public static bool Dispatch(InputEvent input, Memory<byte> next, Action? saveCurrent)
    {
        // 다른 일반 명령은 이 부모가 소비하지 않는다.
        if ((input.Code & 0x03ffffffU) != Command) return false;
        // 뗌은 저장도 next 변경도 없이 소비한다.
        if ((input.Code & InputCode.Release) != 0) return true;
        // y가 비영일 때만 같은 실제 지도 저장을 먼저 실행하며 실패하면 next를 바꾸지 않는다.
        if (input.Y != 0)
        {
            (saveCurrent ?? throw new InvalidOperationException("SaveGoMain의 선택된 실제 저장 경계 미연결"))();
        }
        BinaryPrimitives.WriteUInt32LittleEndian(next.Span, 3);
        return true;
    }
}
