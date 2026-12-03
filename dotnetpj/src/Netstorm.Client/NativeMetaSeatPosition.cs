using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 메타 전투의 현재 참가자 크기와 카메라를 실제 좌석 좌표로 환산한다.
namespace Netstorm.Client;

/// <summary>NativeMetaSail.cpp의 여덟 좌석 계산과 포구 조회 순서다.</summary>
public static class NativeMetaSeatPosition
{
    /// <summary>원문의 단정도 대각선 성분이다.</summary>
    private static readonly float Diagonal = BitConverter.UInt32BitsToSingle(0x3f3504f8);
    /// <summary>좌석별 현재 칸 보정이다.</summary>
    private static readonly (float X, float Y)[] Offset = [(0, 1), (0, -1), (-1, 0), (1, 0), (-Diagonal, -Diagonal), (Diagonal, Diagonal), (-Diagonal, Diagonal), (Diagonal, -Diagonal)];
    /// <summary>좌석별 참가자 폭과 높이 배율이다.</summary>
    private static readonly (float X, float Y)[] Scale = [(0.5f, 1), (0.5f, 0), (0, 0.5f), (1, 0.5f), (0, 0), (1, 1), (0, 1), (1, 0)];
    /// <summary>전투 TYPE의 C 프레임에 더하는 좌석 순서다.</summary>
    private static readonly int[] SeatOrder = [4, 0, 6, 2, 7, 3, 5, 1];

    /// <summary>실제 장기 저장소의 현재 C 프레임과 SHP 포구·현재 렌더러를 빌려 계산한다.</summary>
    public static float[] CalculateCurrent(ClientChallengeGlobals challenge, RawSurfaceStorage storage, ClientCameraGlobals camera, ReadOnlyMemory<byte> participant, uint battle, uint seat)
        => Calculate(challenge, participant, battle, seat, camera.RendererView,
            type => CurrentFirstFrame(storage, type), (type, frame) => CurrentMuzzle(storage, type, frame));

    /// <summary>실제 현재 TYPE의 C 방향 첫 프레임을 조회한다.</summary>
    public static int CurrentFirstFrame(RawSurfaceStorage storage, uint type) => storage.Frames[checked((int)type)].Run((byte)'C').First;

    /// <summary>실제 현재 TYPE·SHP의 범위 진단 뒤 선택된 포구를 읽는다.</summary>
    public static float[] CurrentMuzzle(RawSurfaceStorage storage, uint type, int frame)
    {
        OriginalTypeRecord record = storage.Types[checked((int)type)]; SquidDisplayShape shape = storage.Shapes[checked((int)type)];
        var access = new RiftShapeAccessHooks
        {
            TypeNumber = selected => selected.Token, FrameError = storage.RecordDisplayFrameError, Assertion = storage.AssertDisplay,
            Shape = (selected, currentFrame) =>
            {
                SquidDisplayShape current = storage.Shapes[checked((int)selected)];
                if (!current.Loaded || currentFrame < 0 || currentFrame >= current.Frames.Count)
                    throw new ArgumentOutOfRangeException(nameof(currentFrame), "메타 좌석 진단복귀 뒤 SHP 포구 물리 범위");
                SquidDisplayFrame header = current.Frames[currentFrame]; return [header.MuzzleX, header.MuzzleY];
            },
        };
        return RawRiftShapeAccess.ReadFrame(new(type, record.Flags1, shape.FrameCount, shape.Loaded, record.MaxHitPoints), frame, 0, access);
    }

    /// <summary>현재 참가자·전투·카메라와 실제 포구 장치를 빌려 좌표 두 개를 반환한다.</summary>
    public static float[] Calculate(ClientChallengeGlobals challenge, ReadOnlyMemory<byte> participant, uint battle, uint seat, RawCameraViewState camera, Func<uint, int> firstFrame, Func<uint, int, float[]> muzzle)
    {
        if (seat >= Offset.Length) throw new ArgumentOutOfRangeException(nameof(seat), "메타 좌석의 읽기 전용8쌍 물리 범위");
        int width = BinaryPrimitives.ReadInt32LittleEndian(participant.Span.Slice(0xc4, 4));
        int height = BinaryPrimitives.ReadInt32LittleEndian(participant.Span.Slice(0xc8, 4));
        float x = (float)((double)width / BitConverter.UInt32BitsToSingle(camera.CellFloatBits[0]) * Scale[seat].X + Offset[seat].X);
        float y = (float)((double)height / BitConverter.UInt32BitsToSingle(camera.CellFloatBits[1]) * Scale[seat].Y + Offset[seat].Y);
        uint type = challenge.BattleType;
        int frame = unchecked((firstFrame ?? throw new InvalidOperationException("메타 좌석의 실제 첫 프레임 미연결"))(type) + SeatOrder[seat]);
        float[] point = (muzzle ?? throw new InvalidOperationException("메타 좌석의 실제 포구 미연결"))(type, frame);
        if (point.Length < 2) throw new ArgumentOutOfRangeException(nameof(muzzle), "메타 좌석 포구의 실제 좌표 부족");
        float movedX = (float)((double)point[0] / BitConverter.UInt32BitsToSingle(camera.BaseCellFloatBits[0]) + x);
        float movedY = (float)((double)point[1] / BitConverter.UInt32BitsToSingle(camera.BaseCellFloatBits[1]) + y);
        ReadOnlySpan<byte> record = challenge.Battle(battle).Span;
        return [(float)((double)BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(record.Slice(0x10, 4))) + movedX),
            (float)((double)BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(record.Slice(0x14, 4))) + movedY)];
    }
}
