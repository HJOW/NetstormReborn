using Netstorm.Core.Original;

// RawCampaignDevastation.inc의 전체5f 수신을 같은 실제 효과/Host·현재 TYPE·음향에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>실제 대상 메모리·상태 타이머 예약과 전체 효과 수신의 Session 수명이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 현재 패킷/Pool을 사용하는 전체 수신 본체다.</summary>
    private RawBombEffect? _worldBombEffect;
    /// <summary>현재 권한·실제 자원 누적과 Session 소유 두 지연 역할이다.</summary>
    private BombEffectState? _worldBombEffectState;
    /// <summary>현재 TYPE 비용/장기 효과 시간과 실제 소리 토큰 표다.</summary>
    private BombEffectType[]? _worldBombEffectTypes;
    /// <summary>최초 확보한 같은 대상 DWORD 배열이며 해제 후 null이다.</summary>
    private uint[]? _worldBombEffectTargets;
    /// <summary>실제40BYTE 확보 관문에서 만든 같은 미부착 상태 타이머 객체다.</summary>
    private BombEffectTimerProcess? _reservedWorldBombEffectTimer;
    /// <summary>실제 생성이 끝난 예약만 부착하도록 구분한다.</summary>
    private bool _worldBombEffectTimerConstructed;
    /// <summary>현재 설치/반납 관문을 확인하고 실제 수신 본체를 반환한다.</summary>
    public RawBombEffect WorldBombEffect { get { RequireBombEffectWorld(); return _worldBombEffect!; } }
    /// <summary>같은 현재 권한/누적/역할 owner를 빌린다.</summary>
    public BombEffectState WorldBombEffectState { get { RequireBombEffectWorld(); return _worldBombEffectState!; } }
    /// <summary>현재 비용/시간 조회기와 같은 소리 토큰 표를 빌린다.</summary>
    public IReadOnlyList<BombEffectType> WorldBombEffectTypes { get { RequireBombEffectWorld(); return _worldBombEffectTypes!; } }
    /// <summary>현재 실제 대상 예약 개수이며 별도 관측용 배열을 만들지 않는다.</summary>
    public int WorldBombEffectReservations { get { RequireBombEffectWorld(); return _worldBombEffectTargets is null ? 0 : 1; } }
    /// <summary>상태 주문보다 먼저 현재 TYPE·효과 시간과 실제 음향 이름표를 준비한다.</summary>
    public void PrepareBombEffectTypes(IReadOnlyList<RiftTypeDefinition> definitions, Func<string, uint> lookupSound)
    {
        ArgumentNullException.ThrowIfNull(definitions); ArgumentNullException.ThrowIfNull(lookupSound); RequireWorldEffectLifetime();
        if (_worldBombEffect is not null) throw new InvalidOperationException("실제 주문 효과 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("주문 효과 실제 Surface 미연결"); var types = _terrainPopTypes ?? throw new InvalidOperationException("주문 효과 실제 TYPE 미연결");
        if (storage.Source() is not IRawSurfaceSpellAssetSource source || !ReferenceEquals(source.Definitions, definitions)) throw new ArgumentException("주문 효과 같은 실제 자산 정의 필요", nameof(definitions));
        int[] times = storage.BombEffectTimes(); var details = new BombEffectType[188];
        // process/BSS도 실제188칸을 확보하고 각 현재 TYPE/시간을 소비 위치에서 읽는다.
        for (int index = 0; index < details.Length; index++)
        {
            int kind = index; details[kind] = new() { CurrentCost = () => { RequireBombEffectWorld(); return types[kind].Cost; }, CurrentDelay = () => { RequireBombEffectWorld(); return times[kind]; } };
        }
        // 실제 로딩 정의의 block+70만 소리 이름을 적재하며 BSS 번호를 자산으로 추정하지 않는다.
        for (int block = 0; block < definitions.Count; block++)
        {
            int kind = block + 70; if (kind >= details.Length) throw new ArgumentException("주문 효과 실제 자산 TYPE 범위", nameof(definitions));
            string? name = definitions[block].String("fireSound"); details[kind].Sound = string.IsNullOrEmpty(name) ? 0 : lookupSound(name);
        }
        _worldBombEffectTypes = details;
    }

    /// <summary>같은 실제 자산/현재 비용·시간과 기존 생성/삭제·음향 장치를 한 번 조립한다.</summary>
    public void BuildBombEffectWorldDevices(IReadOnlyList<RiftTypeDefinition> definitions, Func<string, uint> lookupSound, Action<uint, uint, uint, uint, uint, uint> sound)
    {
        ArgumentNullException.ThrowIfNull(definitions); ArgumentNullException.ThrowIfNull(lookupSound); ArgumentNullException.ThrowIfNull(sound); RequireBombActivationWorld();
        if (_worldBombEffect is not null) throw new InvalidOperationException("실제 주문 효과 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("주문 효과 실제 Surface 미연결"); var types = _terrainPopTypes ?? throw new InvalidOperationException("주문 효과 실제 TYPE 미연결");
        if (storage.Source() is not IRawSurfaceSpellAssetSource source || !ReferenceEquals(source.Definitions, definitions)) throw new ArgumentException("주문 효과 같은 실제 자산 정의 필요", nameof(definitions));
        if (_worldBombEffectTypes is null) PrepareBombEffectTypes(definitions, lookupSound);
        BombEffectType[] details = _worldBombEffectTypes!;
        var state = new BombEffectState
        {
            SharedSpentCounter = GameAux.ResourcePoolBox, CurrentBoss = () => { RequireBombEffectWorld(); return Gameplay.Authority.Boss ? 1u : 0; },
            CurrentProcessType = () => { RequireBombEffectWorld(); return WorldBombTimerType.Value; },
        };
        var body = new RawBombEffect(Pool, details, state, new()
        {
            StopCast = StopWorldBombCast, Allocate = AllocateWorldBombEffect,
            TargetBuffer = () => { RequireBombEffectWorld(); return (_worldBombEffectTargets ?? throw new InvalidOperationException("주문 효과 실제 대상 예약 누락")).AsMemory(); },
            Apply = ApplyWorldBombEffect,
            Construct = (delay, capacity, members, flags) =>
            {
                RequireBombEffectWorld(); BombEffectTimerProcess process = _reservedWorldBombEffectTimer ?? throw new InvalidOperationException("주문 효과 실제 타이머 예약 누락");
                if (_worldBombEffectTimerConstructed) throw new InvalidOperationException("주문 효과 타이머 중복 생성"); process.InitializeReserved(delay, members, flags); _worldBombEffectTimerConstructed = true; return 1;
            },
            Argument = (x, y) => { RequireBombEffectWorld(); if (x != 0 || y != 0) throw new InvalidOperationException("주문 효과 타이머 실제 부모 인자 오류"); return checked((uint)RawBombTimerPacket.Parent(Pool, types, SidLists.Residences.Items())); },
            Attach = (token, type, parent, form, flags) =>
            {
                RequireBombEffectWorld(); if (token != 1 || !_worldBombEffectTimerConstructed || _reservedWorldBombEffectTimer is not { } process || parent > ushort.MaxValue || form > ushort.MaxValue) throw new InvalidOperationException("주문 효과 실제 타이머 객체/부착 인자 오류");
                _reservedWorldBombEffectTimer = null; _worldBombEffectTimerConstructed = false; _ = PlayerProcesses.Attach(process, type, (int)parent, flags, (int)form);
            },
            Sound = (token, loop, volume, pan, priority, limit) => { RequireBombEffectWorld(); sound(token, loop, volume, pan, priority, limit); },
            Destroy = (parent, table, flags) => { RequireBombEffectWorld(); if (!IsWorldBombTable(table)) throw new InvalidOperationException("주문 효과 실제 삭제 표 오류"); DestroyWorldObject(parent, flags); },
            Release = () => { RequireBombEffectWorld(); if (_worldBombEffectTargets is null) throw new InvalidOperationException("주문 효과 실제 대상 반납 순서 오류"); _worldBombEffectTargets = null; },
        });
        _worldBombEffectTypes = details; _worldBombEffectState = state; _worldBombEffect = body;
    }
    /// <summary>처음은 실제 DWORD 배열, 다음40BYTE는 같은 실제 타이머 객체를 확보한다.</summary>
    private bool AllocateWorldBombEffect(uint bytes)
    {
        RequireBombEffectWorld();
        try
        {
            if (_worldBombEffectTargets is null) { if ((bytes & 3) != 0) throw new InvalidOperationException("주문 효과 대상 DWORD 크기 오류"); _worldBombEffectTargets = new uint[checked((int)(bytes / 4))]; }
            else { if (bytes != 40 || _reservedWorldBombEffectTimer is not null) throw new InvalidOperationException("주문 효과 타이머 확보 순서 오류"); _reservedWorldBombEffectTimer = MakeUnstartedBombTimer(); }
            return true;
        }
        catch (OutOfMemoryException) { return false; }
    }
    /// <summary>현재 첫493을 매번 찾아 실제 종료하며 삭제 실패를 무한 반복으로 숨기지 않는다.</summary>
    private void StopWorldBombCast(int carrier)
    {
        RequireBombEffectWorld();
        // 원문처럼 종료 뒤 바뀐 현재 종속 체인을 다시 조회한다.
        while (PlayerProcesses.FindEvent(carrier, 0x493) is { } cast)
        {
            uint pid = Kernel.Find(cast); PlayerProcesses.Kill(cast, 0); if (ReferenceEquals(Kernel.Get(pid), cast)) throw new InvalidOperationException("주문 시전 종료의 실제 삭제 실패");
        }
    }
    /// <summary>현재+c0를 분배하며 원본 빈 ret4인 맨 오 워/첫 Wind 효과를 소환 자격으로 바꾸지 않는다.</summary>
    private void ApplyWorldBombEffect(int parent, uint table, int target)
    {
        RequireBombEffectWorld(); if (!IsWorldBombTable(table)) throw new InvalidOperationException("주문 효과 실제 가상 표 오류");
        switch (table)
        {
            case 0x5026a0: case 0x502778: case 0x502840: case 0x5025d8: return;
            case 0x503188: ApplyWorldBombTreason(parent, target); return;
            case 0x502908: case 0x502b70: case 0x5029d0: case 0x502aa8: ApplyWorldBombStrike(parent, target); return;
            case 0x5030c0: ApplyWorldBombHardener(parent, target); return;
            case 0x502448: ApplyWorldBombHeal(parent, target); return;
            case 0x502370: ApplyWorldBombBlast(parent, target); return;
            default: ApplyWorldBombStatus(parent, target); return;
        }
    }
    /// <summary>현재 설치/반납 뒤 첫 효과나 원시 쓰기를 거부한다.</summary>
    private void RequireBombEffectWorld() { RequireWorldEffectLifetime(); if (_worldBombEffect is null) throw new InvalidOperationException("실제 주문 효과 미설치"); }
    /// <summary>현재 실제 부모/VT를 검사한 뒤 같은 전체 수신을 실행한다.</summary>
    public void ReceiveWorldBombEffect(ReadOnlySpan<byte> packet) { RequireBombEffectWorld(); CheckWorldBombPacket(packet); _worldBombEffect!.Receive(packet); }
    /// <summary>같은 Host 자식 정리 뒤 미소비 예약/대상 메모리와 이 Session의 본체만 반납한다.</summary>
    private void ReleaseBombEffectWorld()
    {
        _reservedWorldBombEffectTimer?.Dispose(); _reservedWorldBombEffectTimer = null; _worldBombEffectTimerConstructed = false; _worldBombEffectTargets = null; _worldBombEffect = null; _worldBombEffectState = null; _worldBombEffectTypes = null;
    }
}
