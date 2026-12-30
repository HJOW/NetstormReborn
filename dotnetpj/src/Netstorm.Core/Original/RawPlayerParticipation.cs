// PATCH의 실제 로그인·방향별 동맹·AI 부착/해제에서 Player 기록의 쓰기와 효과를 복원한다.
using System.Text;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 PlayerParticipationAssertion, PlayerParticipationState, PlayerParticipationReads 등 형식이 있다.
namespace Netstorm.Core.Original;

// Player 참여 모듈을 담는 네임스페이스다. 2026-11-07 F2d Player 이식에서 추가됐다.

// 원문의 진단 후 계속 진행하는 두 assertion 경계다. 2026-11-07 F2d Player 이식에서 추가됐다.
public enum PlayerParticipationAssertion
{
    /// <summary>기존 brain이 0이어야 하는 진단이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    BrainAlreadyAssigned,

    /// <summary>번호 얻기·Chat 방문에서 metamap 아님을 확인하는 진단이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    MetamapMode,
}

// 각 함수가 실제 도달 시 읽는 mutable 전역이다. 2026-11-07 F2d Player 이식에서 추가됐다.
public sealed class PlayerParticipationState
{
    /// <summary>현재 로컬 소유자다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public uint LocalOwner { get; set; } = 1u;

    /// <summary>현재 known 값이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public uint PlayerKnown { get; set; }

    /// <summary>전투 모드다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public bool Battle { get; set; }

    /// <summary>metamap 모드다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public bool Metamap { get; set; }

    /// <summary>로컬 전송 여부다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public bool LocalTransport { get; set; }
}

// 실제 세션의 다른 모듈이 소유한 현재 전역을 각 원문 읽기 위치에 연결한다. 2026-11-07 F2d Player 이식에서 추가됐다.
public sealed class PlayerParticipationReads
{
    /// <summary>같은 PlayerWorld의 현재 소유자·known 값이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Func<uint>? LocalOwner { get; set; }

    /// <summary>같은 PlayerWorld의 현재 known 값이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Func<uint>? PlayerKnown { get; set; }

    /// <summary>같은 월드의 전투 모드다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Func<bool>? Battle { get; set; }

    /// <summary>같은 월드의 metamap 모드다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Func<bool>? Metamap { get; set; }

    /// <summary>전송 계층의 로컬 전송 여부다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Func<bool>? LocalTransport { get; set; }
}

// 실제 전송·Chat UI와 실제 AI 소유자의 파괴·반납 경계다. 2026-11-07 F2d Player 이식에서 추가됐다.
public sealed class PlayerParticipationHooks
{
    /// <summary>원문 assert 보고 후 계속 수행하는 진단이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Action<PlayerParticipationAssertion>? Assertion { get; set; }

    /// <summary>실제 연결 번호 재배치다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Action<int, int>? AssignConnection { get; set; }

    /// <summary>로그인 거부 순서다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Action<int>? RejectLogin { get; set; }

    /// <summary>연결 해제 순서다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Action<int>? Disconnect { get; set; }

    /// <summary>실제 채널 초기화다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Action<uint>? ClearChat { get; set; }

    /// <summary>고정 나머지 인자를 갖는 실제 등록이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Action<uint, string, uint>? AddChat { get; set; }

    /// <summary>논리 packet이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Action<uint, uint, uint>? SendAlliance { get; set; }

    /// <summary>실제 소유자의 파괴다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Action<uint>? DestructBrain { get; set; }

    /// <summary>CRT 반납이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Action<uint>? FreeBrain { get; set; }
}

// 동맹 요청 입력(fb·fa·7e·db)의 스팸 계수·시각 상태다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.
public sealed class AllianceRequestState
{
    /// <summary>소유자별 누적 요청 횟수 9칸이다. 세션 수명 동안 초기화하지 않는다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.</summary>
    public uint[] Counters { get; } = new uint[9];

    /// <summary>소유자별 sampled·start 시각 9쌍이다. 첫 요청에 9회 clock 저장 뒤 1로 센다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.</summary>
    public uint[,] Clocks { get; } = new uint[9, 2];

    /// <summary>초기 BSS 0이며 첫 fb 입력에 1이 된다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.</summary>
    public uint Initialized { get; set; }

    /// <summary>묶음·풀림 경계의 signed 초 단위다. 초기값 60이다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.</summary>
    public int WindowSeconds { get; set; } = 60;

    /// <summary>안내 한도의 signed 횟수다. 초기값 3이다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.</summary>
    public int Limit { get; set; } = 3;
}

// 동맹 요청 입력이 쓰는 Client 쪽 clock·소유자·송신·Tell 효과다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.
public sealed class AllianceRequestInputHooks
{
    /// <summary>CRT clock 32비트다. 경과·묶음 시각을 잰다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.</summary>
    public Func<uint>? Clock { get; set; }

