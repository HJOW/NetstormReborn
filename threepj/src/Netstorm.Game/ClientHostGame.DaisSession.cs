using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Netstorm.Core.Original;

// R6-G2 Dais·룬 진입점의 제품 결선이다. 기술/SP/갱신 콜백은 2026-12-17 2.220에서 원문 공통 규칙에 잇는다.
namespace Netstorm.Client.Host;

/// <summary>Dais 진입점 17종·룬 진입점 2종을 실제 Game 장치에 잇고 의식 수명 2종을 연결한다.
/// 근거: cpppj RawCampaignSession.cpp 3772행·3824~3825행·3939행 ConnectRitual 위치와 RawCampaignRitual.inc 92~159행 조립.
/// 2026-12-13 R6-G2에서 추가했다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 Client의 현재 벽시각·Player 이름·전역 음향·Tell을 사제 포획 안내에 연결한다.</summary>
    private PriestTakenNoticeHooks NativePriestTakenNoticeHooks(HostMissionAudio audio)
    {
        ArgumentNullException.ThrowIfNull(audio);
        return new()
        {
            WallSeconds = () => _surfaceGlobals.WallSeconds(),
            Name = owner => (_nativeChatIdentity ?? throw new InvalidOperationException("사제 포획 안내의 실제 Player 이름 미설치")).NameForOwner(owner),
            Sound = name => { _ = audio.PlayAmbient(name, 0, 0, 0, 1, 0); },
            Tell = section => (_menuInput ?? throw new InvalidOperationException("사제 포획 안내의 실제 Tell 미설치")).ShowTell(section),
        };
    }

    /// <summary>Dais·룬 진입점을 실제 Game 장치에 결선하고 공유 의식 슬롯을 연결한다.
    /// 본체가 아직 없는 갈래(로컬 기술·의식 뒤 갱신·비로컬 SP/타입)는 호출 시 명시 실패를 유지한다.</summary>
    /// <param name="session">결선할 미션 세션이다.</param>
    /// <param name="audio">실제 장기 음향이다.</param>
    /// <param name="menuInput">실제 메뉴 입력(Tell)이다.</param>
    /// <param name="definitions">같은 순서의 실제 자산 정의다. 경로 메타 조회에 쓴다.</param>
    private void BindNativeDaisSessionEntryPoints(HostSession session, HostMissionAudio audio, HostMenuInput menuInput, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(audio);
        ArgumentNullException.ThrowIfNull(menuInput);
        ArgumentNullException.ThrowIfNull(definitions);
        // Dais 위치 음향은 같은 장기 음향의 위치 재생에 잇는다. 근거: cpppj 3772행 hooks playAt 조립.
        session.BindDaisSoundAt((x, y, name, loop) => audio.PlayEffectAt(x, y, name, loop));
        // 제단 사제 해방의 여섯 전역 음향 인자를 같은 실제 재생기에 전달한다.
        session.BindAltarGlobalSound((name, loop, volume, pan, priority, limit) =>
            { _ = audio.PlayAmbient(name, loop, unchecked((int)volume), unchecked((int)pan), priority, unchecked((int)limit)); });
        // Dais 희생 종료 음성은 같은 실제 입력 명령 큐에 cue를 넣는다. 근거: cpppj Ritual.inc 126행 dais stopVoice와 452fe0 입력 명령 큐다.
        session.BindDaisStopVoice((cue, first, second) => _driver.Input.PushCommand(cue, unchecked((int)first), unchecked((int)second)));
        // Dais 희생 안내는 같은 실제 Tell 소비자에 Stormpower/AltarUpgrade 키로 잇는다. 근거: cpppj Ritual.inc 130~132행 dais chat과 원본 4cf960 Tell wrapper.
        // LAN 사망 안내(현재 Player 색·이름의 원문 Tell)도 같은 Tell 소비자로 보낸다(cpppj CP1564, 2026-12-24 DN 2.444 DN-CP1564-1).
        session.BindDaisChatNotice(notice => menuInput.ShowTell(RawDaisMultiplayer.SacrificeTell(notice, _gameplay.PlayerRecords.Records.Span)));
        // Dais 경로 종류·메타 조회는 같은 실제 사제 월드·자산 정의에 잇는다. 근거: cpppj Ritual.inc 114~115행 dais processType·pathMetadata 조립.
        session.BindDaisProcessType(type => session.PriestWorld.MovementProcessType(type));
        session.BindDaisPathMetadata(sid =>
        {
            uint type = session.Pool.Slot(sid)[RawSidPool.TypeOffset];
            RiftTypeDefinition definition = definitions[(int)type - 70];
            return new RawPathStartType((float)definition.Number("speed")!.Value, (float)definition.Number("turningSpeed")!.Value, definition.SpecialFrames.DefaultFrame);
        });
        // Dais 경로 막힘 정리는 같은 실제 건설 밀어내기에 잇는다. 근거: cpppj 3824~3825행 startBlocked·arrivalBlocked 겹침 정리(Displace) 조립.
        session.BindDaisClearBlocked((point, type, owner) => { _ = session.DisplaceConstructionUnits(point.X, point.Y, type, owner); });
        // Dais 로컬 기술 획득·의식 뒤 갱신·비로컬 SP/타입을 원문 공통 규칙과 현재 제품 장치에 잇는다. 근거: RawCampaignRitual.inc 134~141행 dais 조립.
        session.BindDaisLocalType(type => LearnNativeDaisLocalTechnology(session, type, menuInput));
        session.BindDaisRefreshLocal(() => RefreshNativeLocalRitual(session));
        session.BindDaisNormalizeForeignSp(owner => NormalizeNativeForeignRitualSp(session, owner));
        session.BindDaisGrantForeignType((owner, type) => GrantNativeForeignRitualType(owner, type));
        // noIsland 획득의 로컬 랭크 상승(원문 0044fa00): Core rank·Chat 접두와, 인수 0이면 기술 재구성·NewRank·snapshot·복구 저장까지(cpppj CP1564, 2026-12-24 DN 2.444).
        session.BindDaisLocalSpecial(argument => RawDaisMultiplayer.AdvanceLocalRank(argument, new LocalRankAdvanceHooks
        {
            Core = () => _gameplay.CoreData.Read(_gameplay.Player, _surfaceGlobals.Storage.OwnerMode.Challenge ? 1u : 0u,
                new() { Assertion = line => ErrorLog.RecordAssertion("_myCoreData == &lastKnownCoreData", ".\\Player.cpp", line) }),
            MaximumRank = NativeMaximumRank, RefreshRank = RefreshNativeChatRankPrefix,
            ClearTechnology = session.ClearLocalTechnologyContents,
            EnsureBaseTechnology = index => session.EnsureLocalTechnology(session.LocalRankBaseType(index)),
            Subscriber = () => session.WorldGlobals.MySubscriber,
            EnsureThemeTechnology = theme => session.EnsureLocalTechnology(session.LocalRankThemeType(theme)),
            Tell = menuInput.ShowTell,
            Snapshot = () =>
            {
                uint owner = session.MissionPlayer.TemplateOwner;
                if (_surfaceGlobals.Storage.OwnerMode.Battle) SnapshotNativeBattle(owner);
                if (_surfaceGlobals.Storage.OwnerMode.Fort) SnapshotNativeFort(owner);
            },
            SaveReconnect = () => WriteNativeSavedState(session),
        }));
        // Dais 지연 소리 사슬은 같은 장기 음향의 실제 SoundProcessSystem·이름표·벽시계에 잇는다. 근거: cpppj Ritual.inc 101행 dais 조립과 2026-12-17 2.219 결선.
        session.BindDaisReserveSound(() => audio.ReserveDaisSound(session));
        session.BindDaisLoadSound((name, alternate, flags) => audio.LoadDaisSound(session, name, alternate, flags));
        session.BindDaisAttachSound((dais, sound, alternate, flags) => audio.AttachDaisSound(session, dais, sound, alternate, flags));
        session.BindDaisSetSoundStart((process, time) => audio.SetDaisSoundStart(session, process, time));
        session.BindDaisWallSeconds(() => audio.DaisWallSeconds(session));
        // 의식 수명 호출자를 연결한다. 설치 사슬 안이 아니라 게임 플로우 위치에서 부른다. 근거: cpppj 3939행 ConnectRitual() 위치(2.035 기각 판정).
        session.ConnectDaisRitualBodies();
        session.ConnectPriestRitualFrame();
        session.ConnectRuneRegularBodies();
        // 같은 현재 가상 Count와 설정·Tell을 실제 다이스/제단 최초 후처리에 연결한다.
        var counts = new NativeFortSaveVirtual(_surfaceGlobals);
        session.ConnectDaisPostPopWorld(sid => counts.Level(unchecked((uint)sid)), key =>
        {
            int value = 0;
            (_startup ?? throw new InvalidOperationException("다이스 경고의 실제 설정 미설치")).Configuration.ReadInt(key, ref value);
            return value != 0;
        }, menuInput.ShowTell);
    }

    /// <summary>현재 로컬 기술 획득을 실제 기술 부모·내용물·snapshot·설정·Tell에 잇는다.</summary>
    /// <param name="session">기술을 획득할 실제 제품 미션 Session이다.</param>
    /// <param name="type">획득할 현재 TYPE 번호다.</param>
    /// <param name="menuInput">NewTech Tell을 실제 안내 창에 전달하는 메뉴 입력이다.</param>
    /// <remarks>2026-12-17 2.220에서 R4-4 남음 2b Dais 로컬 기술 획득 종단용으로 추가했다. 근거: RawCampaignSession.cpp LearnNewTechnology와 RawNewTechnology.cpp 갱신 순서다.</remarks>
    private void LearnNativeDaisLocalTechnology(HostSession session, uint type, HostMenuInput menuInput)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(menuInput);
        // 메뉴 미션은 로그인 9단계 적재 전에도 같은 조립된 월드를 쓰므로 현재 미션 Session인지로 확인한다. (2026-12-19 2.290)
        if (!ReferenceEquals(session, _missionSession) || session.PlayerRecordViewsReleased)
            throw new InvalidOperationException("기술 획득은 현재 실제 미션 Session에서만 실행한다");
        IReadOnlyList<OriginalTypeRecord> types = _surfaceGlobals.Storage.Types;
        RawNewTechnology.Acquire(OriginalEdition.Patch1078, type, new NewTechnologyHooks
        {
            TechnologyParent = () => session.PlayerWorld.CurrentTechnology(),
            Find = (parent, mask, kind, index) =>
            {
                if (parent > 65535U || parent >= (uint)session.Pool.Capacity)
                    throw new ArgumentOutOfRangeException(nameof(parent), "기술 획득의 현재 부모 SID 범위");
                int found = session.PriestWorld.Carrier.FindContained((int)parent, mask, kind, index);
                if (found == 0) return 0U;
                ReadOnlySpan<byte> raw = session.Pool.Slot(found);
                return (uint)(raw[18] | (raw[19] << 8));
            },
            Create = (parent, kind, argument, flags, attach, quality) =>
            {
                if (parent > 65535U || parent >= (uint)session.Pool.Capacity)
                    throw new ArgumentOutOfRangeException(nameof(parent), "기술 획득의 실제 부모 SID 범위");
                _ = session.WorldContentCreate.Create((int)parent, kind, argument, flags, attach, quality);
            },
            Snapshot = () =>
            {
                uint owner = session.MissionPlayer.TemplateOwner;
                if (_surfaceGlobals.Storage.OwnerMode.Battle) SnapshotNativeBattle(owner);
                if (_surfaceGlobals.Storage.OwnerMode.Fort) SnapshotNativeFort(owner);
            },
            Type = number => number < (uint)types.Count ? number : throw new ArgumentOutOfRangeException(nameof(number), "기술 획득의 현재 TYPE 물리 범위"),
            Name = number =>
            {
                if (number >= (uint)types.Count) throw new ArgumentOutOfRangeException(nameof(number), "기술 획득 이름의 현재 TYPE 범위");
                return TranslateNativeChatText(types[(int)number].Description);
            },
            Configure = (key, value) => { _ = (_startup ?? throw new InvalidOperationException("기술 획득의 실제 설정 미설치")).Configuration.Set(key, value); },
            Format = (pattern, value) =>
            {
                string text = pattern.Replace("%d", value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
                if (Encoding.Latin1.GetByteCount(text) >= 256) throw new ArgumentOutOfRangeException(nameof(pattern), "기술 획득 그림의 실제 지문 형식 범위");
                return text;
            },
            Tell = key => menuInput.ShowTell(key),
        });
    }

    /// <summary>의식 뒤 로컬 Core·CoreData·전체 snapshot을 실제 제품 장치로 갱신한다.</summary>
    /// <param name="session">갱신할 실제 제품 미션 Session이다.</param>
    /// <remarks>2026-12-17 2.220에서 R4-4 남음 2b Dais 의식 뒤 로컬 갱신 종단용으로 추가했다. 근거: RawCampaignRitual.inc 135행 refreshLocal과 RawRitualRefresh.cpp 순서다.</remarks>
    private void RefreshNativeLocalRitual(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        RawRitualRefresh.RefreshLocalRitualData(OriginalEdition.Patch1078, new RitualRefreshHooks
        {
            Core = () => CreateNativeFortSnapshot().RefreshCurrentPlayerCore(),
            TemplateOwner = () => session.MissionPlayer.TemplateOwner,
            CoreData = owner => CreateNativeFortSnapshot().CoreData(owner, _spGlobals, _stateResources.FortCoreSeed),
            Snapshot = () =>
            {
                uint owner = session.MissionPlayer.TemplateOwner;
                if (_surfaceGlobals.Storage.OwnerMode.Battle) SnapshotNativeBattle(owner);
                if (_surfaceGlobals.Storage.OwnerMode.Fort) SnapshotNativeFort(owner);
            },
        });
    }

    /// <summary>비로컬 희생 SP에 실제 분산 저장소를 통해 5000을 더한다.</summary>
    /// <param name="session">SP를 갱신할 실제 제품 미션 Session이다.</param>
    /// <param name="owner">보상받을 다른 owner 번호다.</param>
    /// <remarks>2026-12-17 2.220에서 R4-4 남음 2b Dais 비로컬 SP 변환 종단용으로 추가했다. 근거: RawCampaignRitual.inc 136~139행 normalizeForeignSp다.</remarks>
    private void NormalizeNativeForeignRitualSp(HostSession session, uint owner)
    {
        ArgumentNullException.ThrowIfNull(session);
        var reads = new PlayerSpSetReads
        {
            ClientActive = () => _gameplay.Player.PlayerKnown,
            LocalOwner = () => _gameplay.Player.BattleOwner,
            Editor = () => _gameplay.World.Editor != 0 ? 1U : 0U,
        };
        RawForeignRitualReward.GrantForeignRitualSp(owner,
            player => RawFortMoneyLoad.ReadPlayerSpAmount(player, session.Sp, reads),
            (player, amount) => RawFortMoneyLoad.SetPlayerSpAmount(player, amount, session.Sp, reads, RefreshNativeStormPower));
    }

    /// <summary>비로컬 의식으로 획득한 TYPE 기술 비트를 현재 Core 기록에 켠다.</summary>
    /// <param name="owner">기술 비트를 받을 다른 owner 번호다.</param>
    /// <param name="type">획득한 현재 TYPE 번호다.</param>
    /// <remarks>2026-12-17 2.220에서 R4-4 남음 2b Dais 비로컬 타입 획득 종단용으로 추가했다. 근거: RawCampaignRitual.inc 140~144행 grantForeignType이다.</remarks>
    private void GrantNativeForeignRitualType(uint owner, uint type)
    {
        IReadOnlyList<OriginalTypeRecord> types = _surfaceGlobals.Storage.Types;
        RawForeignRitualReward.GrantForeignRitualType(
            new PlayerCoreRecordsView { Bytes = _gameplay.CoreData.Records(), Origin = 0U }, owner, type,
            selected =>
            {
                if (selected >= (uint)types.Count) throw new ArgumentOutOfRangeException(nameof(selected), "비로컬 의식의 현재 TYPE 물리 범위");
                return types[(int)selected].TechBitIndex;
            },
            line => throw new InvalidOperationException("비로컬 의식 기술 비트 진단: " + line));
    }
}
