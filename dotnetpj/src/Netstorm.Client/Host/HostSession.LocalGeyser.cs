using Netstorm.Core.Original;

// 로컬 후보/생성을 같은 실제 건설 확정·factory·Pop·삭제와 공유 자원에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 살아 있는 World의 로컬/일반 간헐천 요청 부모다.</summary>
public sealed partial class HostSession
{
    /// <summary>이번 World가 빌린 실제 본체다. 장기 전역과 최근 목록은 소유하지 않는다.</summary>
    private RawLocalGeyser? _worldLocalGeyser;
    /// <summary>같은 장기 Client의 현재 역할/권한 owner다.</summary>
    private LocalGeyserState? _worldLocalGeyserState;
    /// <summary>준비된 실제 본체만 빌리며 수명 뒤 사용을 거부한다.</summary>
    public RawLocalGeyser WorldLocalGeyser { get { RequireLocalGeyserWorld(); return _worldLocalGeyser!; } }
    /// <summary>실제 확정 준비 뒤 같은 물리와 현재 설정·시각 장치를 한 번 연결한다.</summary>
    public void BuildLocalGeyserWorldDevices(ClientConstructionGlobals owner, Func<string, int, int> configInt, Func<double> wallSeconds)
    {
        ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(configInt); ArgumentNullException.ThrowIfNull(wallSeconds); RequireConstructionConfirmWorld();
        if (_worldLocalGeyser is not null || !ReferenceEquals(owner, _worldConstructionConfirmOwner)) throw new InvalidOperationException("로컬 간헐천의 같은 건설 owner/한 번 준비 계약");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("로컬 간헐천 실제 저장소 미설치"); RawPlayerGeyserBounds bounds = owner.PlayerBounds(); LocalGeyserState state = owner.LocalGeyserState();
        var body = new RawLocalGeyser(() => { RequireLocalGeyserWorld(); return PlayerRecords; }, Pool, storage.Hash, storage.Spots, storage.Types, storage.Frames, storage.RecentGeysers, state, new()
        {
            ConfigInt = configInt, WallSeconds = wallSeconds, PlayerBounds = bounds.Bounds, PlayerBoundsRecord = bounds.BoundsRecord,
            NegativeQuantity = () => storage.TraceGraph(0x1d, "로컬 간헐천 원본 진단: reps >= 0\n"),
            RegionExists = region => { RequireLocalGeyserWorld(); return (TerrainBinding ?? throw new InvalidOperationException("간헐천 제외의 실제 섬 미설치")).Islands.Exists(region) != 0; },
            Destroy = (sid, flags) => { RequireLocalGeyserWorld(); if (!storage.DestroyAsset(sid, flags)) throw new InvalidOperationException("간헐천 교체의 실제 가상 삭제 거부"); },
            Confirm = request => { RequireLocalGeyserWorld(); ValidateLocalGeyserWorld(); if (request.Type != storage.Links.NoIslandType || request.Player != 0 || request.Argument != 0 || request.Direction != 0 || request.Flags != 0 || request.TimeLow != 0 || request.TimeHigh != 0 || request.Quality != 0) throw new InvalidOperationException("간헐천 받침의 실제 noIsland/Player0 요청 필요"); _ = ConfirmWorldConstruction(request); },
            Create = (type, flags) => { RequireLocalGeyserWorld(); return storage.CreateAsset(type, flags); },
            Pop = (sid, x, y, flags) => { RequireLocalGeyserWorld(); storage.PopAsset(sid, x, y, flags); },
        });
        body.BindResourcePool(GameAux.ResourcePoolBox); _worldLocalGeyserState = state; _worldLocalGeyser = body;
    }
    /// <summary>새 요청 전에 같은 실제 역할/권한·받침 물리와 원문 미지원 flags를 확인한다.</summary>
    private void ValidateLocalGeyserWorld()
    {
        RequireLocalGeyserWorld(); RawSurfaceStorage storage = _surfaceStorage!; uint type = storage.Links.NoIslandType; LocalGeyserState state = _worldLocalGeyserState!;
        if (type >= storage.Types.Count || type != (state.SharedNoIslandType ?? throw new InvalidOperationException("현재 간헐천 받침 역할 미연결"))()
            || type != _worldConstructionConfirmOwner!.FailureWorld().PatternTypes.Span[3]
            || Gameplay.Authority.Boss != state.SharedBoss!() || OwnerMode.Fort != state.SharedFort!()
            || (storage.Types[(int)type].Flags1 & 0x8010) != 0 || (storage.Types[(int)type].Flags2 & 0x400000) != 0 || type == GameAux.DaisTypeBox.Value)
            throw new InvalidOperationException("건설/간헐천의 현재 실제 전역 불일치");
    }
    /// <summary>현재 Player 순서의 로컬 생성 전체를 실행한다. 완료 표식을 합성하지 않는다.</summary>
    public void GenerateLocalGeysers() { ValidateLocalGeyserWorld(); _worldLocalGeyser!.Generate(); }
    /// <summary>세계 배치 부모가 선택한 수량/난수/범위·허용 인수를 실제 같은 생성기에 전달한다.</summary>
    public void PopulateGeysers(int quantity, GameRandom random, FortRandomRectangle rectangle, GeyserPlacementOptions options) { ValidateLocalGeyserWorld(); _worldLocalGeyser!.Populate(quantity, random, rectangle, options); }
    /// <summary>간헐천을 직접 놓는 쪽이 섬 밖의 자리에 같은 받침(noIsland, Player0)을 먼저 확정한다.</summary>
    /// <param name="x">받침 3×3칸의 왼쪽 위 가로 칸이다.</param>
    /// <param name="y">받침 3×3칸의 왼쪽 위 세로 칸이다.</param>
    /// <remarks>사용: 21차 캠페인의 시작 배치가 간헐천마다 한 번 부른다. 2026-12-29 DN 2.499(간헐천 아랫부분 제보)에서 추가했다.</remarks>
    private void ConfirmGeyserSupport(int x, int y) { ValidateLocalGeyserWorld(); _ = ConfirmWorldConstruction(new(_surfaceStorage!.Links.NoIslandType, x, y, 0, 0, 0, 0, 0, 0, 0)); }
    /// <summary>준비 전과 World 반납 뒤 이번 본체의 호출을 거부한다.</summary>
    private void RequireLocalGeyserWorld() { RequireConstructionConfirmWorld(); if (_worldLocalGeyser is null) throw new InvalidOperationException("실제 로컬 간헐천 미설치"); }
    /// <summary>장기 상태/최근 목록/자원은 보존하고 이번 본체 대여만 반납한다.</summary>
    private void ReleaseLocalGeyserWorld() { ReleaseWorldGeyserWorld(); _worldLocalGeyser = null; _worldLocalGeyserState = null; }
}
