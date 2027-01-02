// cpppj/src/o/RawSmokeEffect.cpp의 냉각 연기 생성·공통 입자/시간·프레임·색/선 요청 수명을 복원한다.
// 원본 Smoke.cpp(004a8140·004a86e0·004a8240·004a82b0·004a85a0)의 전체 경과 시간·동적 입자 꼬리·난수 소비와 float 저장 위치를 보존한다.
// (2026-12-24 DN 2.423 R6-01: 아이스 캐논 발사 뒤 냉각 김을 cpppj처럼 그리기 위해 추가)
namespace Netstorm.Core.Original;

/// <summary>원본 128바이트 연기 객체의 의미 필드다. 실제 포인터는 소유 배열/등록 토큰으로 표현한다.</summary>
/// <remarks>사용법은 <see cref="RawSmokeLifetime"/>이 초기화하고 <see cref="RawSmokeFrame"/>이 매 프레임 갱신한다. 2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed class SmokeFields
{
    /// <summary>공통 form/부모/영역/목록 슬롯/깊이다.</summary>
    public RenderProcessFields Registration { get; } = new();
    /// <summary>동일 24바이트 입자 전체 용량이다.</summary>
    public FieryTailParticle[] Particles { get; set; } = [];
    /// <summary>+24 입자 용량이다. 소멸 뒤에도 숫자는 유지한다.</summary>
    public int Capacity { get; set; }
    /// <summary>+28 사용한 꼬리 수다.</summary>
    public int Total { get; set; }
    /// <summary>+2c 유효 저장소 존재 여부다. 소멸 뒤 해제 배열을 읽지 않는다.</summary>
    public bool HasStorage { get; set; }
    /// <summary>+30 직전 게임 시각이다.</summary>
    public double LastTime { get; set; }
    /// <summary>+38 누적 경과 시간이다(원문 FADD QWORD).</summary>
    public double Elapsed { get; set; }
    /// <summary>+40 이번 프레임 경과(10배)다.</summary>
    public float Delta { get; set; }
    /// <summary>+44 비율을 곱한 경과다.</summary>
    public float ScaledDelta { get; set; }
    /// <summary>+48 최초 시각/영역 초기화 여부다.</summary>
    public bool First { get; set; }
    /// <summary>+50 다음 방출 시각이다.</summary>
    public float Due { get; set; }
    /// <summary>+54 개별 가로 바람이다.</summary>
    public float WindX { get; set; }
    /// <summary>+58 개별 세로 바람이다.</summary>
    public float WindY { get; set; }
    /// <summary>+5c 포구 가로 픽셀 오프셋이다.</summary>
    public int HotspotX { get; set; }
    /// <summary>+60 포구 세로 픽셀 오프셋이다.</summary>
    public int HotspotY { get; set; }
    /// <summary>+64 남은 방출 수다. -1이면 시각 간격으로 계속 방출한다.</summary>
    public int Remaining { get; set; }
    /// <summary>+68 최대 수명이다.</summary>
    public float MaximumLife { get; set; } = 100;
    /// <summary>+6c 기본 속도다.</summary>
    public float Velocity { get; set; } = -1;
    /// <summary>+70 위치 분산이다.</summary>
    public float Spread { get; set; } = 9;
    /// <summary>+74 방출 간격이다.</summary>
    public float Period { get; set; } = 5;
    /// <summary>+78 속도 분산이다.</summary>
    public float Noise { get; set; } = .5f;
}

/// <summary>실제 004a8140의 부모와 설정 가능한 생성 값이다.</summary>
/// <remarks>2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed record SmokeRequest
{
    /// <summary>같은 raw 부모 SID다.</summary>
    public int Parent { get; init; }
    /// <summary>현재 SHP +20 포구 가로 signed WORD의 확장값이다.</summary>
    public int HotspotX { get; init; }
    /// <summary>현재 SHP +22 포구 세로 signed WORD의 확장값이다.</summary>
    public int HotspotY { get; init; }
    /// <summary>개별 가로 바람이다.</summary>
    public float WindX { get; init; }
    /// <summary>개별 세로 바람이다.</summary>
    public float WindY { get; init; }
    /// <summary>최대 수명이다.</summary>
    public float MaximumLife { get; init; } = 100;
    /// <summary>기본 속도다.</summary>
    public float Velocity { get; init; } = -1;
    /// <summary>위치 분산이다.</summary>
    public float Spread { get; init; } = 9;
    /// <summary>방출 간격이다.</summary>
    public float Period { get; init; } = 5;
    /// <summary>속도 분산이다.</summary>
    public float Noise { get; init; } = .5f;
}

