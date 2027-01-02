// RawCampaignCarrierInput.inc의 실제 사용자 명령을 같은 실제 선택·경로·음향·건설에 연결한다.
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// 같은 Native 풀/TYPE/선택/경로 owner로 실제 운반체 사용자 입력을 만드는 세션 결선이다.
public sealed partial class HostSession
{
    /// <summary>같은 현재 풀/TYPE로 만든 실제 운반체 입력 본체다.</summary>
    private RawCarrierInput? _worldCarrierInput;
    /// <summary>같은 현재 사제·골렘 TYPE 상태다.</summary>
    private CarrierInputState? _worldCarrierInputState;
    /// <summary>같은 현재 내려놓기 지도 한계 상태다.</summary>
    private CarrierDropPointState? _worldCarrierInputDropState;

    /// <summary>실제 운반체 입력 본체만 반환한다.</summary>
    public RawCarrierInput WorldCarrierInput { get { RequireCarrierInputWorld(); return _worldCarrierInput!; } }
    /// <summary>실제 운반체 입력 상태만 반환한다.</summary>
    public CarrierInputState WorldCarrierInputState { get { RequireCarrierInputWorld(); return _worldCarrierInputState!; } }
    /// <summary>현재 살아 있는 월드에 운반체 입력 본체가 이미 설치됐는지 확인한다.</summary>
    public bool HasCarrierInputWorld { get { RequireWorldEffectLifetime(); return _worldCarrierInput is not null; } }

