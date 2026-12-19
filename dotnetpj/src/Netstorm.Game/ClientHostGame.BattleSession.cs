using System.Buffers.Binary;
using System.Text;

// 같은 Native State7의 준비된 Player/Core·Surface를 일반 전투 Session에 인계한다.
namespace Netstorm.Client.Host;

/// <summary>원문 GeneralBattle 생성자의 무초기화 장치 조립과 현재 이름 인계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>실제 전투 준비 뒤 장기 소유자를 빌린다. Zone·Login 적재와 State8 예약은 다음 호출자가 수행한다.</summary>
    /// <param name="request">같은 State7 앞부분과 월드 인계가 캡처한 실제 요청이다.</param>
    public HostSession PrepareNativeGeneralBattleSession(ClientNativeBattleStartingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("현재 전투 실제 표시/연소 장치는 Windows 전용이다");
        var storage = _surfaceGlobals.Storage;
        if (_missionSession is not null || _missionRuntime is not null || _gameplay.Borrowed() || storage.Borrowed())
            throw new InvalidOperationException("전투 Session의 이전 실제 Runtime 반납 필요");
        if (request.Starting is null || BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span) != 7
            || !storage.UsesNativeTransmissionDevices() || !storage.OwnerMode.Battle || storage.OwnerMode.Fort || storage.OwnerMode.Challenge
            || !storage.Links.Battle || storage.Links.Mission || _gameplay.World.MissionPost || _gameplay.World.Editor != 0)
            throw new InvalidOperationException("전투 Session의 실제 State7/비미션 전투 준비 필요");
        // 준비된 Player1의 실제 Core10BYTE 주소만 허용하며 Player 선택·초기화를 다시 실행하지 않는다.
        // 메타 전투방(이전 상태 33)에서 시작하면 원문 정리가 Core를 비운 채 둔다. cpp 대기실 경로처럼 Player1 Core를 다시 고른다.
        // 2026-12-20 2.344에서 추가했다. 없으면 전투 월드를 만들지 못했다.
        if (_gameplay.CoreData.Current.IsEmpty) _gameplay.CoreData.Select(_gameplay.Player, 0u, 1, 1);
        var players = _gameplay.PlayerRecords.Records;
        if (players.Length != 9 * 180 || !_gameplay.CoreData.Players.Equals(players)
            || !_gameplay.CoreData.Current.Equals(players.Slice(180 + 0x6c, 10)))
            throw new InvalidOperationException("전투 Session의 같은 준비 Player/Core 별칭 필요");
        return CreateNativePreparedWorldSession(request);
    }

    /// <summary>원문 생성자의 모드 쓰기 뒤 현재 복구 표식을 대조하고 BYTE 이름과 NUL만 덮는다. 뒤쪽 기존 바이트는 보존한다.</summary>
    private void CopyNativeBattleHandle(ClientNativeBattleStartingRequest request)
    {
        byte[] current = _subscriberGlobals.Handle;
        string name = request.Handle;
        if (request.Reconnect != (BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Current.Span[0x84..]) != 0)
            || (!request.Reconnect && name.Length == 0) || name.Length >= current.Length || name.Contains('\0'))
            throw new InvalidOperationException("전투 Session의 실제 복구 표식/사용자 이름 범위");
        Encoding.Latin1.GetBytes(name, current); current[name.Length] = 0;
    }
}
