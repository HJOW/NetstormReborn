// 고정 0x6c SP 통지를 같은 실제 SP/소유자/지급 표에 연결한다.
using System.Buffers.Binary;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// 0x6c 장치 수명이다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>실제 송금 안내/방송/부족분/가산 효과다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private sealed class MoneyNoticeDevices
    {
        /// <summary>실제 MessageBoard 효과다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
        public Action<uint, uint, int>? Notice { get; set; }
        /// <summary>실제 방송이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
        public Action<byte[]>? Broadcast { get; set; }
        /// <summary>부족분 실제 건설 환불이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
        public Action<uint, uint, float, float, uint, uint>? ChargeShortfall { get; set; }
        /// <summary>실제 소유자 가산이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
        public Action<uint, float>? AddOwner { get; set; }
        /// <summary>실제 로컬 가산이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
        public Action<float>? AddLocal { get; set; }
    }

    /// <summary>같은 현재 세션의 실제 0x6c 장치다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private MoneyNoticeDevices? _worldMoneyNotice;

    /// <summary>원문 여섯 SP 지급 간격이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private static readonly int[] IncomePeriods = [0, 30, 60, 120, 300, 600];
    /// <summary>원문 네 지급액이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private static readonly int[] IncomeAmounts = [500, 1000, 2500, 5000];

    /// <summary>실제 안내/방송/부족분/가산이 준비된 뒤 0x6c 장치를 한 번 연결한다.</summary>
    public void BuildMoneyNoticeWorldDevices(Action<uint, uint, int> notice, Action<byte[]> broadcast, Action<uint, uint, float, float, uint, uint> chargeShortfall, Action<uint, float> addOwner, Action<float> addLocal)
    {
        ArgumentNullException.ThrowIfNull(notice); ArgumentNullException.ThrowIfNull(broadcast); ArgumentNullException.ThrowIfNull(chargeShortfall); ArgumentNullException.ThrowIfNull(addOwner); ArgumentNullException.ThrowIfNull(addLocal);
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "송금 장치 설치의 Player 뷰가 반납됨");
        if (_worldMoneyNotice is not null) throw new InvalidOperationException("송금 안내 장치 중복 연결");
        _worldMoneyNotice = new MoneyNoticeDevices { Notice = notice, Broadcast = broadcast, ChargeShortfall = chargeShortfall, AddOwner = addOwner, AddLocal = addLocal };
    }

    /// <summary>같은 실제 표로 지급 간격을 읽는다.</summary>
    private int ReadIncomePeriod()
    {
        byte[] options = BattleOptions;
        if (options.Length != 87 || options[20] >= IncomePeriods.Length) throw new ArgumentOutOfRangeException(nameof(options), "전투 자원 옵션의 실제 표 범위");
        return IncomePeriods[options[20]];
    }

    /// <summary>같은 실제 표로 지급액을 읽는다.</summary>
    private int ReadIncomeAmount()
    {
        byte[] options = BattleOptions;
        if (options.Length != 87 || options[21] >= IncomeAmounts.Length) throw new ArgumentOutOfRangeException(nameof(options), "전투 자원 옵션의 실제 표 범위");
        return IncomeAmounts[options[21]];
    }

    /// <summary>원격 전투의 0x6c 장치를 이 세션의 보상·건설·방송으로 묶는다(cpp 45c3c0의 같은 효과).</summary>
    /// <param name="notice">안내 표시(종류, 보낸 소유자, 금액)다.</param>
    /// <remarks>2026-12-20 2.351에서 추가했다. 그전에는 연결이 없어 전투에서 송금하면 서버가 종료했다.</remarks>
    public void BindBattleMoneyNotice(Action<uint, uint, int> notice)
    {
        BuildMoneyNoticeWorldDevices(
            notice,
            packet => (_surfaceStorage ?? throw new InvalidOperationException("송금 방송의 실제 저장소 미연결")).BroadcastAssetPacket(packet),
            (type, player, x, y, argument, direction) => WorldConstructionPlace.ChargeShortfall(type, player, x, y, argument, direction),
            (owner, amount) => Reward.AddSp(owner, amount),
            amount => Reward.AddSp(MissionPlayer.BattleOwner, amount));
    }

    /// <summary>같은 실제 본체로 고정 0x6c 수신을 실행한다.</summary>
    public void ReceiveWorldMoneyNotice(ReadOnlyMemory<byte> packet)
    {
        if (_playerRecordsReleased) throw new ObjectDisposedException(nameof(HostSession), "송금 수신의 Player 뷰가 반납됨");
        MoneyNoticeDevices devices = _worldMoneyNotice ?? throw new InvalidOperationException("송금 안내 장치 미연결");
        if (packet.Length < 11) throw new ArgumentOutOfRangeException(nameof(packet), "SP 통지 11바이트 부족");
        ReadOnlySpan<byte> span = packet.Span;
        int amount = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(7, 4));
        if (span[6] == 0)
        {
            if (Gameplay.Authority.Server && span[5] != MissionPlayer.BattleOwner)
            {
                uint source = span[5];
                float available = source is >= 1 and <= 8 ? BitConverter.UInt32BitsToSingle(Sp.Get(source)) : 0.0f;
                if ((double)available < (double)amount)
                {
                    (devices.ChargeShortfall ?? throw new InvalidOperationException("송금 안내의 실제 부족분 미연결"))(0, span[5], -10000.0f, -10000.0f, 0, 0);
                    return;
                }
            }
            if (span[5] != MissionPlayer.BattleOwner)
            {
                uint source = span[5];
                float negated = unchecked((float)unchecked((int)unchecked(0u - unchecked((uint)amount))));
                (devices.AddOwner ?? throw new InvalidOperationException("송금 안내의 실제 가산 미연결"))(source, negated);
            }
        }
        if (span[6] == 2)
        {
            if (ReadIncomePeriod() == 0) return;
            if (amount != ReadIncomeAmount()) return;
            (devices.Notice ?? throw new InvalidOperationException("송금 안내의 실제 상태 표시 미연결"))(18, span[5], amount);
        }
        uint recipient = span[4];
        float current = (float)amount;
        if (recipient == MissionPlayer.BattleOwner) (devices.AddLocal ?? throw new InvalidOperationException("송금 안내의 실제 가산 미연결"))(current);
        else (devices.AddOwner ?? throw new InvalidOperationException("송금 안내의 실제 가산 미연결"))(recipient, current);
        if (span[4] == MissionPlayer.BattleOwner && span[6] == 0) (devices.Notice ?? throw new InvalidOperationException("송금 안내의 실제 상태 표시 미연결"))(4, span[5], amount);
        if (Gameplay.Authority.Server) (devices.Broadcast ?? throw new InvalidOperationException("송금 안내의 실제 방송 미연결"))(packet.ToArray());
    }

    /// <summary>같은 Session의 내용물 자식보다 먼저 송금 연결을 반납한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void ReleaseMoneyNoticeWorld() => _worldMoneyNotice = null;
}
