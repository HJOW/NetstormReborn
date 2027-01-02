using System.Buffers.Binary;
using Netstorm.Client.Input;

// 메타맵의 참가·항해 명령을 현재 Client 장치에 묶는다. cpppj UberGump/ClientMetaPacketReceivers의 같은 조립이다.
namespace Netstorm.Client.Host;

/// <summary>메타 항해 결선 부분이다. 2026-12-20 2.341에서 추가했다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>입력 큐의 참가·항해 명령을 처리한다. 메타 세션이 아니면 소비하지 않는다.</summary>
    /// <param name="input">같은 입력 큐의 사건이다.</param>
    /// <returns>소비하면 참이다.</returns>
    private bool DispatchNativeMetaSailInput(InputEvent input)
    {
        if (_missionSession is not { OwnerMode.Challenge: true }) return false;
        return NativeMetaSail.Dispatch(input, BindNativeMetaSailInput);
    }

    /// <summary>명령 처리 시점의 진단 값·빈 좌석·안내·송신 장치를 만든다.</summary>
    private NativeMetaSailInputHooks BindNativeMetaSailInput()
    {
        var startup = _startup ?? throw new InvalidOperationException("메타 항해의 시작 설정 없음");
        var sail = new NativeMetaSailHooks
        {
            Subscriber = () => CurrentSubscriber,
            Seat = (participant, battle, seat) => NativeMetaSeatPosition.CalculateCurrent(_challenge, _surfaceGlobals.Storage, _gameplay.Camera, participant, battle, seat),
            Send = packet => _connections.Registry.SendMutableNative(11, packet, _gameplay.PlayerRecords.Records, _surfaceGlobals.Storage.AssertDisplay),
            Animate = MoveNativeMetaParticipant,
        };
        return new()
        {
            PassedDiagnostics = () => _nsInfoGlobals.PassedDiags.Value,
            NoShowWarning = () => startup.Configuration.GetInt("noShowWarnFailedDiags"),
            ServerSelection = () => _nsInfoGlobals.ServerSelection.Value,
            FreeSlots = battle =>
            {
                ReadOnlySpan<byte> record = _challenge.Battle(battle).Span;
                uint count = 0;
                // 좌석 8개의 참가자 번호가 정확히 0인 곳을 센다.
                for (int slot = 0; slot < 8; ++slot)
                    if (BinaryPrimitives.ReadUInt32LittleEndian(record[(0x38 + slot * 4)..]) == 0) ++count;
                return count;
            },
            Tell = section => { _ = (_menuInput ?? throw new InvalidOperationException("메타 안내의 메뉴 입력 없음")).TryShowTell(section); },
            Join = parameter => NativeMetaSail.Join(_challenge, parameter, sail),
            Sail = (x, y) => NativeMetaSail.Sail(_challenge, x, y, sail),
            Suppress = () => { _ = startup.Configuration.SetInt("noShowWarnFailedDiags", 1); },
        };
    }
}
