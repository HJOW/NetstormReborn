using Netstorm.Core.Original;

// 같은 실제 Native 장기 장부를 음향/비행에 빌리며 독립typed Session의 원문 수명도 보존한다.
namespace Netstorm.Client.Host;

/// <summary>실제 현재 소리 장부의 조회와 World 반납 관문이다.</summary>
public sealed partial class HostSession
{
    /// <summary>독립typed 입력만 Session 소유 장부를 가지며 Native에는 사용하지 않는다.</summary>
    private RawSoundProcessState? _standaloneSoundState;
    /// <summary>Native에서만 실제 같은 이름표/위치음을 연결한다. 독립typed는 거짓을 반환한다.</summary>
    public bool BindWorldAttackSound(IRawSurfaceAttackSoundNames names, Action<float, float, uint> sound)
    {
        RequireWorldEffectLifetime(); ArgumentNullException.ThrowIfNull(names); ArgumentNullException.ThrowIfNull(sound);
        if (_surfaceStorage is not { } storage || !storage.UsesNativeTransmissionDevices()) return false;
        storage.BindAttackSound(names, sound); return true;
    }
    /// <summary>같은 현재 장부만 반환하고 준비/재결합에서 프레임·stamp를 지우지 않는다.</summary>
    public RawSoundProcessState WorldSoundState
    {
        get
        {
            RequireWorldEffectLifetime();
            if (_surfaceStorage is { } storage && storage.UsesNativeTransmissionDevices()) return storage.SoundState();
            return _standaloneSoundState ??= new() { SharedProcessType = GameAux.SoundProcessTypeBox, Debug = new(() => AiChecking.Read()) };
        }
    }
}
