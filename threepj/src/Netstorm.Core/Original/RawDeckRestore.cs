// 실제352BYTE Deck의 저장4필드 복원과 FullDeck을 원문 순서로 실행한다.
namespace Netstorm.Core.Original;

/// <summary>Deck.cpp의 저장/전체 추가와 공통 Entry가 선택하는 실제 진단행이다.</summary>
public enum DeckRestoreAssertion : uint
{
    /// <summary>type DWORD의 BYTE 축소 진단이다.</summary>
    TypeTruncated = 0x2d,
    /// <summary>chance DWORD의 BYTE 축소 진단이다.</summary>
    ChanceTruncated = 0x2e,
    /// <summary>power DWORD와 저장 signed BYTE의 차이다.</summary>
    PowerTruncated = 0x2f,
    /// <summary>remaining DWORD의 BYTE 축소 진단이다.</summary>
    RemainingTruncated = 0x30,
    /// <summary>FullDeck 기본 추가의 중복 진단이다.</summary>
    FullDuplicate = 0x64,
    /// <summary>FullDeck 기본 추가의66개 용량 진단이다.</summary>
    FullCapacity = 0x66,
    /// <summary>저장4필드 추가의 중복 진단이다.</summary>
    RestoredDuplicate = 0x6f,
    /// <summary>저장4필드 추가의66개 용량 진단이다.</summary>
    RestoredCapacity = 0x71,
}

/// <summary>실제 TYPE getter의 현재 group/flags2 반환이다. 각 원문 조회마다 새로 읽는다.</summary>
public readonly record struct FullDeckType(
    // TYPE+9c의 signed group이다.
    int Group,
    // TYPE+ec의 현재 플래그다.
    uint Flags2);

/// <summary>FullDeck의 현재 타입 수와 짧은 평가에서 선택하는 두 예외 타입을 빌린다.</summary>
public sealed record FullDeckGlobals
{
    /// <summary>최초/매 반복 끝에 읽는 현재 signed 타입 수다.</summary>
    public required Func<int> TypeCount { get; init; }
    /// <summary>group10의 비선택 조건에서 읽는 현재 너겟 타입이다.</summary>
    public required Func<uint> NuggetType { get; init; }
    /// <summary>너겟과 다를 때만 읽는 현재 간헐천 타입이다.</summary>
    public required Func<uint> GeyserType { get; init; }
}

/// <summary>큰 외부 TYPE 조회/선택 진단만 공급하며 난수와 직접 쓰기는 본문이 소유한다.</summary>
public sealed record DeckRestoreHooks
{
    /// <summary>같은 index도 원문 위치마다 다시 읽는 실제 TYPE다.</summary>
    public Func<uint, FullDeckType>? Type { get; init; }
    /// <summary>현재 Deck/전역을 바꾸고 정상 복귀하거나 명시 중단할 수 있는 실제 진단이다.</summary>
    public Action<DeckRestoreAssertion>? Assertion { get; init; }
}

/// <summary>cpppj o/RawDeckRestore.h/.cpp의 Open/저장4필드 추가/FullDeck과 명령 부모다.</summary>
public static class RawDeckRestore
{
    /// <summary>선택된 필수 경계의 누락을 선행 쓰기 이후 해당 위치에서 거부한다.</summary>
    private static T Need<T>(T? effect) where T : class => effect ?? throw new InvalidOperationException("Deck 복원의 실제 경계 미연결");

    /// <summary>이웃 필드를 섞지 않고 현재 signed count DWORD를 읽는다.</summary>
    private static int Count(ReadOnlySpan<byte> deck) => unchecked((int)ProductionDeckLayout.Read(deck, ProductionDeckLayout.Count));

    /// <summary>실제 BYTE 범위만 거부하며 count66 진단을 선행 물리 검사로 바꾸지 않는다.</summary>
    private static byte Byte(ReadOnlySpan<byte> deck, int at) => at < 0 || at >= deck.Length
        ? throw new ArgumentOutOfRangeException(nameof(at), "Deck 복원 항목 실제물리범위") : deck[at];

