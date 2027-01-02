using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 Root·Challenge 접속 상태의 원문 순서와 실제 하위 장치를 연결한다.
namespace Netstorm.Client;

/// <summary>cpppj/src/client/MetaConnectionRuntime.cpp의 메타 접속 상태 하위 장치다.</summary>
public sealed class ClientMetaConnectionHooks
{
    /// <summary>현재 진행 메시지를 표시한다.</summary>
    public Action<string>? Progress { get; init; }
    /// <summary>현재 Root 서버 번호의 주소를 읽는다.</summary>
    public Func<int, string>? RootAddress { get; init; }
    /// <summary>현재 Challenge 서버 번호의 주소를 읽으며 범위 밖이면 null이다.</summary>
    public Func<int, string?>? ChallengeAddress { get; init; }
    /// <summary>선택한 엔드포인트에 실제 TCP 접속을 요청한다.</summary>
    public Func<string, uint, uint, bool>? Connect { get; init; }
    /// <summary>같은 현재 연결의 상태를 읽는다.</summary>
    public Func<int, int>? Status { get; init; }
    /// <summary>같은 현재 연결의 열림 여부를 읽는다.</summary>
    public Func<int, bool>? IsOpen { get; init; }
    /// <summary>선택한 현재 연결을 반납한다.</summary>
    public Action<int>? Disconnect { get; init; }
    /// <summary>원문 즉시 상태를 요청한다.</summary>
    public Action<uint>? Request { get; init; }
    /// <summary>현재 Root에 실제 로그인 패킷을 보낸다.</summary>
    public Action<uint>? RootLogin { get; init; }
    /// <summary>현재 Challenge에 실제 로그인 패킷을 보낸다.</summary>
    public Action? ChallengeLogin { get; init; }
    /// <summary>서버 번호 진단을 기록한다.</summary>
    public Action<string>? Diagnostic { get; init; }
    /// <summary>
    /// 사용자가 IPv4[:포트]로 고른 직접 서버 접속이면 참을 돌려준다. 참이면 20의 실패 문구가 주소 확인 안내로 바뀌고, 26의 접속 실패는 38(자동 로컬 서버 전환) 대신 20으로 간다.
    /// 생략하면 원문 동작(직접 접속 아님)이다.
    /// </summary>
    /// <remarks>근거: cpppj client/MetaConnectionRuntime.cpp directServer_(CP1561). 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    public Func<bool>? Direct { get; init; }
}

/// <summary>메타 연결 상태 20~27의 실제 분기와 선택된 효과 순서를 실행한다.</summary>
public static class ClientMetaConnectionState
{
    /// <summary>도달한 위치에서만 실제 장치를 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("메타 접속 상태의 실제 선택 장치 미연결");
    /// <summary>같은 현재 144바이트 상태의 선택한 DWORD를 읽는다.</summary>
    private static uint Read(Memory<byte> bytes, int offset = 0) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span[offset..]);
    /// <summary>선택한 상태의 첫 DWORD만 쓰고 나머지를 보존한다.</summary>
    private static void Write(Memory<byte> bytes, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Span, value);

    /// <summary>현재 Client 상태에서 Root 또는 Challenge 접속 단계를 수행한다.</summary>
    /// <param name="selected">현재 상태 번호 20~27이다.</param>
    /// <param name="state">같은 Client의 현재·예약 상태다.</param>
    /// <param name="hooks">원문 도달 위치에서 호출할 실제 장치다.</param>
    /// <returns>정상 완료 시 공통 상태 확정이다.</returns>
    public static LocalMissionParentResult Run(uint selected, LocalMissionStateStorage state, ClientMetaConnectionHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (Read(state.Current) != selected) throw new InvalidOperationException("메타 연결의 실제 current 계약");
        switch (selected)
        {
            case 20:
                // 직접 접속 실패는 주소·포트 확인 안내로 바꾼다(2026-12-24 DN 2.439 DN-MPIP-1, cpppj CP1561).
                Need(hooks.Progress)(hooks.Direct?.Invoke() == true ? "Multiplayer server connection failed. Check the address and port." : "Failed to connect."); Write(state.Next, 3); break;
            case 21:
            {
                Need(hooks.Progress)("Contacting Root Server.");
                string endpoint = Need(hooks.RootAddress)(unchecked((int)Read(state.Current, 0x44)));
                if (endpoint.Length == 0) Need(hooks.Diagnostic)("nextState.serverNum is invalid.\n");
                _ = Need(hooks.Connect)(endpoint, 0, 0); Write(state.Next, 22); break;
            }
            case 22:
            {
                int status = Need(hooks.Status)(10); bool open = Need(hooks.IsOpen)(10);
                if (!open || status < 0) { Need(hooks.Disconnect)(10); Need(hooks.Progress)("Root Server login failure."); Need(hooks.Request)(20); }
                else if (status == 0) Write(state.Next, 22);
                else { Need(hooks.RootLogin)(10); Need(hooks.Request)(23); }
                break;
            }
            case 23: Need(hooks.Progress)("Root Server connected. Awaiting login reply."); break;
            case 24: Need(hooks.Request)(25); break;
            case 25:
            {
                Need(hooks.Progress)("Contacting Challenge Server.");
                string? endpoint = Need(hooks.ChallengeAddress)(unchecked((int)Read(state.Current, 0x44)));
                if (endpoint is null) { Need(hooks.Diagnostic)("nextState.serverNum is invalid.\n"); Need(hooks.Request)(20); break; } // 원문은 없는 주소를 읽어 종료된다. 서버 목록이 없는 LAN에서 구역을 옮길 때 게임이 끝나지 않게 접속 실패(20)로 보낸다. 2026-12-25 DN 2.471
                _ = Need(hooks.Connect)(endpoint, 0, 1); Write(state.Next, 26); break;
            }
            case 26:
            {
                int status = Need(hooks.Status)(11); bool open = Need(hooks.IsOpen)(11);
                // 직접 접속은 자동 로컬 서버 전환(38) 없이 실패(20)로 돌아간다(2026-12-24 DN 2.439 DN-MPIP-1, cpppj CP1561).
                if (!open || status < 0) { Need(hooks.Disconnect)(11); Write(state.Next, hooks.Direct?.Invoke() == true ? 20u : 38u); }
                else if (status == 0) Write(state.Next, 26);
                else { Need(hooks.ChallengeLogin)(); Need(hooks.Progress)("Challenge Server connected. Awaiting login reply."); Need(hooks.Request)(27); }
                break;
            }
            case 27: break;
            default: throw new InvalidOperationException("메타 연결 상태 20~27 밖은 미연결");
        }
        return LocalMissionParentResult.Commit;
    }
}
