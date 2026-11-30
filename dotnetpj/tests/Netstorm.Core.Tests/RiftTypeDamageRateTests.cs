using Netstorm.Assets;
using Netstorm.Core.Original;

// cpppj/tests/RiftTypeTests.cpp의 실제두판본217정의·초기0·순서있는숫자저장을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>hpPerSec와PATCH전용signed모드/float공중피해를 실제원본선언과 비교한다.</summary>
public sealed class RiftTypeDamageRateTests
{
    /// <summary>보호원본이 있는 실제저장소 루트를읽기전용으로 찾는다.</summary>
    private static string Root()
    {
        // 실제원본 경계까지 부모를따라가며 파일을수정하지 않는다.
        for (DirectoryInfo? current = new(AppContext.BaseDirectory); current is not null; current = current.Parent) if (File.Exists(Path.Combine(current.FullName, "originals", "Netstorm.exe"))) return current.FullName;
        throw new DirectoryNotFoundException("보호원본 루트 없음");
    }
    /// <summary>누락/기본0만 비교하지 않고 실제비영 자산선언과 내장초기0을 확인한다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078)] [InlineData(OriginalEdition.Cd1072)]
    public void ProtectedDamageRatesMatchEveryOriginalAsset(OriginalEdition edition)
    {
        string path = Path.Combine(Root(), edition == OriginalEdition.Patch1078 ? "originals" : "originalCD", edition == OriginalEdition.Patch1078 ? "netstorm.tarc" : "NETSTORM.TARC"); TaffArchive archive = TaffArchive.Open(path); IReadOnlyList<string> order = RiftTypeLoadOrder.Get(edition); List<RiftTypeSource> sources = []; List<RiftTypeDefinition> definitions = [];
        // 기대값의원본선언을타입표와독립해서읽는다.
        foreach (string name in order) { Assert.True(archive.TryFind("d/" + name + ".type", out TaffEntry entry)); var definition = RiftTypeDefinition.Parse(OriginalText.DecodeWindows1252(archive.Read(entry))); definitions.Add(definition); sources.Add(new(name, definition)); }
        var table = new RiftTypeTable(edition, sources); int positive = 0, airEnabled = 0, airPositive = 0;
        // 두판본의모든217정의를빠짐없이방문하고순수숫자선언과비교한다.
        for (int block = 0; block < definitions.Count; block++)
        {
            OriginalTypeRecord actual = table.Types[block + 70]; float expected = (float)(definitions[block].Number("hpPerSec") ?? 0); Assert.Equal(BitConverter.SingleToUInt32Bits(expected), BitConverter.SingleToUInt32Bits(actual.DamagePerSecond)); if (expected > 0) positive++;
            int mode = edition == OriginalEdition.Patch1078 ? (int)(definitions[block].Number("useairdamage") ?? 0) : 0; float rate = edition == OriginalEdition.Patch1078 ? (float)(definitions[block].Number("airdamage") ?? 0) : 0; Assert.Equal(mode, actual.UseAirDamage); Assert.Equal(BitConverter.SingleToUInt32Bits(rate), BitConverter.SingleToUInt32Bits(actual.AirDamagePerSecond)); if (mode != 0) airEnabled++; if (rate > 0) airPositive++;
            OriginalTypeRecord copy = actual.Clone(); Assert.Equal(actual.DamagePerSecond, copy.DamagePerSecond); Assert.Equal(actual.UseAirDamage, copy.UseAirDamage); Assert.Equal(actual.AirDamagePerSecond, copy.AirDamagePerSecond);
        }
        Assert.True(positive > 0); Assert.Equal(edition == OriginalEdition.Patch1078 ? 15f : 10f, table.Types[71].DamagePerSecond); Assert.Equal(edition == OriginalEdition.Patch1078 ? 1 : 0, airEnabled); Assert.Equal(airEnabled, airPositive);
        // 원문내장타입의미지정세필드는초기0을유지한다.
        for (int type = 0; type < 70; type++) { Assert.Equal(0, table.Types[type].DamagePerSecond); Assert.Equal(0, table.Types[type].UseAirDamage); Assert.Equal(0, table.Types[type].AirDamagePerSecond); }
    }
    /// <summary>대소문자/중복속성의float저장과signed절삭·CD미지원 경계를 보존한다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078)] [InlineData(OriginalEdition.Cd1072)]
    public void OrderedDamageStoresKeepBitsAndCdUnsupportedFields(OriginalEdition edition)
    {
        var empty = RiftTypeDefinition.Parse("typename empty {} A00:default:\"a.gif\"#0;"); var changed = RiftTypeDefinition.Parse("typename damage { hpPerSec=3.25; HpPeRsEc=-7.5; useairdamage=2.9; USEAIRDAMAGE=-1.75; airdamage=3.25; AIRDAMAGE=-7.5; } A00:default:\"a.gif\"#0;"); var sources = RiftTypeLoadOrder.Get(edition).Select((name, index) => new RiftTypeSource(name, index == 0 ? changed : empty)).ToArray(); var table = new RiftTypeTable(edition, sources);
        Assert.Equal(0xc0f00000u, BitConverter.SingleToUInt32Bits(table.Types[70].DamagePerSecond)); Assert.Equal(edition == OriginalEdition.Patch1078 ? -1 : 0, table.Types[70].UseAirDamage); Assert.Equal(edition == OriginalEdition.Patch1078 ? 0xc0f00000u : 0, BitConverter.SingleToUInt32Bits(table.Types[70].AirDamagePerSecond)); Assert.Equal(0, table.Types[71].DamagePerSecond); Assert.Equal(0, table.Types[71].UseAirDamage); Assert.Equal(0, table.Types[71].AirDamagePerSecond);
    }
}
