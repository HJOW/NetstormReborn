using Netstorm.Core.Original;
using Netstorm.Net;

// 원문 고정 gameplay 수신 26개와 실제 Session 대여를 연결한다.
namespace Netstorm.Client;

/// <summary>현재 실제 게임 세션의 불변 수신 코드와 원본 metadata를 유지한다.</summary>
public static partial class NativeGameplayPacketReceivers
{
    /// <summary>원본 관찰기의 NULL·빈 함수·가변 패킷 종류다.</summary>
    private enum GameplayObserverKind
    {
        /// <summary>관찰기가 없는 원본 행이다.</summary>
        None,
        /// <summary>반환만 하는 비영 관찰기다.</summary>
        Empty,
        /// <summary>경로 노드 수로 길이를 확정한다.</summary>
        Path,
        /// <summary>개발 명령 문자열의 길이를 확정한다.</summary>
        Developer,
        /// <summary>여러 객체 삭제 수로 길이를 확정한다.</summary>
        Delete,
        /// <summary>문자열 알림의 길이를 확정한다.</summary>
        Tell,
        /// <summary>압축 객체의 길이를 확정한다.</summary>
        Compressed,
    }
    /// <summary>하나의 원본 메시지 번호·고정 코드·길이·관찰기다.</summary>
    /// <param name="Type">원본 메시지 번호다.</param>
    /// <param name="Entry">원본의 불변 수신 코드 식별자다.</param>
    /// <param name="Length">고정 길이 또는 가변 표시 WORD다.</param>
    /// <param name="Observer">현재 송신·수신 관찰기 종류다.</param>
    private readonly record struct GameplayReceiverSpec(uint Type, uint Entry, ushort Length, GameplayObserverKind Observer);
    /// <summary>PATCH 원본의 실제 26개 고정 수신과 관찰기다.</summary>
    private static readonly GameplayReceiverSpec[] GameplayReceivers =
    [
        new(0x2c, 0x00433c30, 35, GameplayObserverKind.Empty), new(0x2d, 0x004327b0, 18, GameplayObserverKind.Empty),
        new(0x2e, 0x00433170, 8, GameplayObserverKind.Empty), new(0x30, 0x00489ee0, 0xffff, GameplayObserverKind.Path),
        new(0x31, 0x0044dba0, 0xffff, GameplayObserverKind.Developer), new(0x33, 0x004a71c0, 18, GameplayObserverKind.Empty),
        new(0x34, 0x004333f0, 12, GameplayObserverKind.Empty), new(0x35, 0x0046e940, 20, GameplayObserverKind.Empty),
        new(0x38, 0x0045e410, 0xffff, GameplayObserverKind.None), new(0x39, 0x0045e2b0, 0xffff, GameplayObserverKind.None),
        new(0x3a, 0x0046a0c0, 0xffff, GameplayObserverKind.None), new(0x3b, 0x00466d30, 0xffff, GameplayObserverKind.None),
        new(0x3c, 0x00466b60, 0xffff, GameplayObserverKind.None), new(0x4a, 0x00432710, 7, GameplayObserverKind.Empty),
        new(0x4b, 0x004326e0, 6, GameplayObserverKind.Empty), new(0x53, 0x004436b0, 6, GameplayObserverKind.Empty),
        new(0x5b, 0x004266c0, 6, GameplayObserverKind.Empty), new(0x62, 0x00433120, 0xffff, GameplayObserverKind.Delete),
        new(0x65, 0x00432850, 13, GameplayObserverKind.Empty), new(0x6a, 0x0044a280, 0xffff, GameplayObserverKind.None),
        new(0x70, 0x004cf980, 0xffff, GameplayObserverKind.Tell), new(0x73, 0x0045e5d0, 0xffff, GameplayObserverKind.None),
        new(0x74, 0x0045e4f0, 0xffff, GameplayObserverKind.None), new(0x7a, 0x00434080, 0xffff, GameplayObserverKind.Compressed),
        new(0x7e, 0x00497030, 28, GameplayObserverKind.Empty), new(0x86, 0x00426490, 20, GameplayObserverKind.Empty),
    ];

