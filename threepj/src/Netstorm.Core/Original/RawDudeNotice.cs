using System.Buffers.Binary;

// 원문 Dude의 주변 반응·거주 구역 선택·출입구·대피 요청을 같은 raw 월드에 적용한다.
namespace Netstorm.Core.Original;

/// <summary>실제 경로 생성기가 읽는 TYPE+e0의 현재 속도 저장소다.</summary>
public sealed class DudeNoticeTypeData
{
    /// <summary>대피 요청 앞에서 두 배로 쓰고 원문 정수 백업으로 복원하는 속도다.</summary>
    public float Speed { get; set; }
}

/// <summary>같은 Host 시계와 현재 프로세스/출입구 분류 전역이다.</summary>
public sealed class DudeNoticeState
{
    /// <summary>실제 Regular와 같은 double 시계다.</summary>
    public required SquidProcessState Clock { get; init; }
    /// <summary>종속 화염 프로세스의 현재 타입이다.</summary>
    public uint BurningProcessType { get; init; } = 14;
    /// <summary>독립 구성의 경로 프로세스 타입이다.</summary>
    public uint PathProcessType { get; init; } = 24;
    /// <summary>WORD 쓰기 뒤 표면 통지를 받는 다리 타입이다.</summary>
    public uint BridgeType { get; init; } = 82;
    /// <summary>출입구 높이를 구분하는 원문005424b8/CD005395cc 마스크다.</summary>
    public uint RaisedGenusMask { get; init; } = 0x50444200;
    /// <summary>연결 시 실제 Native005410d0을 소비 위치에서 읽는다.</summary>
    public Func<uint>? SharedPathType { get; init; }
    /// <summary>현재 경로 역할을 사본 없이 조회한다.</summary>
    public uint PathType() => SharedPathType?.Invoke() ?? PathProcessType;
}

/// <summary>실제 Regular·화염·경로 생성과 프레임 쓰기의 호출 경계다.</summary>
public sealed record DudeNoticeHooks
{
    /// <summary>같은 Host의 maskfff0/value5100 Regular 조회다.</summary>
    public Func<int, RegularProcess?>? TaskRegular { get; init; }
    /// <summary>event5107/payload5/flags50의 실제 Regular 생성이다.</summary>
    public Func<int, RegularProcess?>? AddTaskRegular { get; init; }
    /// <summary>원문 new90/Burning14 모드0 생성이다.</summary>
    public Action<int>? CreateBurning { get; init; }
    /// <summary>현재 경로의 마지막 꼭짓점 조회다.</summary>
    public Func<int, (float X, float Y)?>? PathEndpoint { get; init; }
    /// <summary>현재 두 배 속도를 읽는 실제 DudePath24 생성 요청이다.</summary>
    public Func<int, float, float, bool>? StartPath { get; init; }
    /// <summary>경로 성공 뒤 현재 I단계에서 A첫 프레임을 쓰는 장치다.</summary>
    public Action<int, int, uint>? SetFrame { get; init; }
    /// <summary>다리 타입의 task WORD 변경 뒤 실제 표면 통지다.</summary>
    public Action<int>? NotifySurface { get; init; }
}

/// <summary>cpppj RawDudeNotice의 실제 탐색·상태·거리·출입구·속도 대입 몸체다.</summary>
public sealed class RawDudeNotice
{
    /// <summary>같은 자산·Form이 사용하는 SID 저장소다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>주변 반응의 원문 사각형 탐색용 네 단계 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>현재 발자국·분류 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 A/I 단계 Run 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>경로 생성기와 공유하는 mutable 속도 표다.</summary>
    private readonly IReadOnlyList<DudeNoticeTypeData> _speeds;
    /// <summary>실제 거주 구역 active DWORD 목록이다.</summary>
    private readonly RawPostPopList _residences;
    /// <summary>현재 시계·역할·출입구 마스크다.</summary>
    private readonly DudeNoticeState _state;
    /// <summary>연결 시의 실제 함수 값 사본이다.</summary>
    private readonly DudeNoticeHooks _hooks;

