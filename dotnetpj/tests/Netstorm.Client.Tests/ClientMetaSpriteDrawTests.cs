using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;
using ShapeDatabase = Netstorm.Client.Display.ShapeDatabase;

// 메타 그림의 실제 CS 할당·풀과 픽셀 표면을 함께 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 그림의 현재 장기 저장소와 실제 출력 경계 검사다.</summary>
public sealed class ClientMetaSpriteDrawTests
{
    /// <summary>두 행의 원색 픽셀을 가진 작은 VFX 블록을 만든다.</summary>
    private static byte[] TinyShape()
    {
        byte[] shape = new byte[46]; GumpFontFixture.Put(shape, 0, 0x30312e31);
        GumpFontFixture.Put(shape, 4, 1); GumpFontFixture.Put(shape, 8, 16);
        GumpFontFixture.Put(shape, 32, 1); GumpFontFixture.Put(shape, 36, 1);
        new byte[] { 4, 100, 0, 4, 100, 0 }.CopyTo(shape, 40);
        return shape;
    }

    /// <summary>CS가 소유한 현재 이미지와 클립을 같은 픽셀 표면에 반영한다.</summary>
    [Fact]
    public void ParticipantDrawUsesCurrentChallengeImageAndTargetClip()
    {
        var storage = new RawSurfaceStorage(); int sid = storage.Pool.Allocate(SidAllocation.Client);
        Span<byte> obj = storage.Pool.AllocatedBytes(sid); obj[10] = 108;
        BinaryPrimitives.WriteUInt32LittleEndian(obj[26..], 2);
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        byte[] shape = TinyShape(); uint token = challenge.AllocateArray(shape.Length);
        shape.CopyTo(challenge.ArrayBytes(token));
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Participant(0).Span[0xc0..], token);
        var frames = WorldFrameTables.Create([]); var database = new ShapeDatabase(shape);
        byte[] pixels = new byte[64 * 64]; Array.Fill(pixels, (byte)255);
        ClientMetaSpriteDraw.Draw(storage, challenge, frames, database,
            () => throw new InvalidOperationException("참가자 이미지에 글꼴 불필요"), key => key,
            sid, new(30, 30), pixels, 64, 64, new(0, 0, 64, 64), 7, 5, 0);
        Assert.Contains((byte)100, pixels);
        Array.Fill(pixels, (byte)255);
        ClientMetaSpriteDraw.Draw(storage, challenge, frames, database,
            () => throw new InvalidOperationException("참가자 이미지에 글꼴 불필요"), key => key,
            sid, new(30, 30), pixels, 64, 64, new(0, 0, 10, 10), 7, 5, 0);
        Assert.All(pixels, value => Assert.Equal(255, value));

