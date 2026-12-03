using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 메타 좌석의 여덟 위치와 실제 선택 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 전투 좌석의 크기·카메라·프레임 결합을 대조한다.</summary>
public sealed class NativeMetaSeatPositionTests
{
    /// <summary>각 좌석의 위치와 프레임 순서가 전투 원점·포구와 함께 적용된다.</summary>
    [Fact]
    public void EightSeatsUseParticipantSizeCameraAndActualFrame()
    {
        var challenge = new ClientChallengeGlobals { BattleType = 109 }; challenge.Prepare();
        byte[] participant = new byte[0xcc];
        BinaryPrimitives.WriteInt32LittleEndian(participant.AsSpan(0xc4), 64);
        BinaryPrimitives.WriteInt32LittleEndian(participant.AsSpan(0xc8), 44);
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Battle(1).Span.Slice(0x10), BitConverter.SingleToUInt32Bits(10));
        BinaryPrimitives.WriteUInt32LittleEndian(challenge.Battle(1).Span.Slice(0x14), BitConverter.SingleToUInt32Bits(20));
        var camera = new RawCameraViewState(); RawCameraView.Initialize(camera);
        float diagonal = BitConverter.UInt32BitsToSingle(0x3f3504f8);
        (float X, float Y)[] expected = [(13, 27), (13, 21), (10, 24), (16, 24), (11 - diagonal, 22 - diagonal), (15 + diagonal, 26 + diagonal), (11 - diagonal, 26 + diagonal), (15 + diagonal, 22 - diagonal)];
        int[] order = [4, 0, 6, 2, 7, 3, 5, 1];
        // 좌석마다 원문 C 프레임 순서와 현재 카메라 및 크기를 함께 확인한다.
        for (uint seat = 0; seat < 8; seat++)
        {
            var calls = new List<string>();
            float[] actual = NativeMetaSeatPosition.Calculate(challenge, participant, 1, seat, camera,
                type => { calls.Add($"first:{type}"); return 100; },
                (type, frame) => { calls.Add($"muzzle:{type}:{frame}"); return [16, 22]; });
            Assert.Equal(expected[seat].X, actual[0], 5); Assert.Equal(expected[seat].Y, actual[1], 5);
            Assert.Equal(new[] { "first:109", $"muzzle:109:{100 + order[seat]}" }, calls);
        }
    }

    /// <summary>좌석 범위 관문은 다른 참가자 또는 장치를 요구하기 전에 적용한다.</summary>
    [Fact]
    public void InvalidSeatReturnsBeforeReadingOtherDevices()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMetaSeatPosition.Calculate(null!, ReadOnlyMemory<byte>.Empty, 0, 8, null!, null!, null!));
    }

    /// <summary>실제 장기 저장소와 현재 렌더러의 변경을 매 호출 다시 읽는다.</summary>
    [Fact]
    public void CurrentBindingReadsLiveFrameShapeAndRenderer()
    {
        var shape = new SquidDisplayShape { Loaded = true, FrameCount = 8 };
        // 좌석0이 선택하는 C+4 포구를 포함해 실제 프레임 여덟 개를 준비한다.
        for (int index = 0; index < 8; index++) shape.Frames.Add(new SquidDisplayFrame { MuzzleX = (short)(index == 4 ? 16 : 0), MuzzleY = 11 });
        var frames = new RiftTypeFrames(Enumerable.Range(0, 8).Select(index => new RiftFrameCode((byte)'C', 0, (byte)index, 0)));
        var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, [new OriginalTypeRecord()], [frames], [shape]);
        var challenge = new ClientChallengeGlobals { BattleType = 0 }; challenge.Prepare();
        var camera = new ClientCameraGlobals(); RawCameraView.Initialize(camera.RendererView);
        byte[] participant = new byte[0xcc]; BinaryPrimitives.WriteInt32LittleEndian(participant.AsSpan(0xc4), 64);
        float[] first = NativeMetaSeatPosition.CalculateCurrent(challenge, storage, camera, participant, 0, 0);
        Assert.Equal(3f, first[0]); Assert.Equal(2f, first[1]);
        storage.Shapes[0].Frames[4].MuzzleX = 32;
        Assert.Equal(4f, NativeMetaSeatPosition.CalculateCurrent(challenge, storage, camera, participant, 0, 0)[0]);
        camera.RendererView.CellFloatBits[0] = BitConverter.SingleToUInt32Bits(32);
        float[] second = NativeMetaSeatPosition.CalculateCurrent(challenge, storage, camera, participant, 0, 0);
        Assert.Equal(3f, second[0]); Assert.Equal(2f, second[1]);
        storage.Shapes[0].Frames[4].MuzzleY = 22;
        Assert.Equal(3f, NativeMetaSeatPosition.CalculateCurrent(challenge, storage, camera, participant, 0, 0)[1]);
    }
}
