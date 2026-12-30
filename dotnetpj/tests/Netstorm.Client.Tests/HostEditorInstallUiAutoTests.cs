// 제품 Editor 설치 UI의 CarrierDrop 단계가 checkpoint 뒤 실제 Game 준비를 원문 위치에서 부르는지 검증한다.
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HostEditorInstallUiAutoTests 형식이 있다.
namespace Netstorm.Client.Tests;

// H-1f1b21b3 UI 준비 자동 호출을 검사한다. 2026-12-02 H-1f1b21b3에서 추가됐다.
// 생성자에서 만드는 실제 SDL 숨김 창의 전체 수명을 직렬 실행한다.
[Collection("ErrorLogSerial")]
public sealed class HostEditorInstallUiAutoTests
{
    /// <summary>4x2 화면으로 입력과 프레임 구동기만 갖춘 최소 게임 객체를 만든다.</summary>
    private static ClientHostGame MinimalGame()
    {
        var screen = new Screen(4, 2);
        var driver = new HostFrameDriver(screen, new InputQueue());
        var options = HostOptions.Parse([]);
        var game = new ClientHostGame(driver, options);
        return game;
    }

    /// <summary>CarrierDrop 이외의 UI 준비 단계가 호출되면 이름만 기록하는 훅을 만든다.</summary>
    private static HostEditorUiPreparationHooks Others(List<string> trace) => new()
    {
        Devastation = () => trace.Add("devastation"), CarrierDrop = () => trace.Add("carrier-stub"),
        PriestPrayer = () => trace.Add("prayer"), Builder = () => trace.Add("builder"),
        Placement = () => trace.Add("placement"), Cursor = () => trace.Add("cursor"),
    };

    /// <summary>여섯 단계 모두 호출자의 대리 장치 대신 실제 Game 준비로 잇는다.</summary>
    [Fact]
    public void ProductDevicesKeepFiveStepsAndWrapCarrierDrop()
    {
        using var game = MinimalGame();
        var trace = new List<string>();
        var others = Others(trace);
        var built = game.BuildNativeEditorInstallUiDevices(others);
        Assert.NotSame(others.Devastation, built.Devastation);
        Assert.NotSame(others.CarrierDrop, built.CarrierDrop);
        Assert.NotSame(others.PriestPrayer, built.PriestPrayer); Assert.NotSame(others.Placement, built.Placement);
        Assert.NotSame(others.Cursor, built.Cursor); Assert.NotSame(others.Builder, built.Builder);
    }

    /// <summary>Devastation 단계도 같은 실제 Game 준비 관문에 닿고 호출자 장치를 실행하지 않는다.</summary>
    [Fact]
    public void WrappedDevastationReachesActualGamePreparationGuard()
    {
        using var game = MinimalGame();
        var trace = new List<string>();
        var built = game.BuildNativeEditorInstallUiDevices(Others(trace));
        var direct = Assert.Throws<InvalidOperationException>(() => game.PrepareNativeDevastationWorld());
        var wrapped = Assert.Throws<InvalidOperationException>(() => built.Devastation!());
        Assert.Equal(direct.Message, wrapped.Message);
        Assert.Equal("Devastation 준비의 실제 Session 미설치", wrapped.Message);
        Assert.Empty(trace);
    }

    /// <summary>감싼 CarrierDrop은 탐침의 명시 호출 없이 같은 실제 Game 준비 가드에 닿는다.</summary>
    [Fact]
    public void WrappedCarrierDropReachesActualGamePreparationGuard()
    {
        using var game = MinimalGame();
        var trace = new List<string>();
        var built = game.BuildNativeEditorInstallUiDevices(Others(trace));
        var direct = Assert.Throws<InvalidOperationException>(() => game.PrepareNativeCarrierDropWorld());
        var wrapped = Assert.Throws<InvalidOperationException>(() => built.CarrierDrop!());
        Assert.Equal(direct.Message, wrapped.Message);
        Assert.Equal("운반물 준비의 실제 Session 미설치", wrapped.Message);
        Assert.Empty(trace);
    }

