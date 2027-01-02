using System.Buffers.Binary;
using Netstorm.Client.Player;
using Netstorm.Core.Original;

// World 없는 부모와 기존 Editor가 같은 실제 CoreData 읽기/부분 효과를 사용한다.
namespace Netstorm.Client.Host;

/// <summary>004beca0의 현재 Client 물리와 도달 위치별 실제 장치다. 조립으로 조회/초기화하지 않는다.</summary>
public sealed record FortCoreDataLoadContext
{
    /// <summary>현재 missionPost/editor 자연 관문을 같은 실제 전역에서 읽는다.</summary>
    public required CampaignWorldGlobals World { get; init; }
    /// <summary>현재 두 owner/known을 소유하는 실제 Player다.</summary>
    public required PlayerWorldState Player { get; init; }
    /// <summary>실제 active/current/cache·Player 뷰의 장기 소유자다.</summary>
    public required ClientCoreDataGlobals Core { get; init; }
    /// <summary>005c89b8의 현재 중첩 DWORD다.</summary>
    public required UIntBox LoadingDepth { get; init; }
    /// <summary>Core getter마다 읽는 현재 메타맵 모드다.</summary>
    public required Func<bool> Metamap { get; init; }
    /// <summary>실제로 lowWORD를 읽을 때만 빌리는 같은 Fort seed DWORD다.</summary>
    public Func<UIntBox>? Seed { get; init; }
    /// <summary>선택적 실제 World의 기존 깊이 소비자 동기화다.</summary>
    public Action<uint>? DepthChanged { get; init; }
    /// <summary>현재 Template/Player/MemStream의 원문 식·경로·행 진단이다. 복귀하면 원문을 계속한다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
    /// <summary>0042f540의 실제 Chat 랭크 prefix 갱신이다.</summary>
    public Action? RefreshRank { get; init; }
    /// <summary>무결성 불일치의 Core+4=1 뒤 실제00540cb8→005318ec 쓰기다.</summary>
    public Action? InvalidData { get; init; }
}

