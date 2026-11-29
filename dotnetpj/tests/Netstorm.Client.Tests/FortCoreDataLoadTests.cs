using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 독립 입력 바이트와 실제 Client Core/Template를 사용하며 World를 만들지 않는다.
namespace Netstorm.Client.Tests;

/// <summary>CoreData 읽기의 unsigned 병합·무결성·현재 포인터·부분 쓰기/깊이 계약이다.</summary>
public sealed class FortCoreDataLoadTests
{
    /// <summary>실제 장기 Player/Core/Template와 명시 진단 효과만 보유하는 World 없는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 World 플래그·Player 기록·Core 포인터다.</summary>
        public readonly ClientGameplayGlobals Game = new();
        /// <summary>동일 manager와 선택 stream을 소유한다.</summary>
        public readonly CampaignTemplateStorage Storage = new();
        /// <summary>실제 중첩 DWORD 입력이다.</summary>
        public readonly UIntBox Depth = new() { Value = 3 };
        /// <summary>상위 WORD 보존을 확인할 실제 seed다.</summary>
        public readonly UIntBox Seed = new() { Value = 0xface0099 };
        /// <summary>진입/정상 및 실패 반납의 실제 동기화 기록이다.</summary>
        public readonly List<uint> Depths = [];
        /// <summary>실제 랭크 갱신 선택 횟수다.</summary>
        public int Ranks;
        /// <summary>현재 무결성 불일치 선택 횟수다.</summary>
        public int Invalid;
        /// <summary>Core를 실제 Player+6c에 선택하고 전용 World 없이 manager를 설치한다.</summary>
        public Scene()
        {
            Game.World.MissionPost = false; Game.World.Editor = 0;
            Game.PlayerRecords.Initialize((_, _) => { }); Game.CoreData.Players = Game.PlayerRecords.Records;
            Game.CoreData.Select(Game.Player, 0, 1, 1); Game.CoreData.Current.Span.Fill(0xcc); Game.CoreData.Active = 0;
            Storage.Install(1, new FortTemplate(), "core.fort");
        }
        /// <summary>선택된 효과만 기록하고 진단은 원문 위치에서 중단한다.</summary>
        public FortCoreDataLoadContext Context() => new()
        {
            World = Game.World, Player = Game.Player, Core = Game.CoreData, LoadingDepth = Depth, Metamap = () => false,
            Seed = () => Seed, DepthChanged = Depths.Add,
            Assertion = (expression, file, line) => throw new IOException($"{expression}:{file}:{line:x}"),
            RefreshRank = () => Ranks++, InvalidData = () => { Assert.Equal(1, Game.CoreData.Current.Span[4]); Invalid++; },
        };
        /// <summary>현재 실제 CoreData 노드에 독립 입력을 쓴다.</summary>
        public TemplateWriteStream Input(byte[] bytes)
        {
            TemplateWriteStream stream = Storage.CreateSection(1, "CoreData"); Storage.WriteSection(stream, bytes); return stream;
        }
        /// <summary>실제 선택 반환 stream의 현재 cursor를 다시 읽는다.</summary>
        public uint Position()
        {
            uint position = 0;
            Storage.AccessSection(Storage.CurrentWriteStream(1), (fields, _) => position = BinaryPrimitives.ReadUInt32LittleEndian(fields[4..]));
            return position;
        }
    }

    /// <summary>원문10BYTE 필드의 독립 입력이다. 뒤5BYTE도 그대로 보존해야 한다.</summary>
    private static byte[] Core(ushort wins, ushort losses, byte rank) => [(byte)wins, (byte)(wins >> 8), (byte)losses, (byte)(losses >> 8), rank, 5, 0x21, 0x43, 0x65, 0x87];
    /// <summary>제품 writer를 쓰지 않고 각 대상 bit/저장 폭 계약으로 세 유효 무결성 블록을 만든다.</summary>
    private static byte[] FullInput(byte[] core, byte[] expected)
    {
        List<byte> bytes = [.. core, 0x11, 0x22];
        // 원문 그룹 순서인 랭크·승리·패배를 독립 필드에서 읽는다.
        foreach (uint field in new uint[] { expected[4], BinaryPrimitives.ReadUInt16LittleEndian(expected), BinaryPrimitives.ReadUInt16LittleEndian(expected.AsSpan(2)) })
        {
            // 대상 bit 외의 잡음은 모두1이며 제품 난수/저장기를 호출하지 않는다.
            for (int bit = 0; bit < 32; bit++)
            {
                int width = bit < 8 ? 1 : bit < 16 ? 2 : 4; uint mask = 1u << bit;
                uint maximum = width == 4 ? uint.MaxValue : (1u << (width * 8)) - 1;
                uint value = (~mask & maximum) | (field & mask);
                // 해당 BYTE/WORD/DWORD 폭만 little endian으로 입력에 쓴다.
                for (int index = 0; index < width; index++) bytes.Add((byte)(value >> (index * 8)));
            }
        }
        Assert.Equal(276, bytes.Count); return [.. bytes];
    }

    /// <summary>정상276BYTE는 실제 Player Core/seed를 갱신하고 랭크 뒤 세 무결성을 확인한다.</summary>
    [Fact]
    public void FullNativeStreamWritesActualCoreSeedAndReturnsDepth()
    {
        var scene = new Scene(); byte[] core = Core(1000, 33, 7); scene.Input(FullInput(core, core)); Memory<byte> actual = scene.Game.CoreData.Current;
        FortCoreDataLoad.Load(scene.Storage, 1, false, scene.Context());
        Assert.Equal(core, actual.ToArray()); Assert.True(actual.Equals(scene.Game.CoreData.Current)); Assert.Equal(1u, scene.Game.CoreData.Active);
        Assert.Equal(0xface2211u, scene.Seed.Value); Assert.Equal(276u, scene.Position()); Assert.Equal(new uint[] { 4, 3 }, scene.Depths);
        Assert.Equal(3u, scene.Depth.Value); Assert.Equal(1, scene.Ranks); Assert.Equal(0, scene.Invalid);
    }

    /// <summary>post/editor 두 자연 관문은 잘못된 슬롯과 미설치 Core/depth/장치보다 먼저 반환한다.</summary>
    [Theory]
    [InlineData(true, 0u)]
    [InlineData(false, 1u)]
    public void NaturalModesDoNotSelectStorageOrMissingLowerDevices(bool post, uint editor)
    {
        var scene = new Scene(); scene.Game.World.MissionPost = post; scene.Game.World.Editor = editor;
        var context = scene.Context() with { Player = null!, Core = null!, LoadingDepth = null!, Metamap = null!, Seed = null, RefreshRank = null, InvalidData = null };
        FortCoreDataLoad.Load(scene.Storage, uint.MaxValue, true, context);
        Assert.Equal(3u, scene.Depth.Value); Assert.Empty(scene.Depths); Assert.Equal(0u, scene.Game.CoreData.Active); Assert.Equal(0xface0099u, scene.Seed.Value);
    }

    /// <summary>빈 실제 stream은 깊이만 왕복하고 Core/랭크/seed 장치를 선택하지 않는다.</summary>
    [Fact]
    public void EmptyStreamOnlyBorrowsAndReturnsDepth()
    {
        var scene = new Scene(); scene.Input([]); byte[] before = scene.Game.CoreData.Current.ToArray();
        FortCoreDataLoad.Load(scene.Storage, 1, false, scene.Context() with { RefreshRank = null, Seed = null, InvalidData = null });
        Assert.Equal(before, scene.Game.CoreData.Current.ToArray()); Assert.Equal(0u, scene.Game.CoreData.Active); Assert.Equal(new uint[] { 4, 3 }, scene.Depths);
        Assert.Equal(0u, scene.Position()); Assert.Equal(0, scene.Ranks);
    }

    /// <summary>rank BYTE→wins/losses WORD의 unsigned 최소 병합과 나머지 BYTE 보존을 확인한다.</summary>
    [Fact]
    public void MinimumMergeUsesUnsignedFieldsAndPreservesRemainingBytes()
    {
        var scene = new Scene(); byte[] current = Core(0x8001, 0x2345, 0xff), cached = Core(0x9000, 0x1234, 0x80);
        cached.CopyTo(scene.Game.CoreData.Cached(), 0); scene.Input(current);
        FortCoreDataLoad.Load(scene.Storage, 1, true, scene.Context() with { Seed = null, InvalidData = null });
        Assert.Equal(Core(0x8001, 0x1234, 0x80), scene.Game.CoreData.Current.ToArray()); Assert.Equal(10u, scene.Position()); Assert.Equal(1, scene.Ranks);
        Assert.Equal(0xface0099u, scene.Seed.Value); Assert.Equal(cached, scene.Game.CoreData.Cached());
    }

    /// <summary>그룹의 expected는 고정하고 불일치 후의 현재 Core+4 쓰기/실제 효과만 수행한다.</summary>
    [Fact]
    public void IntegrityMismatchWritesCurrentRankBeforeInvalidEffect()
    {
        var scene = new Scene(); byte[] core = Core(1000, 33, 7), bytes = FullInput(core, core); bytes[12] ^= 1; scene.Input(bytes);
        FortCoreDataLoad.Load(scene.Storage, 1, false, scene.Context());
        Assert.Equal(1, scene.Invalid); Assert.Equal(1, scene.Game.CoreData.Current.Span[4]); Assert.Equal(1000, BinaryPrimitives.ReadUInt16LittleEndian(scene.Game.CoreData.Current.Span));
        Assert.Equal(276u, scene.Position()); Assert.Equal(0xface2211u, scene.Seed.Value); Assert.Equal(3u, scene.Depth.Value);
    }

    /// <summary>랭크 callback 뒤의 현재 Core 포인터로 무결성을 읽고 진입 때 복사한 포인터와 구별한다.</summary>
    [Fact]
    public void RankCallbackChangesCurrentCoreBeforeIntegrityReads()
    {
        var scene = new Scene(); byte[] first = Core(1000, 33, 7), second = Core(222, 8, 9); Memory<byte> old = scene.Game.CoreData.Current;
        scene.Input(FullInput(first, second));
        FortCoreDataLoad.Load(scene.Storage, 1, false, scene.Context() with { RefreshRank = () => { scene.Ranks++; scene.Game.CoreData.Current = second; } });
        Assert.Equal(first, old.ToArray()); Assert.True(scene.Game.CoreData.Current.Equals(second.AsMemory())); Assert.Equal(0, scene.Invalid);
        Assert.Equal(1, scene.Ranks); Assert.Equal(0xface2211u, scene.Seed.Value);
    }

    /// <summary>본문 callback 실패는 선행 Core/cursor/active를 유지하고 seed 이전에서 깊이만 반납한다.</summary>
    [Fact]
    public void RankFailureKeepsCopiedCoreAndCursorWithoutReadingSeed()
    {
        var scene = new Scene(); byte[] core = Core(1000, 33, 7); scene.Input(FullInput(core, core));
        Assert.Throws<IOException>(() => FortCoreDataLoad.Load(scene.Storage, 1, false, scene.Context() with { RefreshRank = () => throw new IOException("랭크 중단") }));
        Assert.Equal(core, scene.Game.CoreData.Current.ToArray()); Assert.Equal(1u, scene.Game.CoreData.Active); Assert.Equal(10u, scene.Position());
        Assert.Equal(0xface0099u, scene.Seed.Value); Assert.Equal(new uint[] { 4, 3 }, scene.Depths); Assert.Equal(3u, scene.Depth.Value);
    }

    /// <summary>논리 end 진단은 Core/cursor를 먼저 쓴 뒤 발생하며 seed 대입보다 앞선다.</summary>
    [Theory]
    [InlineData(9u, 0, 10u)]
    [InlineData(11u, 1, 12u)]
    public void LogicalEndFailurePreservesCopyAndAdvancedCursor(uint end, int ranks, uint position)
    {
        var scene = new Scene(); byte[] core = Core(1000, 33, 7);
        TemplateWriteStream stream = scene.Input([.. core, 0x11, 0x22]);
        scene.Storage.AccessSection(stream, (fields, _) => BinaryPrimitives.WriteUInt32LittleEndian(fields[8..], end));
        Assert.Throws<IOException>(() => FortCoreDataLoad.Load(scene.Storage, 1, false, scene.Context()));
        // end 밖의 바이트는 재선택 때 미정 영역이므로 입력으로 보장한 prefix만 비교한다. 정상 전체10BYTE 복사는 별도276BYTE 검사에서 확인한다.
        int known = Math.Min(core.Length, (int)end);
        Assert.Equal(core[..known], scene.Game.CoreData.Current[..known].ToArray()); Assert.Equal(1u, scene.Game.CoreData.Active);
        Assert.Equal(position, scene.Position()); Assert.Equal(ranks, scene.Ranks); Assert.Equal(0xface0099u, scene.Seed.Value);
        Assert.Equal(new uint[] { 4, 3 }, scene.Depths); Assert.Equal(3u, scene.Depth.Value);
    }

    /// <summary>진입 깊이 통지는 try 이전이다. 그 장치가 실패하면 이미 증가한 DWORD를 되돌리지 않는다.</summary>
    [Fact]
    public void EntryDepthCallbackFailurePreservesIncrementBeforeBody()
    {
        var scene = new Scene();
        Assert.Throws<IOException>(() => FortCoreDataLoad.Load(scene.Storage, uint.MaxValue, false, scene.Context()
            with { DepthChanged = _ => throw new IOException("진입 깊이 통지 중단") }));
        Assert.Equal(4u, scene.Depth.Value); Assert.Equal(0u, scene.Game.CoreData.Active); Assert.Equal(0xface0099u, scene.Seed.Value);
    }
}
