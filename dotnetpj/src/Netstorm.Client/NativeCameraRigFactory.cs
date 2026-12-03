using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 현재 객체와 커널에서 기존 카메라 Rig를 찾거나 실제 Form으로 부착한다.
namespace Netstorm.Client;

/// <summary>원본 카메라 Rig 검색과 부착에 필요한 현재 장치다.</summary>
public sealed class NativeCameraRigFactoryHooks
{
    /// <summary>현재 카메라의 실제 부모 객체를 조회한다.</summary>
    public Func<uint>? CurrentObject { get; init; }
    /// <summary>현재 실제 커널을 조회한다.</summary>
    public Func<Kernel>? Kernel { get; init; }
    /// <summary>현재 실제 Form 물리를 조회한다.</summary>
    public Func<uint, ReadOnlyMemory<byte>>? Raw { get; init; }
    /// <summary>현재 실제 프로세스 호스트를 조회한다.</summary>
    public Func<SquidProcessHost>? Host { get; init; }
    /// <summary>현재 카메라 애니메이터 TYPE을 조회한다.</summary>
    public Func<uint>? Type { get; init; }
    /// <summary>원본 검색 진단을 소비한다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
}

/// <summary>현재 부모의 첫 카메라 Rig를 재사용하거나 새 실제 프로세스를 부착한다.</summary>
public static class NativeCameraRigFactory
{
    /// <summary>선택된 위치에서만 실제 장치를 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("CameraRig 공장의 실제 장치 미연결");

    /// <summary>부모 0은 조기 반환하며 새 생성 뒤 부모를 다시 조회해 현재 객체에 부착한다.</summary>
    public static void Retarget(float initial, float target, NativeCameraRigGlobals globals, NativeCameraRigHooks rigHooks, NativeCameraRigFactoryHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(rigHooks); ArgumentNullException.ThrowIfNull(hooks);
        uint owner = Need(hooks.CurrentObject)(); if (owner == 0) return;
        Kernel kernel = Need(hooks.Kernel)();
        // 실제 PID 순서에서 현재 Form TYPE과 첫 같은 부모를 다시 확인한다.
        for (uint pid = 0; pid <= kernel.Capacity(); pid++)
        {
            if (kernel.Get(pid) is not SquidProcess process) continue;
            ReadOnlyMemory<byte> raw = Need(hooks.Raw)(unchecked((uint)process.Form()));
            if (raw.Length < 11) throw new ArgumentOutOfRangeException(nameof(hooks), "CameraRig 현재 ProcessForm 물리 부족");
            if (raw.Span[10] != Need(hooks.Type)()) continue;
            BaseProcess? selected = kernel.Get(pid);
            if (selected is null) Need(hooks.Assertion)("p != NULL", ".\\Animator3d.cpp", 0x344);
            if (selected is not NativeCameraRig rig) throw new InvalidOperationException("현재 CameraAnimator TYPE의 실제 클래스 미연결");
            if (unchecked((uint)rig.Parent()) == owner) { rig.Target(target); return; }
        }

        var created = new NativeCameraRig(initial, target, globals, rigHooks); bool handedToHost = false;
        try
        {
            uint current = Need(hooks.CurrentObject)(); if (current == 0) return;
            if (current > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(hooks), "CameraRig 현재 DWORD owner의 WORD 물리 범위");
            SquidProcessHost host = Need(hooks.Host)(); uint type = Need(hooks.Type)();
            handedToHost = true; _ = host.Attach(created, type, unchecked((int)current), 0x10);
        }
        finally { if (!handedToHost) created.Dispose(); }
    }
}
