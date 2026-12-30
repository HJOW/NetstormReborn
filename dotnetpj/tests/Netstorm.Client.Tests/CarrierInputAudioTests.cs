// 운반체 음향표가 자산 정의의 move·drop 이름을 소리 핸들로 바꾸는지 창 없이 검증한다.
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 CarrierInputAudioTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 실제 자산 정의와 소리 이름표를 빌리는 운반체 음향 집중 검사다.
public sealed class CarrierInputAudioTests
{
    /// <summary>같은 정의를 읽을 수 있는 최소 .type 원문이다.</summary>
    private static RiftTypeDefinition Define(string body) => RiftTypeDefinition.Parse("typename probe { " + body + " } A00:default:\"a.gif\"#0;");

    /// <summary>자산 정의를 TYPE 번호로 바꿔 음향을 조회한다.</summary>
    [Fact]
    public void Build_MapsDefinitionsToTypes()
    {
        IReadOnlyList<RiftTypeDefinition> definitions = [Define("moveSound = \"m.wav\"; dropSound = \"d.wav\";"), Define("moveSound = \"m2.wav\";")];
        List<string?> lookedUp = [];
        IReadOnlyList<CarrierInputType> audio = CarrierInputAudio.Build(definitions, 72, name => { lookedUp.Add(name); return (uint)(100 + lookedUp.Count); });
        Assert.Equal(72, audio.Count);
        // 내장 타입 70개에는 이동 소리가 없는지 확인한다.
        for (int type = 0; type < 70; type++) Assert.Equal(0u, audio[type].MoveSound);
        Assert.Equal(101u, audio[70].MoveSound);
        Assert.Equal(102u, audio[70].DropSound);
        Assert.Equal(103u, audio[71].MoveSound);
        Assert.Equal(0u, audio[71].DropSound);
        Assert.Equal(["m.wav", "d.wav", "m2.wav"], lookedUp);
    }

    /// <summary>없는 이름은 조회 없이 0이다.</summary>
    [Fact]
    public void Build_MissingNamesYieldZeroWithoutLookup()
    {
        IReadOnlyList<RiftTypeDefinition> definitions = [Define("")];
        int calls = 0;
        IReadOnlyList<CarrierInputType> audio = CarrierInputAudio.Build(definitions, 71, name => { calls++; return 1; });
        Assert.Equal(0u, audio[70].MoveSound);
        Assert.Equal(0u, audio[70].DropSound);
        Assert.Equal(0, calls);
    }

    /// <summary>표 밖 자산 TYPE는 건너뛴다.</summary>
    [Fact]
    public void Build_SkipsTypesBeyondTable()
    {
        IReadOnlyList<RiftTypeDefinition> definitions = [Define("moveSound = \"m.wav\"; dropSound = \"d.wav\";")];
        int calls = 0;
        IReadOnlyList<CarrierInputType> audio = CarrierInputAudio.Build(definitions, 70, name => { calls++; return 1; });
        Assert.Equal(70, audio.Count);
        Assert.Equal(0, calls);
    }

    /// <summary>음수 TYPE 수는 거부한다.</summary>
    [Fact]
    public void Build_RejectsNegativeTypeCount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarrierInputAudio.Build([], -1, _ => 0));
    }
}
