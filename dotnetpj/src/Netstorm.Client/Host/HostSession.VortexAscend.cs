// 신전 상승(Ascend)의 명령·정기 사건·섬 제거를 실제 월드 장치에 잇는다.
// 근거: cpppj src/client/RawCampaignVortex.inc와 RawCampaignSession.cpp의 신전 정기 갈고리다.
using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 VortexWorldHooks, HostSession 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>신전 상승이 게임 계층에서 빌리는 이름·안내·음향·상태 장치다. 2026-12-23 DN 2.400에서 추가했다.</summary>
public sealed class VortexWorldHooks
{
    /// <summary>소유자 번호의 현재 Player 이름이다. 없으면 SOMEONE이다.</summary>
    public required Func<uint, string> PlayerName { get; init; }

    /// <summary>원문 레벨과 글을 진단 로그에 남긴다.</summary>
    public required Action<int, string> Log { get; init; }

    /// <summary>위치 없는 전역 음향을 이름으로 재생한다.</summary>
    public required Action<string> Sound { get; init; }

    /// <summary>안내 페이지가 읽는 설정 값을 쓴다.</summary>
    public required Action<string, string> SetConfig { get; init; }

    /// <summary>이름의 안내 페이지를 연다.</summary>
    public required Action<string> Tell { get; init; }

    /// <summary>현재 전투·요새 상태를 Template에 저장한다(004bfac0).</summary>
    public required Action Snapshot { get; init; }

    /// <summary>마지막 섬이 떠난 로컬 Player의 요새 편집 상태를 요청한다(004b3560).</summary>
    public required Action RequestFortEdit { get; init; }

    /// <summary>Descend의 지역을 일반 입력 큐의 ViewMeta 명령으로 예약한다. 인자는 서버 번호 상위 WORD와 지역이다.</summary>
    public required Action<uint> QueueViewMeta { get; init; }

    /// <summary>현재 선택된 서버 번호다.</summary>
    public required Func<int> ServerSelection { get; init; }
}

// 신전 상승의 장치 수명과 명령 처리다. 2026-12-23 DN 2.400(DN-MP-11)에서 추가했다.
public sealed partial class HostSession
{
    /// <summary>지형 지역이 없는 곳의 번호다(cpppj noRegion).</summary>
    private const int VortexNoRegion = 127;

    /// <summary>게임 계층이 연결한 장치다. 첫 사용 때 월드 본체를 만든다.</summary>
    private VortexWorldHooks? _vortexWorldHooks;

    /// <summary>같은 풀·해시·섬·난수의 후보 판정/삭제 본체다.</summary>
    private RawVortexAscend? _worldVortexAscend;

    /// <summary>게임 계층의 상승 장치를 연결한다. 월드 본체는 첫 상승 사건 때 만든다.</summary>
    /// <param name="hooks">이름·안내·음향·상태 장치다.</param>
    /// <remarks>사용법은 객체 명령 장치를 만든 뒤 한 번 부른다. 다시 부르면 장치를 교체하지 않는다. 2026-12-23 DN 2.400.</remarks>
    public void BindVortexWorld(VortexWorldHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        _vortexWorldHooks ??= hooks;
    }