    /// <summary>같은 장기 Client 소유자로 26개 기준 수신과 원본 관찰기를 설치한다.</summary>
    public static void Install(RawPacketDispatch dispatch, ClientGameplayGlobals game, RawSurfaceStorage storage)
    {
        ArgumentNullException.ThrowIfNull(dispatch); ArgumentNullException.ThrowIfNull(game); ArgumentNullException.ThrowIfNull(storage);
        if (!storage.UsesNativeTransmissionDevices() || !ReferenceEquals(storage.GameAux(), game.GameAux)) throw new ArgumentException("Native gameplay의 실제 전송과 같은 GameAux 필요");
        // 선택한 원본 관찰기와 고정 코드만 등록하고 다른 메시지 표는 건드리지 않는다.
        foreach (GameplayReceiverSpec spec in GameplayReceivers)
        {
            switch (spec.Observer)
            {
                case GameplayObserverKind.None: dispatch.Observe(spec.Type, null); break;
                case GameplayObserverKind.Empty: dispatch.Observe(spec.Type, static _ => { }); break;
                case GameplayObserverKind.Path:
                case GameplayObserverKind.Compressed: dispatch.ObservePacket(spec.Type, (packet, sending) => ClientVariablePacketObservers.Observe(spec.Type, packet, sending, storage.AssertDisplay)); break;
                case GameplayObserverKind.Developer: dispatch.ObservePacket(spec.Type, (packet, sending) => RawDeveloperCommandPacket.Observe(packet, sending, storage.AssertDisplay)); break;
                case GameplayObserverKind.Delete: dispatch.ObservePacket(spec.Type, (packet, sending) => RawSquidMutationReceive.ObserveRemoteDeletedMany(packet, sending, storage.AssertDisplay)); break;
                case GameplayObserverKind.Tell: dispatch.ObservePacket(spec.Type, (packet, sending) => RawRemoteTellPacket.Observe(packet, sending, storage.AssertDisplay)); break;
            }
            dispatch.Version(spec.Type, 1, 0); dispatch.RequireLength(spec.Type, spec.Length);
            dispatch.RegisterCanonicalDirect(spec.Type, spec.Entry, (_, _, packet) =>
            {
                var session = game.RequireSession(); using var runtime = game.PinCurrentRuntime(session); session.ReceiveFixedGameplayPacket(spec.Entry, packet);
            });
        }
    }

    /// <summary>원본 호출 순서에서 현재 고정 코드와 metadata를 검증하고 같은 수신을 대여한다.</summary>
    public static void Bind(RawPacketDispatch dispatch, uint type)
    {
        ArgumentNullException.ThrowIfNull(dispatch);
        // 원본 표의 한 행만 선택하며 다른 종류는 명시적으로 거부한다.
        foreach (GameplayReceiverSpec spec in GameplayReceivers)
        {
            if (spec.Type != type) continue;
            PacketRegistration row = dispatch.Registration(type); CanonicalPacketReceiver? receiver = dispatch.SnapshotReceiver(type);
            bool observerMatches = spec.Observer == GameplayObserverKind.None ? row.Observer is null && row.PacketObserver is null
                : spec.Observer == GameplayObserverKind.Empty ? row.Observer is not null && row.PacketObserver is null
                : row.Observer is null && row.PacketObserver is not null;
            if (receiver is null || receiver.NativeEntry != spec.Entry || row.Version != 1 || row.Mismatch != 0 || row.Length != spec.Length || !observerMatches)
                throw new InvalidOperationException("Native gameplay의 실제 고정F/metadata 불일치");
            dispatch.RegisterCanonical(type, receiver); return;
        }
        throw new ArgumentException("알 수 없는 Native gameplay 수신 등록 종류", nameof(type));
    }
}
