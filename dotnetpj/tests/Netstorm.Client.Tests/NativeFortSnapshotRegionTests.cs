using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using static Netstorm.Client.Tests.TemplateStorageTestSupport;

// 실제 장기 해시/지도와 기존 섹션의 객체·영역 저장 결과 및 중도 실패 효과를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 저장 장치의 공간 조회와120바이트 기록 경계를 확인한다.</summary>
public sealed partial class NativeFortSnapshotTests
{
    /// <summary>현재 섬0의 존재/활동/현재 소유자/지역만 명시 입력한다.</summary>
    private static void Island(Scene scene, byte region = 0)
    {
        Span<byte> records = scene.Surface.Storage.Islands.Records;
        BinaryPrimitives.WriteInt32LittleEndian(records, 1);
        BinaryPrimitives.WriteUInt32LittleEndian(records[8..], 1);
        BinaryPrimitives.WriteUInt32LittleEndian(records[12..], 1);
        records[16] = region; records[17] = 1;
        scene.Surface.Storage.Chunks.At(0, 0).Island = 0;
    }
    /// <summary>같은 실제 표면0과 객체1의 공간 해시 및 raw 슬롯을 명시 입력한다.</summary>
    private static void TerrainAndObject(Scene scene)
    {
        scene.Factory(5, 97, 1, 0x5070c0); scene.Factory(6, 6, 1);
        // 두 슬롯의 좌표는 동일해도 각 해시 단계에서 독립적으로 찾는다.
        for (int sid = 5; sid <= 6; sid++)
        {
            BinaryPrimitives.WriteSingleLittleEndian(scene.Raw(sid)[14..], 2);
            BinaryPrimitives.WriteSingleLittleEndian(scene.Raw(sid)[18..], 3);
            scene.Surface.Storage.Types[scene.Raw(sid)[10]].FootX = 1;
            scene.Surface.Storage.Types[scene.Raw(sid)[10]].FootY = 1;
        }
        scene.Surface.Storage.Hash.Cell(0, 2, 3) = 5;
        scene.Surface.Storage.Hash.Cell(1, 1, 1) = 6;
        scene.Surface.Storage.Links.Mission = true;
    }
    /// <summary>이름 선택으로 수명을 바꾸지 않고 실제 노드의 논리 데이터만 복사한다.</summary>
    private static byte[] Saved(Scene scene, string name)
    {
        TemplateWriteStream stream = scene.Templates.FindSection(1, name);
        Assert.NotEqual(0u, stream.Section);
        byte[] result = [];
        scene.Templates.AccessSection(stream, (fields, memory) =>
        {
            uint data = BinaryPrimitives.ReadUInt32LittleEndian(fields);
            int end = BinaryPrimitives.ReadInt32LittleEndian(fields[8..]);
            result = end == 0 ? [] : memory.Buffer!(data)[..end].ToArray();
        });
        return result;
    }
    /// <summary>원래20개 영역을 저장하고 같은 해시의 terrain 위 객체 한 개만 원문 위치/TYPE로 직렬화한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ObjectsUsesActualHashAndSharedScopeWithoutWorld(bool fort)
    {
        var scene = new Scene(false); Island(scene); TerrainAndObject(scene);
        scene.Surface.Storage.OwnerMode.Fort = fort;
        byte[] raw = scene.Raw(6).ToArray(); scene.Save.Objects(1);
        Assert.Equal(new byte[] { 2, 99, 1, 0, 0x23, 6 }, Saved(scene, "Terr00"));
        // 나머지19영역은 version만 기록한다.
        for (int region = 1; region < 20; region++) Assert.Equal(new byte[] { 2 }, Saved(scene, $"Terr{region:00}"));
        Assert.Equal(2u, scene.Templates.SerializationGlobals.Version);
        Assert.Equal(fort ? 2u : 1u, scene.Templates.SerializationGlobals.Scope);
        if (fort)
        {
            byte[] chaff = Saved(scene, "Chaff"); Assert.Equal(769, chaff.Length); Assert.Equal(2, chaff[0]);
            // 전체256청크는 각 marker와0개 count를 남기며 terrain 위 객체는 Chaff에서 제외된다.
            for (int index = 1; index < chaff.Length; index += 3) Assert.Equal(new byte[] { 99, 0, 0 }, chaff[index..(index + 3)]);
        }
        Assert.Equal(raw, scene.Raw(6).ToArray()); Assert.True(scene.Game.PlayerRecords.Records.IsEmpty);
        Assert.False(scene.Game.Borrowed()); Assert.False(scene.Surface.Storage.Borrowed());
    }
    /// <summary>실제 직렬화 장기 owner의 두 변경 가능한 mask를 현재 객체 필터/owner 쓰기에 사용한다.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ObjectsUsesCurrentBattleAndOwnerMasks(bool battleMask, bool ownerMask)
    {
        var scene = new Scene(false); Island(scene); TerrainAndObject(scene);
        scene.Surface.Storage.Links.Mission = false;
        scene.Surface.Storage.Types[6].Flags2 = 0x200; scene.Raw(6)[34] = 7;
        scene.Templates.SerializationGlobals.BattleSavedMask = battleMask ? 0x200u : 0;
        scene.Templates.SerializationGlobals.OwnerSavedMask = ownerMask ? 0x200u : 0;
        scene.Save.Objects(1);
        byte[] expected = !battleMask ? [2, 99, 0, 0] : ownerMask ? [2, 99, 1, 0, 0x23, 6, 7] : [2, 99, 1, 0, 0x23, 6];
        Assert.Equal(expected, Saved(scene, "Terr00"));
    }
    /// <summary>첫 manager 진단의 정상 복귀로 바뀐 현재 TemplateOwner와 새 manager를 실제 읽기 위치에서 사용한다.</summary>
    [Fact]
    public void ObjectsReadsOwnerAfterReturningManagerAssertion()
    {
        var scene = new Scene(false); scene.Templates.Clear(1); scene.Game.Player.TemplateOwner = 8;
        List<string> diagnostics = [];
        scene.Assertion = (text, _, _) =>
        {
            diagnostics.Add(text); Assert.Equal("tm", text);
            scene.Templates.Install(1, EmptyFort(), "replacement.fort"); scene.Game.Player.TemplateOwner = 1;
        };
        scene.Save.Objects(1);
        Assert.Equal(new[] { "tm" }, diagnostics); Assert.Equal(new byte[] { 2 }, Saved(scene, "Terr19"));
    }
    /// <summary>기존120바이트를 같은 manager에 넣어 실제 getter/stream 교체를 검사한다.</summary>
    private static void TerritoryInput(Scene scene, byte[] records)
    {
        FortTemplate fort = EmptyFort(); SetSection(fort, "Territory", records);
        scene.Templates.Install(1, fort, "territory.fort");
    }
    /// <summary>지도 진단의 정상 복귀에서 바뀐 같은 scope를 객체가 즉시 읽으며 사본을 되쓰지 않는다.</summary>
    [Fact]
    public void ObjectsSharesCurrentScopeAcrossReturningMapAssertion()
    {
        var scene = new Scene(false); Island(scene); TerrainAndObject(scene);
        scene.Surface.Storage.Chunks.Mode = 0; int assertions = 0;
        scene.Assertion = (text, _, line) =>
        {
            Assert.Equal("isValid()", text); Assert.Equal(0xb7u, line); assertions++;
            scene.Surface.Storage.Chunks.Mode = 1; scene.Templates.SerializationGlobals.Scope = 2;
        };
        scene.Save.Objects(1);
        Assert.Equal(1, assertions); Assert.Equal(new byte[] { 2, 99, 0, 0 }, Saved(scene, "Terr00"));
        Assert.Equal(1u, scene.Templates.SerializationGlobals.Scope);
    }
    /// <summary>선택된 객체 가상표가 없으면 marker/count 예약까지의 prefix와 같은 Temp를 보존한다.</summary>
    [Fact]
    public void ObjectsMissingVirtualBodyKeepsReservedCountAndEarlierWrites()
    {
        var scene = new Scene(false); Island(scene); TerrainAndObject(scene);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Raw(6), 0xdeadbeef);
        Assert.Throws<InvalidOperationException>(() => scene.Save.Objects(1));
        byte[] prefix = Saved(scene, "Temp");
        Assert.Equal(4, prefix.Length); Assert.Equal(new byte[] { 2, 99 }, prefix[..2]);
        Assert.Empty(Saved(scene, "Terr00")); Assert.Equal(1u, scene.Templates.SerializationGlobals.Scope);
    }
    /// <summary>일반 경로는 기존 bit0 관문에 따라 현재 지도 기록만 교체하고 같은 게임 난수를 소비하지 않는다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TerritoryUsesCurrentMapOnlyForEnabledRecords(bool enabled)
    {
        var scene = new Scene(false); Island(scene);
        byte[] records = Enumerable.Repeat((byte)0xa4, 120).ToArray(); records[1] = enabled ? (byte)1 : (byte)0;
        TerritoryInput(scene, records); scene.Surface.Storage.Chunks.At(0, 0).Record = [1, 2, 3, 4, 5, 6];
        var random = new GameRandom(0x12345678); scene.Save.Territory(1, random);
        byte[] expected = (byte[])records.Clone(); if (enabled) new byte[] { 1, 2, 3, 4, 5, 6 }.CopyTo(expected, 0);
        Assert.Equal(expected, Saved(scene, "Territory")); Assert.Equal(0x12345678u, random.State());
        Assert.Equal(120u, scene.Templates.Territory(1).Position); Assert.True(scene.Game.PlayerRecords.Records.IsEmpty);
    }
    /// <summary>Editor는 실제 같은 게임 난수를 누락19지역에만 소비하며 기존 record의 나머지 BYTE를 유지한다.</summary>
    [Fact]
    public void TerritoryEditorUsesSameRandomOnlyForMissingRegions()
    {
        var scene = new Scene(false); Island(scene); scene.Game.World.Editor = 1;
        byte[] records = Enumerable.Repeat((byte)0xa4, 120).ToArray(); TerritoryInput(scene, records);
        scene.Surface.Storage.Chunks.At(0, 0).Record = [1, 2, 3, 4, 5, 6];
        var random = new GameRandom(0x12345678); scene.Save.Territory(1, random);
        byte[] actual = Saved(scene, "Territory"); Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, actual[..6]);
        uint state = 0x12345678;
        // 독립 식으로19번 상태 전이와 누락 순번/지정 BYTE 보존을 대조한다.
        for (int region = 1; region < 20; region++)
        {
            state = unchecked(state * 0x10003u + 3u); int at = region * 6;
            Assert.Equal(new byte[] { (byte)(0x80 | (region - 1)), 0xa7, 0xa4, (byte)(((state >> 16) % 254) + 1), 0xa4, 0xa4 }, actual[at..(at + 6)]);
        }
        Assert.Equal(state, random.State()); Assert.False(scene.Surface.Storage.Borrowed());
    }
    /// <summary>짧은 기존 자료는 복사 전 물리 선택에서 실패하며 새 Territory/RNG 효과를 만들지 않는다.</summary>
    [Fact]
    public void TerritoryShortPhysicalSourceStopsBeforeRandomAndReplacement()
    {
        var scene = new Scene(false); TerritoryInput(scene, new byte[119]); scene.Game.World.Editor = 1;
        var random = new GameRandom(7);
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Save.Territory(1, random));
        Assert.Equal(119, Saved(scene, "Territory").Length); Assert.Equal(7u, random.State());
    }
}
