using System.Buffers.Binary;
using Netstorm.Core.Original;

// RawCampaignSession.cpp의 최종 실제 Regular 등록·실패 문맥을 같은 Native Host에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>기존 초기 등록 사슬을 유지하며 실제 Game 준비의 마지막 Kernel 경계를 설치한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Session의 실제 초기 사슬을 최종 등록했는지다.</summary>
    private bool _worldKernelRegistered;
    /// <summary>초기 등록/반납 상태만 읽으며 Kernel이나 게임값을 만들지 않는다.</summary>
    public bool NativeKernelRegistered => _worldKernelRegistered;
    /// <summary>같은 장기 Kernel/Host를 확인하고 원문 최외곽 Regular의 실패 문맥을 설치한다.</summary>
    public void BuildKernelWorldDevices(Action<int, string> log)
    {
        ArgumentNullException.ThrowIfNull(log); RequireBombRegularWorld(); RequireGemRewardWorld();
        if (_worldKernelRegistered) throw new InvalidOperationException("실제 Kernel 초기등록 중복 연결");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("Kernel 초기등록 실제 Native Surface 미연결");
        if (!storage.Processes().UsesKernel(Kernel) || !ReferenceEquals(storage.Processes().Host(), PlayerProcesses) || !ReferenceEquals(PlayerProcesses.Pool(), Pool))
            throw new InvalidOperationException("Kernel 초기등록의 같은 실제 Kernel/Host/Pool 필요");
        RegularHandler previous = PlayerProcesses.Regular() ?? throw new InvalidOperationException("실제 Kernel 초기 Regular 사슬 미연결");
        PlayerProcesses.SetRegularHandler((sid, ev, count, payload) =>
        {
            RequireWorldEffectLifetime();
            try { return previous(sid, ev, count, payload); }
            catch
            {
                // 원문 LogRegularFailure는 noexcept다. 진단 장치 실패도 원래 게임 예외를 가리지 않는다.
                try
                {
                    uint type = 0xffff, table = 0, raw42 = 0; int frame = 0;
                    if (sid >= 0 && sid < Pool.Capacity) { ReadOnlySpan<byte> raw = Pool.RawSlot(sid); type = raw[10]; table = BinaryPrimitives.ReadUInt32LittleEndian(raw); frame = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]); raw42 = BinaryPrimitives.ReadUInt32LittleEndian(raw[42..]); }
                    log(0x1d, $"실제 Regular 실패 SID{sid} TYPE{type} VT{table:x8} event{ev} count{count} payload{BitConverter.SingleToUInt32Bits(payload):x8} frame{frame} raw42={raw42:x8}\n");
                }
                catch { /* 원문 noexcept 진단처럼 최초 Regular 예외를 그대로 전파한다. */ }
                throw;
            }
        });
        _worldKernelRegistered = true;
    }
    /// <summary>현재 Host 자식을 정리한 뒤 표지만 반납하며 다른 장기 프로세스는 보존한다.</summary>
    private void ReleaseKernelWorld() => _worldKernelRegistered = false;
}
