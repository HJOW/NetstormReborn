using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 연결 완료 뒤 현재 전역과 화면·서버 장치를 같은 순서로 갱신한다.
namespace Netstorm.Client;

/// <summary>cpppj/src/client/NativeMetaConnectedState.cpp의 현재 공유 전역이다.</summary>
public sealed class ClientMetaConnectedGlobals
{
    /// <summary>같은 Client의 현재·다음 상태다.</summary>
    public required LocalMissionStateStorage State { get; init; }
    /// <summary>현재 메타 데이터 모드다.</summary>
    public required UIntBox MetadataMode { get; init; }
    /// <summary>현재 메타 접속 여부다.</summary>
    public required UIntBox Connected { get; init; }
    /// <summary>현재 게임 로그인 통지 여부다.</summary>
    public required UIntBox Notified { get; init; }
    /// <summary>현재 전투장 호스트 인덱스 캐시다.</summary>
    public required UIntBox PeerIndex { get; init; }
    /// <summary>현재 호스트 값 캐시다.</summary>
    public required UIntBox PeerValue { get; init; }
    /// <summary>현재 자기 전투 번호 캐시다.</summary>
    public required UIntBox Battle { get; init; }
    /// <summary>현재 자기 좌석 캐시다.</summary>
    public required UIntBox Seat { get; init; }
    /// <summary>현재 게임 서버 포트다.</summary>
    public required UIntBox GamePort { get; init; }
}

/// <summary>메타 접속 상태가 선택한 실제 UI·전송 장치다.</summary>
public sealed class ClientMetaConnectedHooks
{
    /// <summary>접속 진행 창을 닫는다.</summary>
    public Action? CloseProgress { get; init; }
    /// <summary>현재 메타 표시 전체를 다시 구성한다.</summary>
    public Action? Display { get; init; }
    /// <summary>현재 Root 연결에 로그인 요청을 보낸다.</summary>
    public Action<uint>? RootLogin { get; init; }
    /// <summary>현재 게임 포트의 실제 리스너를 연다.</summary>
    public Action<uint>? Listen { get; init; }
    /// <summary>현재 언어로 표시 문자열을 번역한다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>이미 번역한 진행 메시지를 표시한다.</summary>
    public Action<string>? Progress { get; init; }
    /// <summary>현재 모달의 실제 serial이며 창이 없으면 null이다.</summary>
    public Func<uint?>? ModalSerial { get; init; }
    /// <summary>같은 상태 저장소의 즉시 상태를 요청한다.</summary>
    public Action<uint>? Request { get; init; }
}

/// <summary>메타 State29~32의 현재 전역과 선택 효과 순서를 처리한다.</summary>
public static class ClientMetaConnectedState
{
    /// <summary>원문이 실제 선택한 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("메타 접속 상태의 실제 선택 장치 미연결");
    /// <summary>같은 현재 블록의 비정렬 DWORD를 읽는다.</summary>
    private static uint Read(Memory<byte> bytes, int offset = 0) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span[offset..]);
    /// <summary>같은 다음 블록의 첫 DWORD만 쓴다.</summary>
    private static void Next(Memory<byte> bytes, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Span, value);

    /// <summary>현재 연결 상태를 실행하고 공통 확정을 반환한다.</summary>
    /// <param name="selected">현재 상태 번호 29~32다.</param>
    /// <param name="globals">같은 Client가 보유한 실제 상태와 전역이다.</param>
    /// <param name="hooks">선택 위치에서 호출할 실제 장치다.</param>
    /// <returns>원문 공통 상태 확정이다.</returns>
    public static LocalMissionParentResult Run(uint selected, ClientMetaConnectedGlobals globals, ClientMetaConnectedHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(hooks);
        LocalMissionStateStorage state = globals.State;
        if (Read(state.Current) != selected || selected < 29 || selected > 32)
            throw new InvalidOperationException("메타 State29~32의 실제 current 계약");
        switch (selected)
        {
            case 29:
            {
                Need(hooks.CloseProgress)(); globals.MetadataMode.Value = 1; globals.Connected.Value = 1;
                Need(hooks.Display)(); Need(hooks.RootLogin)(11); uint port = globals.GamePort.Value;
                globals.PeerIndex.Value = uint.MaxValue; globals.PeerValue.Value = uint.MaxValue;
                globals.Battle.Value = uint.MaxValue; globals.Seat.Value = uint.MaxValue; globals.Notified.Value = 0;
                Need(hooks.Listen)(port); Next(state.Next, 33); break;
            }
            case 30:
                Need(hooks.Progress)(Need(hooks.Translate)("Communicating with Challenge Server.")); globals.Connected.Value = 0; break;
            case 31: globals.Connected.Value = 1; break;
            case 32:
            {
                uint? serial = Need(hooks.ModalSerial)();
                if (serial is null || serial.Value != Read(state.Current, 0x3c)) Need(hooks.Request)(20);
                else Next(state.Next, 32);
                break;
            }
        }
        return LocalMissionParentResult.Commit;
    }
}
