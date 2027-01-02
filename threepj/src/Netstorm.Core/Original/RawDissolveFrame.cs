using System.Buffers.Binary;

// 애시드 포획의 120바이트 Dissolve 효과의 원본 입자/경계/출력 계산을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>원본 24바이트 입자/캡처/공통 등록을 파편과 같은 배치로 들고 Dissolve 고유 꼬리를 따로 보관한다.</summary>
public sealed class DissolveFrameFields
{
    /// <summary>+00..60의 같은 공통 입자/시각/그림/등록 필드이며 중력은 사용하지 않는다.</summary>
    public ShrapnelFrameFields Common { get; } = new();
    /// <summary>+70의 투명도 255를 제외한 실제 원본 픽셀 수다.</summary>
    public int OpaqueCount { get; set; }
    /// <summary>+74의 첫 Frame에서 18400을 호출하는 상태다.</summary>
    public bool ClockStarted { get; set; }
    /// <summary>new0이 비영이었는지와 반납 여부를 추적한다.</summary>
    public bool ParticlesAllocated { get; set; }
}

/// <summary>원본 00450510/004881d0의 Dissolve 효과 입자/경계/출력 몸체다.</summary>
public sealed class RawDissolveFrame
{
    /// <summary>원본 게임 난수의 binary64 단위다.</summary>
    private const double RandomUnit = 1.0 / 65536.0;
    /// <summary>원본 508c40의 세로 기준값이다.</summary>
    private const double PoleY = 36.3;
    /// <summary>원본 418430의 시간 배율 10배다.</summary>
    private const double TimeScale = 10.0;
    /// <summary>원본 508c48의 float 기준이다.</summary>
    private const float PoleX = 20.799999237060547F;
    /// <summary>원본 455930의 상한 float이다.</summary>
    private const float MaximumRandom = 1.2999999523162842F;
    /// <summary>원본 4500a0의 속도 float 상수다.</summary>
    private const float Velocity = 10.0F;
    /// <summary>현재 부모 좌표를 읽는 같은 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 게임 난수 스트림이다.</summary>
    private readonly GameRandom _random;
    /// <summary>같은 Kernel 시각/배율/카메라다.</summary>
    private readonly FieryTailFrameState _state;
    /// <summary>실제 픽셀 출력·메모리·dirty·Form 삭제 경계의 함수 사본이다.</summary>
    private readonly ShrapnelFrameHooks _hooks;

    /// <summary>같은 발행/표시 경계를 검증하고 계산 중 실패하지 않게 보관한다.</summary>
    /// <param name="pool">현재 10.78 풀이다.</param>
    /// <param name="random">같은 게임 난수다.</param>
    /// <param name="state">같은 시각/배율/카메라다.</param>
    /// <param name="hooks">실제 출력/메모리/삭제 함수다.</param>
    public RawDissolveFrame(RawSidPool pool, GameRandom random, FieryTailFrameState state, ShrapnelFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        // 원본 10.78 풀과 모든 실제 출력 경계가 있어야 입자 계산을 시작한다.
        if (pool.Edition != OriginalEdition.Patch1078 || hooks.Reserve is null || hooks.Release is null || hooks.Invalidate is null || hooks.Pixel is null || hooks.RemoveForm is null)
            throw new ArgumentException("Dissolve 원본/실제 출력 경계 미연결");
        _pool = pool; _random = random; _state = state;
        _hooks = new() { Reserve = hooks.Reserve, Release = hooks.Release, Invalidate = hooks.Invalidate, Pixel = hooks.Pixel, RemoveForm = hooks.RemoveForm };
    }

    /// <summary>원본 CRT의 signed64 절삭 뒤 하위 32비트를 적용한다.</summary>
    private static int Truncate(double value)
    {
        // 범위 밖과 비유한 값은 원본 _ftol처럼 0을 반환한다.
        const double limit = 9223372036854775808.0;
        if (!double.IsFinite(value) || value < -limit || value >= limit) return 0;
        return unchecked((int)(uint)(long)value);
    }

