using System.Buffers.Binary;
using System.Text;

// 건설 비용 부족의 현재 Player 기록·권한 분기와 환불 뒤 취소 통지를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>비용 부족 처리의 독립 입력과 실제 현재 권한 조회를 보관한다.</summary>
public sealed partial class ConstructionPlaceState
{
    /// <summary>공유 권한 조회가 없는 입력의 서버 권한이다.</summary>
    public bool Authority { get; set; } = true;
    /// <summary>안내를 선택하는 위치에서 현재 서버 권한을 읽는다.</summary>
    public Func<bool>? SharedAuthority { get; set; }
    /// <summary>독립 재생의 Player0~8 비용 부족 표시 DWORD다.</summary>
    public uint[] PlayerFlags { get; } = new uint[9];
    /// <summary>독립 재생의 Player0~8 안내 이름이며 실제 안내 시점에 읽는다.</summary>
    public string[] PlayerNames { get; } = Enumerable.Repeat(string.Empty, 9).ToArray();
    /// <summary>현재 권한 또는 독립 권한 입력을 선택한다.</summary>
    public bool CurrentAuthority() => SharedAuthority?.Invoke() ?? Authority;
}

/// <summary>건설 취소의 11BYTE 본문 필드이며 대상 Player DWORD는 별도로 전달한다.</summary>
public readonly record struct ConstructionRejectNotice
{
    /// <summary>취소할 원래 X 좌표다.</summary>
    public float X { get; init; }
    /// <summary>취소할 원래 Y 좌표다.</summary>
    public float Y { get; init; }
    /// <summary>원래 TYPE의 하위 BYTE다.</summary>
    public byte Type { get; init; }
    /// <summary>원래 인자의 하위 BYTE다.</summary>
    public byte Argument { get; init; }
    /// <summary>원래 방향의 하위 BYTE다.</summary>
    public byte Direction { get; init; }
}

/// <summary>비용 부족 안내와 취소 전송의 실제 효과를 연결한다.</summary>
public sealed partial record ConstructionPlaceHooks
{
    /// <summary>원문 서식 키와 현재 Player 이름으로 안내를 조립한다.</summary>
    public Func<string, string, string>? Format { get; init; }
    /// <summary>대상 Player를 제외한 다른 Player에게 안내한다.</summary>
    public Action<uint, string>? TellOthers { get; init; }
    /// <summary>대상 Player에게 원문 안내 키를 전달한다.</summary>
    public Action<uint, string>? TellPlayer { get; init; }
    /// <summary>비권한 클라이언트의 로컬 안내를 표시한다.</summary>
    public Action<string>? Tell { get; init; }
    /// <summary>환불 뒤 같은 전체 Player 번호에 취소 본문을 보낸다.</summary>
    public Action<uint, ConstructionRejectNotice>? SendReject { get; init; }
}

/// <summary>00442b50/00442af0의 효과 순서와 현재 Player base 선택을 보존한다.</summary>
public sealed partial class RawConstructionPlace
{
    /// <summary>PATCH Player9개·각180BYTE의 물리 크기다.</summary>
    private const int FinancialPlayersSize = 9 * 180;
    /// <summary>현재 조회기가 없을 때 빌리는 실제 Player 기록이다.</summary>
    private Memory<byte> _financialPlayers;
    /// <summary>호출 진입마다 실제 현재 Player base를 한 번 선택하는 장치다.</summary>
    private Func<Memory<byte>>? _currentFinancialPlayers;

