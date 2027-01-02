using System.Buffers.Binary;
using Netstorm.Core.Original;

// RawCampaignSession.cpp의 최종 실제 Regular 등록·실패 문맥을 같은 Native Host에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>기존 초기 등록 사슬을 유지하며 실제 Game 준비의 마지막 Kernel 경계를 설치한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Session의 실제 초기 사슬을 최종 등록했는지다.</summary>
    private bool _worldKernelRegistered;
    /// <summary>오류 기록의 안쪽에서 현재 정기 사슬을 보관한다.</summary>
    private RegularHandler? _worldKernelRegularInner;
    /// <summary>초기 등록/반납 상태만 읽으며 Kernel이나 게임값을 만들지 않는다.</summary>
    public bool NativeKernelRegistered => _worldKernelRegistered;
    /// <summary>같은 장기 Kernel/Host를 확인하고 원문 최외곽 Regular의 실패 문맥을 설치한다.</summary>
    public void BuildKernelWorldDevices(Action<int, string> log)
    {
        ArgumentNullException.ThrowIfNull(log); RequireGemRewardWorld();
        if (_worldKernelRegistered) throw new InvalidOperationException("실제 Kernel 초기등록 중복 연결");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("Kernel 초기등록 실제 Native Surface 미연결");
        if (!storage.Processes().UsesKernel(Kernel) || !ReferenceEquals(storage.Processes().Host(), PlayerProcesses) || !ReferenceEquals(PlayerProcesses.Pool(), Pool))
            throw new InvalidOperationException("Kernel 초기등록의 같은 실제 Kernel/Host/Pool 필요");
        RegularHandler previous = PlayerProcesses.Regular() ?? throw new InvalidOperationException("실제 Kernel 초기 Regular 사슬 미연결");
        _worldKernelRegularInner = previous;
        PlayerProcesses.SetRegularHandler((sid, ev, count, payload) =>
        {
            RequireWorldEffectLifetime();
            try
            {
                // World 대여 중에는 장기 기본 처리기가 자동 선택되지 않으므로 아크 스파이어와 마나 볼트를 실제 VT 본체로 보낸다.
                // 마나 볼트는 cpppj 세션 분배의 manaRegular 갈래다. 빠지면 볼트가 사라지지 않고 쌓인다. (2026-12-20 2.337)
                uint vtable = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid));
                // 윈드 플라이어(0x50a050)와 아이스 타워(0x50e888)도 cpppj 세션 분배에 있는 장기 본체다. (2026-12-20 2.337)
                // 비 벌룬(0x504198)도 같은 장기 본체다. (2026-12-20 2.339)
                if (vtable == 0x50e668 || (vtable is 0x509810 or RawNuggetRegular.NuggetVtable or 0x50a050 or 0x50e888 or 0x504198 && storage.UsesNativeTransmissionDevices()))
                    return storage.HandleDefaultRegular(sid, ev, count, payload);
                // 애시드 장벽(0x50e738)은 현재 세션의 포획 패킷 본체를 함께 쓴다. (2026-12-20 2.338)
                if (vtable == RawAcidFence.FenceVtable && _worldAcidZap is { } zap && storage.UsesNativeTransmissionDevices())
                    return storage.AcidFence(zap, () => MissionPlayer.BattleOwner).Handle(new Sid(unchecked((ushort)sid)), ev, count, payload);
                // 신전 소용돌이의 사건 0(섬 자산 정리)·1(상승 프레임)·2(회오리)·3(이탈 대기)·4(Descend)다. (2026-12-20 2.337, 0·3·4는 2026-12-23 DN 2.400)
                if (vtable is 0x5196f0 or 0x5197a8 or 0x519860 or 0x519918 && ev <= 4 && _daisAssetRegular is { } vortex)
                    return vortex.Handle(sid, ev, count, payload);
                return (_worldKernelRegularInner ?? throw new InvalidOperationException("Kernel 내부 정기 사슬 미연결"))(sid, ev, count, payload);
            }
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
    /// <summary>최외곽 오류 기록 안쪽에 새 정기를 끼울 때 현재 사슬을 반환한다.</summary>
    private RegularHandler? WorldRegularForComposition() => _worldKernelRegistered ? _worldKernelRegularInner : PlayerProcesses.Regular();
    /// <summary>최외곽 기록이 이미 설치됐다면 내부만 교체하고, 아니면 Host에 직접 설치한다.</summary>
    private void SetWorldRegularForComposition(RegularHandler handler)
    {
        if (_worldKernelRegistered) _worldKernelRegularInner = handler;
        else PlayerProcesses.SetRegularHandler(handler);
    }
    /// <summary>현재 Host 자식을 정리한 뒤 표지와 내부 참조를 반납한다.</summary>
    private void ReleaseKernelWorld() { _worldKernelRegistered = false; _worldKernelRegularInner = null; }
}
