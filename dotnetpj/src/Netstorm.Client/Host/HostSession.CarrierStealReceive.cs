using Netstorm.Core.Original;

// 같은 세션의 Form·Regular·음향을 크랩 수신 본문에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>크랩 내용물 이동 수신에 필요한 현재 장치 수명이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 현재 음향 소유자가 제공한 실제 전역 크랩 소리다.</summary>
    private Action? _worldCarrierStealSound;

    /// <summary>실제 내용물 Form과 음향이 준비된 뒤 수신용 장치를 한 번 연결한다.</summary>
    public void BuildCarrierStealReceiveWorldDevices(Action sound)
    {
        ArgumentNullException.ThrowIfNull(sound); RequireWorldEffectLifetime();
        if (_worldCarrierStealSound is not null) throw new InvalidOperationException("크랩 수신 장치 중복 연결");
        if (_worldContentForms is null || _surfaceStorage is null || !_surfaceStorage.UsesNativeTransmissionDevices())
            throw new InvalidOperationException("크랩 수신의 실제 Native 내용물 장치 미연결");
        _worldCarrierStealSound = sound;
    }

    /// <summary>같은 현재 Form 부모와 실제 491 미리보기 정기로 고정 수신을 실행한다.</summary>
    public void ReceiveWorldCarrierSteal(ReadOnlyMemory<byte> packet)
    {
        RequireWorldEffectLifetime();
        var forms = _worldContentForms ?? throw new InvalidOperationException("크랩의 실제 내용물 부모 미연결");
        Action sound = _worldCarrierStealSound ?? throw new InvalidOperationException("크랩 수신 장치 미연결");
        RawCarrierStealReceive.Receive(Pool, packet,
            (form, flags) => { if (flags != 0) throw new InvalidOperationException("크랩 내용물 분리 flags 오류"); forms.Unpop(form); },
            (form, parent, flags) => forms.Attach(form, parent, flags),
            parent => RawSquidSelection.StartContentPreview(Pool, parent, _islandLoadingDepth.Value,
                (sid, ev, payload) => { _ = PlayerProcesses.AddRegular(sid, ev, payload); },
                () => throw new InvalidOperationException("크랩 내용물 미리보기의 실제 Form 진단")), sound);
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 음향 연결을 반납한다.</summary>
    private void ReleaseCarrierStealReceiveWorld() => _worldCarrierStealSound = null;
}
