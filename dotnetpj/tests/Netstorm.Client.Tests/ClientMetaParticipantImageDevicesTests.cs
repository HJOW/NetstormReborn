using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Host;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 실제 세션 대여와 CS 참가자 기록을 통해 이미지 결선을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>참가자 이미지의 현재 Runtime 및 CS 소유권 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>원본 자산으로 별도 섬을 만들고 같은 참가자 기록에 shape를 저장한 뒤 pin을 반납한다.</summary>
    [Fact]
    public void MetaParticipantImagePinsCurrentSessionAndWritesActualCs()
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true);
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var catalog = new TypeCatalog(startup.Files);
        var shapes = new ShapeDatabase(startup.Files.ReadAllBytes("d/_shapes.shp")); var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        session.BuildTerrainBinding(types, session.TerrainDiagnostics, new() { SetResidenceOwner = session.SetFortObjectOwner, Assertion = reason => throw new InvalidOperationException($"미리보기 섬 진단:{reason}") });
        _ = session.BuildWorldDeletionRootDevices(); int greenCalls = 0;
        var devices = new ClientMetaParticipantImageDevices(surface, challenge, () => catalog, () => shapes,
            () => { Assert.True(surface.Gameplay.RuntimeCallActive(session)); greenCalls++; return 7; });
        Memory<byte> header = challenge.Participant(0).Slice(0xbc, 20); byte[] identity = [0, 1, 0x11, 37, 0, 0];
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            devices.Convert(header, identity); Assert.False(surface.Gameplay.RuntimeCallActive(session)); Assert.Equal(1, greenCalls);
            uint bits = BinaryPrimitives.ReadUInt32LittleEndian(header.Span); uint shape = BinaryPrimitives.ReadUInt32LittleEndian(header.Span[4..]);
            Assert.Equal(0u, bits); Assert.NotEqual(0u, shape); Assert.NotEmpty(challenge.ArrayBytes(shape).ToArray());
            Assert.Throws<ArgumentException>(() => devices.Convert(header, new byte[5])); Assert.False(surface.Gameplay.RuntimeCallActive(session));
            challenge.ClearArray(header); Assert.Throws<InvalidOperationException>(() => challenge.ArrayBytes(shape));
        }
        session.ReleasePlayerRecordViews();
    }

    /// <summary>현재 세션이 없으면 자산이나 화면을 조회하지 않는다.</summary>
    [Fact]
    public void MetaParticipantImageWithoutSessionDoesNotReadAssets()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0);
        var devices = new ClientMetaParticipantImageDevices(surface, new(), () => throw new InvalidOperationException("TYPE 조회 금지"),
            () => throw new InvalidOperationException("SHP 조회 금지"), () => throw new InvalidOperationException("색상 조회 금지"));
        Assert.Throws<InvalidOperationException>(() => devices.Convert(new byte[20], new byte[6]));
    }
}
