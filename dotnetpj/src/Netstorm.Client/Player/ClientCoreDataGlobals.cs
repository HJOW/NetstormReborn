// Client 수명의 현재 CoreData 포인터 슬롯·활성 값·lastKnown 10바이트와 현재 Player뷰를 소유한다.
using Netstorm.Core.Original;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 ClientCoreDataGlobals, BorrowedGlobals 형식이 있다.
namespace Netstorm.Client.Player;

// Client CoreData 전역을 담는 네임스페이스다. 2026-11-07 F2d Player 이식에서 추가됐다.

// Player 원문 기록 자체는 외부 실제 소유자에서 빌리고 현재·캐시 저장소만 장기 소유한다. 2026-11-07 F2d Player 이식에서 추가됐다.
public sealed class ClientCoreDataGlobals
{
    /// <summary>같은 실제 9기록 물리 전체다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private readonly byte[] _records = new byte[144];

    /// <summary>같은 고정 캐시 10바이트다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private readonly byte[] _cached = new byte[10];

    /// <summary>실제 가변 메모리 슬롯이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private Memory<byte> _current;

    /// <summary>현재 실제 Player 물리뷰 슬롯이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    private Memory<byte> _players;

    /// <summary>실제 한 DWORD다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public UIntBox ActiveBox { get; } = new();

    /// <summary>새 Client에서만 현재 NULL·active 0·실제 9기록·별도 lastKnown을 한 번 구성한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public ClientCoreDataGlobals()
    {
        RawPlayerCoreRecords.InitializePlayerCoreRecords(new PlayerCoreRecordsView { Bytes = _records, Origin = 0u });
        RawPlayerCoreRecords.InitializePlayerCore(_cached);
    }

    /// <summary>실제 가변 메모리 슬롯이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Memory<byte> Current
    {
        get => _current;
        set => _current = value;
    }

    /// <summary>실제 한 DWORD다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public uint Active
    {
        get => ActiveBox.Value;
        set => ActiveBox.Value = value;
    }

    /// <summary>같은 고정 캐시 10바이트를 빌린다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <returns>캐시 배열이다.</returns>
    public byte[] Cached() => _cached;

    /// <summary>같은 실제 9기록 물리 전체를 빌린다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <returns>장부 배열이다.</returns>
    public byte[] Records() => _records;

    /// <summary>원문 값을 같은 실제 장부에 쓴다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <param name="subscriber">쓸 구독자 번호다.</param>
    /// <param name="core">복제된 Core 10바이트다.</param>
    public void StoreMetadata(uint owner, uint subscriber, byte[] core) => RawPlayerCoreRecords.WritePlayerCoreMetadata(new PlayerCoreRecordsView { Bytes = _records, Origin = 0u }, owner, subscriber, core);

    /// <summary>현재 실제 Player 물리뷰 슬롯이다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    public Memory<byte> Players
    {
        get => _players;
        set => _players = value;
    }

    /// <summary>실제 두 owner·known·모드를 같은 Raw helper에 빌린다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="player">현재 월드 상태다.</param>
    /// <param name="metamap">같은 현재 DWORD다.</param>
    /// <returns>현재 전역이다.</returns>
    public PlayerCoreDataGlobals Borrow(PlayerWorldState player, uint metamap)
    {
        return Borrow(player, () => metamap);
    }

    /// <summary>같은 Player·Client 필드와 현재 메타 모드 조회를 원문 참조로 빌린다. 생성은 상태를 쓰지 않는다.</summary>
    public PlayerCoreDataGlobals Borrow(PlayerWorldState player, Func<uint> metamap)
    {
        ArgumentNullException.ThrowIfNull(player); ArgumentNullException.ThrowIfNull(metamap);
        return new BorrowedGlobals(this, player, metamap);
    }

