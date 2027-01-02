// 메타맵에서 다른 구역으로 내려가는 확인의 처리다.
using System.Buffers.Binary;
using Netstorm.Core.Original;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 NativeMetaZoneDescendHooks, NativeMetaZoneDescend 형식이 있다.
namespace Netstorm.Client;

/// <summary>구역 하강이 빌리는 실제 송신·안내·정리·상태 장치다.</summary>
public sealed class NativeMetaZoneDescendHooks
{
    /// <summary>현재 구독자 번호다.</summary>
    public required Func<uint> Subscriber { get; init; }

    /// <summary>안내 창을 이름으로 연다.</summary>
    public required Action<string> Tell { get; init; }

    /// <summary>메타 상태 패킷(12바이트)을 서버에 보낸다.</summary>
    public required Action<byte[]> SendStatus { get; init; }

    /// <summary>자기 배를 구역의 좌표 비트로 옮긴다.</summary>
    public required Action<uint, uint> Sail { get; init; }

    /// <summary>현재 메타 표시 객체를 모두 지운다.</summary>
    public required Action LeaveDisplay { get; init; }

    /// <summary>현재 상태를 바로 실행한다.</summary>
    public required Action RunState { get; init; }
}

/// <summary>구역 하강 확인의 본체다.</summary>
/// <remarks>근거: cpppj MetaConnectionRuntime.cpp의 DescendToZone이다. 2026-12-25 DN 2.471에서 추가했다.</remarks>
public static class NativeMetaZoneDescend
{
    /// <summary>구역 기록 하나의 바이트 수다.</summary>
    public const int Stride = 144;

    /// <summary>구역 기록의 개수다.</summary>
    public const int Count = 51;

    /// <summary>잠긴 구역이면 안내만 하고, 아니면 서버에 알리고 배를 옮긴 뒤 메타 상태를 새로 시작한다.</summary>
    /// <param name="zone">확인창이 준 구역 번호다.</param>
    /// <param name="records">현재 구역 기록 7344바이트다.</param>
    /// <param name="current">현재 상태 블록이다.</param>
    /// <param name="hooks">실제 장치다.</param>
    public static void Run(int zone, Memory<byte> records, Memory<byte> current, NativeMetaZoneDescendHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (zone is < 0 or >= Count) throw new ArgumentOutOfRangeException(nameof(zone), "메타 구역 하강의 기록 51개 범위");
        if (Word(records, zone * Stride + 0x84) != 0) { hooks.Tell("ZoneLocked"); return; }
        byte[] packet = [1, 0x1f, 12, 0, 0, 0, 0, 0, 0x80, 0, 0, 0];
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4), hooks.Subscriber());
        hooks.SendStatus(packet);
        // 잠금은 순서 번호로 보지만 항해할 곳은 기록에 적힌 구역 번호로 찾는다. 원문도 둘을 구별한다.
        for (int index = 0; index < Count; index++)
        {
            int at = index * Stride;
            if (Word(records, at) != unchecked((uint)zone)) continue;
            hooks.Sail(Word(records, at + 0x88), Word(records, at + 0x8c));
            break;
        }

        BinaryPrimitives.WriteInt32LittleEndian(current.Span[0x34..], zone);
        BinaryPrimitives.WriteUInt32LittleEndian(current.Span, 19);
        BinaryPrimitives.WriteUInt32LittleEndian(current.Span[0x40..], 1);
        hooks.LeaveDisplay();
        byte[] saved = records.ToArray(); // 상태 실행이 표를 비우므로 표시 정리 뒤의 값을 보관했다가 되돌린다.
        hooks.RunState();
        saved.CopyTo(records);
    }

    /// <summary>구역 기록의 낮은 자리부터 32비트를 읽는다.</summary>
    /// <param name="records">구역 기록이다.</param><param name="at">바이트 위치다.</param><returns>읽은 값이다.</returns>
    private static uint Word(Memory<byte> records, int at) => BinaryPrimitives.ReadUInt32LittleEndian(records.Span.Slice(at, 4));
}
