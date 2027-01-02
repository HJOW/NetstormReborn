// 일반 입력 묶음이 끝난 다음 루프의 호스트 전환을 Native State 블록과 별도로 보관한다.
namespace Netstorm.Client;

/// <summary>DialogAction의 소유 문자열과 고정 해석 인자다. 큐는 동작을 실행하거나 문자열 고리를 다시 읽지 않는다.</summary>
public sealed record ClientDialogAction
{
    /// <summary>정확한 내부 명령 이름이며 취소 때 대소문자를 구분한다.</summary>
    public string Command { get; init; } = "";
    /// <summary>다음 루프까지 소유하는 명령 인자다.</summary>
    public string Argument { get; init; } = "";
    /// <summary>메타 해석 시 고정한 원문 명령 코드이며 최초값은 미해석 sentinel이다.</summary>
    public uint CommandCode { get; init; } = uint.MaxValue;
    /// <summary>원문 숫자 또는 문자열 고리 token이다.</summary>
    public uint Parameter { get; init; }
}

/// <summary>cpppj State.cpp의 단일 대기 전환과 Poll 전후 같은 요청 판정이다.</summary>
public sealed class ClientStateTransitionQueue
{
    /// <summary>Post가 빈 큐에만 넣으므로 현재 한 요청만 소유한다.</summary>
    private ClientDialogAction? _pending;
    /// <summary>새로 수락한 항목의 호스트 수명만 구별한다. Native phase/시각과 별개다.</summary>
    private ulong _sequence;
    /// <summary>현재 실제 대기 요청 유무이며 조회로 소비하지 않는다.</summary>
    public bool Pending => _pending is not null;
    /// <summary>빈 큐에서만 새 요청을 수락하고 감김에서도0을 빈 입력으로 남긴다.</summary>
    public void Post(ClientDialogAction action)
    {
        ArgumentNullException.ThrowIfNull(action); if (_pending is not null) return;
        _pending = action; _sequence = unchecked(_sequence + 1); if (_sequence == 0) _sequence++;
    }
    /// <summary>현재 한 요청을 소유권과 함께 꺼내며 빈 큐는 새 전환을 만들지 않는다.</summary>
    public ClientDialogAction? Take() { ClientDialogAction? current = _pending; _pending = null; return current; }
    /// <summary>Poll 이전에 있던 같은 요청만 꺼낸다. 새 요청/취소 뒤 교체와 예외의 선행 효과는 그대로 남긴다.</summary>
    public ClientDialogAction? TakeAfterPoll(Action poll)
    {
        ArgumentNullException.ThrowIfNull(poll); ulong previous = _pending is null ? 0 : _sequence; poll();
        return previous == 0 || _pending is null || previous != _sequence ? null : Take();
    }
    /// <summary>정확히 같은 내부 명령만 취소하고 다른 소유자의 전환은 보존한다.</summary>
    public bool Cancel(string command)
    {
        if (_pending is null || !string.Equals(_pending.Command, command, StringComparison.Ordinal)) return false;
        _pending = null; return true;
    }
}