    /// <summary>비용 부족 비트를 먼저 켠 뒤 권한별 안내·환불 또는 차감을 원문 순서로 실행한다.</summary>
    public void ChargeShortfall(uint type, uint player, float x, float y, uint argument, uint direction)
    {
        RequirePatch();
        Memory<byte> selected = _currentFinancialPlayers is not null ? FinancialPlayers() : _financialPlayers;
        if (type >= _types.Count || type > byte.MaxValue) throw new ArgumentOutOfRangeException(nameof(type), "건설 비용 TYPE 범위");
        float cost = _types[(int)type].Cost;
        if (player > 8) throw new ArgumentOutOfRangeException(nameof(player), "건설 비용 Player 번호 범위");
        int offset = checked((int)player * 180);
        uint flags = selected.IsEmpty ? _state.PlayerFlags[player] : BinaryPrimitives.ReadUInt32LittleEndian(selected.Span[(offset + 0x54)..]);
        bool reported = (flags & 0x400) != 0;
        if (selected.IsEmpty) _state.PlayerFlags[player] = flags | 0x400;
        else BinaryPrimitives.WriteUInt32LittleEndian(selected.Span[(offset + 0x54)..], flags | 0x400);
        if (_state.CurrentAuthority())
        {
            if (!reported) NeedFinancial(_hooks.TellOthers)(player, NeedFinancial(_hooks.Format)("ClientCheated(%s)", FinancialName(selected, offset, player)));
            NeedFinancial(_hooks.TellPlayer)(player, "ServerThinksYouCheated");
            if (0f < x && x < 256f && 0f < y && y < 256f) Reject(type, player, x, y, argument, direction);
            return;
        }
        AddMoney(player, -cost);
        if (!reported) NeedFinancial(_hooks.Tell)(NeedFinancial(_hooks.Format)("ServerCheated(%s)", FinancialName(selected, offset, player)));
    }

    /// <summary>환불의 현재 TYPE/상태 재조회가 끝난 뒤 원래 좌표와 하위 BYTE 인자를 취소 통지한다.</summary>
    public void Reject(uint type, uint player, float x, float y, uint argument, uint direction)
    {
        RequirePatch(); Refund(type, player);
        NeedFinancial(_hooks.SendReject)(player, new() { X = x, Y = y, Type = unchecked((byte)type), Argument = unchecked((byte)argument), Direction = unchecked((byte)direction) });
    }

    /// <summary>같은 수명의 실제 Player 기록을 빌리며 현재 조회기 유무와 무관하게 재연결할 수 있다.</summary>
    public void BindPlayerRecords(Memory<byte> players)
    {
        RequirePatch();
        if (players.Length != FinancialPlayersSize) throw new ArgumentException("건설 비용 Player9 기록 크기 오류", nameof(players));
        _financialPlayers = players;
    }

    /// <summary>현재 Player 조회기를 한 번 설치하며 설치 중에는 기록을 조회하지 않는다.</summary>
    public void BindCurrentPlayers(Func<Memory<byte>> players)
    {
        RequirePatch();
        if (players is null || _currentFinancialPlayers is not null) throw new ArgumentException("현재 건설 Player 조회기의 중복/누락", nameof(players));
        _currentFinancialPlayers = players;
    }

    /// <summary>진입 시 선택한 조회기 값으로 실제 Player9의 물리 범위를 확인한다.</summary>
    private Memory<byte> FinancialPlayers()
    {
        Func<Memory<byte>>? read = _currentFinancialPlayers;
        Memory<byte> result = read is null ? _financialPlayers : read();
        if (result.Length != FinancialPlayersSize) throw new ArgumentOutOfRangeException(nameof(result), "현재 건설 Player9 물리 범위");
        return result;
    }

    /// <summary>진입에서 선택한 같은 Player base의 현재 이름만 읽으며 인접 필드까지 NUL을 찾지 않는다.</summary>
    private string FinancialName(Memory<byte> selected, int offset, uint player)
    {
        if (selected.IsEmpty) return _state.PlayerNames[player];
        ReadOnlySpan<byte> name = selected.Span.Slice(offset + 0xc, 32); int end = name.IndexOf((byte)0);
        if (end < 0) throw new ArgumentOutOfRangeException(nameof(selected), "건설 비용 Player 이름 NUL 누락");
        return Encoding.Latin1.GetString(name[..end]);
    }

    /// <summary>최소 환불 생성자를 보존하되 새 비용 처리의 선택된 미연결 효과를 명시적으로 거부한다.</summary>
    private static T NeedFinancial<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("건설 비용 처리의 실제 안내/취소 장치 누락");
}
