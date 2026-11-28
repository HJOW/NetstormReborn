using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 Player/Core/Pool/stream과 동일 난수의 저장 경계를 독립 식으로 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>CoreData와 Money의 현재 장기 owner 및 실패 접두를 검사한다.</summary>
public sealed partial class NativeFortSnapshotTests
{
    /// <summary>원문 게임 난수 한 번의 DWORD 전이를 독립 식으로 계산한다.</summary>
    private static uint AdvanceRandom(uint state) => unchecked((state == 0 ? 0x0bad0badu : state) * 0x10003u + 3u);

    /// <summary>현재 실제 Player 기록에 Core를 선택하고 기술 내용물과 다이스 역할의 명시 입력을 넣는다.</summary>
    private static void CoreInput(Scene scene)
    {
        scene.Game.World.MissionPost = false;
        scene.Game.CoreData.Players = scene.Game.PlayerRecords.Records;
        scene.Game.CoreData.Select(scene.Game.Player, 0, 1, 1);
        new byte[] { 10, 0, 20, 0, 7, 0, 255, 255, 255, 255 }.AsSpan().CopyTo(scene.Game.CoreData.Current.Span);
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Game.PlayerRecords.Records.Span[(180 + 0x9c)..], 5);
        BinaryPrimitives.WriteUInt16LittleEndian(scene.Raw(5)[6..], 6);
        scene.Content(6, 71, 4); scene.Surface.Storage.Types[71].TechBitIndex = 3;
        scene.Game.GameAux.DaisTypeBox.Value = 7;
        scene.Factory(7, 7, 1); scene.Raw(7)[11] = 5 << 5;
    }
    /// <summary>88바이트 원문 SP 서식에서 잡음이 보존하는 각 대상 bit만 읽어 원값을 확인한다.</summary>
    private static uint ReadSp(ReadOnlySpan<byte> bytes)
    {
        uint value = 0; int at = 0;
        // 각 저장 폭의 대상 bit는 난수 잡음으로 덮이지 않는다.
        for (int bit = 0; bit < 32; bit++)
        {
            int width = bit < 8 ? 1 : bit < 16 ? 2 : 4;
            uint word = width == 1 ? bytes[at] : width == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(bytes[at..])
                : BinaryPrimitives.ReadUInt32LittleEndian(bytes[at..]);
            value |= word & (1u << bit); at += width;
        }
        Assert.Equal(88, at); return value;
    }
    /// <summary>Money는 같은 게임 난수를 정확히 한 번 소비하고 같은 실제 manager에 float4바이트를 쓴다.</summary>
    [Fact]
    public void MoneyUsesSameGameRandomAndActualFourByteSection()
    {
        var scene = new Scene(false); var random = new GameRandom(0x12345678);
        scene.Save.Money(1, random); uint expected = AdvanceRandom(0x12345678);
        Assert.Equal(expected, random.State()); byte[] saved = Saved(scene, "Money");
        Assert.Equal(4, saved.Length); Assert.Equal((float)((expected >> 16) % 1010 + 333), BinaryPrimitives.ReadSingleLittleEndian(saved));
        Assert.True(scene.Game.PlayerRecords.Records.IsEmpty); Assert.False(scene.Game.Borrowed());
    }
    /// <summary>post/editor 자연 반환에는 Player/Core/seed/난수 장치를 요구하거나 stream을 만들지 않는다.</summary>
    [Theory]
    [InlineData(true, 0u)]
    [InlineData(false, 1u)]
    public void CoreNaturalReturnDoesNotSelectMissingLowerOwners(bool post, uint editor)
    {
        var scene = new Scene(false); scene.Game.World.MissionPost = post; scene.Game.World.Editor = editor;
        scene.Save.CoreData(1, null!, null!);
        Assert.Empty(Saved(scene, "CoreData")); Assert.True(scene.Game.PlayerRecords.Records.IsEmpty);
    }
    /// <summary>기존 비영 seed에서는 재시드를 하지 않고 같은 Core10바이트와 세 SP의1536회 난수를 저장한다.</summary>
    [Fact]
    public void CoreWritesSamePlayerTechnologyDaisAndThreeSpFields()
    {
        var scene = new Scene(); CoreInput(scene);
        var random = new GameRandom(0x12345678); var seed = new UIntBox { Value = 0xface1234 };
        var sp = new ClientSpGlobals(random, new(), new(), () => throw new IOException("비영 seed의 시각 조회 금지"));
        Memory<byte> current = scene.Game.CoreData.Current; scene.Save.CoreData(1, sp, seed);
        byte[] saved = Saved(scene, "CoreData"); Assert.Equal(276, saved.Length);
        Assert.Equal(new byte[] { 10, 0, 20, 0, 7, 4, 8, 0, 0, 0, 0x34, 0x12 }, saved[..12]);
        Assert.Equal(7u, ReadSp(saved.AsSpan(12, 88))); Assert.Equal(10u, ReadSp(saved.AsSpan(100, 88)));
        Assert.Equal(20u, ReadSp(saved.AsSpan(188, 88))); Assert.Equal(0xface1234u, seed.Value);
        uint expected = 0x12345678;
        // 원문 세 writer가 각512번 소비하는 총 전이만 별도로 계산한다.
        for (int index = 0; index < 1536; index++) expected = AdvanceRandom(expected);
        Assert.Equal(expected, random.State()); Assert.True(current.Equals(scene.Game.CoreData.Current));
        Assert.Equal(saved[..10], scene.Game.PlayerRecords.Records.Span.Slice(180 + 0x6c, 10).ToArray());
        Assert.False(scene.Game.Borrowed()); Assert.False(scene.Surface.Storage.Borrowed());
    }
    /// <summary>seed low0에서 실제 CRT/시각 재시드 후 비영 low16을 고르고 같은 난수로 세 SP를 잇는다.</summary>
    [Fact]
    public void CoreEmptySeedReseedsSharedCrtModeAndRandomInOriginalOrder()
    {
        var scene = new Scene(); CoreInput(scene);
        var random = new GameRandom(9); var crt = new UIntBox { Value = 77 }; var mode = new UIntBox { Value = 7 };
        int times = 0; var sp = new ClientSpGlobals(random, crt, mode, () => { times++; return 1760000000; });
        var seed = new UIntBox { Value = 0xface0000 }; scene.Save.CoreData(1, sp, seed);
        uint expectedCrt = 1760000000, first = 0, second = 0, third = 0;
        // CRT의100회 폐기와 세 곱 인자를 독립 식으로 계산한다.
        for (int index = 0; index < 103; index++)
        {
            expectedCrt = unchecked(expectedCrt * 214013u + 2531011u); uint value = (expectedCrt >> 16) & 0x7fffu;
            if (index == 100) first = value; else if (index == 101) second = value; else if (index == 102) third = value;
        }
        uint expected = unchecked(first * second * third), low;
        // 원문 do의 첫 Next를 생략하지 않고 low16이 비영일 때까지 같은 상태를 전진한다.
        do { expected = AdvanceRandom(expected); low = expected >> 16; } while (low == 0);
        Assert.Equal(0xface0000u | low, seed.Value);
        // 그 뒤 세 SP가 동일 상태를 이어서 소비한다.
        for (int index = 0; index < 1536; index++) expected = AdvanceRandom(expected);
        Assert.Equal(expected, random.State()); Assert.Equal(expectedCrt, crt.Value); Assert.Equal(7u, mode.Value); Assert.Equal(1, times);
    }
    /// <summary>실제 선택 가상표 미연결에서 새 CoreData와 선행 기술 갱신을 보존하며 RNG/seed는 아직 소비하지 않는다.</summary>
    [Fact]
    public void CoreMissingVirtualKeepsEarlierCoreRefreshAndCreatedSection()
    {
        var scene = new Scene(); CoreInput(scene); BinaryPrimitives.WriteUInt32LittleEndian(scene.Raw(7), 0xdeadbeef);
        var random = new GameRandom(7); var seed = new UIntBox { Value = 0x1234 };
        var sp = new ClientSpGlobals(random, new(), new(), () => throw new IOException("미도달 시각 조회"));
        Assert.Throws<InvalidOperationException>(() => scene.Save.CoreData(1, sp, seed));
        Assert.Empty(Saved(scene, "CoreData")); Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Game.CoreData.Current.Span[6..]));
        Assert.Equal(7u, random.State()); Assert.Equal(0x1234u, seed.Value);
    }
    /// <summary>메타 Core 진단의 정상 복귀에서 바뀐 실제 포인터를 반환하고 오래된 사본을 쓰지 않는다.</summary>
    [Fact]
    public void CoreReadReturnsCurrentPointerAfterReturningDiagnostic()
    {
        var scene = new Scene(false); scene.Game.CoreData.Current = new byte[10]; int calls = 0;
        Memory<byte> selected = scene.Game.CoreData.Read(scene.Game.Player, 1, new()
        {
            Assertion = line => { Assert.Equal(0x55u, line); calls++; scene.Game.CoreData.Current = scene.Game.CoreData.Cached(); },
        });
        Assert.Equal(1, calls); Assert.True(selected.Equals(scene.Game.CoreData.Current));
        selected.Span[0] = 123; Assert.Equal(123, scene.Game.CoreData.Cached()[0]);
    }
}
