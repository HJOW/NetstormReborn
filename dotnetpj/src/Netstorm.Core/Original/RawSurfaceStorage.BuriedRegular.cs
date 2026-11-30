// 매몰 정기는 같은 장기 프레임·첫 게임 난수로 실행하며 Session/World를 요구하지 않는다.
namespace Netstorm.Core.Original;

/// <summary>RawSurfaceStorage.cpp의 BuriedRegular 장기 본체를 유지한다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>최초 보상 선택과 같은 실제 난수 owner다.</summary>
    private GameRandom? _buriedRandom;
    /// <summary>첫 실제 호출 뒤 세션 반납에도 남는 매몰 정기다.</summary>
    private RawBuriedRegular? _buriedRegular;
    /// <summary>현재 TYPE 프레임과 같은 표시 실행기를 빌려 실제 장기 본체를 한 번 구성한다.</summary>
    public RawBuriedRegular BuriedRegular()
    {
        GameRandom random = _buriedRandom ?? throw new InvalidOperationException("오벨리스크의 실제 장기 난수 소유자 미결합");
        return _buriedRegular ??= new(Pool, Frames, FrameExecutor(), random);
    }
}
