using System.Buffers.Binary;
using Netstorm.Core.Original;

// 저장 호출은 같은 장기 Player/Deck을 빌리고 Runtime이나 반납 책임을 만들지 않는다.
namespace Netstorm.Client.Host;

/// <summary>cpppj/src/client/NativeFortSnapshot.cpp의 GetDeck/AppendDeck/ActivateDeck/FactoryProducts/RefreshDeck을 연결한다.</summary>
public sealed class NativeFortProductionDeck
{
    /// <summary>현재 Pool/TYPE/공장 목록과 같은 Player를 소유하는 장기 표면이다.</summary>
    public ClientSurfaceGlobals Surface { get; }
    /// <summary>선택 위치의 현재 getTeleportTechFree를 읽는 실제 설정 장치다.</summary>
    private readonly Func<string, int> _configuration;
    /// <summary>원문 최초 Deck 할당의 미정 바이트만 공급한다. 기본값은 실제 현재 힙 입력이다.</summary>
    private readonly Action<Span<byte>> _allocation;

    /// <summary>동일 PATCH/장기 권한을 확인하며 Player 할당·Deck 생성·World 생성을 앞당기지 않는다.</summary>
    public NativeFortProductionDeck(ClientSurfaceGlobals surface, Func<string, int> configuration, Action<Span<byte>>? allocation = null)
    {
        _ = new NativeFortSaveVirtual(surface);
        ArgumentNullException.ThrowIfNull(configuration);
        Surface = surface; _configuration = configuration; _allocation = allocation ?? ClientAllocationBytes.ReadCurrent;
    }

    /// <summary>현재 Player+68을 읽고0일 때만 같은 장기 저장소에352BYTE를 할당/초기화한다.</summary>
    public uint Get(uint owner) => Surface.Gameplay.ProductionDeckStorage.Get(Surface.Gameplay.PlayerRecords.Records.Span, owner, _allocation);
    /// <summary>처음 반환된 같은 장기 할당을 읽는다. Session/World 모듈의 소멸자를 빌리지 않는다.</summary>
    public Memory<byte> Bytes(uint token) => Surface.Gameplay.ProductionDeckStorage.Bytes(token);
    /// <summary>현재 signed count를 원문 반복 조건에서 읽으며 음수/손상값을 선행 보정하지 않는다.</summary>
    private int Count(uint token) => BinaryPrimitives.ReadInt32LittleEndian(Bytes(token).Span[0x14c..]);
    /// <summary>음수/주소 감김만 거부하고 실제 필드 폭의 물리 검사는 각 Span 접근에 맡긴다. count의 선행66개 제한을 추가하지 않는다.</summary>
    private static int Entry(int index)
    {
        if (index < 0 || index > int.MaxValue / 5)
            throw new ArgumentOutOfRangeException(nameof(index), "Native 저장 Deck의 선택 항목 물리 범위 부족");
        return index * 5;
    }
    /// <summary>원본 진단의 정상 복귀와 그때 변경된 같은 자료를 호출자에게 그대로 돌려준다.</summary>
    private void Assert(string expression, string file, uint line) => Surface.Storage.AssertDisplay(expression, file, line);