    /// <summary>감싼 PriestPrayer도 탐침의 명시 호출 없이 같은 실제 Game 준비 가드에 닿는다.</summary>
    [Fact]
    public void WrappedPriestPrayerReachesActualGamePreparationGuard()
    {
        using var game = MinimalGame();
        var trace = new List<string>();
        var built = game.BuildNativeEditorInstallUiDevices(Others(trace));
        var direct = Assert.Throws<InvalidOperationException>(() => game.PrepareNativePriestPrayerWorld());
        var wrapped = Assert.Throws<InvalidOperationException>(() => built.PriestPrayer!());
        Assert.Equal(direct.Message, wrapped.Message);
        Assert.Equal("기도 준비의 실제 Session 미설치", wrapped.Message);
        Assert.Empty(trace);
    }

    /// <summary>감싼 Placement도 탐침의 명시 호출 없이 같은 실제 Game 준비 가드에 닿는다.</summary>
    [Fact]
    public void WrappedPlacementReachesActualGamePreparationGuard()
    {
        using var game = MinimalGame();
        var trace = new List<string>();
        var built = game.BuildNativeEditorInstallUiDevices(Others(trace));
        var direct = Assert.Throws<InvalidOperationException>(() => game.PrepareNativePlacementWorld());
        var wrapped = Assert.Throws<InvalidOperationException>(() => built.Placement!());
        Assert.Equal(direct.Message, wrapped.Message);
        Assert.Equal("배치 준비의 실제 Session 미설치", wrapped.Message);
        Assert.Empty(trace);
    }

    /// <summary>감싼 Cursor도 탐침의 명시 호출 없이 같은 실제 Game 준비 가드에 닿는다.</summary>
    [Fact]
    public void WrappedCursorReachesActualGamePreparationGuard()
    {
        using var game = MinimalGame();
        var trace = new List<string>();
        var built = game.BuildNativeEditorInstallUiDevices(Others(trace));
        var direct = Assert.Throws<InvalidOperationException>(() => game.PrepareNativeCursorWorld());
        var wrapped = Assert.Throws<InvalidOperationException>(() => built.Cursor!());
        Assert.Equal(direct.Message, wrapped.Message);
        Assert.Equal("커서 준비의 실제 Session 미설치", wrapped.Message);
        Assert.Empty(trace);
    }

    /// <summary>감싼 Builder도 탐침의 명시 호출 없이 같은 실제 Game 준비 가드에 닿는다.</summary>
    [Fact]
    public void WrappedBuilderReachesActualGamePreparationGuard()
    {
        using var game = MinimalGame();
        var trace = new List<string>();
        var built = game.BuildNativeEditorInstallUiDevices(Others(trace));
        var direct = Assert.Throws<InvalidOperationException>(() => game.PrepareNativeBuilderWorld());
        var wrapped = Assert.Throws<InvalidOperationException>(() => built.Builder!());
        Assert.Equal(direct.Message, wrapped.Message);
        Assert.Equal("Builder 준비의 실제 Session 미설치", wrapped.Message);
        Assert.Empty(trace);
    }

    /// <summary>전체 설치 경로는 같은 Game 소유 검사를 먼저 통과해야 원문 UI 부모에 닿는다.</summary>
    [Fact]
    public void InstallPathRequiresSameGameOwnedSessionFirst()
    {
        using var game = MinimalGame();
        var session = new HostSession(new Kernel(), new GameRandom(1), new CrtRandom(2));
        try
        {
            var trace = new List<string>();
            var error = Assert.Throws<InvalidOperationException>(() => game.InstallNativeEditorInstallUi(
                session, session.LocalState, new InputQueue(), new ExistingEditorAfterCheckpointEffects(), Others(trace), () => trace.Add("ui")));
            Assert.Equal("Editor 파일의 같은 실제 Game 소유 설치 전 Session 필요", error.Message);
            Assert.Empty(trace);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
