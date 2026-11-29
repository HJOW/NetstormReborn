using System.Buffers.Binary;
using Netstorm.Core.Original;

// 실제 Session의 Core reader가 같은 Player/seed/깊이/무결성 진단을 사용하는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 실제 자산/Session 장면으로 읽기 어댑터의 선택 경계를 검증한다.</summary>
public sealed partial class HostSessionNewFortTests
{
    /// <summary>한 랭크 무결성 블록의 bit0만 다르게 한 독립100BYTE 입력이다. 뒤 두 블록은 부재다.</summary>
    private static byte[] OneInvalidRankBlock()
    {
        byte[] bytes = new byte[100]; new byte[] { 3, 0, 4, 0, 7, 5, 0, 0, 0, 0 }.CopyTo(bytes, 0);
        bytes[10] = 0x11; bytes[11] = 0x22; bytes[13] = 2; bytes[14] = 4; return bytes;
    }

    /// <summary>같은 실제 Core/seed를 읽고 불일치 뒤 현재 PatchSample을 같은 PatchDiagnostic에 저장한다.</summary>
    [Fact]
    public void ExistingCoreReaderUsesActualSessionPatchSampleAndSharedSeed()
    {
        using var scene = new Scene(false); byte[] bytes = OneInvalidRankBlock();
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "CoreData"), bytes);
        scene.Session.Gameplay.PatchSample.Value = 23; scene.Session.Gameplay.PatchDiagnostic.Value = 0xdeadbeef;
        uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value; int ranks = 0; Memory<byte> core = scene.Session.Gameplay.CoreData.Current;
        scene.Session.ReadExistingFortCoreData(1, scene.Seed, refreshRank: () => { ranks++; Assert.Equal(7, core.Span[4]); });
        Assert.Equal(1, ranks); Assert.Equal(1, core.Span[4]); Assert.Equal(3, BinaryPrimitives.ReadUInt16LittleEndian(core.Span));
        Assert.Equal(23u, scene.Session.Gameplay.PatchDiagnostic.Value); Assert.Equal(0xface2211u, scene.Seed.Value);
        Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.Equal(750f, BitConverter.UInt32BitsToSingle(scene.Session.Sp.Get(1)));
        Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>실제 post와 실제 editor 각각은 잘못된 슬롯·미설치 seed/랭크보다 먼저 자연 반환한다.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExistingCoreNaturalModesDoNotRequireSeedOrRank(bool post)
    {
        using var scene = new Scene(false); scene.Session.WorldGlobals.MissionPost = post; scene.Session.WorldGlobals.Editor = post ? 0u : 1u;
        byte[] core = scene.Session.Gameplay.CoreData.Current.ToArray(); uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value;
        scene.Session.ReadExistingFortCoreData(uint.MaxValue, null);
        Assert.Equal(core, scene.Session.Gameplay.CoreData.Current.ToArray()); Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
        Assert.Equal(0xface0099u, scene.Seed.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>선택된 실제 랭크 장치가 없으면 선행 Core 복사/active를 보존하고 전체 성공으로 바꾸지 않는다.</summary>
    [Fact]
    public void ExistingCoreMissingRankPreservesCopyAndReturnsActualDepth()
    {
        using var scene = new Scene(false); byte[] core = [3, 0, 4, 0, 7, 5, 0, 0, 0, 0];
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "CoreData"), core);
        uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value;
        Assert.Throws<InvalidOperationException>(() => scene.Session.ReadExistingFortCoreData(1, null));
        Assert.Equal(core, scene.Session.Gameplay.CoreData.Current.ToArray()); Assert.Equal(1u, scene.Session.Gameplay.CoreData.Active);
        Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.Equal(0xface0099u, scene.Seed.Value); Assert.False(scene.Session.NativeLoaded);
    }
}
