using Netstorm.Core.Original;

// 실제 자산 표에서 원격 구역 그림의 링 간격을 읽는다.
namespace Netstorm.Client;

/// <summary>원격 구역 표식의 현재 SHP 프레임을 조회한다.</summary>
public static class NativeMetaSceneGlyph
{
    /// <summary>프레임 진단 뒤 현재 픽셀 폭과 높이로 배치 간격을 계산한다.</summary>
    public static int Extent(RawSurfaceStorage storage, uint type)
    {
        ArgumentNullException.ThrowIfNull(storage);
        if (type >= storage.Types.Count || type >= storage.Shapes.Count)
            throw new ArgumentOutOfRangeException(nameof(type), "메타 구역 TYPE/SHP의 실제 범위");
        OriginalTypeRecord selected = storage.Types[(int)type];
        SquidDisplayShape shape = storage.Shapes[(int)type];
        var hooks = new RiftShapeAccessHooks
        {
            TypeNumber = current => current.Token,
            FrameError = storage.RecordDisplayFrameError,
            Assertion = (expression, _, line) => storage.AssertDisplay(expression, @"c:\ns\o\rifttype.h", line),
            Shape = (selectedType, index) =>
            {
                SquidDisplayShape current = storage.Shapes[checked((int)selectedType)];
                if (!current.Loaded || index < 0 || index >= current.Frames.Count)
                    throw new ArgumentOutOfRangeException(nameof(index), "메타 구역 진단 복귀 뒤 SHP 물리 범위");
                SquidDisplayFrame frame = current.Frames[index];
                return [frame.Width, frame.Height];
            },
        };
        float[] pixels = RawRiftShapeAccess.ReadFrame(new(type, selected.Flags1, shape.FrameCount, shape.Loaded, selected.MaxHitPoints), 0, 0, hooks);
        return Math.Max((int)pixels[0] / 16, (int)pixels[1] / 11);
    }
}
