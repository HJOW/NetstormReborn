using System.Buffers.Binary;

// 불꽃과 Streak의 원문 입자 프레임·영역 무효화·선 요청을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>cpppj/src/o/RawFieryTailFrame.cpp의 원문 색 개수와 실제 읽을 수 있는 색 DWORD 메모리다.</summary>
public sealed class FieryTailFramePalette
{
    /// <summary>진단 분기가 갱신할 수 있는 실제 색 개수다.</summary>
    public int Count { get; set; }
    /// <summary>색 개수 뒤 인접 DWORD까지 실제로 제공된 저장소다.</summary>
    public ReadOnlyMemory<uint> Readable { get; set; }
}

/// <summary>입자와 부모 화면 끝점 사이에 보내는 원문 선 요청이다.</summary>
/// <param name="X1">입자 화면 가로 좌표다.</param>
/// <param name="Y1">입자 화면 세로 좌표다.</param>
/// <param name="X2">부모 화면 가로 끝점이다.</param>
/// <param name="Y2">부모 화면 세로 끝점이다.</param>
/// <param name="Color">현재 원본 색 DWORD다.</param>
public readonly record struct FieryTailLine(int X1, int Y1, int X2, int Y2, uint Color);

/// <summary>현재 표시 영역과 선을 실제 소비자에게 제출한다.</summary>
public sealed record FieryTailFrameHooks
{
    /// <summary>이전 영역과 새 영역을 순서대로 무효화한다.</summary>
    public Action<FieryTailDirtyRect>? Invalidate { get; init; }
    /// <summary>현재 화면 끝점과 색으로 선을 그린다.</summary>
    public Action<FieryTailLine>? Line { get; init; }
}

