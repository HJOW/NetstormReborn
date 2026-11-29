using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Session의 저장 Deck/생산 재계산/난수/변환표와 실패 효과를 함께 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 실제 자산 장면에 생산/Deck 부모를 연결한다.</summary>
public sealed partial class HostSessionNewFortTests
{
    /// <summary>실제 생산 부모를 설치하고 이번 입력에서 선택하지 않는 외부 UI/음향 효과는 명시 거부한다.</summary>
    private static ClientStateResources FortDeckScene(Scene scene)
    {
        scene.Session.OwnerMode.Fort = true; scene.Session.OwnerMode.Battle = false;
        scene.Session.BuildFlareWorldDevices((_, _, _, _) => throw new InvalidOperationException("Deck 검사에서 미선택 음향"));
        scene.Session.BuildProductionWorldDevices(new()
        {
            ConfigInt = _ => 0, Gump = _ => throw new InvalidOperationException("Deck 검사에서 미선택 Gump"),
            Handle = (_, _, _, _) => throw new InvalidOperationException("Deck 검사에서 미선택 Gump 호출"),
            Command = (_, _, _) => throw new InvalidOperationException("Deck 검사에서 미선택 UI 명령"),
            Log = (_, _) => throw new InvalidOperationException("Deck 검사에서 미선택 로그"),
        });
        return new();
    }
    /// <summary>선택한 같은 실제 Deck의 현재 집계DWORD를 읽는다.</summary>
    private static uint DeckWord(Scene scene, uint token, int at) => BinaryPrimitives.ReadUInt32LittleEndian(scene.Session.WorldProductionDeck.Bytes(token).Span[at..]);

    /// <summary>TypeNames가 current를 바꿔도 최초 Deck stream에서 두 저장 항목을 읽고 실제 생산 재계산/표 반납을 수행한다.</summary>
    [Fact]
    public void ExistingDeckUsesCapturedStreamAndActualProductionRefresh()
    {
        using var scene = new Scene(true); ClientStateResources resources = FortDeckScene(scene); var session = scene.Session;
        scene.Snapshot.Surface.Storage.Types[75].Name = "AB"; scene.Snapshot.Surface.Storage.Types[76].Name = "CD";
        session.Templates.WriteSection(session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(0x4241, 0x4443));
        session.Templates.WriteSection(session.Templates.CreateSection(1, "Deck"), new byte[] { 2, 0, 7, 1, 19, 1, 11, 1, 23 });
        uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value; var expected = new GameRandom(session.Game.State()); uint seed = expected.Next(10000);
        session.ReadExistingFortDeck(1, resources.FortTypeConversion); uint token = session.WorldProductionDeck.Get(1);
        Assert.Equal(seed, DeckWord(scene, token, 344)); Assert.Equal(expected.State(), session.Game.State()); Assert.Equal(1u, DeckWord(scene, token, 348) & 1);
        Assert.Equal("TypeNames", session.Templates.CurrentSection(1)); Assert.Equal(0u, resources.FortTypeConversion.Current());
        Assert.Throws<ArgumentOutOfRangeException>(() => resources.FortTypeConversion.Bytes(1));
        Assert.Equal(0u, DeckWord(scene, token, 332)); Assert.Equal(0u, DeckWord(scene, token, 336));
        Assert.Equal(new byte[] { 76, 11, 255, 23, 0, 76, 11, 255, 23, 0 }, session.WorldProductionDeck.Bytes(token).Span[..10].ToArray());
        Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(session.NativeLoaded);
    }

    /// <summary>빈 Deck은 실제 Clear/Open만 실행하고 기존 현재 변환표/TypeNames/생산 갱신을 건드리지 않는다.</summary>
    [Fact]
    public void EmptyExistingDeckKeepsCurrentConversionAndUsesOneSharedRandom()
    {
        using var scene = new Scene(true); ClientStateResources resources = FortDeckScene(scene); var session = scene.Session;
        uint conversion = resources.FortTypeConversion.Allocate(255); resources.FortTypeConversion.Current() = conversion; resources.FortTypeConversion.Bytes(conversion).Fill(77);
        uint token = session.WorldProductionDeck.Get(1); session.WorldProductionDeck.Append(token, 75, 7);
        var expected = new GameRandom(session.Game.State()); uint seed = expected.Next(10000);
        session.ReadExistingFortDeck(1, resources.FortTypeConversion);
        Assert.Equal(0u, DeckWord(scene, token, 332)); Assert.Equal(seed, DeckWord(scene, token, 344)); Assert.Equal(expected.State(), session.Game.State());
        Assert.Equal(conversion, resources.FortTypeConversion.Current()); Assert.Equal(77, resources.FortTypeConversion.Bytes(conversion)[0]);
        Assert.Equal("Deck", session.Templates.CurrentSection(1)); Assert.False(session.NativeLoaded);
    }

