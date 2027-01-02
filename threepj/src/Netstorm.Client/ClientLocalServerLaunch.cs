using System.Buffers.Binary;
using Netstorm.Core.Original;

// 로컬 서버 실행 상태의 실제 파일 후보와 선택 효과 순서를 보존한다.
namespace Netstorm.Client;

/// <summary>State37이 도달한 시점에 선택하는 현재 UI·파일·프로세스 장치다.</summary>
public sealed class ClientLocalServerLaunchHooks
{
    /// <summary>서버 전환 진행 메시지를 표시한다.</summary>
    public Action? Progress { get; init; }
    /// <summary>현재 검색 장치와 연결을 닫는다.</summary>
    public Action? CloseDiscovery { get; init; }
    /// <summary>현재 설정에서 서버 실행 파일 이름을 읽는다.</summary>
    public Func<string>? Executable { get; init; }
    /// <summary>현재 경로 접두와 실행 파일 이름으로 실제 후보를 구성한다.</summary>
    public Func<string, string, string>? Format { get; init; }
    /// <summary>후보의 실제 파일 출처를 확인한다.</summary>
    public Func<string, uint>? Exists { get; init; }
    /// <summary>선택한 실제 서버를 인자와 대기 값으로 시작한다.</summary>
    public Action<string, string, uint>? Launch { get; init; }
}

/// <summary>원문 State37의 여섯 파일 후보와 실제 실행 순서다.</summary>
public static class ClientLocalServerLaunch
{
    /// <summary>원문의 후보 접두를 실제 검색 순서로 보관한다.</summary>
    private static readonly string[] Prefixes = [@".\debug\", @"..\r\debug\", @"..\..\r\debug\", @".\r\debug\", @".\", @"..\"];

    /// <summary>선택한 위치에 도달한 실제 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("로컬 서버 실행의 실제 선택 장치 미연결");

    /// <summary>진행·검색 종료 뒤 첫 실제 후보를 실행하고 다음 상태를 선택한다.</summary>
    public static LocalMissionParentResult Run(LocalMissionStateStorage state, ClientLocalServerLaunchHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (BinaryPrimitives.ReadUInt32LittleEndian(state.Current.Span) != 37) throw new InvalidOperationException("로컬 서버 실행의 실제 현재 상태 계약");
        Need(hooks.Progress)(); Need(hooks.CloseDiscovery)(); string executable = Need(hooks.Executable)();
        // 앞 후보가 없을 때마다 다음34를 쓰고 첫 실제 파일을 선택한다.
        foreach (string prefix in Prefixes)
        {
            string candidate = Need(hooks.Format)(prefix, executable);
            if (Need(hooks.Exists)(candidate) == 0) { BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 34); continue; }
            Need(hooks.Launch)(candidate, "lan", 0); BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 38); return LocalMissionParentResult.Commit;
        }
        return LocalMissionParentResult.Commit;
    }
}
