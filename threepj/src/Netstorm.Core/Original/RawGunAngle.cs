// PATCH Gunanim의 실제 프레임 인덱스와 Graph 방향 표를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>cpppj RawGunAngle.h의 00467610 계산과 진단 복귀 순서를 제공한다.</summary>
public static class RawGunAngle
{
    /// <summary>DAT00540940의 원본20개 binary32 각도이며 프레임 번호와 구별한다.</summary>
    private static readonly float[] Angles = [0, 21, 35, 52, 71, 86, 97, 115, 121, 148, 180, 205, 237, 256, 272, 282, 291, 314, 328, 345];

    /// <summary>signed 나눗셈의 0 방향 절삭과 상한19를 적용하고 진단 뒤에도 같은 지역 인덱스를 반환한다.</summary>
    public static int PatchGunFrameIndex(int frame, RawCheckingFlag checking, Action<string, string, uint> assertion)
    {
        int index = frame / 5;
        if (index > 18) index = 19;
        if (checking.Read() != 0 && (index < 0 || index >= 20)) assertion("0 <= index && index < 20", "\\Ns\\O\\Gunanim.cpp", 0x387);
        return index;
    }

    /// <summary>실제 프레임을20칸 각도 표로 읽어 원문45/135/225/315 경계의 Graph 번호를 반환한다.</summary>
    public static uint PatchGunGraphFromFrame(int frame, RawCheckingFlag checking, Action<string, string, uint> assertion)
    {
        int index = PatchGunFrameIndex(frame, checking, assertion);
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(frame), "Gunanim 음수 인덱스의 원본 무효 메모리 경로");
        float angle = Angles[index];
        if (angle >= 45) { if (angle < 135) return 1; if (angle < 225) return 2; if (angle < 315) return 3; }
        return 0;
    }
}
