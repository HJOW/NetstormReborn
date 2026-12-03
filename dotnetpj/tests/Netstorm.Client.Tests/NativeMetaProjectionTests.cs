using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Tests;

// cpppj 투영의 관측과 실제 필드 저장 순서를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 렌더러·카메라와 raw 객체의 메타 투영 검사다.</summary>
public sealed class NativeMetaProjectionTests
{
    /// <summary>독립 cpppj 1024개 입력의 결과와 원본 필드를 비교한다.</summary>
    [Fact]
    public void MatchesCppProjectionObservations()
    {
        string[][] rows = X86Fixture.ReadFile("native-meta-projection-cpp.tsv"); Assert.Equal(1024, rows.Length);
        // 각 입력에 독립 렌더러·카메라·객체를 사용한다.
        for (int i = 0; i < rows.Length; i++)
        {
            var renderer = new RawCameraViewState(); renderer.Pixels[0] = i % 401 - 200; renderer.Pixels[1] = i % 301 - 150;
            renderer.CellFloatBits[0] = BitConverter.SingleToUInt32Bits(16); renderer.CellFloatBits[1] = BitConverter.SingleToUInt32Bits(11);
            var view = new MetaProjectionView(renderer, new(i % 31 - 15, i % 27 - 13, 640 + i % 51, 480 + i % 43), 1024 + i % 3 * 256, 768 + i % 2 * 32);
            var state = new MetaProjectionState(); state.Camera.Height = (i % 41 - 20) * .5f; state.ReferenceScale = (i % 13 + 1) * .125f;
            uint flags = i % 2 != 0 ? 0x10u : 0; bool normalize = i % 3 == 0;
            float x = (i % 71 - 35) * .25f, y = (i % 67 - 33) * .5f, z = (i % 61 - 30) * .25f;
            byte[] raw = new byte[50]; Array.Fill(raw, (byte)0xa5);
            var result = NativeMetaProjection.ProjectObject(raw, state, view, flags, x, y, z, normalize);
            string actual = string.Join(',', BitConverter.SingleToUInt32Bits(result.X), BitConverter.SingleToUInt32Bits(result.Y),
                BitConverter.SingleToUInt32Bits(result.Scale), result.Clipped, BinaryPrimitives.ReadUInt16LittleEndian(raw.AsSpan(8)),
                BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(26)), NativeMetaProjection.Denominator(state.Camera));
            Assert.Equal("P" + i, rows[i][0]); Assert.Equal(rows[i][1], actual);
            // 원본이 쓰지 않는 나머지 객체 바이트를 보존한다.
            for (int j = 0; j < raw.Length; j++)
                if (j is not (8 or 9 or 26 or 27 or 28 or 29)) Assert.Equal(0xa5, raw[j]);
        }
    }

    /// <summary>후행 배율 판정은 먼저 기록한 투영 클립 비트를 다시 쓰지 않는다.</summary>
    [Fact]
    public void ScaleClipDoesNotRewriteObjectPlaneClip()
    {
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        var view = new MetaProjectionView(renderer, new(0, 0, 640, 480), 1024, 768);
        byte[] raw = new byte[50];
        var result = NativeMetaProjection.ProjectObject(raw, new(), view, 0, 0, 0, 4, false);
        Assert.Equal(1u, result.Clipped); Assert.True(result.Scale > 0 && result.Scale < .9);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(26)) & 0x4000u);
    }

    /// <summary>최초 보정만 기준을 설정하고 같은 Renderer의 현재 픽셀을 조회한다.</summary>
    [Fact]
    public void CalibrationRunsOnceAndReadsCurrentRenderer()
    {
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        var view = new MetaProjectionView(renderer, new(0, 0, 640, 480), 1024, 768);
        var state = new MetaProjectionState(); var before = NativeMetaProjection.ViewportCenter(view);
        renderer.Pixels[0] = 16; Assert.Equal(before.X + 1, NativeMetaProjection.ViewportCenter(view).X);
        NativeMetaProjection.Calibrate(state, view, null);
        Assert.Equal(1u, state.Calibrated); Assert.Equal(60, state.ReferenceHeight); Assert.True(state.ReferenceScale > 0);
        state.ReferenceHeight = 7; state.ReferenceScale = 9;
        NativeMetaProjection.Calibrate(state, view, null);
        Assert.Equal(7, state.ReferenceHeight); Assert.Equal(9, state.ReferenceScale);
    }

    /// <summary>raw 뒷부분이 부족하면 앞선 분수 기록은 보존한다.</summary>
    [Fact]
    public void ShortObjectPreservesFirstWriteBeforeFailure()
    {
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        var view = new MetaProjectionView(renderer, new(0, 0, 640, 480), 1024, 768);
        byte[] raw = new byte[10]; Array.Fill(raw, (byte)0xa5);
        Assert.Throws<ArgumentOutOfRangeException>(() => NativeMetaProjection.ProjectObject(raw, new(), view, 0, 0, 0, 0, false));
        Assert.Equal(0, raw[8]); Assert.Equal(0, raw[9]); Assert.Equal(0xa5, raw[7]);
    }
}