    /// <summary>상승 본체와 0x51 수신 장치를 처음 한 번 만든다.</summary>
    private RawVortexAscend EnsureVortexWorld()
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "상승 장치의 Player 뷰가 반납됨");
        if (_worldVortexAscend is { } existing) return existing;
        VortexWorldHooks hooks = _vortexWorldHooks ?? throw new InvalidOperationException("신전 상승의 게임 장치 미연결");
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("신전 상승의 TYPE 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("신전 상승의 해시 미연결");
        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("신전 상승의 spot 지도 미연결");
        RawIslandRuntime islands = TerrainBinding?.Islands ?? throw new InvalidOperationException("신전 상승의 섬 목록 미연결");
        var ascend = new RawVortexAscend(Pool, hash, spots, types, islands, Game, () => BridgeState.NoIslandType, new VortexAscendHooks
        {
            IslandNumber = RegionIslandAt,
            ReserveCandidateBuffer = static () => true, // 관리 배열이라 확보 실패가 없다.
            ReleaseCandidateBuffer = static () => { },
            Destroy = (sid, flags) => DestroyWorldObject(sid.Value, flags),
        });
        var broadcast = BuildVortexBroadcast();
        BuildVortexDepartureWorldDevices(types, islands, new VortexDepartureHooks
        {
            Assertion = (expression, file, line) => VortexAssert(expression, file, line),
            State = (sid, state) => SetVortexState(sid.Value, state),
            ReadTerritory = ReadVortexTerritory,
            WriteTerritory = (owner, records) => WriteEditorTerritory(owner, records),
            RefreshProduction = NotifyRegionProduction,
            Snapshot = hooks.Snapshot,
            Owner = (sid, owner) => SetFortObjectOwner(sid.Value, owner),
            Destroy = (sid, flags) => DestroyWorldObject(sid.Value, flags),
            IslandNumber = RegionIslandAt,
            OwnedIslands = owner => new RawIslandQueries(islands, IslandModes).CountOwned(owner),
            RequestEdit = hooks.RequestFortEdit,
            Log = text => hooks.Log(29, text),
            SendExcept = broadcast.SendExcept,
            Regular = sid => _ = PlayerProcesses.AddRegular(sid.Value, 3, 0f),
            WarnAscend = owner =>
            {
                hooks.SetConfig("global.subject", hooks.PlayerName(owner));
                hooks.Tell("WarnAscend");
            },
            Sound = hooks.Sound,
            Candidate = ascend.Candidate,
        });
        _worldVortexAscend = ascend;
        return ascend;
    }

    /// <summary>요청자를 뺀 연결된 Player에게 보내는 서버 방송이다.</summary>
    private RawBattleBroadcast BuildVortexBroadcast()
    {
        var peers = new Action<byte[]>?[9];
        // 1..8 Player의 현재 연결로 사본을 보낸다. 연결 bit는 방송 몸체가 검사한다.
        for (int owner = 1; owner < peers.Length; owner++)
        {
            int target = owner;
            peers[owner] = packet => _ = SendMissionRequest(target, packet.ToArray());
        }

        return new RawBattleBroadcast(Pool.Edition, PlayerRecords, peers, () => MissionPlayer.BattleOwner, () => Gameplay.Authority.Server);
    }

    /// <summary>원문 진단 창을 현재 표면 저장소에 남긴다.</summary>
    private void VortexAssert(string expression, string file, uint line) =>
        (_surfaceStorage ?? throw new InvalidOperationException("신전 상승 진단의 표면 저장소 미연결")).AssertDisplay(expression, file, line);

    /// <summary>신전의 상태 WORD를 쓰고 원문처럼 해당 TYPE만 표면 통지를 보낸다(004ac220).</summary>
    private void SetVortexState(int sid, ushort state) =>
        RawSquidWord.Set(Pool, sid, state, () => BridgeState.BridgeType, current => FixedPacketNeed(_fortBuilding).NotifySurface(current));

    /// <summary>현재 manager의 Territory 120BYTE를 읽는다. 전투 중이라 편집 설치 전 수명 검사를 쓰지 않는다.</summary>
    private void ReadVortexTerritory(uint owner, byte[] records) =>
        RawFortWorldLoad.ReadTerritory(Pool.Edition, owner, records, () => _islandLoadingDepth.Value, value => _islandLoadingDepth.Value = value, new()
        {
            TemplatePresent = selected => EditorTemplateManager(selected) != 0,
            Territory = Templates.SelectTerritory,
            LoadingDepthChanged = SetWorldLoadingDepth,
            Assertion = reason => throw new InvalidOperationException($"신전 상승 Territory 원문 진단:{reason}"),
        });

    /// <summary>신전 소유자의 첫 살아 있는 사제가 신전과 같은 섬에 있는지 확인한다(00492770).</summary>
    private bool PriestOnVortexIsland(int temple, uint owner)
    {
        uint number = new RawPriestLookup(Pool, PriestState.Priests).Find(owner);
        if (number == 0) return false;
        int priest = checked((int)number);
        int island = VortexIslandOf(priest);
        if ((Pool.Slot(priest)[11] & 1u) != 0 || island == VortexNoRegion) return false;
        return island == VortexIslandOf(temple);
    }

    /// <summary>객체 현재 좌표의 지형 지역 번호다.</summary>
    private int VortexIslandOf(int sid)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid);
        return RegionIslandAt(BinaryPrimitives.ReadSingleLittleEndian(raw.Slice(14, 4)), BinaryPrimitives.ReadSingleLittleEndian(raw.Slice(18, 4)));
    }

    /// <summary>신전 객체 명령 WipeOut/Ascend/Descend를 처리한다(004dbac0).</summary>
    /// <param name="temple">명령 대상 신전 SID다.</param>
    /// <param name="code">입력 명령 코드다.</param>
    /// <param name="parameter">0은 사제 위치 확인부터, 1은 안내 페이지에서 확인한 상승이다.</param>
    /// <returns>신전 명령으로 소비했으면 참이다. 상태가 0이 아니면 일반 객체 명령에 맡긴다.</returns>
    /// <remarks>사용법은 일반 객체 명령 분배에서 신전 SID에만 부른다. 2026-12-23 DN 2.400.</remarks>
    public bool CommandWorldVortex(int temple, uint code, ushort parameter)
    {
        uint command = code & 0x03ffffffu;
        // 원문은 신전 가상 함수라 신전 표의 객체만 받는다.
        if (BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(temple)) is not (0x5196f0 or 0x5197a8 or 0x519860 or 0x519918)) return false;
        ushort state = BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(temple).Slice(12, 2));
        if (command == 0x0300006fu)
        {
            VortexAssert("0", "\\Ns\\O\\Vortex.cpp", 0x2ea);
            return true;
        }

        if (command == 0x0300007cu && state == 0)
        {
            EnsureVortexWorld();
            VortexWorldHooks hooks = _vortexWorldHooks!;
            if (!OwnerMode.Battle) VortexAssert("inBattleMode", "\\Ns\\O\\Vortex.cpp", 0x2ef);
            if (parameter == 0)
            {
                if (!PriestOnVortexIsland(temple, Pool.Slot(temple)[34]))
                {
                    hooks.SetConfig("global.param1", ((uint)temple | 0x10000u).ToString(System.Globalization.CultureInfo.InvariantCulture));
                    hooks.Tell("PriestOffIsland");
                    return true;
                }
            }
            else if (parameter != 1) return true;

            SetVortexState(temple, 1);
            byte[] packet = [1, 0x51, 8, 0, unchecked((byte)VortexIslandOf(temple)), unchecked((byte)temple), unchecked((byte)(temple >> 8)), 0];
            hooks.Sound("preparingAscend.wav");
            _ = SendMissionRequest(9, packet);
            return true;
        }

        if (command == 0x030000a7u && state == 0)
        {
            _ = PlayerProcesses.AddRegular(temple, 4, 0f);
            return true;
        }

        return false;
    }

    /// <summary>정기 사건 3의 대기가 끝난 신전 섬을 모두에게 제거 요청한다(004dc220).</summary>
    private void RequestVortexDeparture(int temple, uint island)
    {
        EnsureVortexWorld();
        byte[] packet = [1, 0x51, 8, 0, unchecked((byte)island), unchecked((byte)temple), unchecked((byte)(temple >> 8)), 1];
        (_surfaceStorage ?? throw new InvalidOperationException("신전 이탈 방송의 저장소 미연결")).BroadcastAssetPacket(packet);
        ReceiveWorldVortexDeparture(9, packet);
    }

    /// <summary>정기 사건 4의 실제 요새 지역을 일반 입력 큐의 ViewMeta 명령으로 예약한다(004dc220).</summary>
    private void QueueVortexDescend(float x, float y)
    {
        EnsureVortexWorld();
        VortexWorldHooks hooks = _vortexWorldHooks!;
        RawVortexDeparture body = _worldVortexDeparture ?? throw new InvalidOperationException("상승 수신 장치 미연결");
        int region = body.FortTerritoryAt(x, y, OwnerMode.Fort, VortexNoRegion);
        hooks.QueueViewMeta((unchecked((uint)hooks.ServerSelection()) << 16) | unchecked((uint)region));
    }

    /// <summary>신전 상승 안내의 원문 로그다.</summary>
    private void NoticeVortexLeaving(uint owner)
    {
        EnsureVortexWorld();
        VortexWorldHooks hooks = _vortexWorldHooks!;
        hooks.Log(29, "Player " + hooks.PlayerName(owner) + " is leaving!\n");
    }
}