    /// <summary>540c70 현재 소유자다. 송신 packet 4번에 둔다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.</summary>
    public Func<uint>? LocalOwner { get; set; }

    /// <summary>실제 9바이트 송신이다. ACK·응답을 기다리지 않는다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.</summary>
    public Action<byte[]>? Send { get; set; }

    /// <summary>스팸 안내 문자열이다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.</summary>
    public Action<string>? Tell { get; set; }
}

// 동맹 협상 수신(요청·파기)의 외부 효과 묶음이다. 무승부 마감 시각은 이 묶음의 GameSeconds로 읽는다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.
public sealed class AllianceNegotiationHooks
{
    /// <summary>방장 여부다. 방장이면 수신 packet을 방송한다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.</summary>
    public Func<bool>? Boss { get; set; }

    /// <summary>무시할 구독자인지 묻는다. 참이면 Tell을 건너뛴다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.</summary>
    public Func<uint, bool>? IgnoredSubscriber { get; set; }

    /// <summary>요청·파기 Tell 문자열이다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.</summary>
    public Action<string>? Tell { get; set; }

    /// <summary>제3자 파기 상태(8, 첫째, 둘째)다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.</summary>
    public Action<uint, uint, uint>? Status { get; set; }

    /// <summary>방장의 relay 방송이다. 원본 packet을 그대로 넘긴다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.</summary>
    public Action<ReadOnlySpan<byte>>? Broadcast { get; set; }

    /// <summary>무승부 마감 게임 시각이다. ReceiveDraw가 마감 시각을 정할 때 읽는다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.</summary>
    public Func<double>? GameSeconds { get; set; }
}

// 9×0xb4 Player와 원본 9×9 DWORD 표를 참조한다. 2026-11-07 F2d Player 이식에서 추가됐다.
public sealed class RawPlayerParticipation
{
    /// <summary>PATCH 원본 Player 바이트 간격이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private const int Stride = 0xb4;

    /// <summary>실제 Player 수다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private const int Count = 9;

    /// <summary>플래그 DWORD 위치다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private const int FlagsOffset = 0x50;

    /// <summary>동맹 마스크 DWORD 위치다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private const int AlliesOffset = 0x54;

    /// <summary>brain DWORD 위치다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private const int BrainOffset = 0xb0;

    /// <summary>구독자 DWORD 위치다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private const int SubscriberOffset = 0x2c;

    /// <summary>이름 바이트 위치다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private const int NameOffset = 0xc;

    /// <summary>이름 최대 바이트 수다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private const int NameWidth = 32;

    /// <summary>실제 정상 복귀 증빙이다. 이동 전용이며 복제하지 않는다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public sealed class BrainResetPass
    {
        /// <summary>발급한 실제 모듈이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
        internal RawPlayerParticipation Source { get; }

        /// <summary>발급 모듈의 정체성 번호다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
        internal long ModuleId { get; }

        /// <summary>증빙 소유자다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
        public uint Owner { get; }

        /// <summary>발급 순서 번호다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
        internal uint Serial { get; }

        /// <summary>실제 부모 호출 뒤에만 발급한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
        /// <param name="source">발급 모듈이다.</param>
        /// <param name="moduleId">모듈 정체성 번호다.</param>
        /// <param name="owner">증빙 소유자다.</param>
        /// <param name="serial">발급 순서 번호다.</param>
        internal BrainResetPass(RawPlayerParticipation source, long moduleId, uint owner, uint serial)
        {
            Source = source;
            ModuleId = moduleId;
            Owner = owner;
            Serial = serial;
        }
    }

    /// <summary>모듈 정체성 발급 순서다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private static long _nextModuleId;

    /// <summary>이 모듈의 정체성 번호다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private readonly long _moduleId = Interlocked.Increment(ref _nextModuleId);

    /// <summary>소비한 정상 복귀 증빙의 소유자별 순서 번호다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private readonly Dictionary<uint, uint> _returnedSerials = new();

    /// <summary>다음 발급 순서 번호다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private uint _nextSerial;

    /// <summary>실제 파괴·반납 callback이 끝나기 전 재진입을 막는 호출 수다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private int _activeBrainCalls;

    /// <summary>같은 실제 9 Player 기록이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private readonly Memory<byte> _players;

    /// <summary>한쪽 방향만 바뀔 수 있는 원본 81 DWORD다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private readonly uint[] _allies;

    /// <summary>현재 옵션 저장소 안의 같은 9개 숨김 표시를 사본 없이 빌린다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private readonly Memory<byte> _hidden;

    /// <summary>효과 callback 이후에도 다시 읽는 현재 전역이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private readonly PlayerParticipationState _state;

    /// <summary>실제 전송·Chat·생성 소유자 수명 효과다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private readonly PlayerParticipationHooks _hooks;

    /// <summary>실제 세션이 바인딩한 현재 전역 getter다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private PlayerParticipationReads _reads = new();

