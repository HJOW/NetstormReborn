using System.Buffers.Binary;
using Netstorm.Client.Display;

// cpppj의 장기 카메라와 현재 Renderer 입력을 보존한다.
namespace Netstorm.Client;
/// <summary>메타 투영 카메라의 현재 단정도 필드다.</summary>
public sealed class MetaProjectionCamera
{
    /// <summary>원본 각도의 사인과 코사인이다.</summary>
    public float Sine { get; set; } = (float)Math.Sin(0.7853981852531433);
    /// <summary>원본 각도의 코사인이다.</summary>
    public float Cosine { get; set; } = (float)Math.Cos(0.7853981852531433);
    /// <summary>현재 카메라 높이다.</summary>
    public float Height { get; set; }
    /// <summary>현재 카메라 애니메이터 수다.</summary>
    public uint Animating { get; set; }
}
/// <summary>CS 기록보다 오래 사는 투영 전역이다.</summary>
public sealed class MetaProjectionState
{
    /// <summary>같은 장기 카메라다.</summary>
    public MetaProjectionCamera Camera { get; } = new();
    /// <summary>최초 보정 완료 여부다.</summary>
    public uint Calibrated { get; set; }
    /// <summary>원본의 현재 기준 높이다.</summary>
    public float ReferenceHeight { get; set; } = 22;
    /// <summary>원본의 현재 기준 배율이다.</summary>
    public float ReferenceScale { get; set; } = 1;
}
/// <summary>현재 카메라 출력에서 읽을 화면 범위다.</summary>
public readonly record struct MetaProjectionView(RawCameraViewState Renderer, ScreenRect Viewport, int Width, int Height);
/// <summary>투영된 좌표와 클리핑 및 배율이다.</summary>
public readonly record struct MetaProjectedPoint(float X, float Y, uint Clipped, float Scale);
/// <summary>메타 섬의 현재 화면 투영 계산이다.</summary>
public static class NativeMetaProjection
{
    /// <summary>카메라 높이에 따른 배경 분모다.</summary>
    public static int Denominator(MetaProjectionCamera camera) => camera.Height < 20 ? RawCameraView.FtolLow((20.0 - camera.Height) * camera.Sine + 1.0) : 1;
    /// <summary>현재 Renderer 픽셀과 칸 배율을 이용한 중심 좌표다.</summary>
    private static (float X,float Y) Center(RawCameraViewState renderer, int x, int y) =>
        ((float)((double)unchecked(x + renderer.Pixels[0]) / BitConverter.UInt32BitsToSingle(renderer.CellFloatBits[0])),
         (float)((double)unchecked(y + renderer.Pixels[1]) / BitConverter.UInt32BitsToSingle(renderer.CellFloatBits[1])));
    /// <summary>현재 viewport 경계의 원문 DWORD 합을 먼저 계산한다.</summary>
    public static (float X,float Y) ViewportCenter(MetaProjectionView view) => Center(view.Renderer,
        unchecked(view.Viewport.Left + view.Viewport.Right) / 2, unchecked(view.Viewport.Top + view.Viewport.Bottom) / 2);
    /// <summary>실제 화면 크기의 중심을 viewport와 별도로 계산한다.</summary>
    public static (float X,float Y) ScreenCenter(MetaProjectionView view) => Center(view.Renderer, view.Width / 2, view.Height / 2);
    /// <summary>메타 좌표의 원근 투영과 평면 클리핑을 수행한다.</summary>
    public static MetaProjectedPoint Project(MetaProjectionCamera camera, MetaProjectionView view, float x, float y, float z)
    {
        var viewport = ViewportCenter(view); var screen = ScreenCenter(view);
        double dx = (double)x - viewport.X, dz = (double)z - camera.Height;
        float dy = (float)(((double)y - screen.Y) + dz * camera.Cosine); double depth = dz * camera.Sine;
        if (depth <= -1.0) return new((float)(viewport.X + dx), (float)((double)dy + screen.Y), 1, 0);
        double divisor = depth + 1.0;
        return new((float)(dx / divisor + viewport.X), (float)((double)dy / divisor + screen.Y), 0, (float)(1.0 / divisor));
    }
    /// <summary>최초 기준 투영을 보정하고 실제 진단 뒤 현재 전역에 저장한다.</summary>
    public static void Calibrate(MetaProjectionState state, MetaProjectionView view, Action<string,uint>? assertion)
    {
        if (state.Calibrated != 0) return; var temporary = new MetaProjectionCamera(); var result = Project(temporary,view,0,0,4);
        if (result.Clipped != 0) (assertion ?? throw new InvalidOperationException("메타 투영 진단 미연결"))("!clipped",0x439);
        state.ReferenceScale = result.Scale; state.ReferenceHeight = 60; state.Calibrated = 1;
    }
    /// <summary>투영·선택 정규화·객체 필드 저장 뒤 UI 클리핑을 판정한다.</summary>
    public static MetaProjectedPoint ProjectObject(Memory<byte> raw, MetaProjectionState state, MetaProjectionView view, uint screenFlags, float x, float y, float z, bool normalize)
    {
        var projected = Project(state.Camera,view,x,y,z); float scale = projected.Scale;
        if (normalize && (screenFlags & 0x10) != 0) scale = (float)((double)scale / state.ReferenceScale);
        uint fixedValue = unchecked((uint)RawCameraView.FtolLow((double)scale * 65536.0));
        BinaryPrimitives.WriteUInt16LittleEndian(raw.Span.Slice(8,2),unchecked((ushort)fixedValue));
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Span.Slice(0x1a,4),((fixedValue>>16)&0x3fff)|(projected.Clipped!=0?0x4000u:0));
        uint clipped = projected.Clipped;
        if ((scale < 0.9 || scale > 1.1) && scale != 0) clipped = 1;
        return new(projected.X,projected.Y,clipped,scale);
    }
}
