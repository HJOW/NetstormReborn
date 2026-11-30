using Netstorm.Core.Original;

// 건설과 오벨리스크 보상이 공유할 현재 제외 목록과 보상 장치를 Client 수명에 둔다.
namespace Netstorm.Client;

/// <summary>ClientConstructionGlobals 중 보상 상태·목록·실제 Deck/물리 경계의 장기 소유자다.</summary>
public sealed partial class ClientConstructionGlobals
{
    /// <summary>보상 생성/Pop/가상 삭제와 같은 실제 장기 저장소다.</summary>
    private readonly RawSurfaceStorage _storage;
    /// <summary>다른 seed를 만들지 않고 첫 Client의 같은 게임 난수를 보유한다.</summary>
    private readonly GameRandom _random;
    /// <summary>호출 위치에서 현재 실제 벽시각을 읽는다.</summary>
    private readonly Func<double> _wallSeconds;
    /// <summary>같은188TYPE가 준비된 뒤에만 생성하는 보상 본체다.</summary>
    private RawGemReward? _gemReward;
    /// <summary>0052f7e0의 현재 BYTE 항목 목록이며 SID 목록과 구별한다.</summary>
    public RawPostPopList ConstructionExcludedTypes { get; } = new();
    /// <summary>다음 반복/공개 변환이 다시 읽는 현재 TYPE 개수와 buried 역할이다.</summary>
    public GemRewardState GemState { get; } = new();
    /// <summary>장기 owner 정체성만 결합하며 TYPE·난수·시각·World를 조회하지 않는다.</summary>
    public ClientConstructionGlobals(RawSurfaceStorage storage, GameRandom random, Func<double> wallSeconds, FortFinishOwnerState? finishOwnerState = null)
    {
        ArgumentNullException.ThrowIfNull(storage); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(wallSeconds);
        if (!storage.UsesNativeTransmissionDevices()) throw new ArgumentException("보상 장기 소유자의 실제 Native 저장소 필요", nameof(storage));
        _storage = storage; _random = random; _wallSeconds = wallSeconds; _finishOwnerState = finishOwnerState ?? new();
    }
    /// <summary>재결합 요청이 같은 첫 게임 난수인지 조회만 한다.</summary>
    public bool MatchesRandom(GameRandom random) => ReferenceEquals(_random, random);
    /// <summary>같은 현재 목록·풀·TYPE와 실제 할당/시각/진단을 최초 선택 위치에서 연결한다.</summary>
    public RawGemReward GemReward()
    {
        return _gemReward ??= new(_storage.Pool, _storage.Types, _random, ConstructionExcludedTypes, GemState, new()
        {
            Fill = bytes => ClientAllocationBytes.ReadCurrent(bytes.Span),
            Deck = new()
            {
                WallSeconds = _wallSeconds,
                Assertion = line => _storage.AssertDisplay("isOpen()", @"\Ns\O\Deck.cpp", line),
                Mismatch = (stored, current) => _storage.TraceGraph(0x1d, $"Deck chance mismatch. {unchecked((int)stored)}!={unchecked((int)current)}\n"),
            },
            Assertion = line => _storage.AssertDisplay(line == 0xf6 ? "0" : line == 0x104 ? "type" : "buriedSquid.getType() == buriedType && !buriedSquid.isFree()", @"\Ns\O\Gem.cpp", line),
            DeckAssertion = where =>
            {
                // 44f290/44f160의 실제 여섯 진단 문구/행을 같은 순서로 고른다.
                string[] expressions = ["entry[i].type != type", "totalEntries < MAX_ENTRIES", "type==_type", "chance==_chance", "power==_power", "numRemaining==_numRemaining"];
                uint[] lines = [0x64, 0x66, 0x2d, 0x2e, 0x2f, 0x30];
                _storage.AssertDisplay(expressions[(int)where], @"\Ns\O\Deck.cpp", lines[(int)where]);
            },
            Create = (type, flags) => _storage.CreateAsset(type, flags),
            Pop = (sid, x, y, flags) => _storage.PopAsset(sid, x, y, flags),
            Destroy = (sid, flags) => _storage.DestroyAsset(sid, flags),
        });
    }
}
