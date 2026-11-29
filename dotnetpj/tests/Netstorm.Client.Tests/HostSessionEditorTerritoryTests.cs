using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 현재 Template의 실제120BYTE와 State/owner 재조회·실패 prefix를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>신규 manager의 같은 저장소에서 지역 읽기/회복과 Notify 분리를 확인한다.</summary>
public sealed partial class HostSessionNewFortTests
{
    /// <summary>일곱 기록만 battle bit4를 가진 독립120BYTE 입력을 구성한다.</summary>
    private static byte[] TerritoryInput()
    {
        byte[] records = Enumerable.Range(0, 120).Select(value => (byte)(value + 10)).ToArray();
        // 다른 다섯 필드와 flags의 나머지 비트는 알려진 입력으로 보존한다.
        for (int index = 0; index < 20; index++) records[index * 6 + 1] = index % 3 == 0 ? (byte)0x85 : (byte)0x81;
        return records;
    }
    /// <summary>실제 고정 슬롯에120BYTE와 알려진28BYTE State를 설치한다.</summary>
    private static void TerritoryScene(Scene scene, uint slot, byte[] records)
    {
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(slot, "Territory"), records);
        scene.Session.Templates.InitializeState(slot, Enumerable.Repeat((byte)0xff, 28).ToArray());
    }

    /// <summary>World 없이 같은 현재 stream을120BYTE 읽고pos를 기록하며 SP/난수/깊이/적재 상태를 바꾸지 않는다.</summary>
    [Fact]
    public void ExistingTerritoryReaderUsesActualTemplateCursorAndSharedLifetime()
    {
        using var scene = new Scene(true); byte[] input = TerritoryInput(), output = new byte[120]; TerritoryScene(scene, 1, input);
        uint random = scene.Session.Game.State(), depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value, sp = scene.Session.Sp.Get(1);
        scene.Session.ReadExistingFortTerritory(1, output);
        Assert.Equal(input, output); Assert.Equal(120u, scene.Session.Templates.Territory(1).Position); Assert.Equal("Territory", scene.Session.Templates.CurrentSection(1));
        Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.Equal(random, scene.Session.Game.State()); Assert.Equal(sp, scene.Session.Sp.Get(1)); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>매 flags의 bit4만 지우고 같은 현재 State 첫BYTE만 회복하며 Notify/파일 저장은 호출하지 않는다.</summary>
    [Fact]
    public void EditorTerritoryRecoveryWritesActualRecordsAndSameStateOnly()
    {
        using var scene = new Scene(true); byte[] input = TerritoryInput(), expected = input.ToArray(); TerritoryScene(scene, 1, input);
        // 기대 입력의 flags에서만 알려진 battle bit4를 지운다.
        for (int index = 0; index < 20; index++) expected[index * 6 + 1] &= 0xfb;
        int logs = 0; scene.Session.RecoverEditorTerritory((kind, text) => { Assert.Equal(29u, kind); Assert.Equal("Territory recovered from Battle!\n", text); logs++; });
        Assert.Equal(7, logs); Assert.Equal(expected, scene.Section("Territory")); Assert.Equal(0xfb, scene.Session.CurrentPlayerTemplateState(1).Span[0]);
        Assert.All(scene.Session.CurrentPlayerTemplateState(1).Span[1..28].ToArray(), value => Assert.Equal(0xff, value));
        Assert.Empty(scene.Session.PlayerTemplateMarks); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>로그가 owner를 바꾸면 읽기는 기존 슬롯, 쓰기와 State는 새 현재 슬롯을 사용한다.</summary>
    [Fact]
    public void EditorTerritoryRecoveryRereadsOwnerBeforeWriteAndState()
    {
        using var scene = new Scene(true); byte[] input = TerritoryInput(); TerritoryScene(scene, 1, input);
        NewFortManagerDevices.CreateNewEditorFortManager(scene.Session.Templates, scene.Workspace.Files, 2, scene.Workspace.Files.ResolvePath("other-territory.fort"), 0);
        TerritoryScene(scene, 2, new byte[120]); int logs = 0;
        scene.Session.RecoverEditorTerritory((_, _) => { logs++; scene.Session.MissionPlayer.TemplateOwner = 2; });
        Assert.Equal(7, logs); Assert.Equal(input, scene.Section("Territory"));
        Assert.Equal(0xff, scene.Session.CurrentPlayerTemplateState(1).Span[0]); Assert.Equal(0xfb, scene.Session.CurrentPlayerTemplateState(2).Span[0]);
        Assert.Equal(0x81, scene.Session.Templates.Template(2).Section("Territory")[1]); Assert.Empty(scene.Session.PlayerTemplateMarks);
    }

    /// <summary>로그 부재/명시 중단은 이미 읽은cursor를 보존하고 실제 기록/State 쓰기를 실행하지 않는다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EditorTerritoryLogFailureKeepsReadCursorWithoutWriting(bool supplied)
    {
        using var scene = new Scene(true); byte[] input = TerritoryInput(); TerritoryScene(scene, 1, input);
        if (supplied) Assert.Throws<IOException>(() => scene.Session.RecoverEditorTerritory((_, _) => throw new IOException("로그 중단")));
        else Assert.Throws<InvalidOperationException>(() => scene.Session.RecoverEditorTerritory(null));
        Assert.Equal(input, scene.Section("Territory")); Assert.Equal(120u, scene.Session.Templates.Territory(1).Position);
        Assert.Equal(0xff, scene.Session.CurrentPlayerTemplateState(1).Span[0]); Assert.Empty(scene.Session.PlayerTemplateMarks);
    }

    /// <summary>battle bit가 없는 입력도 State를 회복하며 로그 callback을 요구하지 않는다.</summary>
    [Fact]
    public void EditorTerritoryWithoutBattleFlagsStillRecoversState()
    {
        using var scene = new Scene(true); TerritoryScene(scene, 1, new byte[120]); scene.Session.RecoverEditorTerritory(null);
        Assert.Equal(new byte[120], scene.Section("Territory")); Assert.Equal(0xfb, scene.Session.CurrentPlayerTemplateState(1).Span[0]);
        Assert.Empty(scene.Session.PlayerTemplateMarks); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>잘못된폭/manager/반납 경계는 출력·깊이·기록을 성공으로 바꾸지 않는다.</summary>
    [Fact]
    public void ExistingTerritoryRejectsInvalidOutputMissingManagerAndReleasedSession()
    {
        using var scene = new Scene(true, manager: false); byte[] output = Enumerable.Repeat((byte)0xa5, 120).ToArray();
        Assert.Throws<ArgumentException>(() => scene.Session.ReadExistingFortTerritory(1, new byte[119]));
        Assert.Contains("MissingTerritoryTemplate", Assert.Throws<InvalidOperationException>(() => scene.Session.ReadExistingFortTerritory(1, output)).Message);
        Assert.All(output, value => Assert.Equal(0xa5, value)); scene.Session.ReleasePlayerRecordViews();
        Assert.Throws<InvalidOperationException>(() => scene.Session.RecoverEditorTerritory((_, _) => throw new IOException("미선택 로그")));
        Assert.Equal(0u, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
    }
}
