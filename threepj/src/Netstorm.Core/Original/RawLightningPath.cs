using System.Buffers.Binary;

// cpppj/src/o/RawLightningPath.cpp의 현재 좌표 스냅샷·재귀 입자와 난수 저장 경계를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>원본 24BYTE 입자이며 Previous는 같은 고정 배열의 index+1 토큰이다.</summary>
public struct LightningParticle
{
    /// <summary>생성 시 저장한 픽셀 X다.</summary>
    public float X;
    /// <summary>생성 시 저장한 픽셀 Y다.</summary>
    public float Y;
    /// <summary>재귀 가지의 굵기다.</summary>
    public float Strength;
    /// <summary>표시 프레임의 흔들림 가중치다.</summary>
    public float JitterWeight;
    /// <summary>10배 시간 단위의 남은 수명이다.</summary>
    public float Life;
    /// <summary>0은 NULL, 비영 값은 같은 배열의 이전 점이다.</summary>
    public uint Previous;
}
/// <summary>빔 하나의 용량 전체와 계속 증가하는 사용 꼬리를 보유한다.</summary>
public sealed class LightningParticles
{
    /// <summary>정식 생성자가 120개를 확보하며 죽은 입자를 재사용하지 않는다.</summary>
    public LightningParticle[] Values { get; set; } = [];
    /// <summary>사용한 꼬리이며 소진 뒤에도 줄이지 않는다.</summary>
    public int Total { get; set; }
    /// <summary>경로와 같은 빔 소유 토큰이다.</summary>
    public uint Owner { get; set; }
}
/// <summary>미작성 바이트를 보존하는 원본 64BYTE 경로 이미지다.</summary>
public sealed class LightningPathFields
{
    /// <summary>float/DWORD 비트이며 +34/+3c만 호스트 토큰이다.</summary>
    public byte[] Bytes { get; } = new byte[64];
    /// <summary>현재 little endian DWORD 하나를 읽는다.</summary>
    public uint Word(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(Bytes.AsSpan(offset));
    /// <summary>다른 바이트를 유지하고 DWORD 하나만 쓴다.</summary>
    public void Word(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(Bytes.AsSpan(offset), value);
    /// <summary>현재 float32 저장 비트를 읽는다.</summary>
    public float Float(int offset) => BitConverter.UInt32BitsToSingle(Word(offset));
    /// <summary>원문의 fstp float 경계에 해당하는 한 필드를 쓴다.</summary>
    public void Float(int offset, float value) => Word(offset, BitConverter.SingleToUInt32Bits(value));
}
/// <summary>매 생성 시 읽는 현재 viewport 배율과 높이 보정 TYPE다.</summary>
public sealed class LightningPathState
{
    /// <summary>같은 게임의 타일당 가로 픽셀이다.</summary>
    public float ScaleX { get; set; } = 16;
    /// <summary>같은 게임의 타일당 세로 픽셀이다.</summary>
    public float ScaleY { get; set; } = 11;
    /// <summary>시작 높이를 76픽셀 보정하는 현재 반더 타워 TYPE다.</summary>
    public uint VanderType { get; set; } = 148;
    /// <summary>양끝 높이를 48픽셀 보정하는 현재 TYPE다.</summary>
    public uint TallType { get; set; } = 149;
    /// <summary>시작 X도 5픽셀 보정하는 현재 맨 오 워 TYPE다.</summary>
    public uint ManOWarType { get; set; } = 144;
}
/// <summary>같은 풀·게임 난수와 실제 중심 조회로 원본 빔 경로를 만든다.</summary>
public sealed class RawLightningPath
{
    /// <summary>원문 float 최소 진행 간격이다.</summary>
    private static readonly float MinimumStep = BitConverter.UInt32BitsToSingle(0x3da3d70a);
    /// <summary>재귀 가지를 더 만드는 최소 굵기다.</summary>
    private static readonly float BranchThreshold = BitConverter.UInt32BitsToSingle(0x3df5c28f);
    /// <summary>진행 간격 감소의 원문 float 상수다.</summary>
    private static readonly float StepDecay = BitConverter.UInt32BitsToSingle(0x3f666666);
    /// <summary>최소 난수 구간에 사용하는 원문 float 1/3이다.</summary>
    private static readonly float Third = BitConverter.UInt32BitsToSingle(0x3eaaaaab);
    /// <summary>상위16비트 난수를 넓은 구간으로 변환하는 원문 단위다.</summary>
    private const double RandomUnit = 1.0 / 65536.0;
    /// <summary>생성 시 현재 양끝 TYPE를 읽는 동일한 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>표시/게임 계산과 공유하는 단일 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>생성 시마다 읽는 현재 배율/TYPE 전역이다.</summary>
    private readonly LightningPathState _state;
    /// <summary>같은 월드의 실제 004adea0 발자국 중심 조회다.</summary>
    private readonly Func<int, (float X, float Y)> _center;
    /// <summary>판본·최초 배율·중심 장치를 검사하며 모든 참조는 본체보다 오래 살아야 한다.</summary>
    public RawLightningPath(RawSidPool pool, GameRandom random, LightningPathState state, Func<int, (float X, float Y)> center)
    {
        if (pool.Edition != OriginalEdition.Patch1078 || center is null || !float.IsFinite(state.ScaleX) || !float.IsFinite(state.ScaleY) || state.ScaleX <= 0 || state.ScaleY <= 0)
            throw new ArgumentException("빔 경로 판본/배율/중심 조회 오류");
        _pool = pool; _random = random; _state = state; _center = center;
    }
    /// <summary>00471b20: 현재 양끝의 다른 높이 보정을 적용하고 이후 추적할 SID는 저장하지 않는다.</summary>
    public void Initialize(LightningPathFields fields, int source, int target, uint owner)
    {
        if (owner == 0 || (uint)source >= _pool.Capacity || (uint)target >= _pool.Capacity) throw new ArgumentOutOfRangeException(nameof(source), "빔 경로 소유자/자산 번호 오류");
        fields.Bytes.AsSpan(0, 16).Clear(); var from = _center(source);
        fields.Float(0, (float)((double)_state.ScaleX * from.X)); fields.Float(4, (float)((double)_state.ScaleY * from.Y));
        byte sourceType = _pool.Slot(source)[10];
        if (sourceType == _state.VanderType) fields.Float(4, (float)((double)fields.Float(4) - 76));
        else if (sourceType == _state.TallType) fields.Float(4, (float)((double)fields.Float(4) - 48));
        else if (sourceType == _state.ManOWarType) { fields.Float(4, (float)((double)fields.Float(4) - 48)); fields.Float(0, (float)((double)fields.Float(0) - 5)); }
        var to = _center(target); fields.Float(8, (float)((double)_state.ScaleX * to.X)); fields.Float(12, (float)((double)_state.ScaleY * to.Y));
        byte targetType = _pool.Slot(target)[10]; fields.Float(12, (float)((double)fields.Float(12) - (targetType == _state.TallType || targetType == _state.ManOWarType ? 48 : 16)));
        double dx = (double)fields.Float(0) - fields.Float(8), dy = (double)fields.Float(4) - fields.Float(12);
        fields.Float(16, (float)dx); fields.Float(20, (float)dy); fields.Float(24, (float)Math.Sqrt(dx * dx + dy * dy)); fields.Float(28, (float)Math.Atan2(-dy, dx));
        fields.Float(32, 2); fields.Word(56, 0); fields.Word(60, owner);
    }
    /// <summary>00471ca0: 직접 픽셀 좌표만 저장하며 TYPE·SID·중심·배율을 읽지 않는다.</summary>
    public void InitializePoints(LightningPathFields fields, (float X, float Y) from, (float X, float Y) to, uint owner)
    {
        if (owner == 0) throw new ArgumentException("직접빔 경로 소유토큰0"); fields.Bytes.AsSpan(0, 16).Clear();
        fields.Float(0, from.X); fields.Float(4, from.Y); fields.Float(8, to.X); fields.Float(12, to.Y);
        double dx = (double)from.X - to.X, dy = (double)from.Y - to.Y;
        fields.Float(16, (float)dx); fields.Word(60, owner); fields.Word(56, 0); fields.Float(32, 2); fields.Float(20, (float)dy); fields.Float(24, (float)Math.Sqrt(dx * dx + dy * dy)); fields.Float(28, (float)Math.Atan2(-dy, dx));
    }
    /// <summary>서로 다른 빔의 저장소와 손상된 꼬리를 쓰기 전에 거부한다.</summary>
    private static void Validate(LightningPathFields fields, LightningParticles particles)
    {
        if (particles.Owner == 0 || fields.Word(60) != particles.Owner || particles.Total < 0 || particles.Total > particles.Values.Length)
            throw new ArgumentException("빔 경로/입자 소유자 또는 꼬리 오류");
    }
    /// <summary>00487b20: 죽은 입자를 재사용하지 않고 고정 배열 꼬리만 증가시킨다.</summary>
    private static uint Append(LightningParticles particles)
    {
        if (particles.Total >= particles.Values.Length) throw new InvalidOperationException("빔 입자 용량 원본 assert"); return (uint)++particles.Total;
    }
    /// <summary>같은 현재 사용 꼬리의 이전 입자를 원래 주소 의미로 반환한다.</summary>
    private static ref LightningParticle At(LightningParticles particles, uint token)
    {
        if (token == 0 || token > particles.Total) throw new ArgumentOutOfRangeException(nameof(token), "빔 이전 입자 토큰 오류"); return ref particles.Values[token - 1];
    }
    /// <summary>004720f0: 흔들리지 않는 시작점과 float0.15 진행·기본 각도를 저장한다.</summary>
    public void Seed(LightningPathFields fields, LightningParticles particles)
    {
        Validate(fields, particles); uint token = Append(particles);
        At(particles, token) = new() { X = fields.Float(0), Y = fields.Float(4), Strength = 1, JitterWeight = 0, Life = fields.Float(32), Previous = 0 };
        fields.Float(36, BitConverter.UInt32BitsToSingle(0x3e19999a)); fields.Float(40, BitConverter.UInt32BitsToSingle(0x3e19999a)); fields.Word(52, token); fields.Float(44, 0); fields.Word(48, fields.Word(28));
    }
    /// <summary>원문 00455930의 넓은 구간 연산이며 중간 간격을 float로 줄이지 않는다.</summary>
    private double Random(float low, float high) => _random.Next(65536) * RandomUnit * Math.Abs((double)high - low) + low;
    /// <summary>00471fc0: 주점 뒤 재귀 가지를 생성하며 재귀 결과를 주점으로 대체하지 않는다.</summary>
    private uint Branch(LightningPathFields fields, LightningParticles particles, float angle, float length, uint previous, float strength, float lifeOffset)
    {
        double cosine = Math.Cos(angle), sine = Math.Sin(angle); LightningParticle before = At(particles, previous); uint token = Append(particles);
        At(particles, token) = new() { X = (float)((double)before.X - cosine * length), Y = (float)(sine * length + before.Y), Strength = strength, JitterWeight = 1, Life = (float)((double)lifeOffset + fields.Float(32)), Previous = previous };
        if (BranchThreshold < strength && _random.Next(100) < 85)
        {
            float spread = fields.Float(40) < MinimumStep ? .5f : .25f; double offset = Random(-spread, spread);
            _ = Branch(fields, particles, (float)(offset * strength + angle), (float)((double)length * .5), token, (float)((double)strength * .5), lifeOffset);
        }
        return token;
    }
    /// <summary>00472180: 현재 진행까지 가지를 만들고 완료 시 끝점을 한 번만 추가한다.</summary>
    public void Step(LightningPathFields fields, LightningParticles particles, float progress, float lifeOffset)
    {
        Validate(fields, particles); if (fields.Word(56) != 0) return;
        if (!float.IsFinite(progress) || !float.IsFinite(lifeOffset)) throw new ArgumentException("빔 경로 진행/수명 입력 오류"); if (progress > 1) progress = 1;
        // 누적 진행을 매회 float에 저장하고 다시 읽어 원문 분기와 난수 소비를 유지한다.
        while (fields.Float(44) < progress)
        {
            float step = fields.Float(40); if (!(step > 0) || !float.IsFinite(step)) throw new InvalidOperationException("빔 경로 시작점 초기화 누락");
            float spread = step < MinimumStep ? .5f : .25f; double offset = Random(-spread, spread); fields.Float(48, (float)(offset * step + fields.Float(48)));
            uint current = Branch(fields, particles, (float)(offset + fields.Float(28)), (float)((double)fields.Float(24) * step), fields.Word(52), 1, lifeOffset);
            fields.Word(52, current); fields.Float(44, (float)((double)fields.Float(44) + fields.Float(40)));
            float maximum = (float)((double)fields.Float(40) * StepDecay); if (maximum < MinimumStep) maximum = MinimumStep;
            fields.Float(36, maximum); float low = (float)((double)maximum * Third); double probe = Random(low, maximum);
            fields.Float(40, probe < MinimumStep ? MinimumStep : (float)Random((float)((double)fields.Float(36) * Third), fields.Float(36)));
        }
        if (progress == 1)
        {
            uint token = Append(particles); At(particles, token) = new() { X = fields.Float(8), Y = fields.Float(12), Strength = 1, JitterWeight = progress, Life = fields.Float(32), Previous = fields.Word(52) }; fields.Word(56, 1);
        }
    }
}
