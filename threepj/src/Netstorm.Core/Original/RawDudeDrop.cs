using System.Buffers.Binary;
using Netstorm.Core.Simulation;

// 원문 두 배출 부모의 난수·출입구·owner·float 지연을 실제 생성/task에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>cpppj RawDudeDrop의 무작위 배출과 출입구 배출 부모다.</summary>
public sealed class RawDudeDrop
{
    /// <summary>같은 자산·생성·task·출입구가 공유하는 실제 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>현재 부모의 발자국 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 공장·Pop·population을 실행하는 생성기다.</summary>
    private readonly RawDudeSpawn _spawn;
    /// <summary>실제 Host의 Regular 예약 처리기다.</summary>
    private readonly RawDudeTask _task;
    /// <summary>부모 출입구 계산을 재사용하는 실제 처리기다.</summary>
    private readonly Func<int, (float X, float Y)> _residencePoint;
    /// <summary>x/y 두 회를 순서대로 소비하는 같은 게임 난수다.</summary>
    private readonly GameRandom _random;

    /// <summary>모든 하위 처리기의 같은 풀을 확인하며 난수·생성·배출을 실행하지 않는다.</summary>
    public RawDudeDrop(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, RawDudeSpawn spawn, RawDudeTask task, RawDudeNotice notice, GameRandom random)
        : this(pool, types, spawn, task, random, (notice ?? throw new ArgumentNullException(nameof(notice))).ResidencePoint)
    {
        if (!ReferenceEquals(pool, notice.Pool)) throw new ArgumentException("Dude drop/Spawn/Task/Point SID 풀 불일치");
    }

    /// <summary>실제 현재 출입구 몸체를 직접 빌린다. 미사용 반응/경로의 대용 장치를 만들지 않는다.</summary>
    public RawDudeDrop(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, RawDudeSpawn spawn, RawDudeTask task, GameRandom random, Func<int, (float X, float Y)> residencePoint)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(spawn);
        ArgumentNullException.ThrowIfNull(task); ArgumentNullException.ThrowIfNull(residencePoint); ArgumentNullException.ThrowIfNull(random);
        if (!ReferenceEquals(pool, spawn.Pool) || !ReferenceEquals(pool, task.Pool))
            throw new ArgumentException("Dude drop/Spawn/Task/Point SID 풀 불일치");
        Pool = pool; _types = types; _spawn = spawn; _task = task; _residencePoint = residencePoint; _random = random;
    }

    /// <summary>float 양끝 차이와 난수 곱을 double로 유지한다. 최종 좌표 저장 때만 float로 줄인다.</summary>
    private double RandomFloat(float minimum, float maximum)
    {
        double factor = (double)_random.Next(65536) / 65536d;
        return factor * Math.Abs((double)maximum - minimum) + minimum;
    }

    /// <summary>현재 부모에서 실제 Dude를 배출하고 무작위5103/출입구5104 작업을 예약한다.</summary>
    public void Drop(int source, int index, bool random)
    {
        bool patch = Pool.Edition == OriginalEdition.Patch1078;
        if (source == 0) { if (patch) throw new InvalidOperationException("Dude drop sourceSID 원본 assert"); return; }
        ReadOnlySpan<byte> raw = Pool.Slot(source); if ((raw[11] & 1) != 0) return;
        byte type = raw[10]; if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(source), "Dude drop 현재 타입 오류");
        (float X, float Y) point;
        if (random)
        {
            OriginalTypeRecord record = _types[type];
            if (record.FootX < 0 || record.FootY < 0 || record.FootX > 256 || record.FootY > 256) throw new ArgumentOutOfRangeException(nameof(source), "Dude drop 원본 발자국 범위 오류");
            float x = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), y = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]);
            if (!float.IsFinite(x) || !float.IsFinite(y)) throw new ArgumentException("Dude drop 유한 source 좌표 오류", nameof(source));
            point = ((float)((double)x - RandomFloat(.1f, (float)record.FootX - .1f)),
                (float)((double)y - RandomFloat(.1f, (float)record.FootY - .1f)));
        }
        else point = _residencePoint(source);
        int born = _spawn.Spawn(point.X, point.Y, Pool.Slot(source)[patch ? 34 : 32]);
        if (patch && (born == 0 || (Pool.Slot(born)[11] & 3) != 0)) return;
        float delay = (float)((double)index * (random ? .1f : .7f));
        _task.Set(born, random ? 0x5103u : 0x5104u, delay);
    }
}