    /// <summary>원문 Borrow의 참조 필드를 실제 소유자에 직접 연결하며 고정 캐시 span만 값형 별칭으로 보관한다.</summary>
    private sealed class BorrowedGlobals : PlayerCoreDataGlobals
    {
        /// <summary>현재 포인터·활성 값·Player 뷰 슬롯의 실제 Client다.</summary>
        private readonly ClientCoreDataGlobals _owner;
        /// <summary>두 owner와 known의 실제 Player 전역이다.</summary>
        private readonly PlayerWorldState _player;
        /// <summary>원문의 const 메타 모드 참조를 읽는 장치다.</summary>
        private readonly Func<uint> _metamap;
        /// <summary>같은 고정10BYTE 캐시를 빌리며 초기화·필드 되쓰기를 하지 않는다.</summary>
        internal BorrowedGlobals(ClientCoreDataGlobals owner, PlayerWorldState player, Func<uint> metamap)
        {
            _owner = owner; _player = player; _metamap = metamap; Cached = owner._cached;
        }
        /// <summary>실제 Template owner를 각 원문 위치에서 읽고 쓴다.</summary>
        public override uint TemplateOwner { get => _player.TemplateOwner; set => _player.TemplateOwner = value; }
        /// <summary>실제 전투 owner를 각 원문 위치에서 읽고 쓴다.</summary>
        public override uint BattleOwner { get => _player.BattleOwner; set => _player.BattleOwner = value; }
        /// <summary>현재 known을 즉시 공개하며 예외 뒤에도 보존한다.</summary>
        public override uint PlayerKnown { get => _player.PlayerKnown; set => _player.PlayerKnown = value; }
        /// <summary>같은 Client 활성 DWORD를 즉시 읽고 쓴다.</summary>
        public override uint Active { get => _owner.ActiveBox.Value; set => _owner.ActiveBox.Value = value; }
        /// <summary>원문 const 모드 참조를 현재 조회하며 빌린 참조를 통한 쓰기는 거부한다.</summary>
        public override uint Metamap { get => _metamap(); set => throw new InvalidOperationException("CoreData의 빌린 const 메타 모드 쓰기"); }
        /// <summary>현재 포인터 슬롯을 직접 읽고 써 진단·Chat 재진입과 실패 접두를 보존한다.</summary>
        public override Memory<byte> Current { get => _owner._current; set => _owner._current = value; }
        /// <summary>현재 Player 뷰 슬롯의 const 참조다. 슬롯 교체는 실제 Client 소유자에서 수행한다.</summary>
        public override Memory<byte> Players { get => _owner._players; set => throw new InvalidOperationException("CoreData의 빌린 const Player 뷰 쓰기"); }
    }

    /// <summary>실제 진단·현재 재조회를 직접 실행한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="player">현재 월드 상태다.</param>
    /// <param name="metamap">같은 현재 DWORD다.</param>
    /// <param name="hooks">진단 훅이다.</param>
    /// <returns>현재 CoreData 메모리다.</returns>
    public Memory<byte> Read(PlayerWorldState player, uint metamap, PlayerCoreDataHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        return RawPlayerCoreData.ReadPlayerCoreData(Borrow(player, metamap), new() { Assertion = hooks.Assertion, Current = () => _current });
    }

    /// <summary>호출자가 원문 위치에서 명시 요청할 때만 실제 선택·정리 본문을 실행한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="player">현재 월드 상태다.</param>
    /// <param name="metamap">같은 현재 DWORD다.</param>
    /// <param name="owner">고를 소유자다.</param>
    /// <param name="templateOwner">쓸 Template 소유자다.</param>
    public void Select(PlayerWorldState player, uint metamap, uint owner, uint templateOwner)
    {
        ArgumentNullException.ThrowIfNull(player);
        RawPlayerCoreData.SelectPlayerCoreData(Borrow(player, metamap), owner, templateOwner);
    }

    /// <summary>lastKnown이 아닌 같은 실제 9기록을 빌리며 base·owner는 원문 위치에서 재조회한다. 2026-11-07 F2d Player 이식에서 추가됐다.</summary>
    /// <param name="edition">원본 판본이다.</param>
    /// <param name="player">현재 월드 상태다.</param>
    /// <param name="metamap">같은 현재 DWORD다.</param>
    /// <param name="state">복원 관문이다.</param>
    /// <param name="owner">고를 소유자다.</param>
    /// <param name="hooks">진단·Chat 훅이다.</param>
    public void Restore(OriginalEdition edition, PlayerWorldState player, uint metamap, PlayerCoreRestoreState state, uint owner, PlayerCoreRestoreHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(player);
        RawPlayerCoreData.RestorePlayerCoreData(edition, Borrow(player, metamap), new PlayerCoreRecordsView { Bytes = _records, Origin = 0u }, state, owner, hooks);
    }
}
