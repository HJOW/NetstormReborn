using Netstorm.Client;
using Netstorm.Core.Original;

// 현재 원격 구역 그림의 프레임과 진단 복귀를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 자산 표의 구역 표식 간격 검사다.</summary>
public sealed class NativeMetaSceneGlyphTests
{
    /// <summary>프레임 치수, 부호 있는 나눗셈과 실제 물리 범위를 확인한다.</summary>
    [Fact]
    public void ExtentReadsCurrentFrameAndChecksBounds()
    {
        var storage = new RawSurfaceStorage();
        var shape = new SquidDisplayShape { Loaded = true, FrameCount = 1 };
        shape.Frames.Add(new SquidDisplayFrame { Width = 160, Height = 121 });
        storage.InitializeAssetTables([new OriginalTypeRecord()], [new RiftTypeFrames([])], [shape]);
        Assert.Equal(11, NativeMetaSceneGlyph.Extent(storage, 0));
        storage.Shapes[0].Frames[0].Width = -17;
        storage.Shapes[0].Frames[0].Height = -23;
        Assert.Equal(-1, NativeMetaSceneGlyph.Extent(storage, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMetaSceneGlyph.Extent(storage, 1));
    }

    /// <summary>진단에서 SHP를 교체하면 복귀 뒤 교체된 현재 프레임을 읽는다.</summary>
    [Fact]
    public void ReadsReplacementAfterAssertionReturns()
    {
        var storage = new RawSurfaceStorage();
        storage.InitializeAssetTables([new OriginalTypeRecord()], [new RiftTypeFrames([])], [new SquidDisplayShape { Loaded = false, FrameCount = 1 }]);
        int calls = 0;
        storage.BindDisplayDiagnostics(new StringBox(), (expression, file, line) =>
        {
            calls++;
            Assert.Equal("frameCheck( abstract, frame, false )", expression);
            Assert.Equal(@"c:\ns\o\rifttype.h", file);
            Assert.Equal(0xe1u, line);
            var replacement = new SquidDisplayShape { Loaded = true, FrameCount = 1 };
            replacement.Frames.Add(new SquidDisplayFrame { Width = 48, Height = 55 });
            storage.Shapes[0] = replacement;
        });
        Assert.Equal(5, NativeMetaSceneGlyph.Extent(storage, 0));
        Assert.Equal(1, calls);
    }
}