    /// <summary>같은 실제 사제·경로·음향·건설 장치로 운반체 입력 본체를 한 번 연결한다. 호출자 갈고리(커서·강조·희생 UI)는 그대로 빌린다.</summary>
    /// <param name="caller">호출자가 묶은 커서·강조·희생 UI 갈고리다. 비어 있으면 실제 효과 때 거부한다.</param>
    /// <param name="audio">같은 TYPE 수의 실제 음향 핸들표다.</param>
    /// <param name="lookupSound">실제 소리 이름표 조회다.</param>
    /// <param name="playSound">실제 음향 재생이다.</param>
    /// <param name="owner">같은 Native/건설 owner다. 내부 하강점의 전체 배치 검사를 빌린다.</param>
    /// <remarks>사용법은 실제 선택 전에 한 번 호출한다. 원문 `RawCampaignSession::MakeCarrierInput`과 같은 순서로 상태를 결정하고 갈고리를 잇는다. 제단 자격은 실제 희생 요청 몸체가 없어 R6 명시 실패로 남긴다. DN은 공용 하강점 대신 같은 owner로 내부 하강점을 둔다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public void BuildCarrierInputWorldDevices(CarrierInputHooks caller, IReadOnlyList<CarrierInputType> audio, Func<string?, uint> lookupSound, Action<uint> playSound, ClientConstructionGlobals owner)
    {
        ArgumentNullException.ThrowIfNull(caller);
        ArgumentNullException.ThrowIfNull(audio);
        ArgumentNullException.ThrowIfNull(lookupSound);
        ArgumentNullException.ThrowIfNull(playSound);
        ArgumentNullException.ThrowIfNull(owner);
        RequireWorldEffectLifetime();
        if (_worldCarrierInput is not null) throw new InvalidOperationException("운반체 입력 장치 중복 연결");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("운반체 입력의 실제 Native Surface 미연결");
        if (!storage.UsesNativeTransmissionDevices() || !ReferenceEquals(owner, _worldGemOwner) || !owner.MatchesRandom(Game) || !ReferenceEquals(owner.PlacementPipeline().Pool, Pool)) throw new ArgumentException("운반체 입력의 같은 Native/건설 owner 필요", nameof(owner));
        if (audio.Count != storage.Types.Count) throw new ArgumentException("운반체 입력 음향표 TYPE 수 불일치", nameof(audio));
        _ = PriestWorld; _ = WorldGunTarget; _ = PathCarrierArrival;
        RawPlayerPlacementAnchor anchor = FixedPacketNeed(_motionAnchor);
        RawPathCleanup cleanup = FixedPacketNeed(_pathCleanup);
        RawSoundProcessState soundState = WorldSoundState;
        var state = new CarrierInputState();
        var dropState = new CarrierDropPointState();
        CarrierInputStateSetup.Resolve(state, dropState, storage.Types, PriestWorld.Movement.Priest, Gameplay.WorldCells.Value);
        var point = new RawCarrierDropPoint(Pool, storage.Types, dropState, new()
        {
            MayPlace = query => { RequireCarrierInputWorld(); return owner.MayPlace(query); },
            Center = sid => { RequireCarrierInputWorld(); return WorldGunTarget.Center(sid); },
        });
        var body = new RawCarrierInput(Pool, storage.Types, audio, soundState.TypeFrames, () => WorldSoundState.Frame, state, new()
        {
            SelectCursor = caller.SelectCursor,
            Highlight = caller.Highlight,
            Multiple = caller.Multiple,
            Assertion = caller.Assertion,
            EarlyLocal = caller.EarlyLocal,
            EarlyRemote = caller.EarlyRemote,
            Marker = caller.Marker,
            RefreshCursor = caller.RefreshCursor,
            ShowSacrifice = dais => { RequireCarrierInputWorld(); if (!WorldGlobals.MissionPost) (caller.ShowSacrifice ?? throw new InvalidOperationException("일반전투 희생 메뉴 소비자 미연결"))(dais); },
            Immobile = sid => { RequireCarrierInputWorld(); return PriestWorld.PriestState.GroundImmobile(unchecked((int)sid.Value)); },
            Content = (sid, mask) => { RequireCarrierInputWorld(); return new Sid(unchecked((ushort)PriestWorld.Carrier.FindContained(unchecked((int)sid.Value), mask, 0, 0))); },
            Candidate = (sid, place) => { RequireCarrierInputWorld(); var found = PathCarrierArrival.PickupCandidate(unchecked((int)sid.Value), place.X, place.Y); return (new Sid(unchecked((ushort)found.Sid)), found.Special); },
            DropPoint = (sid, type) => { RequireCarrierInputWorld(); return point.Find(unchecked((int)sid.Value), type); },
            Graph = sid => { RequireCarrierInputWorld(); return anchor.GraphFor(sid.Value); },
            Connected = (first, second) => { RequireCarrierInputWorld(); return anchor.GraphAt(first.X, first.Y) == anchor.GraphAt(second.X, second.Y); },
            Surface = place => { RequireCarrierInputWorld(); (float truncatedX, float truncatedY) = RawCursorPosition.TruncatePoint(place.X, place.Y); int x = unchecked((int)truncatedX), y = unchecked((int)truncatedY); if (x < 0 || x >= RawSquidHash.WorldCells || y < 0 || y >= RawSquidHash.WorldCells) throw new ArgumentOutOfRangeException(nameof(place), "운반체 입력 spot 물리 범위"); return unchecked((uint)_terrainSpots[y * RawSquidHash.WorldCells + x]); },
            Geyser = place => { RequireCarrierInputWorld(); return new Sid(unchecked((ushort)FindWorldTypeAt(place.X, place.Y, GameAux.GeyserType))); },
            ValidGeyser = (sid, target) => { RequireCarrierInputWorld(); return PathCarrierArrival.ValidGeyser(unchecked((int)sid.Value), unchecked((int)target.Value)); },
            ReturnPlace = place => { RequireCarrierInputWorld(); return new Sid(unchecked((ushort)cleanup.ReturnPlaceAt(place.X, place.Y, 0))); },
            DaisAt = place => { RequireCarrierInputWorld(); return new Sid(unchecked((ushort)PathGenusAt(place.X, place.Y, 0x400000u))); },
            // 제단 자격은 이동 수신과 같은 다이스 판정을 쓴다. 2026-12-19 2.306: 미연결 예외라 사제를 든 운반체로 제단을 누르면 종료됐다.
            AltarAllowed = (altar, parent) => { RequireCarrierInputWorld(); return SessionDaisRegular.CanBridge(altar.Value, parent.Value); },
            LocalOwner = () => { RequireCarrierInputWorld(); return MissionPlayer.BattleOwner; },
            Checking = () => { RequireCarrierInputWorld(); return AiChecking.Read() != 0; },
            EarlySacrifice = () => { RequireCarrierInputWorld(); return !WorldGlobals.MissionPost && (caller.EarlySacrifice ?? throw new InvalidOperationException("일반전투 희생 제한시간 소비자 미연결"))(); },
            Select = (sid, force, activate) => { RequireCarrierInputWorld(); SelectViaActiveSelection(sid, force, activate); },
            Request = (sid, destination, sacrifice) => { RequireCarrierInputWorld(); RequestWorldCarrierMove(unchecked((int)sid.Value), destination, sacrifice); },
            Pickup = sid => { RequireCarrierInputWorld(); RequestWorldCarrierPickup(unchecked((int)sid.Value)); },
            DropCargo = (parent, content) => { RequireCarrierInputWorld(); CarrierInputGuards.CheckDropContent(content); RequestWorldCarrierDrop(unchecked((int)parent.Value), unchecked((int)content)); },
            Random = (low, high) => { RequireCarrierInputWorld(); if (high <= low) throw new ArgumentOutOfRangeException(nameof(high), "이동 음향 정수 난수 구간"); return unchecked(low + (int)Game.Next(unchecked((uint)(high - low)))); },
            NamedSound = (priest, index) => { RequireCarrierInputWorld(); playSound(lookupSound(CarrierInputGuards.MoveSoundName(priest, index))); },
            Sound = sound => { RequireCarrierInputWorld(); playSound(sound); },
        });
        _worldCarrierInputState = state; _worldCarrierInputDropState = dropState; _worldCarrierInput = body;
    }

    /// <summary>준비 전이나 반납 뒤 보관된 본체가 실제 입력에 다시 진입하지 못하게 한다.</summary>
    private void RequireCarrierInputWorld()
    {
        RequireWorldEffectLifetime(); if (_worldCarrierInput is null) throw new InvalidOperationException("실제 운반체 입력 미설치");
    }

    /// <summary>Host 자식 정리 뒤 이번 세션의 입력 본체/상태만 반납한다.</summary>
    private void ReleaseCarrierInputWorld() { _worldCarrierInput = null; _worldCarrierInputState = null; _worldCarrierInputDropState = null; }
}