    /// <summary>
    /// 이 첫 구현은 PATCH 전용이다. 실제 저장소·모드·효과 대상은 객체보다 오래 살아야 한다.
    /// </summary>
    /// <param name="edition">원본 판본이다.</param>
    /// <param name="players">9×180바이트 기록이다.</param>
    /// <param name="allies">81 DWORD 표다.</param>
    /// <param name="hidden">9바이트 숨김 표다.</param>
    /// <param name="state">현재 전역이다.</param>
    /// <param name="hooks">외부 효과 묶음이다.</param>
    /// <exception cref="ArgumentException">Player 참여 초기화의 PATCH 저장소 크기 오류다.</exception>
    public RawPlayerParticipation(OriginalEdition edition, Memory<byte> players, uint[] allies, Memory<byte> hidden, PlayerParticipationState state, PlayerParticipationHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(allies);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks);
        if (edition != OriginalEdition.Patch1078 || players.Length != Stride * Count || allies.Length != Count * Count || hidden.Length != Count)
        {
            throw new ArgumentException("Player 참여 초기화의 PATCH 저장소 크기 오류");
        }

        _players = players;
        _allies = allies;
        _hidden = hidden;
        _state = state;
        _hooks = hooks;
    }

    /// <summary>이 몸체가 쓰는 Player 기록이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Memory<byte> Players => _players;
    /// <summary>같은Session의방향별표인지연결부모가검증할수있게실제배열을빌린다.</summary>
    public uint[] Alliances => _allies;
    /// <summary>같은옵션+3e의숨김부분뷰인지연결부모가검증한다.</summary>
    public Memory<byte> Hidden => _hidden;

    /// <summary>다섯 현재 조회를 모두 공급한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="reads">바인딩할 getter 묶음이다.</param>
    /// <exception cref="ArgumentException">현재 전역 조회 누락이다.</exception>
    public void BindCurrentInputs(PlayerParticipationReads reads)
    {
        ArgumentNullException.ThrowIfNull(reads);
        if (reads.LocalOwner is null || reads.PlayerKnown is null || reads.Battle is null || reads.Metamap is null || reads.LocalTransport is null)
        {
            throw new ArgumentException("Player 참여 현재 전역 조회 누락", nameof(reads));
        }

        _reads = reads;
    }

    /// <summary>
    /// 유효 owner의 bit1 부재에서만 flags를 고치고 연결을 수락한다.
    /// </summary>
    /// <param name="pending">대기 번호다.</param>
    /// <param name="owner">소유자 번호다.</param>
    /// <returns>수락하면 참이다.</returns>
    public bool CheckLogin(int pending, int owner)
    {
        if (owner > 0 && owner < Count && (Read((uint)owner, FlagsOffset) & 1u) == 0u)
        {
            uint player = (uint)owner;
            Put(player, FlagsOffset, (Read(player, FlagsOffset) & ~0x100u) | 3u);
            if (!(LocalTransport() && pending == owner))
            {
                Require(_hooks.AssignConnection)(pending, owner);
            }

            return true;
        }

        Require(_hooks.RejectLogin)(pending);
        Require(_hooks.Disconnect)(pending);
        return false;
    }

    /// <summary>
    /// 자기 bit를 포함한 마스크를 쓰고, known이면 양방향 Chat 표시를 재구성한다.
    /// </summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <param name="mask">쓸 마스크다.</param>
    public void SetAlliance(uint owner, uint mask)
    {
        Player(owner);
        mask |= 1u << (int)(owner & 31u);
        Put(owner, AlliesOffset, mask);
        // 원본은 한 행의 9개 DWORD를 각각 0·1로 갱신하는 반복문이다. 2026-11-07 F2d Player 이식에서 추가됐다.
        for (uint target = 0u; target < Count; ++target)
        {
            _allies[(int)(owner * Count + target)] = (mask >> (int)target) & 1u;
        }

        if (PlayerKnown() == 0u)
        {
            return;
        }

        Require(_hooks.ClearChat)(0x40u);
        Require(_hooks.ClearChat)(0x80u);
        // 채널 효과 뒤 현재 값을 다시 읽어 다음 소유자를 처리하는 반복문이다. 2026-11-07 F2d Player 이식에서 추가됐다.
        for (uint player = 0u; player < Count; ++player)
        {
            if (LocalOwner() >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(owner), "Player 참여 Chat의 로컬 번호 오류");
            }

            if (_allies[(int)(LocalOwner() * Count + player)] != 0u && _allies[(int)(player * Count + LocalOwner())] != 0u)
            {
                Require(_hooks.AddChat)(Read(player, SubscriberOffset), Name(player), 0x40u);
            }

            if (Metamap())
            {
                Require(_hooks.Assertion)(PlayerParticipationAssertion.MetamapMode);
            }

            if (_hidden.Span[(int)player] != 0)
            {
                Require(_hooks.AddChat)(Read(player, SubscriberOffset), Name(player), 0x80u);
            }
        }
    }

    /// <summary>
    /// 지정 방향의 한 bit·한 칸만 켜며 battle이면 현재 마스크를 서버에 요청한다.
    /// </summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <param name="target">대상 번호다.</param>
    public void AddAlly(uint owner, uint target)
    {
        Player(owner);
        Player(target);
        Put(owner, AlliesOffset, Read(owner, AlliesOffset) | (1u << (int)(target & 31u)));
        if (Metamap())
        {
            Require(_hooks.Assertion)(PlayerParticipationAssertion.MetamapMode);
        }

        bool battle = Battle();
        _allies[(int)(owner * Count + target)] = 1u;
        if (battle)
        {
            if (Metamap())
            {
                Require(_hooks.Assertion)(PlayerParticipationAssertion.MetamapMode);
            }

            Require(_hooks.SendAlliance)(9u, owner, Read(owner, AlliesOffset));
        }
    }

    /// <summary>
    /// 지정 방향의 한 bit·한 칸만 끄며 battle이면 현재 마스크를 서버에 요청한다.
    /// 근거: cpppj `o/RawPlayerParticipation.cpp`의 `RemoveAlly`(48f710). 2026-11-11 F3 동맹 해제 본체에서 추가됐다.
    /// </summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <param name="target">끊을 상대 번호다.</param>
    /// <exception cref="ArgumentOutOfRangeException">소유자·상대 방향성 표 범위 오류다.</exception>
    public void RemoveAlly(uint owner, uint target)
    {
        Put(owner, AlliesOffset, Read(owner, AlliesOffset) & ~(1u << (int)(target & 31u)));
        if (Metamap())
        {
            Require(_hooks.Assertion)(PlayerParticipationAssertion.MetamapMode);
        }

        bool battle = Battle();
        long cell = (long)owner * Count + target;
        // 원본의 방향성 표 범위 검사를 그대로 둔다. 2026-11-11 F3 동맹 해제 본체에서 추가됐다.
        if (cell < 0 || cell >= _allies.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "Player 참여 동맹 방향성 표 범위 오류");
        }

        _allies[(int)cell] = 0u;
        if (battle)
        {
            if (Metamap())
            {
                Require(_hooks.Assertion)(PlayerParticipationAssertion.MetamapMode);
            }

            Require(_hooks.SendAlliance)(9u, owner, Read(owner, AlliesOffset));
        }
    }

    /// <summary>
    /// 같은 수신 packet의 자기 bit→Player 마스크→방향표·Chat→broadcast 순서를 보존한다.
    /// </summary>
    /// <param name="packet">쓸 수신 버퍼다. 9바이트 이상이다.</param>
    /// <param name="broadcast">같은 변경 바이트를 읽는 방송이다.</param>
    public void ReceiveAlliance(Span<byte> packet, Action<ReadOnlySpan<byte>> broadcast)
    {
        ArgumentNullException.ThrowIfNull(broadcast);
        if (packet.Length < 9)
        {
            throw new ArgumentOutOfRangeException(nameof(packet), "동맹 수신의 실제 9바이트 미만 입력");
        }

        uint owner = packet[4];
        Player(owner);
        uint mask = 1u << (int)(owner & 31u);
        // 비정렬 packet+5의 현재 DWORD를 원본 순서로 조립하는 반복문이다. 2026-11-07 F2d Player 이식에서 추가됐다.
        for (int index = 0; index < 4; ++index)
        {
            mask |= (uint)packet[5 + index] << (index * 8);
        }

        // 원본은 입력 packet에도 self bit를 기록하는 반복문이다. 2026-11-07 F2d Player 이식에서 추가됐다.
        for (int index = 0; index < 4; ++index)
        {
            packet[5 + index] = (byte)(mask >> (index * 8));
        }

        Put(owner, AlliesOffset, mask);
        SetAlliance(owner, mask);
        Require(broadcast)(packet);
    }

    /// <summary>동맹 패킷의 원본 BYTE를 읽는다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.</summary>
    /// <param name="packet">읽을 패킷이다.</param>
    /// <param name="offset">읽을 위치다.</param>
    /// <exception cref="ArgumentOutOfRangeException">동맹 수신의 실제 packet BYTE 범위 오류다.</exception>
    private static byte AlliancePacketByte(ReadOnlySpan<byte> packet, int offset)
    {
        if (offset < 0 || offset >= packet.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "동맹 수신의 실제 packet BYTE 범위 오류");
        }

        return packet[offset];
    }

    /// <summary>원본 Tell 색 이름(~l·~r·~w·~u·~s·~y·~d·~a, 그 밖은 ~q)이다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.</summary>
    /// <param name="owner">색을 찾을 소유자 번호다.</param>
    private static string AllianceTellColor(uint owner)
    {
        string[] colors = ["~l", "~r", "~w", "~u", "~s", "~y", "~d", "~a"];
        return owner >= 1u && owner <= 8u ? colors[(int)owner - 1] : "~q";
    }

    /// <summary>
    /// 동맹 요청 packet을 방장이면 방송하고 대상이 자신이면서 무시 구독자가 아니면 Tell한다.
    /// 근거: cpppj `o/RawPlayerParticipation.cpp`의 `ReceiveAllianceRequest`. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.
    /// </summary>
    /// <param name="packet">받을 요청 packet이다. 6바이트 이상이다.</param>
    /// <param name="hooks">묶은 협상 효과다. 도달한 분기마다 필수로 요구한다.</param>
    /// <exception cref="ArgumentNullException">협상 효과가 비었다.</exception>
    /// <exception cref="ArgumentOutOfRangeException">동맹 수신의 실제 packet BYTE 범위 오류다.</exception>
    /// <exception cref="InvalidOperationException">도달한 실제 외부 효과 미연결이다.</exception>
    public void ReceiveAllianceRequest(ReadOnlySpan<byte> packet, AllianceNegotiationHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        bool boss = Require(hooks.Boss)();
        uint requester = AlliancePacketByte(packet, 4);
        if (boss)
        {
            Require(hooks.Broadcast)(packet);
        }

        if (AlliancePacketByte(packet, 5) == LocalOwner() && !Require(hooks.IgnoredSubscriber)(Read(requester, SubscriberOffset)))
        {
            string color = AllianceTellColor(AlliancePacketByte(packet, 4));
            string name = Name(requester);
            Require(hooks.Tell)($"AllianceRequested({color},{name},{AlliancePacketByte(packet, 4)})");
        }
    }

    /// <summary>
    /// 동맹 파기 packet을 방장이면 양쪽 해제·방송하고 자신이 당사자면 Tell, 제3자면 상태를 남긴다.
    /// 근거: cpppj `o/RawPlayerParticipation.cpp`의 `ReceiveBrokenAlliance`. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.
    /// </summary>
    /// <param name="packet">받을 파기 packet이다. 6바이트 이상이다.</param>
    /// <param name="hooks">묶은 협상 효과다. 도달한 분기마다 필수로 요구한다.</param>
    /// <exception cref="ArgumentNullException">협상 효과가 비었다.</exception>
    /// <exception cref="ArgumentOutOfRangeException">동맹 수신의 실제 packet BYTE 범위 오류다.</exception>
    /// <exception cref="InvalidOperationException">도달한 실제 외부 효과 미연결이다.</exception>
    public void ReceiveBrokenAlliance(ReadOnlySpan<byte> packet, AllianceNegotiationHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint first = AlliancePacketByte(packet, 4);
        uint second = AlliancePacketByte(packet, 5);
        string firstColor = AllianceTellColor(first);
        string secondColor = AllianceTellColor(second);
        if (Require(hooks.Boss)())
        {
            RemoveAlly(first, second);
            RemoveAlly(second, first);
            Require(hooks.Broadcast)(packet);
        }

        // 원본 relay 뒤 현지 판정을 그대로 둔다. 2026-11-11 F3 동맹 협상 수신 본체에서 추가됐다.
        uint local = LocalOwner();
        if (local == first)
        {
            Require(hooks.Tell)($"AllianceBroken({Name(second)},{secondColor})");
            return;
        }

        if (local == second)
        {
            Require(hooks.Tell)($"AllianceBroken({Name(first)},{firstColor})");
            return;
        }

        Require(hooks.Status)(8u, first, second);
    }

    /// <summary>
    /// fb·fa·7e·db 입력을 처리하고 실제 송신·안내 효과를 부른다. fb가 아니면 거짓을 돌려준다.
    /// 근거: cpppj `o/RawPlayerParticipation.cpp`의 `HandleAllianceRequestInput`. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.
    /// </summary>
    /// <param name="event">받은 입력 사건 번호다. 상위 modifier·high bit를 먼저 가린다.</param>
    /// <param name="target">자를 상대 번호다. fb 안내 한도 검사용이다.</param>
    /// <param name="state">스팸 계수·시각 상태다. 호출자가 소유한다.</param>
    /// <param name="players">이름을 읽는 9×0xb4 Player 바이트다.</param>
    /// <param name="hooks">묶은 입력 효과다. 도달한 분기마다 필수로 요구한다.</param>
    /// <exception cref="ArgumentNullException">상태·효과가 비었다.</exception>
    /// <exception cref="ArgumentOutOfRangeException">안내 이름 NUL·범위 오류다.</exception>
    /// <exception cref="InvalidOperationException">도달한 실제 외부 효과 미연결이다.</exception>
    public static bool HandleAllianceRequestInput(uint @event, int target, AllianceRequestState state, ReadOnlySpan<byte> players, AllianceRequestInputHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks);
        uint command = @event & 0x03ffffffu;
        if (command != 0x020000fbu && command != 0x020000fau && command != 0x0200007eu && command != 0x020000dbu)
        {
            return false;
        }

        if ((@event & 0x80000000u) != 0u)
        {
            return true;
        }

        byte message = command == 0x020000fau ? (byte)0x79u : command == 0x0200007eu ? (byte)0x78u : command == 0x020000dbu ? (byte)0x6fu : (byte)0x77u;
        if (command == 0x020000fbu)
        {
            if (state.Initialized == 0u)
            {
                // 첫 start는 9회 clock 저장 뒤 1로 세며 sampled는 손대지 않는다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.
                for (uint slot = 0u; slot < Count; ++slot)
                {
                    state.Clocks[slot, 1] = Require(hooks.Clock)();
                    state.Counters[slot] = 0u;
                }

                state.Initialized = 1u;
            }
            else
            {
                // 4a68b0처럼 clock을 sample하고 경과 signed초/1000으로 묶음을 가린다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.
                for (uint slot = 0u; slot < Count; ++slot)
                {
                    state.Clocks[slot, 0] = Require(hooks.Clock)();
                    int elapsed = unchecked((int)(state.Clocks[slot, 0] - state.Clocks[slot, 1])) / 1000;
                    if (elapsed >= state.WindowSeconds)
                    {
                        state.Clocks[slot, 1] = Require(hooks.Clock)();
                        state.Counters[slot] = 0u;
                    }
                }
            }

            int limit = state.Limit;
            if (target < 1 || target > 8)
            {
                return true;
            }

            uint owner = unchecked((uint)target);
            uint count = state.Counters[owner] + 1u;
            state.Counters[owner] = count;
            if (unchecked((int)count) > limit)
            {
                int offset = (int)owner * Stride + NameOffset;
                if (offset < 0 || offset > players.Length - NameWidth)
                {
                    throw new ArgumentOutOfRangeException(nameof(players), "동맹 요청 안내의 실제 Player 이름 범위 오류");
                }

                // 원본처럼 32바이트에서 첫 NUL까지 읽는다. 2026-11-11 F3 동맹 요청 입력 처리 본체에서 추가됐다.
                int length = 0;
                // 32바이트 이름 칸에서 NUL 전까지의 길이를 센다.
                while (length < NameWidth && players[offset + length] != 0)
                {
                    ++length;
                }

                if (length == NameWidth)
                {
                    throw new ArgumentOutOfRangeException(nameof(players), "동맹 요청 안내의 실제 이름 NUL 누락");
                }

                string text = "AllianceSpam(" + limit + "," + AllianceTellColor(owner) + "," + Encoding.Latin1.GetString(players.Slice(offset, length)) + ")";
                Require(hooks.Tell)(text);
                return true;
            }
        }

        byte[] packet = [1, message, 6, 0, (byte)Require(hooks.LocalOwner)(), command == 0x020000dbu ? (byte)1 : unchecked((byte)target)];
        Require(hooks.Send)(packet);
        return true;
    }

    /// <summary>
    /// 무승부 packet을 거절이면 Tell·전원 flag 해제로, 수락이면 flag·상태·방장 방송·마감 시각으로 잇는다.
    /// 근거: cpppj `o/RawPlayerParticipation.cpp`의 `ReceiveDraw`. 2026-11-11 F3 무승부 마감 수신 본체에서 추가됐다.
    /// </summary>
    /// <param name="packet">받을 무승부 packet이다. 6바이트 이상이다.</param>
    /// <param name="deadline">방장이 정하는 무승부 마감 시각이다. 호출자가 소유한다.</param>
    /// <param name="hooks">묶은 협상 효과다. 도달한 분기마다 필수로 요구한다.</param>
    /// <exception cref="ArgumentNullException">협상 효과가 비었다.</exception>
    /// <exception cref="ArgumentOutOfRangeException">동맹 수신의 실제 packet BYTE 범위 오류다.</exception>
    /// <exception cref="InvalidOperationException">도달한 실제 외부 효과 미연결이다.</exception>
    public void ReceiveDraw(ReadOnlySpan<byte> packet, ref double deadline, AllianceNegotiationHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (AlliancePacketByte(packet, 5) == 0)
        {
            if ((Read(LocalOwner(), FlagsOffset) & 0x80u) != 0u)
            {
                Require(hooks.Tell)("DrawNotAccepted");
            }

            // Tell 뒤바뀜과 무관하게 1..8 전원의 0x80 bit를 지우는 반복문이다. 2026-11-11 F3 무승부 마감 수신 본체에서 추가됐다.
            for (uint target = 1u; target < Count; ++target)
            {
                Put(target, FlagsOffset, Read(target, FlagsOffset) & ~0x80u);
            }

            return;
        }

        uint owner = AlliancePacketByte(packet, 4);
        Put(owner, FlagsOffset, Read(owner, FlagsOffset) | 0x80u);
        Require(hooks.Status)(6u, AlliancePacketByte(packet, 4), 0u);
        if (Require(hooks.Boss)())
        {
            Require(hooks.Broadcast)(packet);
            if (AlliancePacketByte(packet, 5) != 0)
            {
                deadline = Require(hooks.GameSeconds)() + 20.0;
            }
        }
    }

    /// <summary>
    /// 실제 생성 소유자가 전달한 brain을 기록하고 flags를 켠다.
    /// </summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <param name="brain">쓸 brain 값이다.</param>
    public void AttachBrain(uint owner, uint brain)
    {
        if (BrainReturnedForState(owner))
        {
            throw new InvalidOperationException("반납된 AI 소유자의 새 brain 설치 금지");
        }

        if (Read(owner, BrainOffset) != 0u)
        {
            Require(_hooks.Assertion)(PlayerParticipationAssertion.BrainAlreadyAssigned);
        }

        Put(owner, BrainOffset, brain);
        Put(owner, FlagsOffset, Read(owner, FlagsOffset) | 0x20u);
        if (unchecked((int)Read(owner, SubscriberOffset)) < 1)
        {
            if (Metamap())
            {
                Require(_hooks.Assertion)(PlayerParticipationAssertion.MetamapMode);
            }

            Put(owner, SubscriberOffset, owner + 10000u);
            Span<byte> raw = PlayerBytes(owner);
            // 원본은 DWORD 7개와 마지막 WORD를 써서 30바이트만 지우는 반복문이다. 2026-11-07 F2d Player 이식에서 추가됐다.
            for (int offset = 0x30; offset < 0x4e; ++offset)
            {
                raw[offset] = 0;
            }
        }
    }

    /// <summary>현재 실제 소유자의 토큰만 읽는다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <returns>brain 값이다.</returns>
    public uint Brain(uint owner) => Read(owner, BrainOffset);

    /// <summary>
    /// 실제 파괴→반납→brain 0이다. 원본대로 flags는 지우지 않는다.
    /// </summary>
    /// <param name="owner">소유자 번호다.</param>
    public void RemoveBrain(uint owner)
    {
        if (BrainReturnedForState(owner))
        {
            throw new InvalidOperationException("반납된 AI 소유자의 반복 reset 금지");
        }

        uint brain = Brain(owner);
        if (brain == 0u)
        {
            return;
        }

        ++_activeBrainCalls;
        try
        {
            Require(_hooks.DestructBrain)(brain);
            Require(_hooks.FreeBrain)(brain);
            Put(owner, BrainOffset, 0u);
        }
        finally
        {
            --_activeBrainCalls;
        }
    }

    /// <summary>
    /// 원문 cleanup의 owner1..8 위치에서 끝낸 뒤에만 이동 전용 증빙을 만든다.
    /// </summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <returns>정상 복귀 증빙이다.</returns>
    /// <exception cref="ArgumentOutOfRangeException">State AI 반납의 실제 owner 범위다.</exception>
    public BrainResetPass RemoveBrainForState(uint owner)
    {
        if (owner < 1u || owner >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "State AI 반납의 실제 owner 범위");
        }

        RemoveBrain(owner);
        return new BrainResetPass(this, _moduleId, owner, ++_nextSerial);
    }

    /// <summary>
    /// 정상 복귀와 현재 모듈의 같은 대여만 소비한다.
    /// </summary>
    /// <param name="pass">소비할 증빙이다.</param>
    /// <exception cref="ArgumentException">같은 실제 AI 모듈의 정상 reset 증빙이 아니다.</exception>
    /// <exception cref="InvalidOperationException">진행 중 효과·이미 반납·현재 brain 변경이다.</exception>
    public void ReturnBrainForState(BrainResetPass pass)
    {
        ArgumentNullException.ThrowIfNull(pass);
        uint owner = pass.Owner;
        if (!ReferenceEquals(pass.Source, this) || pass.ModuleId != _moduleId || owner < 1u || owner >= Count)
        {
            throw new ArgumentException("같은 실제 AI 모듈의 정상 reset 증빙 필요", nameof(pass));
        }

        if (_activeBrainCalls != 0)
        {
            throw new InvalidOperationException("진행 중 AI 파괴·반납 효과의 증빙 소비 금지");
        }

        if (_returnedSerials.ContainsKey(owner) || Brain(owner) != 0u)
        {
            throw new InvalidOperationException("현재 brain 0인 미반납 AI 소유자 증빙 필요");
        }

        _returnedSerials[owner] = pass.Serial;
    }

    /// <summary>
    /// 보관한 실제 증빙만 조회하며 현재 brain이 바뀌었으면 명시 수명 오류다.
    /// </summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <returns>반납됐으면 참이다.</returns>
    /// <exception cref="InvalidOperationException">반납된 소유자의 현재 brain 정체성 변경이다.</exception>
    public bool BrainReturnedForState(uint owner)
    {
        Player(owner);
        if (!_returnedSerials.ContainsKey(owner))
        {
            return false;
        }

        if (Brain(owner) != 0u)
        {
            throw new InvalidOperationException("반납된 AI 소유자의 현재 brain 정체성 변경");
        }

        return true;
    }

    /// <summary>0번 중립은 대상이 아니다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public void RemoveAllBrains()
    {
        // 실제 owner1..8의 현재 값을 각 방문 시점에 새로 읽는 반복문이다. 2026-11-07 F2d Player 이식에서 추가됐다.
        for (uint owner = 1u; owner < Count; ++owner)
        {
            if (!BrainReturnedForState(owner))
            {
                RemoveBrain(owner);
            }
        }
    }

    /// <summary>0번 중립 기록은 허용한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="owner">기록 번호다.</param>
    /// <returns>기록 뷰다.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Player 참여 번호 범위 오류다.</exception>
    private Span<byte> Player(uint owner)
    {
        if (owner >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "Player 참여 번호 범위 오류");
        }

        return _players.Slice((int)(owner * Stride), Stride).Span;
    }

    /// <summary>기록 뷔를 배열로 본다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="owner">기록 번호다.</param>
    /// <returns>기록 뷰다.</returns>
    private Span<byte> PlayerBytes(uint owner) => Player(owner);

    /// <summary>정렬되지 않은 원본 DWORD를 읽는다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="owner">기록 번호다.</param>
    /// <param name="offset">읽을 위치다.</param>
    /// <returns>조합한 값이다.</returns>
    private uint Read(uint owner, int offset)
    {
        ReadOnlySpan<byte> raw = Player(owner);
        uint result = 0u;
        // 낮은 바이트부터 모으는 반복문이다. 2026-11-07 F2d Player 이식에서 추가됐다.
        for (int index = 0; index < 4; ++index)
        {
            result |= (uint)raw[offset + index] << (index * 8);
        }

        return result;
    }

    /// <summary>같은 기록의 지정 DWORD만 변경한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="owner">기록 번호다.</param>
    /// <param name="offset">쓸 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    private void Put(uint owner, int offset, uint value)
    {
        Span<byte> raw = Player(owner);
        // 낮은 바이트부터 기록하는 반복문이다. 2026-11-07 F2d Player 이식에서 추가됐다.
        for (int index = 0; index < 4; ++index)
        {
            raw[offset + index] = (byte)(value >> (index * 8));
        }
    }

    /// <summary>원본 이름 필드의 정상 문자열만 제공한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="owner">기록 번호다.</param>
    /// <returns>이름 문자열이다.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Player 참여 이름의 NUL 종료 없음이다.</exception>
    private string Name(uint owner)
    {
        ReadOnlySpan<byte> raw = Player(owner);
        int length = 0;
        // 플레이어 이름의 NUL 전까지 길이를 센다.
        while (length < NameWidth && raw[NameOffset + length] != 0)
        {
            ++length;
        }

        if (length == NameWidth)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "Player 참여 이름의 NUL 종료 없음");
        }

        return Encoding.Latin1.GetString(raw.Slice(NameOffset, length));
    }

    /// <summary>값형 사본과 섞지 않고 실제 세션의 현재 값을 읽는다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <returns>로컬 소유자다.</returns>
    private uint LocalOwner() => _reads.LocalOwner is not null ? _reads.LocalOwner() : _state.LocalOwner;

    /// <summary>기술 부모와 같은 현재 known 값을 읽는다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <returns>known 값이다.</returns>
    private uint PlayerKnown() => _reads.PlayerKnown is not null ? _reads.PlayerKnown() : _state.PlayerKnown;

    /// <summary>현재 전투 모드를 읽는다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <returns>전투 모드다.</returns>
    private bool Battle() => _reads.Battle is not null ? _reads.Battle() : _state.Battle;

    /// <summary>각 진단 직전에 현재 metamap을 읽는다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <returns>metamap 모드다.</returns>
    private bool Metamap() => _reads.Metamap is not null ? _reads.Metamap() : _state.Metamap;

    /// <summary>실제 로컬 전송 여부를 읽는다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <returns>로컬 전송 여부다.</returns>
    private bool LocalTransport() => _reads.LocalTransport is not null ? _reads.LocalTransport() : _state.LocalTransport;

    /// <summary>실제 도달한 효과만 필수로 요구한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <typeparam name="T">장치 대리자 형식이다.</typeparam>
    /// <param name="callback">확인할 장치다.</param>
    /// <returns>연결된 장치다.</returns>
    /// <exception cref="InvalidOperationException">외부 효과 미연결이다.</exception>
    private static T Require<T>(T? callback)
        where T : class
    {
        if (callback is null)
        {
            throw new InvalidOperationException("Player 참여 초기화의 실제 외부 효과 미연결");
        }

        return callback;
    }
}