    /// <summary>현재 판본 배열과 목록 계약을 확인하며 생성/반응/경로 요청은 실행하지 않는다.</summary>
    public RawDudeNotice(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types,
        IReadOnlyList<RiftTypeFrames> frames, IReadOnlyList<DudeNoticeTypeData> speeds, RawPostPopList residences,
        DudeNoticeState state, DudeNoticeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(speeds); ArgumentNullException.ThrowIfNull(residences);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(state.Clock); ArgumentNullException.ThrowIfNull(hooks);
        int count = pool.Edition == OriginalEdition.Patch1078 ? 188 : 171;
        if (types.Count != count || frames.Count != count || speeds.Count != count) throw new ArgumentException("Dude notice 타입/판본배열 오류");
        _ = residences.Items(); Pool = pool; _hash = hash; _types = types; _frames = frames; _speeds = speeds;
        _residences = residences; _state = state; _hooks = hooks with { };
    }

    /// <summary>free/contained는 거부하고 반응 없이 반환할 dead 자산은 읽는다.</summary>
    private ReadOnlySpan<byte> Slot(int sid)
    {
        if (sid < 5 || sid >= Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "Dude notice SID 오류");
        ReadOnlySpan<byte> raw = Pool.Slot(sid);
        if ((raw[11] & 9) != 0 || raw[10] >= _types.Count) throw new InvalidOperationException("Dude notice 현재자산 상태/타입 오류");
        return raw;
    }

    /// <summary>현재 종속 체인을 원문 next 순서로 찾아 살아 있는 역할을 반환한다.</summary>
    private int Process(int sid, uint type)
    {
        int current = BinaryPrimitives.ReadUInt16LittleEndian(Slot(sid)[6..]), visited = 0;
        // 손상 체인의 무한 반복을 거부하며 정상 원문 순서는 보존한다.
        while (current != 0)
        {
            if (current >= Pool.Capacity || ++visited > Pool.Capacity) throw new InvalidOperationException("Dude notice 종속체인 오류");
            ReadOnlySpan<byte> raw = Pool.Slot(current);
            if (raw[10] == type && (raw[11] & 2) == 0) return current;
            current = BinaryPrimitives.ReadUInt16LittleEndian(raw[4..]);
        }
        return 0;
    }

    /// <summary>원문 float 바이어스를 double로 더한 뒤 정상 CRT int32로 절삭한다.</summary>
    private static float SnapCoordinate(float value)
    {
        double wide = (double)value + .9999f;
        if (!double.IsFinite(wide) || wide < int.MinValue || wide > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(value), "Dude notice 스냅좌표 오류");
        return (int)wide;
    }

