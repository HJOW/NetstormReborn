using System.Buffers.Binary;

// EvilRay의 현재 입자·음향·dirty 및 세 타원 출력을 보존한다.
namespace Netstorm.Core.Original;

/// <summary>실제 타원 출력의 화면 중심·signed 반경·색이다.</summary>
/// <param name="X">화면 가로 중심이다.</param>
/// <param name="Y">화면 세로 중심이다.</param>
/// <param name="Radius">현재 원문 반경이다.</param>
/// <param name="Color">현재 공유 색 DWORD다.</param>
public readonly record struct EvilRayCircle(int X, int Y, int Radius, uint Color);

/// <summary>선택된 프레임 효과를 실제 장치에 전달한다.</summary>
public sealed record EvilRayFrameHooks
{
    /// <summary>현재 원천의 signed SHP 폭이다.</summary>
    public Func<int, short>? ShapeWidth { get; init; }
    /// <summary>현재 TYPE의 시작 또는 끝 음향 번호다.</summary>
    public Func<int, bool, uint>? SoundId { get; init; }
    /// <summary>현재 raw 위치의 실제 소리다.</summary>
    public Action<float, float, uint>? Sound { get; init; }
    /// <summary>이전 영역과 새 영역의 dirty 요청이다.</summary>
    public Action<FieryTailDirtyRect>? Invalidate { get; init; }
    /// <summary>종료할 때 실제 자기 삭제를 요청한다.</summary>
    public Action<uint>? Kill { get; init; }
    /// <summary>현재 출력에 원문 고정 clip을 적용한다.</summary>
    public Action<int, int, int, int>? Clip { get; init; }
    /// <summary>원문 타원 인자를 실제 래스터에 보낸다.</summary>
    public Action<EvilRayCircle>? Circle { get; init; }
    /// <summary>원본 진단이며 정상 복귀를 허용한다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
}