/// <summary>모든 연기 효과가 같은 월드에서 재사용하는 원본 005c7aa8의 공유 색 객체다.</summary>
/// <remarks>2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed class SmokeLifetimeState
{
    /// <summary>첫 생성 뒤 재사용하는 비영 토큰이다.</summary>
    public uint Palette { get; set; }
}

/// <summary>실제 소멸의 입자 버퍼 반납과 객체 반납을 구별한다.</summary>
public enum SmokeRelease
{
    /// <summary>200입자 배열 반납이다.</summary>
    Particles,
    /// <summary>scalar deleting destructor의 객체 반납이다.</summary>
    Object,
}

/// <summary>실제 입자 배열/공유 색 확보 경계다.</summary>
/// <remarks>2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed class SmokeLifetimeHooks
{
    /// <summary>200×24 입자 또는 8바이트 색 객체의 실제 확보 요청이다.</summary>
    public Func<uint, bool>? Reserve { get; set; }
    /// <summary>실제 공유 색 객체 확보가 끝난 비영 토큰이다.</summary>
    public Func<uint>? CreatePalette { get; set; }
    /// <summary>원문 77..88의 12 DWORD를 실제 색 배열에 만든다.</summary>
    public Action<uint>? BuildPalette { get; set; }
}

/// <summary>실제 프레임/출력 소비 장치와 같은 Host의 자기 삭제다.</summary>
/// <remarks>2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed record SmokeFrameHooks
{
    /// <summary>이전/새 영역의 원문 dirty 통지다.</summary>
    public Action<FieryTailDirtyRect>? Invalidate { get; init; }
    /// <summary>같은 y에서 x..x+1인 실제 2픽셀 선 요청이다.</summary>
    public Action<FieryTailLine>? Line { get; init; }
    /// <summary>살아 있는 입자가 없으면 같은 프로세스를 flags0으로 없앤다.</summary>
    public Action<uint>? Kill { get; init; }
}

/// <summary>연기 공통 정수화·좌표 읽기와 팔레트 표다.</summary>
public static class RawSmokeMath
{
    /// <summary>정상 좌표의 원본 __ftol 하위 DWORD를 보존하고 비유한/64비트 넘침은 0이다.</summary>
    /// <param name="value">정수화할 값이다.</param>
    public static int Integer(double value)
    {
        if (!double.IsFinite(value) || value >= 9223372036854775808.0 || value < -9223372036854775808.0) return 0;
        return unchecked((int)(uint)(ulong)(long)value);
    }
    /// <summary>원본 비정렬 float 좌표를 little endian으로 읽는다.</summary>
    /// <param name="raw">부모 슬롯 바이트다.</param>
    /// <param name="at">읽을 위치다.</param>
    public static float Coordinate(ReadOnlySpan<byte> raw, int at) => BitConverter.Int32BitsToSingle(System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(raw.Slice(at, 4)));
    /// <summary>signed 덧셈을 원본 32비트 감김으로 처리한다.</summary>
    /// <param name="value">원래 값이다.</param>
    /// <param name="add">더할 값이다.</param>
    public static int Add(int value, int add) => unchecked(value + add);
    /// <summary>원본 00487cd0(77,88)의 연속 팔레트 번호 12개다. RGB 근사 색을 만들지 않는다.</summary>
    public static uint[] BuildPalette()
    {
        var colors = new uint[12];
        // 양끝 포함 오름차순이다.
        for (int index = 0; index < colors.Length; index++) colors[index] = 77u + (uint)index;
        return colors;
    }
}