        // 같은 가상표 분배기가 메타 그림을 호출해 현재 출력 표면을 갱신한다.
        BinaryPrimitives.WriteUInt32LittleEndian(obj, 0x0050c9f0);
        var additional = new SpriteVirtualAdditional(storage.Pool, frames, _ => throw new InvalidOperationException(),
            meta: (current, at) => ClientMetaSpriteDraw.Draw(storage, challenge, frames, database,
                () => throw new InvalidOperationException(), key => key, current, at, pixels, 64, 64,
                new(0, 0, 64, 64), 7, 5, 0));
        additional.Draw(sid, new(30, 30)); Assert.Contains((byte)100, pixels);
    }

    /// <summary>Rig가 필요한 파괴 경로는 소유자가 없을 때 이미지나 CS를 임의 생성하지 않는다.</summary>
    [Fact]
    public void DestroyedParticipantRequiresActualRig()
    {
        var storage = new RawSurfaceStorage(); int sid = storage.Pool.Allocate(SidAllocation.Client);
        Span<byte> obj = storage.Pool.AllocatedBytes(sid); obj[10] = 108;
        BinaryPrimitives.WriteUInt16LittleEndian(obj[12..], 1);
        BinaryPrimitives.WriteUInt32LittleEndian(obj[26..], 0x8000);
        var challenge = new ClientChallengeGlobals(); byte[] shape = TinyShape();
        var error = Assert.Throws<InvalidOperationException>(() => ClientMetaSpriteDraw.Draw(storage, challenge,
            WorldFrameTables.Create([]), new ShapeDatabase(shape), () => throw new InvalidOperationException(), key => key,
            sid, new(0, 0), new byte[64], 8, 8, new(0, 0, 8, 8), 7, 5, 0));
        Assert.Contains("실제 장치 미연결", error.Message);
        Assert.Equal(0u, challenge.Current);
    }

    /// <summary>Rig가 보유한 깊은 복사본은 원래 참가자 이미지 반납 뒤에도 표시된다.</summary>
    [Fact]
    public void DestroyedParticipantCanDrawCopiedRigImageAfterSourceRelease()
    {
        var storage = new RawSurfaceStorage(); int sid = storage.Pool.Allocate(SidAllocation.Client);
        Span<byte> obj = storage.Pool.AllocatedBytes(sid); obj[10] = 108;
        BinaryPrimitives.WriteUInt16LittleEndian(obj[12..], 1);
        BinaryPrimitives.WriteUInt32LittleEndian(obj[26..], 0x8002);
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        byte[] shape = TinyShape(); uint token = challenge.AllocateArray(shape.Length); shape.CopyTo(challenge.ArrayBytes(token));
        Memory<byte> source = challenge.Participant(0).Slice(0xbc, 20);
        BinaryPrimitives.WriteUInt32LittleEndian(source.Span[4..], token);
        BinaryPrimitives.WriteUInt32LittleEndian(source.Span[16..], (uint)shape.Length);
        byte[] copied = new byte[20]; challenge.CopyImage(copied, source, null); challenge.ClearArray(source);
        byte[] pixels = new byte[64 * 64]; Array.Fill(pixels, (byte)255);
        ClientMetaSpriteDraw.Draw(storage, challenge, WorldFrameTables.Create([]), new ShapeDatabase(shape),
            () => throw new InvalidOperationException(), key => key, sid, new(30, 30), pixels, 64, 64,
            new(0, 0, 64, 64), 7, 5, 0, qa => { Assert.Equal(1u, qa); return copied; });
        Assert.Contains((byte)100, pixels); Assert.Throws<InvalidOperationException>(() => challenge.ArrayBytes(token));
        challenge.ClearArray(copied);
    }

    /// <summary>실제 TYPE 그림 위에 현재 CS 설명을 같은 글꼴과 화면으로 합성한다.</summary>
    [Fact]
    public void BattleDrawUsesActualShapeAndDescriptionFont()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var files = GameFileSystem.Open(data); var definitions = MissionFortLoad.LoadTypeDefinitions(files);
        byte[] shapeBytes = files.ReadAllBytes("d/_shapes.shp"); var database = new ShapeDatabase(shapeBytes);
        var storage = new RawSurfaceStorage(); storage.Types.AddRange(MissionFortLoad.LoadTypeTable(files).Types);
        storage.Shapes.AddRange(TerrainDisplayShapes.Build(definitions, new Netstorm.Assets.ShapeDatabase(shapeBytes)));
        Assert.True(storage.Shapes[109].Loaded);
        int sid = storage.Pool.Allocate(SidAllocation.Client); storage.Pool.AllocatedBytes(sid)[10] = 109;
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        Span<byte> battle = challenge.Battle(0).Span;
        BinaryPrimitives.WriteUInt32LittleEndian(battle[0x18..], 78);
        BinaryPrimitives.WriteUInt32LittleEndian(battle[0x1c..], 78);
        byte[] widths = new byte[1024], mask = new byte[256]; mask[65] = 1;
        byte[] cache = GumpFontFixture.GlyphCache(widths, mask); GumpFontFixture.Put(cache, 36 + 65 * 4, 2);
        var fonts = new FontStore(path => path == "d/!Arial.normal.12.0.chfnt" ? cache : null,
            "Arial", (_, _, _, _) => throw new InvalidOperationException("예상하지 않은 글꼴 생성"));
        var frames = WorldFrameTables.Create(definitions); byte[] plain = new byte[640 * 480]; byte[] described = new byte[plain.Length];
        ClientMetaSpriteDraw.Draw(storage, challenge, frames, database, () => fonts, key => key,
            sid, new(320, 240), plain, 640, 480, new(0, 0, 640, 480), 7, 5, 0);
        battle[0xf9] = 65; battle[0xfa] = 0;
        ClientMetaSpriteDraw.Draw(storage, challenge, frames, database, () => fonts, key => key,
            sid, new(320, 240), described, 640, 480, new(0, 0, 640, 480), 7, 5, 0);
        Assert.Contains(plain, value => value != 0);
        Assert.NotEqual(plain, described);

        // 현재 좌석의 포구 프레임을 실제 TYPE과 SHP에서 읽어 표시한다.
        battle[0xf9] = 0; BinaryPrimitives.WriteUInt32LittleEndian(battle[0x38..], 1);
        byte[] occupied = new byte[plain.Length];
        ClientMetaSpriteDraw.Draw(storage, challenge, frames, database, () => fonts, key => key,
            sid, new(320, 240), occupied, 640, 480, new(0, 0, 640, 480), 7, 5, 0);
        Assert.NotEqual(plain, occupied);
    }
}
