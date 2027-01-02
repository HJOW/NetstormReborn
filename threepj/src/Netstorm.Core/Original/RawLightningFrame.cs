using System.Buffers.Binary;

// cpppj/src/o/RawLightningFrame.cpp의 시간 조각·전체 용량 수명·굵기 선 출력 순서를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>같은 Kernel 게임 시각과 현재 화면 배율·카메라를 빌리는 빔 전역이다.</summary>
public sealed class LightningFrameState
{
    /// <summary>실제 현재 게임 시각이다.</summary>
    public double Now { get; set; }
    /// <summary>현재 입자 표시 속도 배율이다.</summary>
    public float Rate { get; set; } = 1;
    /// <summary>raw 타일 X의 픽셀 변환 배율이다.</summary>
    public float PixelScaleX { get; set; } = 16;
    /// <summary>raw 타일 Y의 픽셀 변환 배율이다.</summary>
    public float PixelScaleY { get; set; } = 11;
    /// <summary>현재 픽셀 카메라 X다.</summary>
    public float CameraX { get; set; }
    /// <summary>현재 픽셀 카메라 Y다.</summary>
    public float CameraY { get; set; }
}
/// <summary>빔 객체의 단일 의미 상태이며 등록·경로·전체 입자를 함께 소유한다.</summary>
public sealed class LightningFrameFields
{
    /// <summary>같은 Host/Form과 이전 표시 영역이다.</summary>
    public RenderProcessFields Registration { get; } = new();
    /// <summary>실제 용량 전체와 사용 꼬리다.</summary>
    public LightningParticles Particles { get; } = new();
    /// <summary>직전 시간 조각의 게임 시각이다.</summary>
    public double LastTime { get; set; }
    /// <summary>10배 시간의 넓은 누적값이다.</summary>
    public double Elapsed { get; set; }
    /// <summary>현재 시간 조각을 10배 한 float 저장값이다.</summary>
    public float Delta { get; set; }
    /// <summary>현재 시간 조각과 표시 속도의 곱이다.</summary>
    public float ScaledDelta { get; set; }
    /// <summary>최초 Seed/선택 음향 실행 완료 여부다.</summary>
    public bool First { get; set; }
    /// <summary>월드가 소유하는 공유 색 객체 토큰이다.</summary>
    public uint Palette { get; set; }
    /// <summary>용량 전체에서 처음 살아 있는 입자 번호다.</summary>
    public int FirstLive { get; set; }
    /// <summary>같은 객체가 소유한 64BYTE 경로 이미지다.</summary>
    public LightningPathFields Path { get; } = new();
    /// <summary>원본 비영 경로 포인터이며 반납 뒤 필드 값은 보존한다.</summary>
    public bool PathAllocated { get; set; }
    /// <summary>생성 시 거리×원문 float0.025의 흔들림 범위다.</summary>
    public float Jitter { get; set; }
    /// <summary>최초에 한 번 재생하는 파일명이며 null은 무음이다.</summary>
    public string? Sound { get; set; }
}
/// <summary>실제 8비트 선 출력과 dirty·파일명 위치 음향·Host 삭제의 외부 경계다.</summary>
public sealed class LightningFrameHooks
{
    /// <summary>이전 영역·새 영역 순서로 실제 renderer에 전달한다.</summary>
    public Action<int, int, int, int>? Invalidate { get; set; }
    /// <summary>이전 점→현재 점, 중심선→보조선의 실제 색 번호를 전달한다.</summary>
    public Action<int, int, int, int, uint>? Line { get; set; }
    /// <summary>raw 부모 위치와 파일명이며 사전 등록 SoundHandle과 구별한다.</summary>
    public Action<float, float, string>? Sound { get; set; }
    /// <summary>원본 41bf10(this,0)의 실제 Host 삭제다.</summary>
    public Action? RemoveForm { get; set; }
    /// <summary>현재 함수 사본을 보관하며 캡처한 외부 owner의 수명은 빌린다.</summary>
    internal LightningFrameHooks Copy() => new() { Invalidate = Invalidate, Line = Line, Sound = Sound, RemoveForm = RemoveForm };
}
/// <summary>원본00472310/004724f0의 빔 수명·표시 본체다. 피해는 별도 시전 로직이다.</summary>
public sealed class RawLightningFrame
{
    /// <summary>원본 타이머의 한 번 처리하는 최대 게임 시간 조각이다.</summary>
    private const double MaximumStep = .5 * .1;
    /// <summary>원본 시간 배율이다.</summary>
    private const double DeltaScale = 10;
    /// <summary>상위16비트 난수의 넓은 변환 단위다.</summary>
    private const double RandomUnit = 1.0 / 65536.0;
    /// <summary>Draw가 공유 팔레트 대신 직접 전달하는 중심선 색이다.</summary>
    private const uint MainColor = 195;
    /// <summary>굵기 보조선의 원본 색 번호다.</summary>
    private const uint SideColor = 85;
    /// <summary>현재 부모 raw 좌표의 동일한 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>경로와 다른 게임 계산에 공유하는 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>같은 입자·경로를 갱신하는 본체다.</summary>
    private readonly RawLightningPath _path;
    /// <summary>같은 게임 시각/배율/카메라 전역이다.</summary>
    private readonly LightningFrameState _state;
    /// <summary>필수 장치의 현재 함수 사본이다.</summary>
    private readonly LightningFrameHooks _hooks;
    /// <summary>같은10.78 풀과 필수 출력·음향·삭제 장치를 보관한다.</summary>
    public RawLightningFrame(RawSidPool pool, GameRandom random, RawLightningPath path, LightningFrameState state, LightningFrameHooks hooks)
    {
        if (pool.Edition != OriginalEdition.Patch1078 || hooks.Invalidate is null || hooks.Line is null || hooks.Sound is null || hooks.RemoveForm is null) throw new ArgumentException("빔 원본/출력 경계 미연결");
        _pool = pool; _random = random; _path = path; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>실제 CRT의 유한 signed32 범위만 0방향으로 절삭한다.</summary>
    private static int Ftol(double value)
    {
        if (!double.IsFinite(value) || value < -2147483648.0 || value >= 2147483648.0) throw new ArgumentOutOfRangeException(nameof(value), "빔 표시 정수화 범위 오류"); return (int)value;
    }
    /// <summary>손상된 꼬리/첫 생존 위치를 출력이나 쓰기 전에 거부한다.</summary>
    private static void Validate(LightningFrameFields fields)
    {
        if (fields.Particles.Total < 0 || fields.Particles.Total > fields.Particles.Values.Length || fields.FirstLive < 0 || fields.FirstLive > fields.Particles.Values.Length) throw new ArgumentException("빔 입자 저장소/꼬리 오류");
    }
    /// <summary>넓은 시간 비교 뒤 float delta를 저장하고 10배 누적을 수행한다.</summary>
    private bool Clock(LightningFrameFields fields)
    {
        double difference = _state.Now - fields.LastTime; fields.Delta = (float)difference; bool finished = !(difference > MaximumStep);
        if (!finished) { fields.Delta = (float)MaximumStep; fields.LastTime += MaximumStep; } else fields.LastTime = _state.Now;
        double wide = (double)fields.Delta * DeltaScale; fields.Delta = (float)wide; fields.ScaledDelta = (float)(wide * _state.Rate); fields.Elapsed += fields.Delta; return finished;
    }
    /// <summary>원본 넓은 간격 연산이며 float 중간 저장을 추가하지 않는다.</summary>
    private double Random(float low, float high) => _random.Next(65536) * RandomUnit * Math.Abs((double)high - low) + low;
    /// <summary>004239f0의 ordered 비교와 오른쪽·아래쪽 1픽셀을 적용한다.</summary>
    private static void Include(float x, float y, ref float left, ref float top, ref float right, ref float bottom)
    {
        left = left < x ? left : x; top = top < y ? top : y;
        float nextRight = (float)((double)x + 1), nextBottom = (float)((double)y + 1); right = nextRight < right ? right : nextRight; if (bottom <= nextBottom) bottom = nextBottom;
    }
    /// <summary>최초 Seed/음향 또는 후속 시간 조각·전체 용량 수명·흔들림·dirty/소진을 수행한다.</summary>
    public void Step(LightningFrameFields fields)
    {
        Validate(fields); if ((uint)fields.Registration.Parent > 65535) throw new ArgumentOutOfRangeException(nameof(fields), "빔 부모 SID 범위 오류");
        ReadOnlySpan<byte> raw = _pool.Slot(fields.Registration.Parent); if (raw[6] == 0 && raw[7] == 0) throw new InvalidOperationException("빔 부모 head 원본 assert");
        float rawX = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), rawY = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]);
        float x = (float)((double)rawX * _state.PixelScaleX), y = (float)((double)rawY * _state.PixelScaleY);
        if (!float.IsFinite(x) || !float.IsFinite(y) || !double.IsFinite(_state.Now) || !double.IsFinite(fields.LastTime) || !float.IsFinite(fields.Jitter)) throw new ArgumentException("빔 좌표/시각/흔들림 오류");
        RenderProcessFields rect = fields.Registration;
        if (!fields.First)
        {
            fields.LastTime = _state.Now; fields.Elapsed = 0; rect.Left = rect.Right = x; rect.Top = rect.Bottom = y; fields.First = true; _path.Seed(fields.Path, fields.Particles);
            if (fields.Sound is not null) _hooks.Sound!(rawX, rawY, fields.Sound); return;
        }
        float left = x, top = y, right = x, bottom = y; bool finished;
        // 영역은 모든 조각에 누적하며 후퇴/0시간도 원문처럼 한 번 처리한다.
        do
        {
            finished = Clock(fields); _path.Step(fields.Path, fields.Particles, (float)fields.Elapsed, fields.Delta); fields.FirstLive = fields.Particles.Values.Length;
            // 실제 사용 꼬리 대신 용량 전체의 죽은/미사용 입자 수명도 줄인다.
            for (int index = 0; index < fields.Particles.Values.Length; index++)
            {
                ref LightningParticle particle = ref fields.Particles.Values[index]; double remaining = (double)particle.Life - fields.Delta; particle.Life = (float)remaining; if (!(remaining > 0)) continue;
                particle.X = (float)(((Random(-fields.Jitter, fields.Jitter) * particle.JitterWeight) * fields.ScaledDelta) + particle.X);
                particle.Y = (float)(((Random(-fields.Jitter, fields.Jitter) * particle.JitterWeight) * fields.ScaledDelta) + particle.Y);
                Include(particle.X, particle.Y, ref left, ref top, ref right, ref bottom); fields.FirstLive = Math.Min(fields.FirstLive, index);
            }
            if (fields.FirstLive >= fields.Particles.Values.Length) { _hooks.RemoveForm!(); return; }
            Invalidate(rect.Left, rect.Top, rect.Right, rect.Bottom); Invalidate(left, top, right, bottom); rect.Left = left; rect.Top = top; rect.Right = right; rect.Bottom = bottom;
        } while (!finished);
    }
    /// <summary>00487ba0의 현재 카메라·1픽셀 여유를 중간 float 저장 없이 정수화한다.</summary>
    private void Invalidate(float left, float top, float right, float bottom) => _hooks.Invalidate!(Ftol(((double)left - 1) - _state.CameraX), Ftol(((double)top - 1) - _state.CameraY), Ftol(((double)right + 1) - _state.CameraX), Ftol(((double)bottom + 1) - _state.CameraY));
    /// <summary>첫 생존점 다음부터 꼬리까지 원문 중심선·굵기 보조선을 순서대로 요청한다.</summary>
    public void Draw(LightningFrameFields fields)
    {
        Validate(fields); if (fields.FirstLive >= fields.Particles.Values.Length) return;
        // 이전 점의 생존 여부는 검사하지 않으며 실제 연결 토큰을 읽는다.
        for (int index = fields.FirstLive + 1; index < fields.Particles.Total; index++)
        {
            LightningParticle particle = fields.Particles.Values[index]; if (!(particle.Life > 0)) continue;
            if (particle.Previous == 0 || particle.Previous > fields.Particles.Values.Length) throw new ArgumentOutOfRangeException(nameof(fields), "빔 이전 점 토큰 오류");
            LightningParticle previous = fields.Particles.Values[particle.Previous - 1];
            float x = (float)((double)particle.X - _state.CameraX), y = (float)((double)particle.Y - _state.CameraY), px = (float)((double)previous.X - _state.CameraX), py = (float)((double)previous.Y - _state.CameraY);
            int ix = Ftol(x), iy = Ftol(y), ipx = Ftol(px), ipy = Ftol(py); _hooks.Line!(ipx, ipy, ix, iy, MainColor);
            if (particle.Strength >= .25f)
            {
                _hooks.Line!(Ftol((double)px + 1), ipy, Ftol((double)x + 1), iy, SideColor);
                if (particle.Strength > .5f) _hooks.Line!(ipx, Ftol((double)py - 1), ix, Ftol((double)y - 1), SideColor);
            }
        }
    }
}
