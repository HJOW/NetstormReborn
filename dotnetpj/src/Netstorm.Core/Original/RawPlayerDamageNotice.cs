using System.Buffers.Binary;

// cpppj/o/RawPlayerDamageNotice.cpp의 실제 Player→현재 AI 피해 통지 래퍼다.
namespace Netstorm.Core.Original;

/// <summary>같은9개 Player 기록/현재 Challenge 모드와 실제 비영 AI 소비자를 빌린다.</summary>
public sealed class RawPlayerDamageNotice
{
    /// <summary>180BYTE씩9개의 실제 현재 공유 Player다.</summary>
    private readonly ReadOnlyMemory<byte> _players;
    /// <summary>선택 시점에 읽는 같은 실제 소유자 모드다.</summary>
    private readonly SquidOwnerMode _mode;
    /// <summary>opaque32 AI 주소를 같은 실제 피해 본체로 전달한다.</summary>
    private readonly Action<uint, int, int>? _ai;
    /// <summary>실제 기록 폭을 확인하되 값 초기화/AI 생성은 하지 않는다.</summary>
    public RawPlayerDamageNotice(ReadOnlyMemory<byte> players, SquidOwnerMode mode, Action<uint, int, int>? ai = null)
    {
        ArgumentNullException.ThrowIfNull(mode);
        if (players.Length != 9 * 180) throw new ArgumentException("피해 통지 Player9 바이트 크기 오류", nameof(players));
        _players = players; _mode = mode; _ai = ai;
    }
    /// <summary>모드→owner→현재 AI DWORD→두 SID 순서를 유지하고 미선택 소비자는 요구하지 않는다.</summary>
    public void Notice(int owner, int victim, int attacker)
    {
        if (_mode.Challenge || owner < 1) return;
        if (owner >= 9) throw new ArgumentOutOfRangeException(nameof(owner), "피해 통지 Player 번호가 실제9기록 범위 밖임");
        uint token = BinaryPrimitives.ReadUInt32LittleEndian(_players.Span[(owner * 180 + 0xb0)..]);
        if (token == 0) return;
        (_ai ?? throw new InvalidOperationException("실제 Player AI 피해 반응00415460 미연결"))(token, victim, attacker);
    }
}