/// <summary>실제 공통 등록 생성/200입자·공유 색 초기화와 반납을 소유한다(004a8140·004a86e0).</summary>
/// <remarks>사용법은 <see cref="SmokeVisualSystem"/>이 생성 때 Initialize/InitializeCooling, 소멸 때 Destroy를 부른다. 2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed class RawSmokeLifetime
{
    /// <summary>원본 005410c4의 연기 TYPE이다.</summary>
    private const uint SmokeType = 21;
    /// <summary>입자 용량이다.</summary>
    private const int ParticleCapacity = 200;
    /// <summary>입자 하나의 원본 바이트 수다.</summary>
    private const uint ParticleBytes = 24;
    /// <summary>공통 표시 목록이다.</summary>
    private readonly RawRenderRegistry _registry;
    /// <summary>같은 월드의 공유 색 객체다.</summary>
    private readonly SmokeLifetimeState _state;
    /// <summary>실제 입자/공유 색 확보 경계다.</summary>
    private readonly SmokeLifetimeHooks _hooks;

    /// <summary>다른 판본/월드나 확보 경계 누락은 등록 전에 거부한다.</summary>
    public RawSmokeLifetime(RawSidPool pool, RawRenderRegistry registry, SmokeLifetimeState state, SmokeLifetimeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(registry); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || !ReferenceEquals(pool, registry.Pool) || hooks.Reserve is null) throw new ArgumentException("냉각 연기 실제 월드/확보 경계 오류");
        _registry = registry; _state = state; _hooks = hooks;
    }
    /// <summary>004a8140: 공통 등록/부착 뒤 입력 값·200입자·공유 표를 초기화한다. 생성자가 쓰지 않는 Delta/ScaledDelta는 보존한다.</summary>
    public void Initialize(SmokeFields fields, uint token, SmokeRequest request)
    {
        ArgumentNullException.ThrowIfNull(fields); ArgumentNullException.ThrowIfNull(request);
        _registry.Construct(fields.Registration, token, request.Parent, SmokeType); fields.Capacity = fields.Total = 0; fields.HasStorage = false; fields.Particles = []; fields.LastTime = fields.Elapsed = 0; fields.First = false;
        fields.MaximumLife = request.MaximumLife; fields.Noise = request.Noise; fields.Spread = request.Spread; fields.HotspotY = request.HotspotY; fields.Velocity = request.Velocity; fields.HotspotX = request.HotspotX; fields.Period = request.Period;
        fields.Registration.ZOrder = RawSmokeMath.Add(fields.Registration.ZOrder, -1);
        if (!_hooks.Reserve!(ParticleCapacity * ParticleBytes)) throw new OutOfMemoryException("냉각 연기 입자 확보 실패");
        fields.Particles = new FieryTailParticle[ParticleCapacity]; fields.Capacity = ParticleCapacity; fields.HasStorage = true; fields.Due = 0; fields.WindX = request.WindX; fields.WindY = request.WindY; fields.Remaining = 8;
        if (_state.Palette == 0)
        {
            if (_hooks.CreatePalette is null || _hooks.BuildPalette is null) throw new InvalidOperationException("냉각 연기 첫 공유 색 표 미연결");
            if (!_hooks.Reserve!(8)) throw new OutOfMemoryException("냉각 연기 공유 색 확보 실패");
            _state.Palette = _hooks.CreatePalette(); if (_state.Palette == 0) throw new OutOfMemoryException("냉각 연기 공유 색 확보 실패"); _hooks.BuildPalette(_state.Palette);
        }
    }
    /// <summary>004a86e0: 같은 기본 생성을 끝낸 뒤 남은 횟수 10·간격 3을 덮어쓴다.</summary>
    public void InitializeCooling(SmokeFields fields, uint token, int parent, int hotspotX, int hotspotY)
    {
        Initialize(fields, token, new SmokeRequest { Parent = parent, HotspotX = hotspotX, HotspotY = hotspotY }); fields.Remaining = 10; fields.Period = 3;
    }
    /// <summary>입자→공통 등록/base→flags1 객체 순서로 반납하며 공유 색은 남긴다. 숫자 카운터는 다시 쓰지 않는다.</summary>
    public void Destroy(SmokeFields fields, uint flags, Action<SmokeRelease> release)
    {
        ArgumentNullException.ThrowIfNull(fields); ArgumentNullException.ThrowIfNull(release);
        if (fields.HasStorage) { release(SmokeRelease.Particles); fields.Particles = []; fields.HasStorage = false; }
        _registry.Destroy(fields.Registration); if ((flags & 1) != 0) release(SmokeRelease.Object);
    }
}

/// <summary>004a8240/004a82b0/004a85a0의 실제 단일 프레임·방출·출력을 처리한다.</summary>
/// <remarks>사용법은 프레임마다 새로 만들어 Step/Draw를 부른다. 2026-12-24 DN 2.423에서 추가했다.</remarks>
public sealed class RawSmokeFrame
{
    /// <summary>현재 부모 raw 좌표 저장소다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>다른 게임 로직과 공유하는 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>현재 시각/픽셀 배율/카메라다.</summary>
    private readonly FieryTailFrameState _state;
    /// <summary>공유 12색과 실제 읽을 수 있는 인접 메모리다.</summary>
    private readonly FieryTailFramePalette _palette;
    /// <summary>dirty/선 출력과 자기 삭제 경계다.</summary>
    private readonly SmokeFrameHooks _hooks;