    /// <summary>현재 count로 고정 항목을 선택해 원문5BYTE·축소 진단·현재 합계/count 증가 순서를 유지한다.</summary>
    private void Append(uint token, uint type)
    {
        // 중복 진단이 정상 복귀하면 현재 count를 조건에서 다시 읽는다.
        for (int index = 0; index < Count(token); index++)
            if (Bytes(token).Span[Entry(index)] == type) Assert("entry[i].type != type", @"\Ns\O\Deck.cpp", 100);
        if (Count(token) >= 66) Assert("totalEntries < MAX_ENTRIES", @"\Ns\O\Deck.cpp", 0x66);
        int at = Entry(Count(token));
        Bytes(token).Span[at + 2] = 1; Bytes(token).Span[at] = unchecked((byte)type);
        Bytes(token).Span[at + 1] = 1; Bytes(token).Span[at + 3] = 255; Bytes(token).Span[at + 4] = 0;
        if ((type & 255) != type) Assert("type==_type", @"\Ns\O\Deck.cpp", 0x2d);
        if (Bytes(token).Span[at + 1] != 1) Assert("chance==_chance", @"\Ns\O\Deck.cpp", 0x2e);
        if (unchecked((sbyte)Bytes(token).Span[at + 2]) != 1) Assert("power==_power", @"\Ns\O\Deck.cpp", 0x2f);
        if (Bytes(token).Span[at + 3] != 255) Assert("numRemaining==_numRemaining", @"\Ns\O\Deck.cpp", 0x30);
        BinaryPrimitives.WriteUInt32LittleEndian(Bytes(token).Span[0x150..], unchecked(BinaryPrimitives.ReadUInt32LittleEndian(Bytes(token).Span[0x150..]) + 1));
        BinaryPrimitives.WriteUInt32LittleEndian(Bytes(token).Span[0x14c..], unchecked(BinaryPrimitives.ReadUInt32LittleEndian(Bytes(token).Span[0x14c..]) + 1));
    }

    /// <summary>첫 현재 type BYTE 일치의 signed power를 복원/증가시키고 없으면 원문 추가를 실행한다.</summary>
    private void Activate(uint token, uint type)
    {
        // DWORD type을 미리BYTE로 자르지 않고 각 현재 항목과 비교한다.
        for (int index = 0; index < Count(token); index++)
        {
            int at = Entry(index); if (Bytes(token).Span[at] != type) continue;
            if (unchecked((sbyte)Bytes(token).Span[at + 2]) < 0) Bytes(token).Span[at + 2] = 0;
            Bytes(token).Span[at + 2] = unchecked((byte)(Bytes(token).Span[at + 2] + 1)); return;
        }
        Append(token, type);
    }

    /// <summary>현재 TYPE 범위 진단 뒤 같은 금지 DWORD를 읽는다. mode0 제품 활성화는 이 bool로 거르지 않는다.</summary>
    private bool Allowed(int type)
    {
        if (type < 1 || type >= Surface.Storage.Types.Count) Assert("typeNum > 0 && typeNum < numTypes", @"\Ns\O\Totalmade.cpp", 0x1d);
        return type > 0 && type < Surface.Storage.Types.Count && Surface.Gameplay.ProductionRestrictions[type] == 0;
    }
    /// <summary>전체 DWORD를 원문Pool/WORD 범위에서 확인한 뒤 실제 SID로 사용한다. SID0을 선행 배제하지 않는다.</summary>
    private int Sid(uint sid) => sid > ushort.MaxValue || sid >= Surface.Storage.Pool.Capacity
        ? throw new ArgumentOutOfRangeException(nameof(sid), "Native 저장 Deck의 실제 Factory SID 범위 부족") : (int)sid;

    /// <summary>현재 Factory+b4의 mode0 제품 검색/허용 조회/Deck 활성화만 실행하며 Content를 생성하지 않는다.</summary>
    private void FactoryProducts(int factory, uint deck)
    {
        RawSurfaceStorage storage = Surface.Storage;
        ReadOnlySpan<byte> raw = storage.Pool.Slot(factory);
        if ((storage.Types[raw[10]].Flags1 & 0x04000000u) == 0) return;
        if (BinaryPrimitives.ReadUInt32LittleEndian(raw) is not (0x509148 or 0x509210))
            throw new InvalidOperationException("Native 저장 생산의 현재 Factory 가상+b4 미연결");
        int remaining = (raw[11] >> 5) + 2; uint[] seen = new uint[255];
        FortContentSaveCursor cursor = NativeFortContentSave.Begin(Surface, (uint)factory);
        // 반환 전에 보관한 next를 사용하며 각 후보의 현재 flags/kind를 다시 읽는다.
        for (; cursor.Current!() != 0; cursor.Next!())
        {
            ReadOnlySpan<byte> item = storage.Pool.Slot(Sid(cursor.Current!())); if ((item[20] & 0x10) == 0) continue;
            uint kind = BinaryPrimitives.ReadUInt16LittleEndian(item[18..]);
            if (kind >= storage.Types.Count) throw new ArgumentOutOfRangeException(nameof(factory), "Native 저장 제품의 현재 TYPE 범위 부족");
            _ = storage.Types[(int)kind]; _ = Allowed(unchecked((int)kind));
            if (deck != 0) Activate(deck, kind);
            if (kind >= seen.Length) throw new ArgumentOutOfRangeException(nameof(factory), "Native 저장 제품의255DWORD 중복표 범위 부족");
            if (seen[kind] == 0) { remaining = unchecked(remaining - 1); seen[kind] = 1; }
        }
        _ = remaining;
    }

