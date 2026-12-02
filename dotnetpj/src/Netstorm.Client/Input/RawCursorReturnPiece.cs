using Netstorm.Core.Original;

// 사용한 생산 조각을 실제 내용물과 난수로 원문 순서에 따라 반환한다.
namespace Netstorm.Client.Input;

/// <summary>현재 선택 타입과 조각 유지·소멸 설정이다.</summary>
public sealed class CursorReturnPieceState
{
    /// <summary>현재 선택한 타입 번호다.</summary>
    public uint Type { get; set; }
    /// <summary>현재 다리 타입 번호다.</summary>
    public uint BridgeType { get; set; } = 82;
    /// <summary>조각 유지 설정이다.</summary>
    public uint KeepPieces { get; set; }
    /// <summary>Fort 모드 설정이다.</summary>
    public uint Fort { get; set; }
    /// <summary>일반 모드의 소멸 시간 번호다.</summary>
    public byte LifetimeIndex { get; set; }
}

/// <summary>조각 반환 시 사용하는 현재 설정 및 타이머 경계다.</summary>
public sealed class CursorReturnPieceHooks
{
    /// <summary>원문 크기의 타이머 할당 성공 여부를 반환한다.</summary>
    public Func<uint, bool>? AllocateTimer { get; set; }
    /// <summary>생성된 조각의 자동 소멸 타이머를 연결한다.</summary>
    public Action<int, uint, float>? CreateTimer { get; set; }
    /// <summary>소비 시 현재 조각 유지 설정을 읽는다.</summary>
    public Func<uint>? ProductTimers { get; set; }
    /// <summary>할당 뒤 현재 Fort 모드를 읽는다.</summary>
    public Func<uint>? FortMode { get; set; }
    /// <summary>할당 뒤 현재 일반 모드 소멸 시간 번호를 읽는다.</summary>
    public Func<byte>? UnitRate { get; set; }
    /// <summary>연결 당시 효과만 복사한다.</summary>
    internal CursorReturnPieceHooks Copy() => (CursorReturnPieceHooks)MemberwiseClone();
}

/// <summary>10.78의 생산 조각 반환과 소멸 시간 선택 본체다.</summary>
public sealed class RawCursorReturnPiece
{
    /// <summary>일반 모드의 세 소멸 시간이다.</summary>
    private static readonly float[] Lifetimes = [10f, 5f, 1f];
    /// <summary>실제 내용물 생성기다.</summary>
    private readonly RawContainedCreate _contained;
    /// <summary>소비 위치에서 다시 읽는 현재 커서 설정이다.</summary>
    private readonly CursorReturnPieceState _state;
    /// <summary>같은 월드의 게임 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>복사된 타이머와 현재 설정 경계다.</summary>
    private readonly CursorReturnPieceHooks _hooks;

    /// <summary>실제 내용물 생성기와 난수, 타이머 경계를 빌린다.</summary>
    public RawCursorReturnPiece(RawContainedCreate contained, CursorReturnPieceState state, GameRandom random, CursorReturnPieceHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(contained); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(hooks);
        if (contained.Pool.Edition != OriginalEdition.Patch1078 || hooks.AllocateTimer is null || hooks.CreateTimer is null) throw new ArgumentException("조각 반환 10.78 자료 또는 타이머 미연결");
        _contained = contained; _state = state; _random = random; _hooks = hooks.Copy();
    }
    /// <summary>같은 실제 풀 정체성을 공개한다.</summary>
    public RawSidPool Pool => _contained.Pool;
    /// <summary>다리 조각은 패턴을 뽑고 일반 조각은 품질과 선택적 타이머를 복원한다.</summary>
    public void Return(uint flags, uint source, uint quality)
    {
        if (source == 0 || source >= Pool.Capacity || source > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(source));
        flags &= ~0x100u;
        if (_state.Type == _state.BridgeType)
        {
            uint pattern = unchecked((uint)CanonDecoder.SelectBridgePattern(unchecked((int)_random.Next(10000)), Pool.Edition));
            _contained.Create((int)source, _state.Type, pattern, flags, 0x10, 0); return;
        }
        if ((_hooks.ProductTimers?.Invoke() ?? _state.KeepPieces) == 0) flags |= 0x100;
        uint decreased = unchecked(quality - 1);
        int sid = _contained.Create((int)source, _state.Type, 0, flags, 0x10, unchecked((int)decreased) < 0 ? 0u : decreased);
        if ((_hooks.ProductTimers?.Invoke() ?? _state.KeepPieces) == 0 && _hooks.AllocateTimer!(0x28))
        {
            uint fort = _hooks.FortMode?.Invoke() ?? _state.Fort;
            float duration = BitConverter.UInt32BitsToSingle(0x38d1b717);
            if (fort == 0)
            {
                byte index = _hooks.UnitRate?.Invoke() ?? _state.LifetimeIndex;
                if (index >= Lifetimes.Length) throw new ArgumentOutOfRangeException(nameof(_state.LifetimeIndex));
                duration = Lifetimes[index];
            }
            _hooks.CreateTimer!(sid, 0, duration);
        }
    }
}
