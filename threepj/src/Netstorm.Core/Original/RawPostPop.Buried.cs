// SquidPostPop.cpp의 같은 풀 buried 등록·판정을 공통 분배기에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>실제 오벨리스크 후처리를 공통 깊이의 한 번 호출로 유지한다.</summary>
public sealed partial class RawPostPop
{
    /// <summary>현재 Session이 같은 장기 Storage에서 빌리는 실제 몸체다.</summary>
    private RawBuriedPostPop? _buriedPostPop;
    /// <summary>다른 풀을 거부하고 null이면 이번 Session의 등록만 반납한다.</summary>
    public void SetBuriedPostPop(RawBuriedPostPop? body)
    {
        if (body is not null && !ReferenceEquals(body.Pool, _pool)) throw new ArgumentException("buried Pop/후처리 풀 불일치", nameof(body));
        _buriedPostPop = body;
    }
    /// <summary>모체 TYPE 추측 없이 현재 실제 가상표로 등록 본체를 선택한다.</summary>
    public bool HandlesBuried(int sid) => _buriedPostPop is not null && _buriedPostPop.Handles(sid);
}
