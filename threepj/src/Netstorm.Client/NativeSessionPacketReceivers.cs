using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 원본 Session의 Carrier·건설·연구 등록 순서를 현재 장기 고정 수신에 적용한다.
namespace Netstorm.Client;

/// <summary>실제 Session 등록 호출자가 수명 관문과 대여를 확보한 뒤 사용하는 Native 등록 본체다.</summary>
public static class NativeSessionPacketReceivers
{
    /// <summary>가장 먼저 등록하는 세 동맹 메시지다.</summary>
    private static readonly uint[] AllianceFirst = [0x77, 0x79, 0x6f];
    /// <summary>동맹 다음에 등록하는 gameplay 메시지의 원본 순서다.</summary>
    private static readonly uint[] GameplayAfterSettings =
    [0x33, 0x34, 0x35, 0x30, 0x6a, 0x2c, 0x3a, 0x39, 0x86, 0x3b, 0x3c, 0x38, 0x73, 0x74, 0x53, 0x62, 0x4a, 0x4b, 0x2d, 0x2e, 0x65, 0x7e, 0x7a, 0x70, 0x5b];
    /// <summary>gameplay 다음에 등록하는 운반·의식 메시지의 원본 순서다.</summary>
    private static readonly uint[] CarrierAfterGameplay = [0x40, 0x4f, 0x50, 0x60, 0x61, 0x5c, 0x5f, 0x7d, 0x6b, 0x6d, 0x75, 0x76];
    /// <summary>건설 상태 다음에 등록하는 건설 관련 메시지의 원본 순서다.</summary>
    private static readonly uint[] ConstructionAfterData = [0x54, 0x51, 0x2f, 0x6c];
    /// <summary>편집기 최종 공개 전 소유자 충돌을 확인하는 원본 gameplay 50행이다.</summary>
    private static readonly uint[] EditorGameplayMessages =
    [0x77, 0x79, 0x6f, 0x51, 0x5b, 0x40, 0x4f, 0x50, 0x60, 0x61, 0x5c, 0x5f, 0x7d, 0x6d, 0x75, 0x76,
        0x3e, 0x3f, 0x54, 0x58, 0x6b, 0x6c, 0x70, 0x2f, 0x2c, 0x7a, 0x4a, 0x4b, 0x2d, 0x2e, 0x53, 0x62, 0x6a,
        0x65, 0x7e, 0x3a, 0x38, 0x73, 0x74, 0x39, 0x86, 0x3b, 0x3c, 0x37, 0x30, 0x33, 0x34, 0x35, 0x31, 0x32];

    /// <summary>편집기 수신 등록 전에 다른 세션·비고정 수신과 세 장기 수신의 주소 충돌을 거부한다.</summary>
    /// <remarks>사용법은 패킷 대여나 등록을 시작하기 전에 호출한다. 빈 수신은 허용하고 검사 중 표를 수정하지 않는다.</remarks>
    public static void ValidateEditorRegistrationOwners(RawPacketDispatch dispatch)
    {
        ArgumentNullException.ThrowIfNull(dispatch);
        // 원문은 50행 모두를 쓰기 전에 검사하며 사용 중인 짧은 수명 수신을 덮지 않는다.
        foreach (uint type in EditorGameplayMessages)
        {
            PacketRegistration row = dispatch.Registration(type);
            if (row.Receive is not null && (row.Leased || row.CanonicalReceive is null))
                throw new InvalidOperationException("Editor gameplay 수신의 다른 소유자 존재: " + type.ToString("x"));
        }
        // Chat·활성 시간·전투 이탈은 같은 원문 주소의 장기 수신만 허용한다.
        foreach ((uint type, uint entry) in new (uint, uint)[] { (0x41, 0x0042dc90), (0x64, 0x004b6180), (0x52, 0x004a71a0) })
        {
            PacketRegistration row = dispatch.Registration(type);
            if (row.Receive is not null && (row.Leased || row.CanonicalReceive?.NativeEntry != entry))
                throw new InvalidOperationException("Editor 장기 수신의 다른 소유자 존재: " + type.ToString("x"));
        }
    }

    /// <summary>같은 Session과 Native 표면에서 원본 순서로 등록한다. 호출자는 실제 수명 관문과 패킷 대여를 관리한다.</summary>
    public static void Bind(RawPacketDispatch dispatch, ClientGameplayGlobals game, RawSurfaceStorage storage, HostSession session)
    {
        ArgumentNullException.ThrowIfNull(dispatch); ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(storage); ArgumentNullException.ThrowIfNull(session);
        if (session.Pool.Edition != OriginalEdition.Patch1078 || !storage.UsesNativeTransmissionDevices() || !ReferenceEquals(storage.GameAux(), game.GameAux)
            || !ReferenceEquals(session.Gameplay, game) || !ReferenceEquals(session.Pool, storage.Pool))
            throw new ArgumentException("Native Session 등록의 같은 실제 전송·게임·풀 필요");
        // 각 등록은 선택한 위치에서만 확인하므로 뒤쪽 실패는 앞선 등록 효과를 유지한다.
        foreach (uint type in AllianceFirst) NativeCarrierPacketReceivers.Bind(dispatch, type);
        NativeGameplayPacketReceivers.Bind(dispatch, 0x31); ClientMissionPacketDefaults.BindSessionSettings(dispatch, game);
        // PATCH의 원본 gameplay 순서를 보존한다.
        foreach (uint type in GameplayAfterSettings) NativeGameplayPacketReceivers.Bind(dispatch, type);
        // 운반 수신은 gameplay 뒤에 이어서 대여한다.
        foreach (uint type in CarrierAfterGameplay) NativeCarrierPacketReceivers.Bind(dispatch, type);
        NativeConstructionPacketReceivers.BindCommandReceivers(dispatch);
        _ = session.WorldConstructionData;
        NativeConstructionPacketReceivers.BindDataReceiver(dispatch);
        // 건설 상태 수신 이후 보조 명령과 연구를 등록한다.
        foreach (uint type in ConstructionAfterData) NativeConstructionPacketReceivers.BindReceiver(dispatch, type);
        NativeConstructionPacketReceivers.BindFactoryResearchReceiver(dispatch);
    }
}
