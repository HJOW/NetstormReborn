using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 Challenge 로그인 응답과 현재 CS·모달 효과를 원문 순서로 연결한다.
namespace Netstorm.Client;

/// <summary>NativeMetaConnectedState.cpp의 State28이 빌리는 현재 전역이다.</summary>
public sealed class ClientMetaLoginGlobals
{
    /// <summary>같은 Client의 현재·단계·즉시 상태 블록이다.</summary>
    public required LocalMissionStateStorage State { get; init; }
    /// <summary>같은 현재 CS 기록 소유자다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }
    /// <summary>현재 메타 영역 번호다.</summary>
    public required UIntBox Zone { get; init; }
}

/// <summary>State28의 각 분기에서 선택할 실제 UI·상태 장치다.</summary>
public sealed class ClientMetaLoginHooks
{
    /// <summary>같은 현재 상태 저장소에 즉시 상태를 요청한다.</summary>
    public Action<uint>? Request { get; init; }
    /// <summary>같은 현재 카메라를 실제 크기로 되돌린다.</summary>
    public Action? ResetCamera { get; init; }
    /// <summary>현재 언어로 원문 메시지를 번역한다.</summary>
    public Func<string, string>? Translate { get; init; }
    /// <summary>원문 256바이트 지역 버퍼의 문자열 한 인자 CRT 서식을 처리한다.</summary>
    public Func<string, string, string>? Format { get; init; }
    /// <summary>완성된 진행 메시지를 그대로 표시한다.</summary>
    public Action<string>? Progress { get; init; }
    /// <summary>현재 실패 안내를 열고 실제 창 serial을 반환한다.</summary>
    public Func<string, uint>? Tell { get; init; }
}

/// <summary>State28의 로그인 결과와 원문 실패 안내 분기를 실행한다.</summary>
public static class ClientMetaLoginState
{
    /// <summary>도달한 위치의 실제 선택 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("메타 로그인 상태의 실제 선택 장치 미연결");
    /// <summary>같은 상태 블록의 비정렬 DWORD를 읽는다.</summary>
    private static uint Read(Memory<byte> bytes, int offset = 0) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span[offset..]);
    /// <summary>같은 즉시 블록의 선택한 DWORD만 쓴다.</summary>
    private static void Write(Memory<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Span[offset..], value);
    /// <summary>원문 표의 여섯 로그인 결과 문구다.</summary>
    private static readonly string[] Reasons = ["Unspecified reason", "Login successful", "Initial info sent", "Player already logged in", "Name length is bad", "The server is full"];

    /// <summary>Unknown을 먼저 번역한 뒤 선택한 이유를 다시 번역한다.</summary>
    /// <param name="code">부호 있는 현재 로그인 결과다.</param>
    /// <param name="translate">같은 현재 언어의 번역기다.</param>
    /// <returns>원문 번역 순서의 결과다.</returns>
    public static string Reason(int code, Func<string, string>? translate)
    {
        string reason = Need(translate)("Unknown error");
        if (code >= 0 && code < Reasons.Length) reason = Reasons[code];
        return Need(translate)(reason);
    }

    /// <summary>현재 State28의 성공 또는 실패 분기를 실행하고 공통 확정을 반환한다.</summary>
    /// <param name="globals">현재 같은 Client와 CS의 물리다.</param>
    /// <param name="hooks">선택한 경로의 실제 하위 장치다.</param>
    /// <returns>원문의 공통 상태 확정이다.</returns>
    public static LocalMissionParentResult Run(ClientMetaLoginGlobals globals, ClientMetaLoginHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(hooks);
        var state = globals.State;
        if (Read(state.Current) != 28) throw new InvalidOperationException("메타 State28의 실제 current 계약");
        if (Read(state.Current, 0x38) == 1)
        {
            RawChallengeState.Reset(globals.Challenge.Bytes.Span); Need(hooks.Request)(29);
            globals.Zone.Value = Read(state.Phase, 0x34); Need(hooks.ResetCamera)();
        }
        else
        {
            string pattern = Need(hooks.Translate)("Challenge server login denied:%s");
            string reason = Reason(unchecked((int)Read(state.Current, 0x38)), hooks.Translate);
            string message = Need(hooks.Format)(pattern, reason); Need(hooks.Progress)(message);
            string section = Read(state.Current, 0x38) switch { 3 => "CSLAlreadyHere", 4 => "CSLBadNameLen", 5 => "CSLServerFull", 6 => "CSLShutdown", _ => "CSLGenericFail" };
            uint serial = Need(hooks.Tell)(section); Write(state.Immediate, 0x3c, serial);
            Need(hooks.Request)(32); Need(hooks.ResetCamera)();
        }
        return LocalMissionParentResult.Commit;
    }
}
