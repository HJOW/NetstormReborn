using System.Buffers.Binary;

// 전투 프레임 끝에 Player 기록의 대기 결과를 소비하는 원문 판단과 쓰기 순서다.
namespace Netstorm.Core.Original;

/// <summary>대기 결과를 처리할 때 도달한 갈래에서만 부르는 현재 장치다.</summary>
public sealed class PlayerNotificationHooks
{
    /// <summary>현재 플레이어가 정해졌으면 참이다(원문 595344).</summary>
    public required Func<bool> Known { get; init; }
    /// <summary>전투 중이면 참이다(원문 594fbc). 단독 미션은 거짓이다.</summary>
    public required Func<bool> Battle { get; init; }
    /// <summary>현재 로컬 owner 번호다(원문 540c70). 하위 처리 뒤 바뀔 수 있어 매번 다시 읽는다.</summary>
    public required Func<uint> Owner { get; init; }
    /// <summary>랭크 상승을 뜻하는 noIsland TYPE 번호다(원문 5411cc).</summary>
    public required Func<uint> NoIslandType { get; init; }
    /// <summary>스톰파워 보상을 뜻하는 nugget TYPE 번호다(원문 5412c0).</summary>
    public required Func<uint> NuggetType { get; init; }
    /// <summary>9명 × 180바이트의 실제 Player 기록이다.</summary>
    public required Func<Memory<byte>> Players { get; init; }
    /// <summary>현재 플레이어의 기술 부모 SID다(원문 48fc60).</summary>
    public required Func<uint> Technology { get; init; }
    /// <summary>Core 10바이트의 기술 합계다(원문 42b210).</summary>
    public required Func<ReadOnlyMemory<byte>, byte> Weight { get; init; }
    /// <summary>기술 부모 안의 실제 내용물을 찾는다(원문 4acac0). 없으면 0이다.</summary>
    public required Func<uint, uint, uint, uint, uint> Contained { get; init; }
    /// <summary>이름 붙은 안내를 띄운다.</summary>
    public required Action<string> Tell { get; init; }
    /// <summary>포획한 TYPE의 보상을 owner에게 준다(원문 448260).</summary>
    public required Action<uint, uint> Grant { get; init; }
    /// <summary>로컬 Core와 저장 자료를 갱신한다(원문 448310).</summary>
    public required Action Refresh { get; init; }
}

/// <summary>의식이 Player 기록에 남긴 결과를 안내·보상으로 바꾸는 원문 490da0이다.</summary>
/// <remarks>사용법: 전투 프레임의 그리기가 끝난 뒤 <see cref="Notify"/>를 한 번 부른다. 대기값(+0xa0)이 2·3이면 제단 단계 상승, 그 밖은 포획한 TYPE이다.
/// 근거: cpppj src/o/RawPlayerNotification.cpp의 NotifyPendingPlayerResult다. Core 기술 합계는 Netstorm.Client의 ClientMetaCoreWeight가 맡는다.
/// 2026-12-27 DN 2.484(DN-EXP-F-02)에서 추가했다. 그전에는 대기값을 쓰기만 하고 처리하지 않았다.</remarks>
public static class RawPlayerNotification
{
    /// <summary>Player 기록 하나의 바이트 수다.</summary>
    private const int RecordSize = 180;
    /// <summary>대기 결과·기술 부모·제단 단계·Core의 기록 안 위치다.</summary>
    private const int PendingOffset = 0xa0, TechnologyOffset = 0x9c, AltarOffset = 0x71, CoreOffset = 0x6c;
    /// <summary>모든 기술을 가졌을 때의 Core 합계다. 이때만 랭크를 올린다.</summary>
    private const byte CompleteWeight = 43;

    /// <summary>현재 플레이어의 대기 결과가 있으면 한 번 처리하고 지운다.</summary>
    /// <param name="hooks">도달한 갈래에서만 부를 실제 장치다.</param>
    public static void Notify(PlayerNotificationHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (!hooks.Known() || !hooks.Battle()) return;
        uint owner = hooks.Owner();
        Memory<byte> players = hooks.Players();
        if ((ulong)owner * RecordSize + RecordSize > (ulong)players.Length) throw new InvalidOperationException("Player 알림의 현재 owner 기록 부족");
        // 하위 처리가 owner를 바꿔도 처음 고른 기록을 끝까지 쓴다.
        Memory<byte> record = players.Slice((int)owner * RecordSize, RecordSize);
        uint pending = Read(record, PendingOffset);
        if (pending == 0 || Read(record, TechnologyOffset) == 0) return;
        uint technology = hooks.Technology();
        if (pending is 2 or 3)
        {
            byte previous = record.Span[AltarOffset]; uint next = pending - 1;
            record.Span[AltarOffset] = (byte)Math.Max(next, previous);
            if (previous < record.Span[AltarOffset]) hooks.Tell("AltarUpgrade");
        }
        else
        {
            bool grant;
            if (pending == hooks.NoIslandType()) { grant = hooks.Weight(record.Slice(CoreOffset, 10)) == CompleteWeight; record.Span[AltarOffset] = 0; }
            else if (pending == hooks.NuggetType()) { record.Span[AltarOffset] = 0; grant = false; }
            else grant = hooks.Contained(technology, 4, pending, 0) == 0;
            if (grant)
            {
                // 앞선 조회가 바꿨을 수 있는 현재 owner와 대기값을 다시 읽어 넘긴다.
                uint currentOwner = hooks.Owner();
                hooks.Grant(Read(record, PendingOffset), currentOwner); hooks.Refresh();
            }
        }
        record.Span.Slice(PendingOffset, 4).Clear();
    }

    /// <summary>기록에서 정렬되지 않은 DWORD를 읽는다.</summary>
    private static uint Read(Memory<byte> record, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(record.Span.Slice(offset, 4));
}
