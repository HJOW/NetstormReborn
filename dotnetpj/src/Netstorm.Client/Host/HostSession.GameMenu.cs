using Netstorm.Core.Original;
using Netstorm.Client.Gump;
using System.Text;

namespace Netstorm.Client.Host; // 실제 세션과 게임 메뉴가 같은 SP 소유자를 공유한다.

/// <summary>적재된 미션·전투 세션의 게임 메뉴 준비와 공유 검산 주소를 제공한다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 State19 메타 월드의 준비를 끝낸 뒤에만 켜지는 메뉴 관문이다.</summary>
    private bool _preparedMetaGameMenus;
    /// <summary>공개된 직접 미션 월드가 실제 메뉴 조회 장치를 준비했는지다.</summary>
    private bool _preparedMissionGameMenus;

    /// <summary>같은 실제 미션 표면·Player·사제·SP가 준비된 경우 메뉴 조회를 허용한다.</summary>
    /// <remarks>전체 Native Load를 합성하지 않으며 호출자는 공개된 같은 미션 Runtime을 먼저 확인한다.</remarks>
    public void EnablePreparedMissionGameMenus()
    {
        if (PlayerRecordViewsReleased || OwnerMode.Challenge || _surfaceStorage is not { } storage || !storage.Borrowed()
            || !ReferenceEquals(Pool, storage.Pool) || !ReferenceEquals(_terrainPopTypes, storage.Types)
            || _priests is null || !ReferenceEquals(PlayerRecordsOwner, Gameplay.PlayerRecords) || !Sp.Initialized
            || !ReferenceEquals(Gameplay.RequireSession(), this))
            throw new InvalidOperationException("미션 게임 메뉴의 실제 표면·Player·사제·SP 준비 필요");
        _preparedMissionGameMenus = true;
    }

    /// <summary>실제 표면·Player·사제 준비를 끝낸 메타 Session에서만 메뉴 관문을 연다.</summary>
    /// <remarks>cpppj RawCampaignSession의 MetaMap 설치 모드에 대응하며 NativeLoaded나 로그인 성공을 쓰지 않는다.</remarks>
    public void EnablePreparedMetaGameMenus()
    {
        if (_preparedMetaGameMenus || NativeLoaded || PlayerRecordViewsReleased || !OwnerMode.Challenge
            || _surfaceStorage is not { } storage || !storage.UsesNativeTransmissionDevices() || !storage.Borrowed()
            || !ReferenceEquals(Pool, storage.Pool) || !ReferenceEquals(_terrainPopTypes, storage.Types)
            || _priests is null || !ReferenceEquals(PlayerRecordsOwner, Gameplay.PlayerRecords) || !Sp.Initialized)
            throw new InvalidOperationException("메타 게임 메뉴의 실제 표면·Player·사제·SP 준비 필요");
        _preparedMetaGameMenus = true;
    }

    /// <summary>메뉴가 적재 완료 또는 실제 준비된 메타 세션만 소비하도록 확인한다.</summary>
    private void RequireLoadedGameMenuSession()
    {
        if (PlayerRecordViewsReleased) throw new ObjectDisposedException(nameof(HostSession), "게임 메뉴의 실제 Player 수명 반납");
        if (!NativeLoaded && !(_preparedMetaGameMenus && OwnerMode.Challenge) && !(_preparedMissionGameMenus && !OwnerMode.Challenge))
            throw new InvalidOperationException("게임 메뉴의 적재 또는 준비된 실제 세션 없음");
    }

    /// <summary>게임 메뉴 작성 전 실제 공유 SP 배열을 원본처럼 한 번 회전한다.</summary>
    /// <remarks>cpppj RawCampaignSession::PrepareGameMenus의 00491680 호출이다. 실제 준비된 메타도 같은 장기 SP를 사용한다.</remarks>
    public void PrepareGameMenus()
    {
        RequireLoadedGameMenuSession(); Sp.Rotate();
    }

    /// <summary>메뉴의 검산이 사제·SP와 공유할 같은 장기 DWORD 주소를 빌린다.</summary>
    /// <remarks>cpppj RawCampaignSession::GameMenuTrackingOffset에 대응한다. 별도 값 사본을 만들지 않는다.</remarks>
    public IntBox GameMenuTrackingOffset()
    {
        RequireLoadedGameMenuSession(); return Sp.TrackingOffsetCurrent;
    }

    /// <summary>메뉴가 현재 세션의 모드·Player·로그인·사제·SP를 같은 실제 저장소에서 읽게 한다.</summary>
    /// <param name="hooks">화면·설정·GUI 등 다른 소유자의 기존 조회를 보존할 장치다.</param>
    /// <remarks>cpppj RawCampaignSession::BindGameMenus의 세션 조회 중 실제 소유자가 확인된 부분이다.</remarks>
    public void BindGameMenuSession(GameMenuGameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks); RequireLoadedGameMenuSession();
        Func<uint, uint>? otherGlobal = hooks.Global;
        hooks.Global = address => address switch
        {
            0x5c85a4 => WorldGlobals.Editor,
            0x594fbc => OwnerMode.Battle ? 1u : 0u,
            0x594fa4 => WorldGlobals.MissionPost ? 1u : 0u,
            0x594fb8 => OwnerMode.Fort ? 1u : 0u,
            0x594fc8 => OwnerMode.Challenge ? 1u : 0u,
            0x594fa0 => BridgeState.Mission ? 1u : 0u,
            0x595344 => MissionPlayer.PlayerKnown,
            0x540c70 => MissionPlayer.BattleOwner,
            0x59507c => unchecked((uint)Gameplay.DenyAscendBox.Value),
            0x5cab30 => Gameplay.UserCheat.Value,
            >= 0x52f81e and < 0x52f827 => HiddenPlayers.Span[checked((int)(address - 0x52f81e))],
            _ => (otherGlobal ?? throw new InvalidOperationException("게임 메뉴의 다른 현재 전역 미연결"))(address)
        };
        hooks.Player = owner => owner < 9 ? PlayerRecords.AsMemory(checked((int)owner * 180), 180)
            : throw new ArgumentOutOfRangeException(nameof(owner), "게임 메뉴 Player 범위 오류");
        hooks.LoggedIn = () => new MissionLoginPlayerCounts(OriginalEdition.Patch1078, PlayerRecords).LoggedIn();
        hooks.Priest = owner => new RawPriestLookup(Pool, PriestState.Priests).Find(owner);
        hooks.Captured = owner => AiPriestCaptured(owner) ? 1u : 0u;
        hooks.Money = owner => BitConverter.UInt32BitsToSingle(Sp.Get(owner));
        hooks.TempleCost = () =>
        {
            uint type = GameAux.TempleTypes[0];
            var types = _terrainPopTypes ?? throw new InvalidOperationException("게임 메뉴의 현재 신전 TYPE 미연결");
            return type < types.Count ? types[(int)type].Cost : throw new ArgumentOutOfRangeException(nameof(type), "게임 메뉴의 현재 신전 TYPE 범위");
        };
        hooks.PriestBusy = sid => sid <= ushort.MaxValue ? (PriestWorld.PriestState.GroundImmobile(unchecked((int)sid)) ? 1u : 0u)
            : throw new ArgumentOutOfRangeException(nameof(sid), "게임 메뉴 사제 SID 범위 오류");
        hooks.Ritual = () => CurrentBattleCompletion().TeamFinished() ? 1u : 0u;
        hooks.OtherRitual = () => CurrentBattleCompletion().FlagFinished(0) ? 1u : 0u;
        hooks.RefreshPriest = RefreshPriestParticipation;
        hooks.Rank = slot => BattleOptionSlots.BattleSlotRank(BattleOptions, unchecked((int)slot));
        hooks.Format = ClientStaticStrings.FormatGameMenuInteger;
        hooks.Level = owner => owner < 9
            ? ClientMetaCoreWeight.Weight(PlayerRecords.AsSpan(checked((int)owner * 180 + 0x6c), 10),
                () => (_terrainPopTypes ?? throw new InvalidOperationException("게임 메뉴의 현재 TYPE 미연결")).Count,
                index => { OriginalTypeRecord type = (_terrainPopTypes ?? throw new InvalidOperationException("게임 메뉴의 현재 TYPE 미연결"))[index]; return (type.TechBitIndex, type.Level); })
            : throw new ArgumentOutOfRangeException(nameof(owner), "게임 메뉴 Player 범위 오류");
    }

    /// <summary>현재 적재 세션의 식별자·동맹·사제·SP를 빌려 개별 참가자 메뉴를 작성한다.</summary>
    /// <param name="subscriber">실제 대상 구독자다.</param>
    /// <param name="meta">현재 메타 기록 또는 메타 조회를 사용하지 않을 때 빈 배열이다.</param>
    /// <param name="chat">같은 Client의 실제 채팅 100행이다.</param>
    /// <param name="identity">주소·실패 이름·선택적 현재 메타 공급자를 보유한 Client 장치다.</param>
    /// <param name="state">메뉴 종료 뒤에도 정적 송금 문자열을 유지할 Client 소유자다.</param>
    /// <param name="hooks">GUI·채팅·허용 조건 등 Client 소유 조회를 보존할 장치다.</param>
    /// <remarks>cpppj RawCampaignSession::MakeObjectMenus의 Player 식별자와 메뉴 세션 경계를 호출 기간에만 조립한다.</remarks>
    public uint OpenSessionPlayerMenu(uint subscriber, byte[] meta, byte[] chat, PlayerIdentityReads identity,
        PlayerMenuState state, PlayerMenuHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(meta); ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(identity); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        RequireLoadedGameMenuSession();
        var reads = new PlayerIdentityReads
        {
            Address = identity.Address, UnknownName = identity.UnknownName, MetaRecords = identity.MetaRecords, MetaView = identity.MetaView,
            LocalOwner = () => MissionPlayer.BattleOwner,
            Subscriber = () => (Gameplay.Subscribers ?? throw new InvalidOperationException("참가자 메뉴의 실제 구독자 미연결")).MySubscriber.Value,
            Name = () =>
            {
                int end = Array.IndexOf(HandleBuffer, (byte)0);
                return end >= 0 ? Encoding.Latin1.GetString(HandleBuffer, 0, end) : throw new InvalidOperationException("참가자 메뉴의 현재 이름 NUL 없음");
            },
            Battle = () => OwnerMode.Battle, Editor = () => WorldGlobals.Editor != 0, Metamap = () => OwnerMode.Challenge
        };
        var actualIdentity = new RawPlayerIdentity(Pool.Edition, PlayerRecords, meta, chat, reads);
        hooks.Mission = () => WorldGlobals.MissionPost;
        hooks.Fort = () => BridgeState.Mission;
        hooks.Money = owner => BitConverter.UInt32BitsToSingle(Sp.Get(owner));
        return new RawPlayerMenu(actualIdentity, Alliances, HiddenPlayers, PriestState.Priests.GetOwnerState(), state, hooks).Open(subscriber);
    }
}