/// <summary>PATCH 004580f0/004583a0의 현재 입자 진행과 출력 본체다.</summary>
public sealed class RawFieryTailFrame
{
    /// <summary>원문 최대 한 번의 게임 시간 조각이다.</summary>
    private const double MaximumStep = .5 * .1;
    /// <summary>입자 시간의 원문 배율이다.</summary>
    private const double DeltaScale = 10;
    /// <summary>dirty 영역의 입자 여백이다.</summary>
    private const double Margin = 10;
    /// <summary>상위16비트 난수의 넓은 변환 단위다.</summary>
    private const double RandomUnit = 1.0 / 65536.0;
    /// <summary>현재 부모 raw를 읽는 같은 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>다른 게임 로직과 같은 원문 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>같은 현재 시간·배율·카메라다.</summary>
    private readonly FieryTailFrameState _state;
    /// <summary>실제 색 개수와 물리 메모리다.</summary>
    private readonly FieryTailFramePalette _palette;
    /// <summary>실제 dirty/선 출력 함수 사본이다.</summary>
    private readonly FieryTailFrameHooks _hooks;
    /// <summary>PATCH 판본과 필수 출력 장치를 첫 효과 전에 확인한다.</summary>
    public RawFieryTailFrame(RawSidPool pool, GameRandom random, FieryTailFrameState state, FieryTailFramePalette palette, FieryTailFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(palette); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || hooks.Invalidate is null || hooks.Line is null) throw new ArgumentException("Fiery Tail 판본/출력 경계 미연결");
        _pool = pool; _random = random; _state = state; _palette = palette; _hooks = hooks with { };
    }
    /// <summary>정상 유한 입력을 원문 CRT처럼 0 방향으로 정수화한다.</summary>
    private static int Ftol(double value) => !double.IsFinite(value) || value < -2147483648d || value >= 2147483648d ? throw new ArgumentOutOfRangeException(nameof(value)) : (int)value;
    /// <summary>손상된 사용 수는 상태를 바꾸기 전에 거부한다.</summary>
    private static void Validate(FieryTailFrameFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields); if (fields.Total < 0 || fields.Total > fields.Particles.Length) throw new ArgumentException("Fiery Tail 현재 입자 수 오류");
    }
    /// <summary>우선 사용 꼬리를 늘리고 가득 차면 죽은 첫 슬롯을 찾는다.</summary>
    private static int Append(FieryTailFrameFields fields)
    {
        if (fields.Total < fields.Particles.Length) return fields.Total++;
        // NaN과 양수 수명은 재사용하지 않는다.
        for (int index = 0; index < fields.Particles.Length; index++) if (fields.Particles[index].Life <= 0) return index;
        return -1;
    }
    /// <summary>빈 슬롯이 없어도 Y→X 순서로 두 난수를 소비한다.</summary>
    private void Emit(FieryTailFrameFields fields, float x, float y, bool initial)
    {
        double noiseY = _random.Next(65536) * RandomUnit * 6 - 3, noiseX = _random.Next(65536) * RandomUnit * 6 - 3, offset = initial ? 0 : fields.Offset;
        int index = Append(fields); if (index < 0) return; ref FieryTailParticle particle = ref fields.Particles[index];
        particle.X = (float)((noiseX + offset) + x); particle.Y = (float)((noiseY + offset) + y); particle.Life = fields.MaximumLife;
    }
    /// <summary>원문 float 저장과 최대 조각 뒤 현재 시각·누적값을 갱신한다.</summary>
    private bool Clock(FieryTailFrameFields fields)
    {
        double difference = _state.Now - fields.LastTime; fields.Delta = (float)difference; bool finished = !(difference > MaximumStep);
        if (!finished) { fields.Delta = (float)MaximumStep; fields.LastTime += MaximumStep; } else fields.LastTime = _state.Now;
        double wide = (double)fields.Delta * DeltaScale; fields.Delta = (float)wide; fields.ScaledDelta = (float)(wide * _state.Rate); fields.Elapsed += fields.Delta; return finished;
    }
    /// <summary>배타적 오른쪽·아래쪽과 원문 ordered 비교로 점을 영역에 포함한다.</summary>
    private static void Include(float x, float y, ref float left, ref float top, ref float right, ref float bottom)
    {
        left = left < x ? left : x; top = top < y ? top : y; float nextRight = (float)((double)x + 1), nextBottom = (float)((double)y + 1);
        right = nextRight < right ? right : nextRight; if (bottom <= nextBottom) bottom = nextBottom;
    }
    /// <summary>현재 카메라와 1픽셀 여유를 반영해 실제 dirty 장치에 전달한다.</summary>
    private void Invalidate(float left, float top, float right, float bottom) => _hooks.Invalidate!(new(Ftol(((double)left - 1) - _state.CameraX), Ftol(((double)top - 1) - _state.CameraY), Ftol(((double)right + 1) - _state.CameraX), Ftol(((double)bottom + 1) - _state.CameraY)));
    /// <summary>첫 10입자 또는 현재 시간 조각별 2입자·수명·dirty를 원문 순서로 실행한다.</summary>
    public void Step(FieryTailFrameFields fields)
    {
        Validate(fields); int parent = fields.Registration.Parent; if (parent < 0 || parent > 65535) throw new ArgumentOutOfRangeException(nameof(fields));
        ReadOnlySpan<byte> raw = _pool.Slot(parent); if (raw[6] == 0 && raw[7] == 0) throw new InvalidOperationException("Fiery Tail 부모 head 원본 assert");
        float x = (float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[14..]) * _state.PixelScaleX), y = (float)((double)BinaryPrimitives.ReadSingleLittleEndian(raw[18..]) * _state.PixelScaleY);
        if (!float.IsFinite(x) || !float.IsFinite(y) || !double.IsFinite(_state.Now) || !double.IsFinite(fields.LastTime)) throw new ArgumentException("Fiery Tail 현재 좌표/시각 오류");
        RenderProcessFields rect = fields.Registration;
        if (!fields.First)
        {
            fields.LastTime = _state.Now; fields.Elapsed = 0; rect.Left = rect.Right = x; rect.Top = rect.Bottom = y; fields.PreviousX = x; fields.PreviousY = y; fields.First = true;
            // 슬롯이 모자라도 실제 최초 방출 횟수만큼 난수를 소비한다.
            for (int index = 0; index < 10; index++) Emit(fields, x, y, true);
            return;
        }
        float left = x, top = y, right = x, bottom = y; bool finished;
        // 시간 조각 사이에도 현재 영역은 누적한다.
        do
        {
            finished = Clock(fields);
            // 각 시간 조각의 최초 두 입자를 먼저 생성한다.
            for (int index = 0; index < 2; index++) Emit(fields, x, y, false);
            // 사용 수가 아닌 용량 전체를 보고 이번 조각에 죽은 입자도 영역에 포함한다.
            for (int index = 0; index < fields.Particles.Length; index++)
            {
                ref FieryTailParticle particle = ref fields.Particles[index]; if (!(particle.Life > 0)) continue; particle.Life = (float)((double)particle.Life - fields.Delta);
                Include((float)((double)particle.X - Margin), (float)((double)particle.Y - Margin), ref left, ref top, ref right, ref bottom);
                Include((float)((double)particle.X + Margin), (float)((double)particle.Y + Margin), ref left, ref top, ref right, ref bottom);
            }
            Invalidate(rect.Left, rect.Top, rect.Right, rect.Bottom); Invalidate(left, top, right, bottom);
            rect.Left = left; rect.Top = top; rect.Right = right; rect.Bottom = bottom; fields.PreviousX = x; fields.PreviousY = y;
        } while (!finished);
    }
    /// <summary>현재 색 개수와 단정도 역수 저장 뒤 실제 읽을 수 있는 색만 반환한다.</summary>
    private uint Color(float life, float maximum)
    {
        if (!float.IsFinite(maximum) || maximum <= 0 || _palette.Count < 0) throw new ArgumentException("Fiery Tail 색 표 분모/개수 오류");
        float reciprocal = (float)(1d / maximum); int index = Math.Max(0, Ftol((double)(float)_palette.Count * Math.Min(life, maximum) * reciprocal));
        return index < _palette.Readable.Length ? _palette.Readable.Span[index] : throw new ArgumentOutOfRangeException(nameof(life), "Fiery Tail 색 표 인접 DWORD 미공급");
    }
    /// <summary>사용 수까지 양수 수명만 선택해 실제 선 요청을 전달한다.</summary>
    public void Draw(FieryTailFrameFields fields, int endpointX, int endpointY)
    {
        Validate(fields); endpointX = unchecked(endpointX + fields.Offset); endpointY = unchecked(endpointY + fields.Offset);
        if (_state.Diagnostic == 2) { _palette.Count = 0x17655; fields.MaximumLife = 0x315a; }
        // 살아 있는 각 입자의 색과 화면 좌표를 현재 값으로 읽는다.
        for (int index = 0; index < fields.Total; index++)
        {
            FieryTailParticle particle = fields.Particles[index]; if (!(particle.Life > 0)) continue; uint color = Color(particle.Life, fields.MaximumLife);
            _hooks.Line!(new(Ftol((double)particle.X - _state.CameraX), Ftol((double)particle.Y - _state.CameraY), endpointX, endpointY, color));
        }
    }
}
