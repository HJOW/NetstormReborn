// 현재 슬롯 BYTE와 전역 DWORD를 진단 앞뒤에 다시 읽는 두 펜스 부모다.
namespace Netstorm.Core.Original;

/// <summary>원문의 서로 다른 펜스 재생성/수명 갱신 부모를 선택한다.</summary>
public enum FenceTypeOperation
{
    /// <summary>457890에서457460의 재생성을 호출한다.</summary>
    Rebuild,
    /// <summary>457e20에서4578f0의 수명 갱신을 호출한다.</summary>
    Refresh,
}
/// <summary>현재 진단과 선택된 기존 실제 몸체만 외부에서 빌린다.</summary>
public sealed class FenceTypeParentHooks
{
    /// <summary>같은 타입 재판정에 성공한 SID의 실제 하위다.</summary>
    public Action<int>? Body { get; set; }
    /// <summary>파일/행을 전달하며 정상 복귀 뒤 원문 분기를 계속하는 진단이다.</summary>
    public Action<string, string, uint>? Assertion { get; set; }
}
/// <summary>RawFenceTypeParent.cpp의 진단·현재 타입 재판정 순서를 보존한다.</summary>
public static class RawFenceTypeParent
{
    /// <summary>같은50BYTE와 현재 전체 DWORD를 읽고 미선택 장치를 실행하지 않는다.</summary>
    public static void Run(ReadOnlySpan<byte> raw, int sid, Func<uint> currentType, RawCheckingFlag checking, FenceTypeOperation operation, FenceTypeParentHooks hooks)
    {
        if (raw.Length != 50 || operation is not (FenceTypeOperation.Rebuild or FenceTypeOperation.Refresh)) throw new ArgumentException("펜스 타입 부모의 물리 슬롯/작업 오류");
        if (checking && raw[10] != currentType())
            (hooks.Assertion ?? throw new InvalidOperationException("펜스 타입 원문 진단 장치 미연결"))(
                "fence.getType() == sunFenceType", "\\Ns\\O\\Fence.cpp", operation == FenceTypeOperation.Rebuild ? 0x60fu : 0x602u);
        if (raw[10] == currentType())
            (hooks.Body ?? throw new InvalidOperationException("펜스 타입 부모의 실제 하위 미연결"))(sid);
    }
}