    /// <summary>저장/전체 추가의 진단행을 구분하며 현재 count를 진단 뒤 재조회한다. count66..69의 실제 metadata 겹침도 보존한다.</summary>
    private static void AppendRestore(Span<byte> deck, uint type, uint chance, uint power, uint remaining, bool restored, DeckRestoreHooks hooks)
    {
        ProductionDeckLayout.Check(deck.Length); int index = 0;
        if (Count(deck) > 0)
        {
            // 진단이 현재 count를 바꿔도 최초 입력 type과 이동한 항목 주소는 유지한다.
            do
            {
                if (Byte(deck, checked(index * 5)) == type) Need(hooks.Assertion)(restored ? DeckRestoreAssertion.RestoredDuplicate : DeckRestoreAssertion.FullDuplicate);
                index++;
            } while (index < Count(deck));
        }
        if (Count(deck) >= 66) Need(hooks.Assertion)(restored ? DeckRestoreAssertion.RestoredCapacity : DeckRestoreAssertion.FullCapacity);
        int count = Count(deck);
        if (count < 0 || (ulong)count * 5 + 5 > (ulong)deck.Length) throw new ArgumentOutOfRangeException(nameof(deck), "Deck 복원 다음Entry 실제물리범위");
        int at = count * 5;
        deck[at + 2] = unchecked((byte)power); deck[at] = unchecked((byte)type); deck[at + 1] = unchecked((byte)chance);
        deck[at + 3] = unchecked((byte)remaining); deck[at + 4] = 0;
        if (deck[at] != type) Need(hooks.Assertion)(DeckRestoreAssertion.TypeTruncated);
        if (deck[at + 1] != chance) Need(hooks.Assertion)(DeckRestoreAssertion.ChanceTruncated);
        if (unchecked((uint)(int)(sbyte)deck[at + 2]) != power) Need(hooks.Assertion)(DeckRestoreAssertion.PowerTruncated);
        if (deck[at + 3] != remaining) Need(hooks.Assertion)(DeckRestoreAssertion.RemainingTruncated);
        uint sum = unchecked(ProductionDeckLayout.Read(deck, ProductionDeckLayout.Chance) + chance);
        uint next = unchecked(ProductionDeckLayout.Read(deck, ProductionDeckLayout.Count) + 1u);
        ProductionDeckLayout.Put(deck, ProductionDeckLayout.Chance, sum); ProductionDeckLayout.Put(deck, ProductionDeckLayout.Count, next);
    }

    /// <summary>원문 관측된 기존 Open을 같은 Deck/전역 난수에 적용한다. 비영 seed는 난수를 소비하지 않는다.</summary>
    public static void OpenRestoredDeck(Memory<byte> deck, GameRandom random, uint seed) => new RawDeckDraw(deck, random, new()).Open(seed);

    /// <summary>네 DWORD 입력을 선행 축소하지 않고 현재5BYTE Entry와 두 집계를 원문 순서로 복원한다.</summary>
    public static void AppendRestoredDeckEntry(Span<byte> deck, uint type, uint chance, uint power, uint remaining, DeckRestoreHooks hooks) =>
        AppendRestore(deck, type, chance, power, remaining, true, hooks);

    /// <summary>세 집계를 초기화하고 현재 TYPE 조건/공유 Next(5)/기본 추가 본체를 실행한다. TYPE 조회로 바뀐 현재 전역을 원문 위치에서 읽는다.</summary>
    public static void LoadFullDeck(Span<byte> deck, GameRandom random, FullDeckGlobals globals, DeckRestoreHooks hooks)
    {
        ProductionDeckLayout.Check(deck.Length);
        ProductionDeckLayout.Put(deck, ProductionDeckLayout.Count, 0); ProductionDeckLayout.Put(deck, ProductionDeckLayout.Chance, 0);
        ProductionDeckLayout.Put(deck, ProductionDeckLayout.Remaining, 0); int index = 0;
        if (globals.TypeCount() <= 0) return;
        // 최초 양수 확인 뒤에는 하위 효과가 타입 수를 바꿔도 현재 한 타입을 끝까지 처리한다.
        do
        {
            uint type = unchecked((uint)index); FullDeckType first = Need(hooks.Type)(type); bool append = true;
            if (first.Group == 10)
            {
                FullDeckType second = Need(hooks.Type)(type);
                if ((second.Flags2 & 0x100u) == 0 && type != globals.NuggetType() && type != globals.GeyserType()) append = false;
            }
            if (append) AppendRestore(deck, type, random.Next(5), 1, 255, false, hooks);
            index++;
        } while (index < globals.TypeCount());
    }

    /// <summary>모드1→현재owner Deck→전체복원→dirty1을 실행하며 실패 뒤의 store는 앞당기지 않는다.</summary>
    public static void GetFullDeckCommand(UIntBox fullDeck, Func<uint> templateOwner, UIntBox productionDirty,
        Func<uint, Memory<byte>>? deck, GameRandom random, FullDeckGlobals globals, DeckRestoreHooks hooks)
    {
        fullDeck.Value = 1; Memory<byte> current = Need(deck)(templateOwner());
        LoadFullDeck(current.Span, random, globals, hooks); productionDirty.Value = 1;
    }
}
