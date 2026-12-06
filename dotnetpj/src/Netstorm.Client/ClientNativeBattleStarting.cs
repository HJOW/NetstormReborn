using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;

// 일반 전투 State7의 정리 전 캡처와 실제 전투 모드 진입을 연결한다.
namespace Netstorm.Client;

/// <summary>현재 Client의 State7과 정리 전 보관 대상이다.</summary>
public sealed class ClientNativeBattleStartingGlobals
{
    /// <summary>같은 현재·다음 상태 블록이다.</summary>
    public required LocalMissionStateStorage State { get; init; }
    /// <summary>같은 실제 구역 예약 수다.</summary>
    public required UIntBox ZonePending { get; init; }
    /// <summary>현재 HTML 배경의 실제 저장소다.</summary>
    public required Memory<byte> Background { get; init; }
    /// <summary>같은 게임 시각 틱 상자다.</summary>
    public required UIntBox GameTicks { get; init; }
    /// <summary>같은 소스 종류 상자다.</summary>
    public required UIntBox SourceType { get; init; }
    /// <summary>CD 확인 결과를 쓸 실제 상자다.</summary>
    public required UIntBox CdPresent { get; init; }
}

/// <summary>한 번의 원문 전투 진입이 보관하는 정리 전 지역값이다.</summary>
public sealed class ClientNativeBattleStartingRequest
{
    /// <summary>요청을 만든 실제 새 전투/저장 복구 경로의 표식이다. Session 생성 때 현재 State7의 재접속 DWORD와 대조한다.</summary>
    public bool Reconnect { get; init; }
    /// <summary>원문 Native 1b처럼 현재 0x54의 40바이트 문자열로 State8에 접속하면 참이다. 1a·LAN 바이너리면 거짓이다.</summary>
    /// <remarks>2026-12-07 1.812에서 H-1f3a3b4(b4)의 텍스트 접속을 구분하려고 추가했다. cpppj LoadNativeBattleWorldBody의 textAddress=true와 LoadLanBattleWorldBody의 거짓에 대응한다.</remarks>
    public bool TextAddress { get; init; }
    /// <summary>한 번만 캡처하는 원문 State7 지역값이다.</summary>
    public LocalMissionStartingSnapshot? Starting { get; internal set; }
    /// <summary>실제 구역 패킷을 저장했는지다.</summary>
    public bool StoredZone { get; internal set; }
    /// <summary>저장된 구역의 실제 소유 토큰이며 구역이 없으면 0이다.</summary>
    public uint ZoneToken { get; internal set; }

    /// <summary>기존 월드 정리 뒤 읽은 실제 로컬 사용자 이름이다.</summary>
    public string Handle { get; private set; } = "";

    /// <summary>같은 현재 NUL 종료 BYTE를 읽고 원래 각 바이트를 보존해 이름을 교체한다.</summary>
    /// <param name="current">실제 현재 사용자 이름의 물리 저장소다.</param>
    public void CaptureCurrentHandle(ReadOnlySpan<byte> current)
    {
        int end = current.IndexOf((byte)0);
        if (end < 0) throw new ArgumentOutOfRangeException(nameof(current), "전투 State7 현재 이름의 NUL 누락");
        Handle = Encoding.Latin1.GetString(current[..end]);
    }
}

/// <summary>State7의 각 위치에서 호출하는 실제 Game 장치다.</summary>
public sealed class ClientNativeBattleStartingHooks
{
    /// <summary>현재 호스트를 실제 미션 로딩 상태로 바꾼다.</summary>
    public Action? BeginLoading { get; init; }
    /// <summary>현재 카메라의 기본 분모를 선택한다.</summary>
    public Action? SelectDenominator { get; init; }
    /// <summary>같은 기존 월드를 지정 이유로 정리한다.</summary>
    public Action<uint>? Cleanup { get; init; }
    /// <summary>현재 CD 확인 결과를 얻는다.</summary>
    public Func<uint>? CheckCd { get; init; }
    /// <summary>명령 창이 있을 때만 현재 명령을 갱신한다.</summary>
    public Action? RefreshCommands { get; init; }
    /// <summary>같은 전투 모드와 전투 링크를 켠다.</summary>
    public Action? SetBattle { get; init; }
    /// <summary>실제 음향 장치가 있으면 전투 장면 음악을 선택한다.</summary>
    public Action? StartBattleScene { get; init; }
}

/// <summary>cpppj UberLan.inc의 Native State7 월드 생성 전 앞부분이다.</summary>
public static class ClientNativeBattleStarting
{
    /// <summary>도달한 선택 장치만 필요로 한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("전투 State7 준비의 실제 선택 장치 미연결");

    /// <summary>현재 State7의 정리 전 캡처와 CD·전투 모드를 원문 순서로 실행한다.</summary>
    /// <param name="globals">같은 실제 Client 상태와 보관 상자다.</param>
    /// <param name="request">같은 진입이 한 번 사용하는 지역값이다.</param>
    /// <param name="hooks">현재 위치에서 선택되는 실제 호스트 장치다.</param>
    public static void Prepare(ClientNativeBattleStartingGlobals globals, ClientNativeBattleStartingRequest request, ClientNativeBattleStartingHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(request); ArgumentNullException.ThrowIfNull(hooks);
        if (BinaryPrimitives.ReadUInt32LittleEndian(globals.State.Current.Span) != 7 || request.Starting is not null)
            throw new InvalidOperationException("전투 State7의 실제 현재 상태 또는 중복 캡처 오류");
        Need(hooks.BeginLoading)(); Need(hooks.SelectDenominator)();
        LocalMissionStartingSnapshot starting = RawLocalMissionState.CaptureStarting(globals.State.Current, globals.ZonePending, globals.Background, globals.GameTicks, globals.SourceType);
        request.Starting = starting; request.StoredZone = starting.ZonePending != 0;
        request.ZoneToken = request.StoredZone ? BinaryPrimitives.ReadUInt32LittleEndian(globals.State.Current.Span[0x80..]) : 0;
        Need(hooks.Cleanup)(1); globals.CdPresent.Value = Need(hooks.CheckCd)(); hooks.RefreshCommands?.Invoke();
        RawLocalMissionState.RestoreStarting(globals.State.Current, starting, globals.GameTicks, globals.SourceType);
        Need(hooks.SetBattle)(); hooks.StartBattleScene?.Invoke();
    }
}