    /// <summary>현재 FullDeck은 같은 TYPE/너겟/간헐천 예외와 Open 뒤 공유 난수를 사용하고 저장 TypeNames를 읽지 않는다.</summary>
    [Fact]
    public void FullExistingDeckUsesActualTypesAndSameRandomAfterOpen()
    {
        using var scene = new Scene(true); ClientStateResources resources = FortDeckScene(scene); var session = scene.Session;
        // 원시 TYPE 입력의 세 group만 전체 Deck 포함 조건으로 둔다.
        foreach (OriginalTypeRecord type in scene.Snapshot.Surface.Storage.Types) { type.Group = 10; type.Flags2 = 0; }
        scene.Snapshot.Surface.Storage.Types[0].Group = 9; scene.Snapshot.Surface.Storage.Types[71].Group = 9; scene.Snapshot.Surface.Storage.Types[72].Group = 9;
        session.GameAux.NuggetTypeBox.Value = uint.MaxValue; session.GameAux.GeyserTypeBox.Value = uint.MaxValue; session.Gameplay.FullDeckBox.Value = 1;
        uint conversion = resources.FortTypeConversion.Allocate(255); resources.FortTypeConversion.Current() = conversion;
        var expected = new GameRandom(session.Game.State()); uint seed = expected.Next(10000);
        uint a = expected.Next(5), b = expected.Next(5), c = expected.Next(5);
        session.ReadExistingFortDeck(1, resources.FortTypeConversion); uint token = session.WorldProductionDeck.Get(1);
        Assert.Equal(3u, DeckWord(scene, token, 332)); Assert.Equal(a + b + c, DeckWord(scene, token, 336)); Assert.Equal(0u, DeckWord(scene, token, 340));
        Assert.Equal(new byte[] { 0, (byte)a, 1, 255, 0, 71, (byte)b, 1, 255, 0, 72, (byte)c, 1, 255, 0 }, session.WorldProductionDeck.Bytes(token).Span[..15].ToArray());
        Assert.Equal(seed, DeckWord(scene, token, 344)); Assert.Equal(expected.State(), session.Game.State()); Assert.Equal(conversion, resources.FortTypeConversion.Current());
        Assert.Equal("Deck", session.Templates.CurrentSection(1)); Assert.False(session.NativeLoaded);
    }

    /// <summary>저장 unsigned power128은 실제 Entry 저장 뒤 원문 축소 진단으로 중단하며 미집계 항목/현재표/Open을 유지한다.</summary>
    [Fact]
    public void ExistingDeckPowerAssertionKeepsEntryConversionAndOpen()
    {
        using var scene = new Scene(true); ClientStateResources resources = FortDeckScene(scene); var session = scene.Session;
        scene.Snapshot.Surface.Storage.Types[75].Name = "AB";
        session.Templates.WriteSection(session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(0x4241));
        session.Templates.WriteSection(session.Templates.CreateSection(1, "Deck"), new byte[] { 1, 0, 7, 128, 19 });
        uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value; var error = Assert.Throws<InvalidOperationException>(() => session.ReadExistingFortDeck(1, resources.FortTypeConversion));
        Assert.Contains("47", error.Message); uint token = session.WorldProductionDeck.Get(1);
        Assert.Equal(new byte[] { 75, 7, 128, 19, 0 }, session.WorldProductionDeck.Bytes(token).Span[..5].ToArray());
        Assert.Equal(0u, DeckWord(scene, token, 332)); Assert.Equal(0u, DeckWord(scene, token, 336)); Assert.Equal(1u, DeckWord(scene, token, 348) & 1);
        Assert.NotEqual(0u, resources.FortTypeConversion.Current()); Assert.Equal(75, resources.FortTypeConversion.Bytes(resources.FortTypeConversion.Current())[0]);
        Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(session.NativeLoaded);
    }

    /// <summary>중첩 TypeNames 진단에서는 두 원문 cleanup이 실제 깊이를 반납하고 기존pointer와 앞선 Clear/Open을 보존한다.</summary>
    [Fact]
    public void ExistingDeckNestedTypeNamesAssertionUnwindsBothDepths()
    {
        using var scene = new Scene(true); ClientStateResources resources = FortDeckScene(scene); var session = scene.Session;
        session.Templates.WriteSection(session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(1));
        session.Templates.WriteSection(session.Templates.CreateSection(1, "Deck"), new byte[] { 1, 75, 7, 1, 19 });
        uint conversion = resources.FortTypeConversion.Allocate(255); resources.FortTypeConversion.Current() = conversion;
        uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value; var before = session.Game.State();
        Assert.Contains("608", Assert.Throws<InvalidOperationException>(() => session.ReadExistingFortDeck(1, resources.FortTypeConversion)).Message);
        Assert.Equal(conversion, resources.FortTypeConversion.Current()); Assert.Equal(0u, DeckWord(scene, session.WorldProductionDeck.Get(1), 332));
        Assert.NotEqual(before, session.Game.State()); Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(session.NativeLoaded);
    }

    /// <summary>실제 생산 모듈이 미설치이면 선택된 Deck getter에서 실패하며 난수/변환표를 소비하거나 적재 성공으로 바꾸지 않는다.</summary>
    [Fact]
    public void ExistingDeckMissingProductionRejectsAtSelectedBoundary()
    {
        using var scene = new Scene(true); var resources = new ClientStateResources(); uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value, random = scene.Session.Game.State();
        Assert.Throws<InvalidOperationException>(() => scene.Session.ReadExistingFortDeck(1, resources.FortTypeConversion));
        Assert.Equal(random, scene.Session.Game.State()); Assert.Equal(0u, resources.FortTypeConversion.Current());
        Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }
}