    /// <summary>00451470/CD004e8e70의 사각형 후보를 실제 finder 순서로 반응시킨다.</summary>
    public void Around(float x, float y)
    {
        int cx = (int)SnapCoordinate(x - 1f), cy = (int)SnapCoordinate(y - 1f);
        var finder = new RawSquidFinder(Pool, _hash, _types);
        // 각 반응 뒤에도 원문 finder의 현재 커서로 다음 후보를 조회한다.
        for (int sid = finder.Begin(new(cx - 4, cy - 4, cx + 4, cy + 4)); sid != 0; sid = finder.Next())
        {
            byte type = Pool.Slot(sid)[10];
            if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "Dude notice 후보타입 오류");
            if ((_types[type].Flags2 & 0x400) != 0) Notice(sid);
        }
    }

    /// <summary>0048fd30/CD00406ef0의 같은 owner 거주 구역을 실제 목록 순서로 고른다.</summary>
    public int NearestResidence(int sid)
    {
        ReadOnlySpan<byte> source = Slot(sid); int ownerOffset = Pool.Edition == OriginalEdition.Patch1078 ? 34 : 32;
        byte owner = source[ownerOffset]; double x = BinaryPrimitives.ReadSingleLittleEndian(source[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(source[18..]);
        float best = 9999f; int result = 0;
        // 같은 owner 후보의 거리와 best float 저장을 실제 active 목록 순서로 처리한다.
        foreach (uint number in _residences.Items())
        {
            if (number == 0 || number >= Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "Dude notice 거주 구역 SID 오류");
            ReadOnlySpan<byte> candidate = Pool.Slot((int)number); if (candidate[ownerOffset] != owner) continue;
            double dx = x - BinaryPrimitives.ReadSingleLittleEndian(candidate[14..]), dy = y - BinaryPrimitives.ReadSingleLittleEndian(candidate[18..]);
            double distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < best) { best = (float)distance; result = (int)number; }
        }
        return result;
    }

    /// <summary>Native48fd30의 signed count와 현재 raw owner/좌표를 사본 없이 조회한다.</summary>
    public static int NearestResidenceCurrent(RawSidPool pool, RawPostPopList residences, int sid)
    {
        ReadOnlySpan<byte> source = pool.Slot(sid); int ownerOffset = pool.Edition == OriginalEdition.Patch1078 ? 34 : 32;
        byte owner = source[ownerOffset]; double x = BinaryPrimitives.ReadSingleLittleEndian(source[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(source[18..]);
        float best = 9999f; int result = 0, count = unchecked((int)residences.Count);
        if (count <= 0) return result;
        ReadOnlySpan<uint> items = residences.Storage;
        // 각 후보 뒤 best float 저장과 엄격한 비교를 원문 순서로 유지한다.
        for (int index = 0; index < count; index++)
        {
            if (index >= items.Length) throw new ArgumentOutOfRangeException(nameof(residences), "Dude 현재 거주 구역 목록 물리 범위");
            uint number = items[index]; if (number >= pool.Capacity) throw new ArgumentOutOfRangeException(nameof(residences), "Dude 현재 거주 구역 SID 물리 범위");
            ReadOnlySpan<byte> candidate = pool.Slot((int)number); if (candidate[ownerOffset] != owner) continue;
            double dx = x - BinaryPrimitives.ReadSingleLittleEndian(candidate[14..]), dy = y - BinaryPrimitives.ReadSingleLittleEndian(candidate[18..]);
            double distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < best) { best = (float)distance; result = (int)number; }
        }
        return result;
    }

    /// <summary>004505a0/CD004e8a30의 발자국 출입구를 계산한다. 일반 포구 중심과 구별한다.</summary>
    public (float X, float Y) ResidencePoint(int sid)
    {
        return ResidencePointCurrent(Pool, _types, sid, _state.RaisedGenusMask);
    }

    /// <summary>같은 출입구 몸체만 현재 Pool/TYPE에 적용한다. 반응/경로 장치를 만들 필요가 없다.</summary>
    public static (float X, float Y) ResidencePointCurrent(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, int sid, uint raisedGenusMask = OriginalTypeRecord.BuildingMask)
    {
        if (sid < 5 || sid >= pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "Dude notice SID 오류");
        ReadOnlySpan<byte> raw = pool.Slot(sid);
        if ((raw[11] & 9) != 0 || raw[10] >= types.Count) throw new InvalidOperationException("Dude notice 현재자산 상태/타입 오류");
        OriginalTypeRecord type = types[raw[10]];
        float x = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]);
        if (!float.IsFinite(x) || x < 0 || x > 256) throw new ArgumentOutOfRangeException(nameof(sid), "Dude notice 거주 구역좌표 오류");
        float y = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]) - (float)type.FootY;
        double entranceX = (double)x - (double)type.FootX * .5;
        if ((type.Flags2 & raisedGenusMask) == 0) y -= .5f;
        else if ((type.Flags2 & 0x10040000) != 0) y += 1f;
        return ((float)(int)entranceX + .5f, y);
    }

    /// <summary>현재 목적지가 같으면 유지하고 새 경로에는 두 배 속도·정수 복원·I단계 프레임을 적용한다.</summary>
    public bool Move(int sid, (float X, float Y) destination, bool quickly = true)
    {
        _ = Slot(sid);
        if (Process(sid, _state.PathType()) != 0)
        {
            var endpoint = (_hooks.PathEndpoint ?? throw new InvalidOperationException("Dude notice 실제기존경로 endpoint 미연결"))(sid)
                ?? throw new InvalidOperationException("Dude notice 현재경로 객체조회 오류");
            if (endpoint == (SnapCoordinate(destination.X), SnapCoordinate(destination.Y))) return true;
        }
        var start = _hooks.StartPath ?? throw new InvalidOperationException("Dude notice 실제DudePath24 생성 미복원");
        byte type = Slot(sid)[10]; float speed = _speeds[type].Speed;
        if (!float.IsFinite(speed) || (double)speed < int.MinValue || (double)speed > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(sid), "Dude notice 속도CRT 정상범위 오류");
        int saved = (int)speed; if (quickly) _speeds[type].Speed = speed + speed;
        bool made = start(sid, destination.X, destination.Y); _speeds[type].Speed = saved;
        if (made)
        {
            ReadOnlySpan<byte> raw = Slot(sid); bool patch = Pool.Edition == OriginalEdition.Patch1078;
            uint frame = patch ? BinaryPrimitives.ReadUInt32LittleEndian(raw[36..]) : raw[34];
            if (frame >= _frames[raw[10]].Codes.Count) throw new ArgumentOutOfRangeException(nameof(sid), "Dude notice 현재단계frame 오류");
            if (_frames[raw[10]].Codes[(int)frame].Side == (byte)'I')
                (_hooks.SetFrame ?? throw new InvalidOperationException("Dude notice 실제A프레임쓰기 미연결"))(sid, _frames[Slot(sid)[10]].Run((byte)'A').First, 0);
        }
        return made;
    }

    /// <summary>dead/notice/fall을 유지하고 Regular→화염→현재 거주 구역→대피 순서로 실행한다.</summary>
    public void Notice(int sid)
    {
        ReadOnlySpan<byte> raw = Slot(sid); uint task = BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]);
        if ((raw[11] & 2) != 0 || task is 0x5107 or 0x5105) return;
        RegularProcess? regular = (_hooks.TaskRegular ?? throw new InvalidOperationException("Dude notice 현재Regular조회 미연결"))(sid);
        if (regular is null) regular = (_hooks.AddTaskRegular ?? throw new InvalidOperationException("Dude notice 실제Regular생성 미연결"))(sid)
            ?? throw new InvalidOperationException("Dude notice 실제Regular생성 실패");
        regular.ResetTask(0x5107, _state.Clock.Now); BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes(sid)[12..], 0x5107);
        if (Pool.Slot(sid)[10] == _state.BridgeType) (_hooks.NotifySurface ?? throw new InvalidOperationException("Dude task 실제표면통지 미연결"))(sid);
        if (Process(sid, _state.BurningProcessType) == 0) (_hooks.CreateBurning ?? throw new InvalidOperationException("Dude notice 실제Burning14 생성 미복원"))(sid);
        int destination = NearestResidence(sid); if (destination == 0) return;
        if ((Pool.Slot(destination)[11] & 3) != 0)
        {
            if (Pool.Edition == OriginalEdition.Patch1078) throw new InvalidOperationException("Dude notice 대피표적 alive 원본 assert");
            return;
        }
        Move(sid, ResidencePoint(destination));
    }

    /// <summary>Regular 조회/생성만 현재 실제 Host에 연결하고 나머지 원문 장치는 그대로 유지한다.</summary>
    public static DudeNoticeHooks MakeHostHooks(RawSidPool pool, SquidProcessHost host, DudeNoticeHooks hooks)
    {
        if (!ReferenceEquals(pool, host.Pool())) throw new ArgumentException("Dude notice/Host SID풀 불일치");
        return hooks with { TaskRegular = sid => host.FindEventMasked(sid, 0xfff0, 0x5100), AddTaskRegular = sid => host.AddRegular(sid, 0x5107, 5, 0x50) };
    }
}
