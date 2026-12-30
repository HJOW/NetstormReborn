// H-1f4b 짧은 State의 TypeNames 단독 호출: 원문과 같은 실패로 판정하고 집중 검사로 고정한다.
// 2026-12-07 1.868에서 H-1f4b용으로 추가했다. 근거: cpppj o/RawFortSnapshotBasics.cpp 37~40행의
// MissingNamesTemplate 판정과 State+17 길이 관문, docs/dotnet-canon-1234-20261129.md의 원문 엄격 순서 판정이다.
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using static Netstorm.Client.Tests.TemplateStorageTestSupport;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostFortTypeNamesStandaloneTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 실제 Fort 선행(Template 적재·State 확장) 없이 TypeNames를 단독 호출하면 원문과 같은 진단으로 실패한다.
public sealed class HostFortTypeNamesStandaloneTests
{
    /// <summary>실제 Template 헤더 없이 단독 호출하면 원문 MissingNamesTemplate 진단으로 실패한다.</summary>
    [Fact]
    public void StandaloneTypeNamesWithoutFortHeadersFailsWithOriginalDiagnostic()
    {
        var game = new ClientGameplayGlobals();
        var templates = new CampaignTemplateStorage();
        var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => throw new IOException("저장 중 시각 조회 금지"));
        surface.BindDisplayDiagnostics((text, file, line) => throw new IOException($"{text}:{file}:{line:x}"));
        surface.Storage.Types.AddRange(Enumerable.Range(0, 188).Select(index => new OriginalTypeRecord { Name = $"type{index}" }));
        var save = new NativeFortSnapshot(surface, templates, _ => 0);
        var failure = Assert.Throws<IOException>(() => save.TypeNames(1));
        Assert.Contains("tm", failure.Message);
        Assert.Contains("Template.cpp", failure.Message);
        Assert.Contains("24a", failure.Message);
    }

    /// <summary>Template 적재 뒤 State가 비어 있으면 조용히 빈 TypeNames로 복귀한다.</summary>
    /// <remarks>
    /// 실제 Fort 선행(InstallFile)까지만 있고 State 확장이 없으면 현재 State가 비어 있어
    /// 원문과 같이 저장을 건너뛴다. 버퍼·플래그를 합성해 통과시키지 않는다.
    /// </remarks>
    [Fact]
    public void StandaloneTypeNamesWithEmptyStateReturnsWithoutWriting()
    {
        var game = new ClientGameplayGlobals();
        var templates = new CampaignTemplateStorage();
        var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => throw new IOException("저장 중 시각 조회 금지"));
        surface.BindDisplayDiagnostics((text, file, line) => throw new IOException($"{text}:{file}:{line:x}"));
        surface.Storage.Types.AddRange(Enumerable.Range(0, 188).Select(index => new OriginalTypeRecord { Name = $"type{index}" }));
        game.Player.TemplateOwner = 1;
        templates.Install(1, EmptyFort(), "probe.fort");
        var save = new NativeFortSnapshot(surface, templates, _ => 0);
        save.TypeNames(1);
        Assert.Empty(templates.Template(1).Section("TypeNames").ToArray());
    }
}