/// <summary>PATCH EvilRay의 프레임과 그리기 본체다.</summary>
public sealed class RawEvilRayFrame
{
    /// <summary>반경 계산의 원문 binary64 단위다.</summary>
    private static readonly double RadiusUnit = BitConverter.UInt64BitsToDouble(0x3fb3b13b13b13b14);
    /// <summary>원천과 부모의 현재 물리 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 시계·화면 배율·카메라다.</summary>
    private readonly FieryTailFrameState _state;
    /// <summary>같은 공유 색의 현재 물리 뷰다.</summary>
    private readonly ReadOnlyMemory<uint> _colors;
    /// <summary>선택된 외부 장치의 함수 사본이다.</summary>
    private readonly EvilRayFrameHooks _hooks;
    /// <summary>첫 효과 전에 원본 판본과 필수 객체만 확인한다.</summary>
    public RawEvilRayFrame(RawSidPool pool, FieryTailFrameState state, ReadOnlyMemory<uint> colors, EvilRayFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("EvilRay 프레임 판본 오류"); _pool = pool; _state = state; _colors = colors; _hooks = hooks with { };
    }
    /// <summary>도달한 장치가 없으면 효과를 합성하지 않는다.</summary>
    private static T Need<T>(T? device) where T : class => device ?? throw new InvalidOperationException("EvilRay 현재 선택 장치 미연결");
    /// <summary>원문 signed64 절삭 결과의 하위 DWORD다.</summary>
    private static int Integer(double value) => !double.IsFinite(value) || value >= 9223372036854775808d || value < -9223372036854775808d ? 0 : unchecked((int)(uint)(long)value);
    /// <summary>전체 DWORD 범위를 확인하고 현재 물리 슬롯을 읽는다.</summary>
    private ReadOnlySpan<byte> Physical(uint sid) => sid >= _pool.Capacity || sid > 65535 ? throw new ArgumentOutOfRangeException(nameof(sid), "EvilRay 현재 SID 물리 범위") : _pool.Slot((int)sid);
    /// <summary>진단을 선택 지점에서 호출하고 복귀를 보존한다.</summary>
    private void Diagnose(string expression, uint line) => Need(_hooks.Assertion)(expression, @".\Evilray.cpp", line);
    /// <summary>현재 카메라와 원문 1픽셀 여유로 dirty를 제출한다.</summary>
    private void Invalidate(float left, float top, float right, float bottom) => Need(_hooks.Invalidate)(new(Integer(((double)left - 1) - _state.CameraX), Integer(((double)top - 1) - _state.CameraY), Integer(((double)right + 1) - _state.CameraX), Integer(((double)bottom + 1) - _state.CameraY)));
    /// <summary>저장한 원천·전체 시간 조각·입자 수명과 현재 위치 음향을 원문 순서로 처리한다.</summary>
    public void Step(EvilRayFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields); uint source = fields.Source; if (source == 0 || source >= _pool.Capacity) Diagnose("sourceSquid.isValid()", 0x55);
        ReadOnlySpan<byte> raw = Physical(source); int sid = (int)source; short width = Need(_hooks.ShapeWidth)(sid);
        float x = (float)((double)_state.PixelScaleX * BinaryPrimitives.ReadSingleLittleEndian(raw[14..]) - width / 2), y = (float)((double)_state.PixelScaleY * BinaryPrimitives.ReadSingleLittleEndian(raw[18..]));
        float left = x, top = y, right = x, bottom = y;
        if (!fields.First) { fields.LastTime = _state.Now; fields.Elapsed = 0; fields.First = true; }
        double difference = (_state.Now - fields.LastTime) * 10; fields.Delta = (float)difference; fields.ScaledDelta = (float)(difference * _state.Rate); fields.LastTime = _state.Now; fields.Elapsed += fields.Delta;
        if (fields.NextEmission <= fields.Elapsed && fields.Stopping == 0)
        {
            uint sound = Need(_hooks.SoundId)(sid, false);
            if (sound == 0)
            {
                uint parent = unchecked((uint)fields.Registration.Parent); ReadOnlySpan<byte> parentRaw = Physical(parent);
                if (parentRaw[6] == 0 && parentRaw[7] == 0) Need(_hooks.Assertion)("parent->getHead() != 0", @"\Ns\O\Baseprocess.cpp", 0xa4);
                sound = Need(_hooks.SoundId)((int)parent, false);
            }
            Need(_hooks.Sound)(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), sound);
            if (fields.Total < fields.Particles.Length)
            {
                if (fields.Total < 0) throw new ArgumentOutOfRangeException(nameof(fields), "EvilRay 현재 입자 꼬리 물리 범위");
                ref FieryTailParticle particle = ref fields.Particles[fields.Total++]; particle.VelocityY = 3; particle.X = x; particle.Y = y; particle.Life = 13;
            }
            fields.NextEmission = (float)(fields.Elapsed + 15);
        }
        bool active = false;
        // 음향 효과가 바꿨을 수 있는 현재 사용 꼬리를 매번 다시 읽는다.
        for (int index = 0; index < fields.Total; index++)
        {
            ref FieryTailParticle particle = ref fields.Particles[index]; if (!(particle.Life > 0)) continue;
            particle.Life = (float)((double)particle.Life - fields.Delta); particle.X = (float)((double)particle.VelocityX * fields.ScaledDelta + particle.X);
            double wideY = (double)particle.VelocityY * fields.ScaledDelta + particle.Y; particle.Y = (float)wideY; int px = Integer(particle.X), py = Integer(wideY);
            float lowX = unchecked(px - 8), lowY = unchecked(py - 8), highX = unchecked(px + 8), highY = unchecked(py + 8);
            left = left < lowX ? left : lowX; top = top < lowY ? top : lowY; right = highX < right ? right : highX; if (bottom <= highY) bottom = highY; active = true;
            if (particle.Life <= 0)
            {
                ReadOnlySpan<byte> parent = Physical(unchecked((uint)fields.Registration.Parent)); float parentX = BinaryPrimitives.ReadSingleLittleEndian(parent[14..]), parentY = BinaryPrimitives.ReadSingleLittleEndian(parent[18..]);
                uint end = Need(_hooks.SoundId)(fields.Registration.Parent, true); Need(_hooks.Sound)(parentX, parentY, end);
            }
        }
        if (!active && fields.Stopping != 0) { Need(_hooks.Kill)(0); return; }
        RenderProcessFields rectangle = fields.Registration; Invalidate(rectangle.Left, rectangle.Top, rectangle.Right, rectangle.Bottom); Invalidate(left, top, right, bottom);
        rectangle.Left = left; rectangle.Top = top; rectangle.Right = right; rectangle.Bottom = bottom;
    }
    /// <summary>원문 진단·고정 clip 뒤 양수 수명의 입자에 세 타원을 순서대로 제출한다.</summary>
    public void Draw(EvilRayFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields); if (fields.Total > fields.Particles.Length) Diagnose("totalParticles <= maxParticles", 0x8c); Need(_hooks.Clip)(0, 0, 639, 479);
        // 살아 있는 사용 꼬리만 현재 색과 카메라로 출력한다.
        for (int index = 0; index < fields.Total; index++)
        {
            FieryTailParticle particle = fields.Particles[index]; if (!(particle.Life > 0)) continue;
            float x = (float)((double)Integer(particle.X) - _state.CameraX); int y = Integer((double)Integer(particle.Y) - _state.CameraY), radius = Math.Max(1, Integer(((13d - particle.Life) * 8) * RadiusUnit));
            if (_colors.Length < 3) throw new ArgumentOutOfRangeException(nameof(fields), "EvilRay 현재 공유3색 미연결");
            Need(_hooks.Circle)(new(Integer(x), y, unchecked(radius - 2), _colors.Span[2])); Need(_hooks.Circle)(new(Integer(x), y, unchecked(radius - 1), _colors.Span[1])); Need(_hooks.Circle)(new(Integer(x), y, radius, _colors.Span[0]));
        }
    }
}