/// <summary>CPP client/FortCoreDataLoad의 같은 stream/10BYTE·최소 병합·seed/세 무결성 블록 부모다.</summary>
public static class FortCoreDataLoad
{
    /// <summary>선택된 원문 위치에서만 실제 장치를 요구한다.</summary>
    private static T Need<T>(T? device) where T : Delegate => device ?? throw new InvalidOperationException("CoreData 읽기의 실제 장치 미연결");
    /// <summary>정렬 가정 없이 현재 stream의 지정 DWORD를 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> bytes, int at) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(at, 4));
    /// <summary>현재 cursor DWORD만 쓰고 이웃 end/capacity를 보존한다.</summary>
    private static void Put(Span<byte> bytes, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(at, 4), value);
    /// <summary>같은 원문 진단을 실제 장치로 전달한다.</summary>
    private static void Diagnose(FortCoreDataLoadContext c, string expression, string file, uint line) => Need(c.Assertion)(expression, file, line);
    /// <summary>매 조회에서 현재 메타 모드/실제 포인터를 다시 읽는다.</summary>
    private static Memory<byte> Current(FortCoreDataLoadContext c) => c.Core.Read(c.Player, Need(c.Metamap)() ? 1u : 0u,
        new() { Assertion = line => Diagnose(c, "_myCoreData == &lastKnownCoreData", @"\Ns\O\Player.cpp", line) });
    /// <summary>현재 Core의 unsigned BYTE/WORD를 물리 범위 안에서 읽는다.</summary>
    private static uint Value(ReadOnlySpan<byte> bytes, int at, int width)
    {
        if (at > bytes.Length || width > bytes.Length - at) throw new ArgumentOutOfRangeException(nameof(bytes), "CoreData 최소 병합의 현재 필드 범위");
        return width == 1 ? bytes[at] : BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(at, 2));
    }
    /// <summary>비교/선택/저장마다 현재 포인터를 재조회하는 원문의 unsigned 최소 병합이다.</summary>
    private static void MergeMinimum(FortCoreDataLoadContext c, int at, int width)
    {
        uint cached = Value(c.Core.Cached(), at, width), current = Value(Current(c).Span, at, width);
        uint selected = current < cached ? Value(Current(c).Span, at, width) : Value(c.Core.Cached(), at, width);
        Span<byte> destination = Current(c).Span;
        if (at > destination.Length || width > destination.Length - at) throw new ArgumentOutOfRangeException(nameof(c), "CoreData 최소 병합의 현재 쓰기 범위");
        if (width == 1) destination[at] = (byte)selected;
        else BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(at, 2), (ushort)selected);
    }
    /// <summary>현재 BYTE/WORD/DWORD를 읽고 cursor를 먼저 쓴 뒤 WORD/DWORD만 논리 end를 진단한다.</summary>
    private static uint ReadInline(Span<byte> fields, MemStreamHooks memory, uint width, FortCoreDataLoadContext c)
    {
        Span<byte> bytes = Need(memory.Buffer)(Read(fields, 0)); uint at = Read(fields, 4);
        if (at > bytes.Length || width > bytes.Length - at) throw new ArgumentOutOfRangeException(nameof(fields), "Fort CoreData 인라인 읽기 물리 범위");
        uint value = 0;
        // 선택한 실제 폭만 낮은 BYTE부터 합성한다.
        for (uint index = 0; index < width; index++) value |= (uint)bytes[(int)(at + index)] << ((int)index * 8);
        Put(fields, 4, unchecked(Read(fields, 4) + width));
        if (width > 1 && unchecked((int)Read(fields, 4)) > unchecked((int)Read(fields, 8)))
            Diagnose(c, "pos<=end", @"c:\ns\o\memstream.h", 0x2e);
        return value;
    }
    /// <summary>같은 선택 stream의 본문이며 callback 뒤의 현재 Core/cursor를 원문 위치에서 재조회한다.</summary>
    private static void ReadBody(Span<byte> fields, MemStreamHooks memory, uint slot, bool minimum, FortCoreDataLoadContext c)
    {
        if (Read(fields, 0) == 0 || Read(fields, 8) == 0) return;
        if ((slot is >= 1 and <= 8 ? slot : 0) != c.Player.BattleOwner)
            Diagnose(c, "getPlayerId() == myPlayerId()", @"\Ns\O\Template.cpp", 0x484);
        c.Core.Active = 1;
        Memory<byte> target = Current(c); Span<byte> source = Need(memory.Buffer)(Read(fields, 0)); uint position = Read(fields, 4);
        if (target.Length < 10 || position > source.Length || 10 > source.Length - position)
            throw new ArgumentOutOfRangeException(nameof(fields), "Fort CoreData10BYTE의 실제 물리 범위");
        source.Slice((int)position, 10).CopyTo(target.Span); Put(fields, 4, unchecked(Read(fields, 4) + 10));
        if (unchecked((int)Read(fields, 4)) > unchecked((int)Read(fields, 8))) Diagnose(c, "pos<=end", @"c:\ns\o\memstream.h", 0x2e);
        if (minimum) { MergeMinimum(c, 4, 1); MergeMinimum(c, 0, 2); MergeMinimum(c, 2, 2); }
        Need(c.RefreshRank)();
        if (unchecked((int)Read(fields, 4)) < unchecked((int)Read(fields, 8)))
        {
            uint word = ReadInline(fields, memory, 2, c); UIntBox seed = Need(c.Seed)();
            seed.Value = (seed.Value & 0xffff0000u) | word;
        }
        // 남은 세 무결성 블록은 랭크 BYTE·승리 WORD·패배 WORD 순서다.
        for (uint group = 0; group < 3; group++)
        {
            if (unchecked((int)Read(fields, 4)) >= unchecked((int)Read(fields, 8))) break;
            Memory<byte> data = Current(c);
            if (data.Length < 5) throw new ArgumentOutOfRangeException(nameof(c), "Fort CoreData 무결성 현재 포인터 폭");
            uint expected = group == 0 ? data.Span[4] : Value(data.Span, (int)(group - 1) * 2, 2);
            // 004bea70의 앞8 BYTE·다음8 WORD·나머지16 DWORD에서 해당 비트만 대조한다.
            for (uint bit = 0; bit < 32; bit++)
            {
                uint encoded = ReadInline(fields, memory, bit < 8 ? 1u : bit < 16 ? 2u : 4u, c), mask = 1u << (int)bit;
                if ((encoded & mask) == (expected & mask)) continue;
                Memory<byte> current = Current(c);
                if (current.Length < 5) throw new ArgumentOutOfRangeException(nameof(c), "Fort CoreData 불일치 현재 포인터 폭");
                current.Span[4] = 1; Need(c.InvalidData)();
            }
        }
    }
    /// <summary>자연 관문 뒤에만 깊이/stream/Core를 선택한다. 부분 쓰기를 보존하고 본문 실패에서는 중첩 깊이만 반납한다.</summary>
    public static void Load(CampaignTemplateStorage storage, uint slot, bool minimum, FortCoreDataLoadContext c)
    {
        ArgumentNullException.ThrowIfNull(storage); ArgumentNullException.ThrowIfNull(c);
        if (c.World.MissionPost || c.World.Editor != 0) return;
        c.LoadingDepth.Value = unchecked(c.LoadingDepth.Value + 1); c.DepthChanged?.Invoke(c.LoadingDepth.Value);
        try
        {
            if (slot >= 9) throw new ArgumentOutOfRangeException(nameof(slot), "Fort CoreData의 실제9슬롯 범위");
            if (Read(storage.Headers.Span, (int)slot * 20) == 0) Diagnose(c, "tm", @"\Ns\O\Template.cpp", 0x47f);
            TemplateWriteStream stream = storage.SelectSection(slot, "CoreData", 1);
            storage.AccessSection(stream, (fields, memory) => ReadBody(fields, memory, slot, minimum, c));
        }
        catch
        {
            c.LoadingDepth.Value = unchecked(c.LoadingDepth.Value - 1); c.DepthChanged?.Invoke(c.LoadingDepth.Value); throw;
        }
        c.LoadingDepth.Value = unchecked(c.LoadingDepth.Value - 1); c.DepthChanged?.Invoke(c.LoadingDepth.Value);
    }
}
