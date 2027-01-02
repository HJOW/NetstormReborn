// 맨 오 워 세 주문은 선택 시점마다 장기 역할 배열의 전체 DWORD를 읽는다.
namespace Netstorm.Core.Original;

/// <summary>RawGameAuxState.h의00541324/328/32c 현재 주문 TYPE 주소다.</summary>
public sealed partial class RawGameAuxState
{
    /// <summary>보호 PE의 최초179/180/181이며 Session/World 준비에서 다시 쓰지 않는다.</summary>
    public uint[] ManoSpellTypes { get; } = [179, 180, 181];
    /// <summary>계열0~2의 같은 현재 전체 DWORD를 반환한다.</summary>
    public uint ManoSpellType(uint level) => level < ManoSpellTypes.Length ? ManoSpellTypes[(int)level] : throw new ArgumentOutOfRangeException(nameof(level), "맨 오 워 현재 주문 계열 범위");
}
