using Netstorm.Core.Original;

// 실제 초기 정의 owner와 현재 두 배열의 한 번 읽기/수명·잘못된 숫자를 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>RawSurfaceBomb.cpp의 spawns/casttime 초기화와 같은 저장소 대여 계약이다.</summary>
public sealed class RawSurfaceBombTypesTests
{
    /// <summary>명시 최초 TYPE와 숫자 정의를 구분하는 읽기 관측 owner다.</summary>
    private sealed class Source : IRawSurfaceSpellAssetSource
    {
        /// <summary>현재 Storage 사본과 구별하는 최초188TYPE다.</summary>
        public IReadOnlyList<OriginalTypeRecord> LoadedTypes { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>시험에서 명시 공급한 실제 파일 정의 경계다.</summary>
        public List<RiftTypeDefinition> Values { get; } = [];
        /// <summary>두 속성별 최초 읽기의 횟수다.</summary>
        public int Reads { get; private set; }
        /// <summary>같은 최초 정의를 빌리며 getter에서 숫자/기대값을 만들지 않는다.</summary>
        public IReadOnlyList<RiftTypeDefinition> Definitions { get { Reads++; return Values; } }
    }
    /// <summary>정의 capability가 없는 초기 TYPE owner를 명시한다.</summary>
    private sealed class TypesOnly : IRawSurfaceAssetSource
    {
        /// <summary>정의가 없는 owner의 정상 TYPE 입력이다.</summary>
        public IReadOnlyList<OriginalTypeRecord> LoadedTypes { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
    }
    /// <summary>선택한 숫자만 넣는 자산 정의다. 제품 초기화 결과를 계산하지 않는다.</summary>
    private static RiftTypeDefinition Definition(double spawns, double casttime)
    {
        var definition = new RiftTypeDefinition(); definition.Properties.Add(new("spawns", spawns)); definition.Properties.Add(new("casttime", casttime)); return definition;
    }
    /// <summary>같은188행과 명시 owner를 설치한다. 이 검사는 전송을 실행하지 않는다.</summary>
    private static RawSurfaceStorage Storage(IRawSurfaceAssetSource? source, bool native = true, int count = 188)
    {
        var types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray(); var frames = Enumerable.Range(0, count).Select(_ => new RiftTypeFrames([])).ToArray(); var shapes = Enumerable.Range(0, count).Select(_ => new SquidDisplayShape()).ToArray();
        var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, types, frames, shapes, assetSource: source);
        if (native) storage.BindTransmissionDevices(new() { Broadcast = _ => throw new InvalidOperationException("숫자 읽기는 송신하지 않음"), Connected = _ => throw new InvalidOperationException("숫자 읽기는 접속을 조회하지 않음"), Send = (_, _) => throw new InvalidOperationException("숫자 읽기는 송신하지 않음") });
        return storage;
    }
    /// <summary>각 속성의 실제 한 번 읽기/절삭·독립 현재 배열과 fresh/prepared 수명을 보존한다.</summary>
    [Fact]
    public void InitialDefinitionsLoadOnceAndBothCurrentArraysSurviveLeases()
    {
        var source = new Source(); source.Values.Add(Definition(1.75, -2.75)); source.Values.Add(Definition(int.MaxValue, int.MinValue)); var storage = Storage(source); byte[] pool = storage.Pool.Bytes.ToArray(); Assert.Equal(0, source.Reads);
        int[] spawns = storage.BombSpawns(); Assert.Equal(1, source.Reads); Assert.Equal(1, spawns[70]); Assert.Equal(int.MaxValue, spawns[71]); Assert.All(spawns.Take(70), value => Assert.Equal(0, value));
        int[] times = storage.BombCastTimes(); Assert.Equal(2, source.Reads); Assert.Equal(-2, times[70]); Assert.Equal(int.MinValue, times[71]); Assert.NotSame(spawns, times); Assert.Equal(pool, storage.Pool.Bytes.ToArray());
        spawns[70] = 42; times[71] = -7; source.Values[0].Properties.Add(new("spawns", double.NaN)); source.Values[0].Properties.Add(new("casttime", double.NaN));
        using (storage.Acquire()) { Assert.Same(spawns, storage.BombSpawns()); Assert.Same(times, storage.BombCastTimes()); }
        using (storage.AcquirePrepared()) { Assert.Equal(42, storage.BombSpawns()[70]); Assert.Equal(-7, storage.BombCastTimes()[71]); }
        using (storage.Acquire()) { Assert.Same(spawns, storage.BombSpawns()); Assert.Equal(42, storage.BombSpawns()[70]); Assert.Equal(-7, storage.BombCastTimes()[71]); }
        Assert.Equal(2, source.Reads); Assert.False(storage.Borrowed());
    }
    /// <summary>없는/문자열 숫자 속성은 원문 Number.value_or(0)이며 다른 행을 보충하지 않는다.</summary>
    [Fact]
    public void MissingNumericPropertyDefaultsToZeroWithinActualDefinitionOnly()
    {
        var source = new Source(); var text = new RiftTypeDefinition(); text.Properties.Add(new("spawns", "9")); source.Values.Add(text); var storage = Storage(source);
        Assert.All(storage.BombSpawns(), value => Assert.Equal(0, value)); Assert.All(storage.BombCastTimes(), value => Assert.Equal(0, value)); Assert.Equal(2, source.Reads);
    }
    /// <summary>유한성과 signed 범위를 절삭 전에 검사하고 실패한 속성만 다시 읽는다.</summary>
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(2147483648.0)]
    [InlineData(-2147483649.0)]
    [InlineData(2147483647.25)]
    public void InvalidNumbersDoNotMarkTheFailedArrayLoaded(double value)
    {
        var source = new Source(); source.Values.Add(Definition(2, 3)); source.Values.Add(Definition(value, 4)); var storage = Storage(source);
        Assert.Throws<ArgumentOutOfRangeException>(() => storage.BombSpawns()); int[] times = storage.BombCastTimes(); Assert.Equal(4, times[71]); source.Values[0].Properties.Add(new("spawns", -3.75)); source.Values[1].Properties.Add(new("spawns", 5));
        Assert.Equal(new[] { -3, 5 }, storage.BombSpawns().Skip(70).Take(2).ToArray()); Assert.Same(times, storage.BombCastTimes()); Assert.Equal(3, source.Reads);
    }
    /// <summary>Native/정의/188TYPE가 없으면 선택 위치에서 실패하며 넘친 block도 거부한다.</summary>
    [Fact]
    public void MissingNativeSourceAndWrongPhysicalRangesStayExplicit()
    {
        var source = new Source(); source.Values.Add(Definition(1, 2)); Assert.Throws<InvalidOperationException>(() => Storage(source, false).BombSpawns()); Assert.Throws<InvalidOperationException>(() => Storage(null).BombCastTimes()); Assert.Throws<InvalidOperationException>(() => Storage(new TypesOnly()).BombSpawns()); Assert.Throws<InvalidOperationException>(() => Storage(source, count: 187).BombSpawns()); Assert.Equal(0, source.Reads);
        source.Values.Clear();
        // 118개의 실제TYPE70..187 뒤119번째 block은 물리188DWORD를 벗어난다.
        for (int i = 0; i < 119; i++) source.Values.Add(Definition(i, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Storage(source).BombSpawns());
    }
}
