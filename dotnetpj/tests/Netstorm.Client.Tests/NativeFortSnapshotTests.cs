using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using static Netstorm.Client.Tests.TemplateStorageTestSupport;

// 동일 Player/Deck/현재 공장과 실제 manager에 저장하는 원문 기본 항목 경계를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Runtime/loaded를 만들지 않고 실제 장기 소유자와 명시 입력만으로 저장을 검증한다.</summary>
public sealed partial class NativeFortSnapshotTests
{
    /// <summary>원문 본체가 현재 필드/진단 변경을 읽는 실제 자료 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>Player·Deck·허용 표와 권한의 장기 소유자다.</summary>
        public readonly ClientGameplayGlobals Game = new();
        /// <summary>Pool·TYPE·공장 목록과 같은 실제 표면이다.</summary>
        public readonly ClientSurfaceGlobals Surface;
        /// <summary>같은 manager/반환 stream/State를 보관한다.</summary>
        public readonly CampaignTemplateStorage Templates;
        /// <summary>이번 동기 저장의 검사 대상이다.</summary>
        public readonly NativeFortSnapshot Save;
        /// <summary>현재 설정 조회가 원문 효과를 바꾸는 입력 경계다.</summary>
        public Func<string, int> Configuration = _ => 0;
        /// <summary>현재 원문 진단과 정상 복귀/실패 입력을 공급한다.</summary>
        public Action<string, string, uint> Assertion = (text, file, line) => throw new IOException($"{text}:{file}:{line:x}");
        /// <summary>실제 최초 Deck/State 할당 입력이 선택된 횟수다.</summary>
        public int Allocations;