    /// <summary>현재 모드·설정·공장 목록·signed count·원문 압축으로 같은 장기 Deck을 재계산한다.</summary>
    public void Refresh(uint owner)
    {
        uint token = Get(owner); RawSurfaceStorage storage = Surface.Storage;
        if (!storage.OwnerMode.Fort && !storage.OwnerMode.Battle) Assert("inFortMode || inBattleMode", @"\Ns\O\Deck.cpp", 0x14b);
        if (!storage.Links.Mission && Surface.Gameplay.FullDeckBox.Value != 0) return;
        // 원문은 현재 count를 반복마다 읽고 기존 signed power만-1로 만든다.
        for (int index = 0; index < Count(token); index++) Bytes(token).Span[Entry(index) + 2] = 255;
        BinaryPrimitives.WriteUInt32LittleEndian(Bytes(token).Span[0x150..], 0);
        if (_configuration("getTeleportTechFree") != 0) Activate(token, Surface.Gameplay.FreeTechnologyTypeBox.Value);
        RawPostPopList factories = storage.SidLists.Factories;
        // 진단 효과 뒤 달라진 count/배열을 각 조건과 modulo 선택 위치에서 다시 읽는다.
        for (int index = 0; index < unchecked((int)factories.Count); index++)
        {
            int count = unchecked((int)factories.Count); uint number = 0;
            if (count != 0)
            {
                int selected = index % count; Span<uint> physical = factories.Storage;
                if (selected < 0 || selected >= physical.Length) throw new ArgumentOutOfRangeException(nameof(owner), "Native 저장 Factory 현재 목록 물리 범위 부족");
                number = physical[selected];
            }
            ReadOnlySpan<byte> raw = storage.Pool.Slot(Sid(number)); if (raw[34] != owner) continue;
            int type = raw[10]; if (type >= storage.Types.Count) throw new ArgumentOutOfRangeException(nameof(owner), "Native 저장 Factory 현재 TYPE 범위 부족");
            if ((storage.Types[type].Flags2 & 0x200) == 0) FactoryProducts(Sid(number), token);
            else if (Allowed(unchecked((int)Surface.Gameplay.GameAux.TempleProductTypeBox.Value))) Activate(token, Surface.Gameplay.GameAux.TempleProductTypeBox.Value);
        }
        int removed = 0;
        // 제외 항목도 먼저 같은5BYTE를 앞으로 복사하고 그 뒤 원본 위치의 signed power를 읽는다.
        for (int index = 0; index < Count(token); index++)
        {
            int source = Entry(index), destination = Entry(index - removed);
            Bytes(token).Span.Slice(source, 5).CopyTo(Bytes(token).Span.Slice(destination, 5));
            if (unchecked((sbyte)Bytes(token).Span[source + 2]) < 0) removed++;
        }
        BinaryPrimitives.WriteUInt32LittleEndian(Bytes(token).Span[0x14c..], unchecked(BinaryPrimitives.ReadUInt32LittleEndian(Bytes(token).Span[0x14c..]) - (uint)removed));
        uint total = 0; int finalCount = Count(token);
        // 최종 합산의 최초 signed count는 고정하며 각 항목의 현재 BYTE를 읽는다.
        for (int index = 0; index < finalCount; index++)
        {
            int at = Entry(index); if (unchecked((sbyte)Bytes(token).Span[at + 2]) > 0) total = unchecked(total + Bytes(token).Span[at + 1]);
        }
        BinaryPrimitives.WriteUInt32LittleEndian(Bytes(token).Span[0x150..], total);
    }
}