    /// <summary>현재 비정렬 float 비트 4바이트를 그대로 읽는다.</summary>
    private static float Float(ReadOnlySpan<byte> raw, int offset) => BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(offset, 4)));

    /// <summary>메모리 포인터가 아니라 필드에 같은 원본 캡처/꼬리 범위를 확인한다.</summary>
    private static void Validate(DissolveFrameFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ShrapnelFrameFields value = fields.Common; long size = (long)value.Image.Width * value.Image.Height;
        // 이미지/용량/꼬리 손상은 변경 전에 거부한다.
        if (value.Image.Width < 1 || value.Image.Height < 1 || size > int.MaxValue || (int)size != value.Image.Pixels.Length ||
            value.Total < 0 || value.Total > value.Particles.Length)
            throw new ArgumentException("Dissolve 캡처/입자 범위 오류");
    }

    /// <summary>현재 부모의 비영 SID에서 현재 raw 좌표를 읽는다.</summary>
    private float[] Position(Sid sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid.Value);
        return [Float(raw, 14), Float(raw, 18)];
    }

    /// <summary>원본 float 시점 차이를 double로 계산하며 중간 float 저장은 원문 출력만 한다.</summary>
    private double Random() => (double)_random.Next(65536) * RandomUnit * ((double)MaximumRandom - 1.0) + 1.0;

    /// <summary>최소 여유 1의 원본 max(1,half/2)를 보장한다.</summary>
    private int Jitter(int width) => (int)_random.Next((uint)(width * 2)) - width;

    /// <summary>고정 pivot을 받는 현재 부모 좌표의 배율 곱에 hotspot을 뺀다.</summary>
    public void Initialize(DissolveFrameFields fields, Sid first, Sid second, int xOriented)
    {
        Validate(fields); ShrapnelFrameFields value = fields.Common; Sid parent = new(unchecked((ushort)value.Registration.Parent));
        float[] point = Position(parent); double x = (double)point[0] * _state.PixelScaleX, y = (double)point[1] * _state.PixelScaleY;
        value.Registration.ZOrder = unchecked((sbyte)_pool.Slot(parent.Value)[35]);
        value.Registration.Left = value.Registration.Right = (float)x; value.Registration.Top = value.Registration.Bottom = (float)y;
        Prepare(fields, Truncate(x - value.Image.HotspotX), Truncate(y - value.Image.HotspotY), first, second, xOriented);
    }

    /// <summary>같은 캡처의 불투명 픽셀마다 입자를 만들며 바깥/안쪽 두 시작을 바꾸지 않는다.</summary>
    public void Prepare(DissolveFrameFields fields, int originX, int originY, Sid first, Sid second, int xOriented)
    {
        Validate(fields); ShrapnelFrameFields value = fields.Common; float[] a = Position(first), b = Position(second);
        float ax = (float)((double)a[0] * _state.PixelScaleX - PoleX);
        double ay = (double)a[1] * _state.PixelScaleY - PoleY;
        double bx = (double)(float)((double)b[0] * _state.PixelScaleX) - PoleX;
        float by = (float)((double)(float)((double)b[1] * _state.PixelScaleY) - PoleY);
        float gapA = (float)(xOriented != 0 ? (double)originX - ax : (double)originY - ay);
        float gapB = (float)(xOriented != 0 ? bx - originX : (double)by - originY);
        int transverse = Truncate(xOriented != 0 ? ay - originY : (double)ax - originX);
        fields.OpaqueCount = value.Image.Pixels.Count(color => color != 255);
        int capacity = fields.OpaqueCount;
        if (fields.ParticlesAllocated) _hooks.Release!(false);
        // 원본 reserved 공간은 capacity*24바이트이며 실패 시 입자 메모리를 공개하지 않는다.
        if (!_hooks.Reserve!((uint)(capacity * 24))) throw new OutOfMemoryException("Dissolve 입자 저장소 확보 실패");
        value.Particles = new ShrapnelParticle[capacity]; value.Total = 0; fields.ParticlesAllocated = true;
        int halfX = value.Image.Width / 2, halfY = value.Image.Height / 2;
        int jitterX = Math.Max(1, halfX / 2), jitterY = Math.Max(1, halfY / 2);
        // 원본 순서대로 가로를 바깥, 세로를 안쪽으로 돌며 불투명 픽셀만 입자로 만든다.
        for (int x = 0; x < value.Image.Width; ++x)
        {
            // 같은 열의 세로 픽셀을 검사하며 투명 픽셀은 난수를 소비하지 않는다.
            for (int y = 0; y < value.Image.Height; ++y)
            {
                int pixel = y * value.Image.Width + x;
                if (value.Image.Pixels[pixel] == 255) continue;
                double noise = Random(); float vx = 0, vy = 0, life = 0;
                // x 방향 분해는 가로 거리로 속도와 수명을 계산한다.
                if (xOriented != 0)
                {
                    float speed = (float)(((double)Math.Abs(x - halfX) / halfX + noise) * Velocity);
                    // 중심 왼쪽과 오른쪽의 시작점과 진행 방향을 원문대로 나눈다.
                    if (Jitter(jitterX) + x < halfX) { vx = -speed; life = (float)(((double)x + gapA) / speed); }
                    else { vx = speed; life = (float)(((((double)value.Image.Width - x) + gapB) - value.Image.Width) / speed); }
                    vy = (float)((double)(transverse - y) / life);
                }
                else
                {
                    float speed = (float)(((double)Math.Abs(y - halfY) / halfY + noise) * Velocity);
                    // 중심 위쪽과 아래쪽의 시작점과 진행 방향을 원문대로 나눈다.
                    if (Jitter(jitterY) + y < halfY) { vy = -speed; life = (float)(((double)y + gapA) / speed); }
                    else { vy = speed; life = (float)(((((double)value.Image.Height - y) + gapB) - value.Image.Height) / speed); }
                    vx = (float)((double)(transverse - x) / life);
                }
                value.Particles[value.Total++] = new ShrapnelParticle
                {
                    X = (float)(originX + x), Y = (float)(originY + y), VelocityX = vx, VelocityY = vy, Life = life, Pixel = (uint)(pixel + 1),
                };
            }
        }
    }

    /// <summary>최초 Frame에서 생성 시각과 현재 시각을 맞춰 timer를 현재 시각으로 초기화하고 delta 0을 적용한다.</summary>
    public void Step(DissolveFrameFields fields)
    {
        Validate(fields); ShrapnelFrameFields value = fields.Common;
        float[] parent = Position(new Sid(unchecked((ushort)value.Registration.Parent)));
        float left = (float)((double)parent[0] * _state.PixelScaleX), top = (float)((double)parent[1] * _state.PixelScaleY), right = left, bottom = top;
        if (!fields.ClockStarted) { value.LastTime = _state.Now; value.Elapsed = 0; fields.ClockStarted = true; }
        double wide = (_state.Now - value.LastTime) * TimeScale;
        value.Delta = (float)wide; value.ScaledDelta = (float)(wide * _state.Rate); value.LastTime = _state.Now; value.Elapsed += value.Delta;
        bool alive = false;
        // 원본 Frame은 꼬리가 아닌 용량 전체를 검사한다.
        for (int index = 0; index < value.Particles.Length; ++index)
        {
            ref ShrapnelParticle particle = ref value.Particles[index];
            if (!(particle.Life > 0)) continue; alive = true;
            particle.Life = (float)((double)particle.Life - value.Delta);
            particle.X = (float)((double)particle.VelocityX * value.ScaledDelta + particle.X);
            double nextY = (double)particle.VelocityY * value.ScaledDelta + particle.Y;
            particle.Y = (float)nextY;
            float x = (float)Truncate(particle.X), y = (float)Truncate(nextY);
            left = Math.Min(left, x); top = Math.Min(top, y);
            right = Math.Max(right, (float)((double)x + 1)); bottom = Math.Max(bottom, (float)((double)y + 1));
        }
        if (!alive) { _hooks.RemoveForm!(); return; }
        RenderProcessFields rect = value.Registration; Invalidate(rect.Left, rect.Top, rect.Right, rect.Bottom); Invalidate(left, top, right, bottom);
        rect.Left = left; rect.Top = top; rect.Right = right; rect.Bottom = bottom;
    }

    /// <summary>공통 dirty를 먼저 이전 영역, 뒤에 새 영역을 같은 카메라로 변환한다.</summary>
    private void Invalidate(float left, float top, float right, float bottom) =>
        _hooks.Invalidate!(new FieryTailDirtyRect(Truncate(((double)left - 1) - _state.CameraX), Truncate(((double)top - 1) - _state.CameraY), Truncate(((double)right + 1) - _state.CameraX), Truncate(((double)bottom + 1) - _state.CameraY)));

    /// <summary>Draw는 원본 현재 투명/현재 bitmap 색과 x의 중간 float 저장을 적용해 표시 경계로 보낸다.</summary>
    public void Draw(DissolveFrameFields fields)
    {
        Validate(fields); ShrapnelFrameFields value = fields.Common;
        // 살아 있는 원본 입자만 현재 색 주소를 요청한다.
        for (int index = 0; index < value.Total; ++index)
        {
            ref ShrapnelParticle particle = ref value.Particles[index];
            if (!(particle.Life > 0)) continue;
            if (particle.Pixel == 0 || particle.Pixel > (uint)value.Image.Pixels.Length) throw new ArgumentOutOfRangeException(nameof(fields), "Dissolve 색 주소 토큰 오류");
            float x = (float)((double)Truncate(particle.X) - _state.CameraX);
            double y = (double)Truncate(particle.Y) - _state.CameraY;
            _hooks.Pixel!(new ShrapnelPixel(Truncate(x), Truncate(y), value.Image.Pixels[particle.Pixel - 1]));
        }
    }
}