        /// <summary>명시188 TYPE와 실제 Player/슬롯을 준비하고 저장 생성자의 무효과를 관측한다.</summary>
        public Scene(bool players = true, ClientStateResources? resources = null)
        {
            Templates = resources?.Templates ?? new();
            var local = new ClientLocalStateGlobals(Game, new());
            Surface = new(Game, new(local), new(), () => throw new IOException("저장 중 시각 조회 금지"));
            Surface.BindDisplayDiagnostics((text, file, line) => Assertion(text, file, line));
            Surface.Storage.Types.AddRange(Enumerable.Range(0, 188).Select(index => new OriginalTypeRecord { Name = $"type{index}" }));
            if (players) Game.PlayerRecords.Initialize((_, _) => { });
            // 실제 Pool 할당 뒤 Factory/Content의 독립 입력만 작성한다.
            for (int sid = 5; sid <= 10; sid++)
            {
                Assert.Equal(sid, Surface.Storage.Pool.Allocate(SidAllocation.Client));
                Raw(sid).Clear(); Raw(sid)[10] = 6;
            }
            Templates.Install(1, EmptyFort(), "snapshot.fort"); Game.Player.TemplateOwner = 1;
            Surface.Storage.OwnerMode.Battle = true;
            Save = new(Surface, Templates, key => Configuration(key), bytes => { Allocations++; bytes.Fill(0xa5); });
            Assert.Equal(0, Allocations); Assert.False(Game.Borrowed()); Assert.False(Surface.Storage.Borrowed());
        }
        /// <summary>원문 생성 입력을 쓰는 현재 할당 범위다.</summary>
        public Span<byte> Raw(int sid) => Surface.Storage.Pool.AllocatedBytes(sid);
        /// <summary>현재 actual Deck 포인터를 선택한다. 처음 요청에서만 원문 할당이 생긴다.</summary>
        public uint Token(uint owner = 1) => Save.Production.Get(owner);
        /// <summary>같은 Deck의 생존352BYTE를 직접 빌린다.</summary>
        public Span<byte> Deck(uint owner = 1) => Save.Production.Bytes(Token(owner)).Span;
        /// <summary>원문5BYTE 항목의 검사 입력을 같은 실제 할당에 쓴다.</summary>
        public void Entry(int index, byte type, byte chance, byte power, byte remaining, byte order)
        {
            Span<byte> item = Deck().Slice(index * 5, 5); item[0] = type; item[1] = chance;
            item[2] = power; item[3] = remaining; item[4] = order;
        }
        /// <summary>현재 Factory의 타입/가상표/소유자를 지정한다.</summary>
        public void Factory(int sid, byte type, byte owner, uint table = 0x509148)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(Raw(sid), table); Raw(sid)[10] = type; Raw(sid)[34] = owner;
        }
        /// <summary>반환 전에 next를 보관하는 실제 Content 검색 입력을 지정한다.</summary>
        public void Content(int sid, ushort kind, byte flags, ushort next = 0)
        {
            Raw(sid)[10] = 6; Raw(sid)[20] = flags;
            BinaryPrimitives.WriteUInt16LittleEndian(Raw(sid)[18..], kind); BinaryPrimitives.WriteUInt16LittleEndian(Raw(sid)[4..], next);
        }
    }

    /// <summary>생성/TypeNames는 Player나 Deck을 확보하지 않고 State 관문과 반환 당시 stream을 그대로 사용한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TypeNamesUsesCurrentStateAndCapturedStreamWithoutWorld(bool names)
    {
        var scene = new Scene(players: false); byte[] state = new byte[28]; state[17] = names ? (byte)1 : (byte)0;
        scene.Templates.InitializeState(1, state); scene.Save.TypeNames(1);
        byte[] saved = scene.Templates.Template(1).Section("TypeNames").ToArray();
        Assert.Equal("State", scene.Templates.CurrentSection(1)); Assert.True(scene.Game.PlayerRecords.Records.IsEmpty);
        Assert.Equal(0, scene.Allocations); Assert.False(scene.Game.Borrowed());
        if (!names) { Assert.Empty(saved); return; }
        Assert.Equal(753, saved.Length); Assert.Equal(188, saved[0]);
        // 해시 본체는 기존 원본 fixture로 검증한 함수를 빌리고 실제188개 현재 이름 전달을 검사한다.
        for (int type = 0; type < 188; type++)
            Assert.Equal(RiftTypeTable.NameHash($"type{type}"), BinaryPrimitives.ReadUInt32LittleEndian(saved.AsSpan(1 + type * 4)));
    }

    /// <summary>manager 누락 진단이 owner/manager를 교체하면 원문 isMine 위치에서 새 현재 owner를 읽는다.</summary>
    [Fact]
    public void TypeNamesRereadsOwnerAfterReturningManagerAssertion()
    {
        var scene = new Scene(players: false); scene.Templates.Clear(1); scene.Game.Player.TemplateOwner = 8;
        var lines = new List<uint>(); scene.Assertion = (text, file, line) =>
        {
            lines.Add(line); Assert.Equal("tm", text); Assert.Equal(@"\Ns\O\Template.cpp", file); Assert.Equal(0x24au, line);
            scene.Game.Player.TemplateOwner = 1; scene.Templates.Install(1, EmptyFort(), "replaced.fort");
        };
        scene.Save.TypeNames(1);
        Assert.Equal(new uint[] { 0x24a }, lines); Assert.Equal(1, scene.Allocations);
        Assert.Empty(scene.Templates.Template(1).Section("TypeNames").ToArray());
        Assert.Equal(28, scene.Templates.Template(1).Section("State").Length);
        Assert.True(scene.Game.PlayerRecords.Records.IsEmpty);
    }

    /// <summary>현재 공장 제품은 금지여도 mode0 Deck에 남고 신전 생산은 금지 판정으로 걸러진다. chance/remaining/order·장기 할당도 보존한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DeckSaveReusesActualPlayerMemoryAndCurrentFactoryProducts(bool templeForbidden)
    {
        var scene = new Scene(); uint token = scene.Token(); scene.Entry(0, 71, 3, 9, 17, 91);
        scene.Entry(1, 72, 5, 4, 18, 92); scene.Entry(2, 74, 9, 1, 19, 93);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Deck()[0x14c..], 3);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Deck()[0x154..], 0x12345678);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Deck()[0x158..], 0x23456789);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Deck()[0x15c..], 0x3456789a);
        scene.Surface.Storage.Types[74].Flags1 = 0x04000000; scene.Surface.Storage.Types[165].Flags2 = 0x200;
        scene.Factory(5, 74, 1); scene.Factory(9, 165, 1); scene.Factory(10, 255, 2, 0);
        scene.Content(6, 71, 0x10, 7); scene.Content(7, 71, 0x10, 8); scene.Content(8, 72, 4);
        BinaryPrimitives.WriteUInt16LittleEndian(scene.Raw(5)[6..], 6);
        scene.Surface.Storage.SidLists.Factories.Append(5); scene.Surface.Storage.SidLists.Factories.Append(9); scene.Surface.Storage.SidLists.Factories.Append(10);
        scene.Game.ProductionRestrictions[71] = 1; scene.Game.ProductionRestrictions[133] = templeForbidden ? 1u : 0u;
        scene.Configuration = key => { Assert.Equal("getTeleportTechFree", key); return 1; };
        scene.Save.Deck(1);
        byte[] expected = templeForbidden ? [2, 71, 3, 2, 17, 153, 1, 1, 255] : [3, 71, 3, 2, 17, 153, 1, 1, 255, 133, 1, 1, 255];
        Assert.Equal(expected, scene.Templates.Template(1).Section("Deck").ToArray());
        Assert.Equal(token, scene.Token()); Assert.Equal(token, BinaryPrimitives.ReadUInt32LittleEndian(scene.Game.PlayerRecords.Records.Span.Slice(180 + 0x68)));
        Assert.Equal(91, scene.Deck()[4]); Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Deck()[0x154..]));
        Assert.Equal(0x23456789u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Deck()[0x158..]));
        Assert.Equal(0x3456789au, BinaryPrimitives.ReadUInt32LittleEndian(scene.Deck()[0x15c..]));
        Assert.Equal(templeForbidden ? 4u : 5u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Deck()[0x150..]));
        Assert.Equal(1, scene.Allocations); Assert.False(scene.Game.Borrowed()); Assert.False(scene.Surface.Storage.Borrowed());
    }

    /// <summary>모드 진단은 먼저 실제 Deck getter를 실행하며 진단 뒤 현재 mission/fullDeck 관문은 기존 자료를 그대로 반환할 수 있다.</summary>
    [Fact]
    public void ModeAssertionPrecedesCurrentFullDeckReturnAndPreservesDeck()
    {
        var scene = new Scene(); byte[] before = scene.Deck().ToArray(); scene.Surface.Storage.OwnerMode.Battle = false;
        scene.Configuration = _ => throw new IOException("미선택 설정 조회"); int calls = 0;
        scene.Assertion = (text, file, line) =>
        {
            Assert.Equal("inFortMode || inBattleMode", text); Assert.Equal(@"\Ns\O\Deck.cpp", file); Assert.Equal(0x14bu, line);
            Assert.Equal(1, scene.Allocations); scene.Game.FullDeckBox.Value = 1; calls++;
        };
        scene.Save.Production.Refresh(1); Assert.Equal(1, calls); Assert.Equal(before, scene.Deck().ToArray());
    }

    /// <summary>음수 signed count는0으로 고치지 않고 전체 Deck 부모도 count의 하위BYTE만 쓰고 끝난다.</summary>
    [Fact]
    public void NegativeCountStaysSignedThroughRefreshAndDeckWriter()
    {
        var scene = new Scene(); BinaryPrimitives.WriteUInt32LittleEndian(scene.Deck()[0x14c..], uint.MaxValue);
        scene.Save.Deck(1);
        Assert.Equal(new byte[] { 255 }, scene.Templates.Template(1).Section("Deck").ToArray());
        Assert.Equal(uint.MaxValue, BinaryPrimitives.ReadUInt32LittleEndian(scene.Deck()[0x14c..]));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Deck()[0x150..]));
    }

    /// <summary>용량 진단 복귀 뒤 count를 재조회하고 새 고정 항목에 쓴 다음 원문 압축을 실행한다.</summary>
    [Fact]
    public void CapacityAssertionCanChangeCountBeforeSelectedAppend()
    {
        var scene = new Scene();
        // 정상66개 입력을 채우고 추가 순간 진단에서만 같은 현재 count를 바꾼다.
        for (int index = 0; index < 66; index++) scene.Entry(index, 71, 3, 4, 5, 6);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Deck()[0x14c..], 66);
        scene.Configuration = _ => 1; var lines = new List<uint>();
        scene.Assertion = (text, file, line) =>
        {
            Assert.Equal("totalEntries < MAX_ENTRIES", text); Assert.Equal(@"\Ns\O\Deck.cpp", file); lines.Add(line);
            Assert.Equal(0x66u, line); Assert.Equal(255, scene.Deck()[2]);
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Deck()[0x150..]));
            BinaryPrimitives.WriteUInt32LittleEndian(scene.Deck()[0x14c..], 1);
        };
        scene.Save.Deck(1);
        Assert.Equal(new uint[] { 0x66 }, lines);
        Assert.Equal(new byte[] { 1, 153, 1, 1, 255 }, scene.Templates.Template(1).Section("Deck").ToArray());
    }

    /// <summary>허용 진단 뒤 현재 TYPE 개수/역할/공장 count를 재조회하고 제거된 다음 Factory는 선택하지 않는다.</summary>
    [Fact]
    public void ReturningAllowedAssertionRereadsRoleAndCurrentFactoryCount()
    {
        var scene = new Scene(); scene.Surface.Storage.Types[165].Flags2 = 0x200;
        scene.Factory(5, 165, 1); scene.Factory(9, 74, 1, 0x12345678);
        scene.Surface.Storage.Types[74].Flags1 = 0x04000000;
        scene.Surface.Storage.SidLists.Factories.Append(5); scene.Surface.Storage.SidLists.Factories.Append(9);
        scene.Game.GameAux.TempleProductTypeBox.Value = 188; int calls = 0;
        scene.Assertion = (text, file, line) =>
        {
            Assert.Equal("typeNum > 0 && typeNum < numTypes", text); Assert.Equal(@"\Ns\O\Totalmade.cpp", file); Assert.Equal(0x1du, line);
            scene.Surface.Storage.Types.AddRange([new()]); scene.Game.GameAux.TempleProductTypeBox.Value = 133;
            scene.Surface.Storage.SidLists.Factories.Count = 1; calls++;
        };
        scene.Save.Deck(1);
        Assert.Equal(1, calls); Assert.Equal(new byte[] { 1, 133, 1, 1, 255 }, scene.Templates.Template(1).Section("Deck").ToArray());
    }

    /// <summary>실제 Factory 가상 몸체가 없으면 선행 power/합계 쓰기만 남고 Deck 섹션 생성은 실행하지 않는다.</summary>
    [Fact]
    public void MissingFactoryVirtualKeepsRefreshPrefixBeforeCreatingDeckSection()
    {
        var scene = new Scene(); scene.Entry(0, 71, 3, 4, 5, 6);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Deck()[0x14c..], 1);
        scene.Surface.Storage.Types[74].Flags1 = 0x04000000; scene.Factory(5, 74, 1, 0x501dd0);
        scene.Surface.Storage.SidLists.Factories.Append(5);
        TemplateWriteStream previous = scene.Templates.FindSection(1, "Deck");
        Assert.Throws<InvalidOperationException>(() => scene.Save.Deck(1));
        Assert.Equal(previous, scene.Templates.FindSection(1, "Deck")); Assert.Equal(255, scene.Deck()[2]);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Deck()[0x150..]));
    }
}
