// RawSurfaceAttack.cpp의 장기SoundState가 Runtime/World 교체에서 같은 장부를 유지한다.
namespace Netstorm.Core.Original;

/// <summary>실제Client의 소리 프로세스와 Wind/공통 비행이 공유할 유일한 현재 장부다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>최초BSS 프레임/256stamp를 보유하며 대여/반납에서 지우지 않는다.</summary>
    private readonly RawSoundProcessState _soundProcessState = new();
    /// <summary>Native의 같은 역할/진단 주소만 연결하고 현재 프레임/stamp는 보존한다.</summary>
    public RawSoundProcessState SoundState()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("장기 소리 장부의 Native 장치 미연결");
        _soundProcessState.SharedProcessType = GameAux().SoundProcessTypeBox; _soundProcessState.Debug = new(Checking()); return _soundProcessState;
    }
}