    /// <summary>출력/삭제가 실제 같은 세계에 연결되었는지 확인한다.</summary>
    public RawSmokeFrame(RawSidPool pool, GameRandom random, FieryTailFrameState state, FieryTailFramePalette palette, SmokeFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(palette); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || hooks.Invalidate is null || hooks.Line is null || hooks.Kill is null) throw new ArgumentException("냉각 연기 판본/실제 출력·삭제 미연결");
        _pool = pool; _random = random; _state = state; _palette = palette; _hooks = hooks;
    }
    /// <summary>손상된 숫자/소유 배열은 변경 전에 거부한다.</summary>
    private static void Validate(SmokeFields fields)
    {
        if (fields.Capacity < 0 || fields.Total < 0 || fields.Total > fields.Capacity || fields.Capacity != fields.Particles.Length) throw new ArgumentOutOfRangeException(nameof(fields), "냉각 연기 현재 입자 용량/꼬리 오류");
    }
    /// <summary>용량 꼬리를 먼저 쓰고 가득 차면 사용한 범위의 수명 0 이하 슬롯만 재사용한다(NaN·양수는 유지). 없으면 -1이다.</summary>
    private static int Append(SmokeFields fields)
    {
        if (fields.Total < fields.Capacity) return fields.Total++;
        // 사용한 범위에서 첫 죽은 슬롯을 찾는다.
        for (int index = 0; index < fields.Total; index++) if (fields.Particles[index].Life <= 0) return index;
        return -1;
    }
    /// <summary>원본 00455930의 실제 상위 16비트 난수와 넓은 중간값이다.</summary>
    private double Random(float low, float high) => _random.Next(65536) * (1.0 / 65536.0) * Math.Abs((double)high - low) + low;
    /// <summary>실패한 Append는 난수/기존 입자를 바꾸지 않는다. 마지막 Spare DWORD도 유지한다.</summary>
    public void Emit(SmokeFields fields, float x, float y, float life)
    {
        ArgumentNullException.ThrowIfNull(fields); if (!fields.HasStorage) return; Validate(fields);
        int at = Append(fields); if (at < 0) return;
        ref FieryTailParticle particle = ref fields.Particles[at];
        particle.VelocityX = (float)(Random(-fields.Noise, fields.Noise) + fields.Velocity); particle.VelocityY = (float)(Random(-fields.Noise, fields.Noise) + fields.Velocity); particle.X = x; particle.Y = y; particle.Life = life;
    }
    /// <summary>같은 공통 dirty helper의 1픽셀 여유와 카메라를 적용한다.</summary>
    private void Invalidate(float left, float top, float right, float bottom) => _hooks.Invalidate!(new(RawSmokeMath.Integer(((double)left - 1) - _state.CameraX), RawSmokeMath.Integer(((double)top - 1) - _state.CameraY),
        RawSmokeMath.Integer(((double)right + 1) - _state.CameraX), RawSmokeMath.Integer(((double)bottom + 1) - _state.CameraY)));
    /// <summary>최초 시각/영역 또는 전체 경과 한 번의 생성/분열·이동·dirty/종료를 처리한다. 별도 시간 조각 반복을 추가하지 않는다.</summary>
    public void Step(SmokeFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields); if (!fields.HasStorage) return; Validate(fields);
        if (fields.Registration.Parent < 0 || fields.Registration.Parent >= _pool.Capacity) throw new ArgumentOutOfRangeException(nameof(fields), "냉각 연기 현재 부모 SID 오류");
        ReadOnlySpan<byte> raw = _pool.Slot(fields.Registration.Parent);
        float parentX = (float)(RawSmokeMath.Coordinate(raw, 14) * (double)_state.PixelScaleX), parentY = (float)(RawSmokeMath.Coordinate(raw, 18) * (double)_state.PixelScaleY);
        if (!fields.First)
        {
            fields.LastTime = _state.Now; fields.Elapsed = 0; fields.Registration.Left = fields.Registration.Right = parentX; fields.Registration.Top = fields.Registration.Bottom = parentY; fields.First = true; return;
        }
        double difference = (_state.Now - fields.LastTime) * 10.0; fields.Delta = (float)difference; fields.ScaledDelta = (float)(difference * _state.Rate); fields.LastTime = _state.Now; fields.Elapsed += fields.Delta;
        if (fields.Remaining > 0 || (fields.Remaining == -1 && fields.Due <= fields.Elapsed))
        {
            float spread = (float)(fields.Spread * .5); float y = (float)(Random(-spread, spread) + fields.HotspotY + parentY); float x = (float)(Random(-spread, spread) + fields.HotspotX + parentX); Emit(fields, x, y, fields.MaximumLife);
            double elapsed = fields.Elapsed; double noise = Random(0, (float)(fields.Period * .25)); fields.Due = (float)(fields.Period * .75 + noise + elapsed); if (fields.Remaining != -1) fields.Remaining = RawSmokeMath.Add(fields.Remaining, -1);
        }
        bool active = false; float left = parentX, top = parentY, right = parentX, bottom = parentY;
        // 분열로 Total이 늘 수 있고 새 꼬리 입자도 같은 프레임에서 순서대로 처리한다.
        for (int index = 0; index < fields.Total; index++)
        {
            if (!(fields.Particles[index].Life > 0)) continue;
            fields.Particles[index].Life = (float)(fields.Particles[index].Life - (double)fields.Delta);
            if (fields.Particles[index].Life > 2 && Random(0, 3) < fields.Delta) { Emit(fields, fields.Particles[index].X, fields.Particles[index].Y, fields.Particles[index].Life); fields.Particles[index].Life = (float)(fields.Particles[index].Life * .8); }
            ref FieryTailParticle particle = ref fields.Particles[index];
            particle.X = (float)(((double)particle.VelocityX + fields.WindX) * fields.ScaledDelta + particle.X); particle.Y = (float)(((double)particle.VelocityY + fields.WindY) * fields.ScaledDelta + particle.Y);
            int x = RawSmokeMath.Integer(particle.X), y = RawSmokeMath.Integer(particle.Y);
            float lowX = RawSmokeMath.Add(x, -1), lowY = RawSmokeMath.Add(y, -1), highX = RawSmokeMath.Add(x, 1), highY = RawSmokeMath.Add(y, 1);
            if (active) { left = Math.Min(left, lowX); top = Math.Min(top, lowY); right = Math.Max(right, highX); bottom = Math.Max(bottom, highY); }
            else { left = lowX; top = lowY; right = highX; bottom = highY; }
            active = true;
        }
        if (!active) { _hooks.Kill!(0); return; }
        RenderProcessFields rectangle = fields.Registration; Invalidate(rectangle.Left, rectangle.Top, rectangle.Right, rectangle.Bottom); Invalidate(left, top, right, bottom);
        rectangle.Left = left; rectangle.Top = top; rectangle.Right = right; rectangle.Bottom = bottom;
    }
    /// <summary>색수 다음 DWORD도 실제 공급된 범위 안에서만 읽는다.</summary>
    private uint Color(float life, float maximum)
    {
        if (!float.IsFinite(maximum) || maximum <= 0 || _palette.Count < 0) throw new ArgumentException("냉각 연기 색 표 분모/개수 오류");
        float reciprocal = (float)(1.0 / maximum); int index = Math.Max(0, RawSmokeMath.Integer((double)(float)_palette.Count * Math.Min(life, maximum) * reciprocal));
        if (index >= _palette.Readable.Length) throw new ArgumentOutOfRangeException(nameof(life), "냉각 연기 색 표 인접 DWORD 미공급"); return _palette.Readable.Span[index];
    }
    /// <summary>좌표를 먼저 정수화한 뒤 카메라를 빼고 원문 색의 2픽셀 선을 제출한다.</summary>
    public void Draw(SmokeFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields); if (!fields.HasStorage) return; Validate(fields);
        // 사용한 꼬리 범위의 양수 수명만 제출한다.
        for (int index = 0; index < fields.Total; index++)
        {
            FieryTailParticle particle = fields.Particles[index]; if (!(particle.Life > 0)) continue;
            float x = (float)(RawSmokeMath.Integer(particle.X) - (double)_state.CameraX); int y = RawSmokeMath.Integer(RawSmokeMath.Integer(particle.Y) - (double)_state.CameraY); uint color = Color(particle.Life, fields.MaximumLife);
            _hooks.Line!(new(RawSmokeMath.Integer(x), y, RawSmokeMath.Integer((double)x + 1), y, color));
        }
    }
}
