using Netstorm.Core.Original;
using Netstorm.Net;

// 원격 Tell의 고정 수신과 가변 길이 관찰기를 현재 Client 표에 설치한다.
namespace Netstorm.Client;

/// <summary>NativeGameplayPacketReceivers.cpp의 70h 행과 실제 Session 대여다.</summary>
public static partial class NativeGameplayPacketReceivers
{
    /// <summary>원격 Tell의 실제 메시지 번호다.</summary>
    private const uint TellMessage = 0x70;
    /// <summary>현재 패킷 종류로 재선택하지 않는 원문 수신 주소다.</summary>
    private const uint TellEntry = 0x004cf980;

    /// <summary>현재 Session을 설치 때 조회하지 않고 실제 진단·길이 관찰기와 고정 수신만 등록한다.</summary>
    public static void InstallTell(ClientGameplayGlobals game, RawSurfaceStorage storage, RawPacketDispatch dispatch)
    {
        ArgumentNullException.ThrowIfNull(game); ArgumentNullException.ThrowIfNull(storage); ArgumentNullException.ThrowIfNull(dispatch);
        if (!ReferenceEquals(storage.GameAux(), game.GameAux)) throw new ArgumentException("원격 Tell의 같은 Client GameAux 필요", nameof(storage));
        dispatch.ObservePacket(TellMessage, (packet, sending) => RawRemoteTellPacket.Observe(packet, sending, storage.AssertDisplay));
        dispatch.Version(TellMessage, 1, 0); dispatch.RequireLength(TellMessage, 0xffff);
        dispatch.RegisterCanonicalDirect(TellMessage, TellEntry, (_, _, packet) =>
        {
            var session = game.RequireSession(); using var runtime = game.PinCurrentRuntime(session); session.ReceiveFixedGameplayPacket(TellEntry, packet);
        });
    }

    /// <summary>원래 caller의 등록 시점에 같은 수신과 관찰기·metadata만 대여한다.</summary>
    public static void BindTell(RawPacketDispatch dispatch)
    {
        ArgumentNullException.ThrowIfNull(dispatch); PacketRegistration row = dispatch.Registration(TellMessage); CanonicalPacketReceiver? receiver = dispatch.SnapshotReceiver(TellMessage);
        if (receiver is null || receiver.NativeEntry != TellEntry || row.Version != 1 || row.Mismatch != 0 || row.Length != 0xffff || row.Observer is not null || row.PacketObserver is null)
            throw new InvalidOperationException("Native 원격 Tell의 실제 고정F/metadata 불일치");
        dispatch.RegisterCanonical(TellMessage, receiver);
    }
}
