using System.Buffers.Binary;
using Netstorm.Core.Original;

// RawCampaignSession.cpp의 현재 총 표적/방향을 같은 실제 Native 장치와 힐의 상태에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>비행/장기 공격도 같은 현재 표적·방향·Player 자료를 사용한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 TYPE별 delayBetweenShots float 표다. 2.269에서 Gun 발사 간격 훅에 연결했다.</summary>
    private float[]? _worldGunFiringIntervals;
    /// <summary>같은 실제188TYPE/해시/SHP와 현재 Player를 빌리는 표적 본체다.</summary>
    private RawGunTarget? _worldGunTarget;
    /// <summary>현재Frame/윈드 아처 역할의 실제 방향 getter다.</summary>
    private RawGunMode? _worldGunMode;
    /// <summary>원문 Session의 같은번호 보충 표이며 현재 값 변경은 표적 본체에 즉시 보인다.</summary>
    private GunTargetType[]? _worldGunTargetTypes;
    /// <summary>같은 실제 총 표적 월드를 빌리는 별도 지상 검색 본체다. 총 표적 월드 없이 호출하면 명시 오류다.</summary>
    private RawGunGroundTarget? _aiGroundTarget;
    /// <summary>같은 실제 총 표적 월드를 빌리는 별도 장애물 수집 본체다. 총 표적 월드 없이 호출하면 명시 오류다.</summary>
    private RawGunBlocker? _aiGunBlocker;
    /// <summary>위 본체가 읽는 두 검색 반경이다. 21차 캠페인만 업그레이드한 사거리에 맞춰 넓힌다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    private GunBlockerState? _aiGunBlockerRanges;
    /// <summary>현재 표적 본체만 반환하고 조회로 새 모듈을 만들지 않는다.</summary>
    public RawGunTarget WorldGunTarget { get { RequireGunTargetWorld(); return _worldGunTarget!; } }
    /// <summary>같은 실제 보충표를 빌리며 TYPE번호/프레임을 재해석하지 않는다.</summary>
    public IReadOnlyList<GunTargetType> WorldGunTargetTypes { get { RequireGunTargetWorld(); return _worldGunTargetTypes!; } }
    /// <summary>같은 실제방향 본체를 빌리며 반환 후에는 다시 조회할 수 없다.</summary>
    public RawGunMode WorldGunMode { get { RequireGunTargetWorld(); return _worldGunMode!; } }
    /// <summary>같은 실제 총 표적 월드를 빌리는 AI 배치 별도 지상 검색 본체다. 처음 호출 때 조립하며 총 표적 월드 없이 호출하면 명시 오류다.</summary>
    /// <remarks>2026-12-10 1.989에서 R6-live4c22 지상 검색 세션 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2976~2977행의 지상 검색 조립이다.
    /// 같은 실제 풀/해시/TYPE/보충표/총 표적/전역(Player 동맹·진단)을 빌리며 제외 TYPE 72·Depend TYPE 1은 원문 상수와 같다.</remarks>
    public RawGunGroundTarget AiGroundTarget { get { RequireGunTargetWorld(); return _aiGroundTarget ??= BuildAiGroundTargetDevice(); } }
    /// <summary>같은 실제 총 표적 월드를 빌리는 AI 배치 별도 장애물 수집 본체다. 처음 호출 때 조립하며 총 표적 월드 없이 호출하면 명시 오류다.</summary>
    /// <remarks>2026-12-10 1.989에서 R6-live4c22 장애물 검색 세션 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 1411~1432행의 장애물 수집 조립이다.
    /// 같은 실제 풀/해시/TYPE/보충표/총 표적/방향과 실제 Gun 조회·포구·재지정을 빌리며 사거리는 원문처럼 group별 최대에 여유를 더한다.</remarks>
    public RawGunBlocker AiGunBlocker { get { RequireGunTargetWorld(); return _aiGunBlocker ??= BuildAiGunBlockerDevice(); } }
    /// <summary>현재188TYPE와 실제 최초 정의/물리프레임을 연결하며 게임 상태는 초기화하지 않는다.</summary>
    public void BuildGunTargetWorldDevices(IReadOnlyList<RiftTypeDefinition> definitions)
    {
        RequireWorldEffectLifetime(); ArgumentNullException.ThrowIfNull(definitions); if (_worldGunTarget is not null) throw new InvalidOperationException("실제 총 표적 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("총 표적 실제 Native Surface 미연결"); var types = _terrainPopTypes ?? throw new InvalidOperationException("총 표적 현재TYPE 미연결"); var shapes = _terrainPopShapes ?? throw new InvalidOperationException("총 표적 실제SHP 미연결"); var hash = _terrainHash ?? throw new InvalidOperationException("총 표적 현재해시 미연결");
        if (!storage.UsesNativeTransmissionDevices() || storage.Source() is not IRawSurfaceSpellAssetSource source || !ReferenceEquals(definitions, source.Definitions) || types.Count != 188 || definitions.Count + 70 > types.Count) throw new ArgumentException("총 표적의 같은 실제188TYPE/정의 owner 필요", nameof(definitions));
        var details = new GunTargetType[types.Count]; var hitTypes = new GunHitType[types.Count]; var intervals = new float[types.Count];
        // 내장TYPE를 포함한현재테마/사거리를같은번호보충표로만든다.
        for (int type = 0; type < details.Length; type++)
        {
            var record = types[type]; details[type] = new() { Theme = record.Theme, Range = record.Range };
            hitTypes[type] = new() { DamagePerSecond = record.DamagePerSecond, SpecialFlyerDamage = record.UseAirDamage != 0, FlyerDamagePerSecond = record.AirDamagePerSecond };
        }
        // 원문 RawCampaignSession.cpp 1310행처럼 자산 정의 delayBetweenShots를 TYPE 간격 float로 읽는다.
        for (int block = 0; block < definitions.Count; block++)
            intervals[block + 70] = (float)(definitions[block].Number("delayBetweenShots") ?? 0);
        // 실제자산의높이와L/M/N/O첫번호만보충하고없는Run의−1도보존한다.
        for (int block = 0; block < definitions.Count; block++)
        {
            int type = block + 70; double height = definitions[block].Number("height") ?? 0; if (!double.IsFinite(height) || height < int.MinValue || height >= 2147483648.0) throw new ArgumentOutOfRangeException(nameof(definitions), "총 표적 현재높이 정수 범위"); details[type].HeightExtension = (int)height;
            // 원문의네방향프레임은현재동일물리표에서읽는다.
            for (int direction = 0; direction < 4; direction++) details[type].DirectionFrames[direction] = WorldFrames[type].Run((byte)('L' + direction)).First;
        }
        GunTargetState state = _worldGunTargetState ?? new GunTargetState(); state.FriendlyFire = new(() => GameAux.MissionSettings[3]); state.Checking = new(() => AiChecking.Read()); state.Angles = storage.AngleDiagnostics();
        state.AllyMaskRead = owner => { RequireGunTargetWorld(); return BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan(checked((int)owner * 180 + 0x54))); };
        state.PlayerFlagsRead = owner => { RequireGunTargetWorld(); return PlayerRecords[checked((int)owner * 180 + 0x50)]; };
        _worldGunTargetTypes = details; _worldGunHitTypes = hitTypes; _worldGunFiringIntervals = intervals; _worldGunMode = new(Pool, WorldFrames, GameAux.WindArcherTypeBox); _worldGunTarget = new(Pool, hash, types, details, shapes, state); _worldGunTargetState = state;
    }
    /// <summary>준비 전/실제 Host/Player 반납 뒤 첫표적 조회를 거부한다.</summary>
    private void RequireGunTargetWorld() { RequireWorldEffectLifetime(); if (_worldGunTarget is null || _worldGunMode is null) throw new InvalidOperationException("실제 총 표적 미설치"); }
    /// <summary>현재부모의여덟DWORD 문맥을같은실제중심/방향과표적본체에전달한다.</summary>
    public bool MayTargetWorldGun(int source, int target)
    {
        RequireGunTargetWorld(); ReadOnlySpan<byte> raw = Pool.Slot(source); var center = _worldGunTarget!.Center(source);
        return _worldGunTarget.MayTarget(new() { X = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), Y = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), CenterX = center.X, CenterY = center.Y, Type = raw[10], Direction = unchecked((int)_worldGunMode!.Get(checked((ushort)source))), Owner = raw[34], Frame = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]), Source = source }, target);
    }
    /// <summary>실제Kernel 자식정리뒤 이Session의 비소유 참조만 반납한다.</summary>
    private void ReleaseGunTargetWorld() { _worldGunTarget = null; _worldGunMode = null; _worldGunTargetTypes = null; _worldGunHitTypes = null; _worldGunFiringIntervals = null; _aiGroundTarget = null; _aiGunBlocker = null; _aiGunBlockerRanges = null; }
    /// <summary>같은 실제 총 표적 월드에 AI 배치 별도 지상 검색 본체를 연결한다.</summary>
    /// <returns>조립한 지상 검색 본체다.</returns>
    /// <remarks>2026-12-10 1.989에서 R6-live4c22 지상 검색 세션 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2976~2977행이다.
    /// 제외 TYPE 72·Depend TYPE 1은 원문 상수이며 진단/메타맵/권한/진단은 같은 실제 장치를 읽는다.</remarks>
    private RawGunGroundTarget BuildAiGroundTargetDevice()
    {
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("AI 지상 검색 현재TYPE 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("AI 지상 검색 현재해시 미연결");
        var globals = new GunGroundTargetGlobals
        {
            ExcludedType = () => 72u,
            DependType = () => 1u,
            Checking = new RawCheckingFlag(() => AiChecking.Read()),
            Metamap = () => OwnerMode.Challenge,
            Boss = () => Gameplay.Authority.Boss,
            Assertion = (text, line) => _aiRuntimeDiagnostics.Add("groundtarget:" + line + ":" + text),
        };
        return new RawGunGroundTarget(Pool, hash, types, WorldGunTargetTypes, WorldGunTarget, WorldGunTargetState, globals);
    }
    /// <summary>같은 실제 총 표적 월드에 AI 배치 별도 장애물 수집 본체를 연결한다.</summary>
    /// <returns>조립한 장애물 수집 본체다.</returns>
    /// <remarks>2026-12-10 1.989에서 R6-live4c22 장애물 검색 세션 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 1411~1432행이다.
    /// 사거리는 원문처럼 group1 최대+10·group0 최대+3이며 스톤 타워 번호는 원문 기본값 78이다.
    /// 현재 표적/방향/포구/재지정은 같은 실제 Gun 조회·총 방향·SHP 포구·Gun 본체에 잇고 새 Gun을 만들지 않는다.</remarks>
    private RawGunBlocker BuildAiGunBlockerDevice()
    {
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("AI 장애물 수집 현재TYPE 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("AI 장애물 수집 현재해시 미연결");
        IReadOnlyList<GunTargetType> details = WorldGunTargetTypes;
        var ranges = new GunBlockerState();
        // 원문49fa 계열 초기화처럼 전체 TYPE 번호순으로 group별 최대 범위를 계산한다.
        for (int type = 0; type < types.Count; type++)
        {
            if (types[type].Group == 1) ranges.CannonRange = Math.Max(ranges.CannonRange, details[type].Range + 10f);
            else if (types[type].Group == 0) ranges.ArcherRange = Math.Max(ranges.ArcherRange, details[type].Range + 3f);
        }
        _aiGunBlockerRanges = ranges;

        var process = new GunProcessState
        {
            SharedAuthority = Gameplay.Authority,
            AllianceRead = (owner, target) => Alliances[owner * 9 + target],
            Checking = new(() => AiChecking.Read()),
            FriendlyFire = new(() => GameAux.MissionSettings[3]),
        };
        uint gunProcessType = GameAux.GunProcessTypeBox.Value;
        GunBlockerHooks hooks = new()
        {
            CurrentTarget = sid =>
            {
                int form = new RawContainedLookup(Pool, static (_, _) => { }).Find(sid.Value, gunProcessType);
                if (form == 0) return null;
                if (PlayerProcesses.FromForm(form) is not GunProcess gun) throw new InvalidOperationException("AI 장애물 통지의 현재 Gun 타입 불일치");
                return new Sid?(new Sid(gun.Fields.Target()));
            },
            Mode = sid => WorldGunMode.Get(sid.Value),
            Muzzle = sid => AiGunBlockerMuzzle(sid),
            SetTarget = (sid, target) =>
            {
                int form = new RawContainedLookup(Pool, static (_, _) => { }).Find(sid.Value, gunProcessType);
                if (form == 0) return;
                if (PlayerProcesses.FromForm(form) is not GunProcess gun) throw new InvalidOperationException("AI 장애물 통지의 기존 Gun 수명 불일치");
                GunBody.SetTarget(gun.Fields, target.Value);
            },
        };
        return new RawGunBlocker(Pool, hash, types, details, WorldGunTarget, process, ranges, hooks);
    }
    /// <summary>같은 실제 SHP 포구와 TYPE 핫스폿으로 장애물 수집의 포구 위치를 계산한다.</summary>
    /// <param name="sid">조회할 Gun SID다.</param>
    /// <returns>포구 좌표다.</returns>
    /// <remarks>2026-12-10 1.989에서 R6-live4c22 장애물 검색 세션 결선용으로 추가했다.
    /// 근거: cpppj <c>src/o/RawFenceTarget.cpp</c>의 Muzzle이다. 현재 SHP 좌표에 포구를 더하고 TYPE 핫스폿을 빼며 배율로 나누지 않는다.</remarks>
    private RawPathPoint AiGunBlockerMuzzle(Sid sid)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid.Value);
        int type = raw[RawSidPool.TypeOffset];
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("AI 장애물 포구 현재TYPE 미연결");
        IReadOnlyList<SquidDisplayShape> shapes = _terrainPopShapes ?? throw new InvalidOperationException("AI 장애물 포구 실제SHP 미연결");
        if (type >= types.Count || type >= shapes.Count) throw new ArgumentOutOfRangeException(nameof(sid), "AI 장애물 포구 TYPE 오류");
        int frame = BinaryPrimitives.ReadInt32LittleEndian(raw.Slice(36, 4));
        SquidDisplayShape shape = shapes[type];
        if (frame < 0 || frame >= shape.Frames.Count) throw new ArgumentOutOfRangeException(nameof(sid), "AI 장애물 포구 SHP 프레임 오류");
        SquidDisplayFrame header = shape.Frames[frame];
        float x = BinaryPrimitives.ReadSingleLittleEndian(raw.Slice(14, 4)) + header.MuzzleX - types[type].HotspotX;
        float y = BinaryPrimitives.ReadSingleLittleEndian(raw.Slice(18, 4)) + header.MuzzleY - types[type].HotspotY;
        return new RawPathPoint(x, y);
    }
}
