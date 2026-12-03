using System.Buffers.Binary;
using Netstorm.Client.Display;

// 실제 전투 섬의 현재 CS 기록과 객체 투영을 순서대로 갱신한다.
namespace Netstorm.Client;

/// <summary>선택된 실제 메타 전투 객체 효과다.</summary>
public sealed class NativeMetaBattleHooks
{
    /// <summary>같은 Pool의 현재 객체 물리다.</summary>
    public required Func<uint, Memory<byte>> Raw { get; init; }
    /// <summary>이미 놓인 객체의 실제 등록 제거다.</summary>
    public required Action<uint, uint> Unpop { get; init; }
    /// <summary>같은 객체의 현재 kind 설정이다.</summary>
    public required Action<uint, uint> SetKind { get; init; }
    /// <summary>실제 위치 설정과 공간 재등록이다.</summary>
    public required Action<uint, float, float, uint> Move { get; init; }
}

/// <summary>00479c40의 단일 전투 섬 갱신이다.</summary>
public static class NativeMetaBattle
{
    /// <summary>원본 비정렬 DWORD를 읽는다.</summary>
    private static uint Read(ReadOnlyMemory<byte> bytes, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span.Slice(offset, 4));
    /// <summary>원본 비정렬 DWORD를 쓴다.</summary>
    private static void Put(Memory<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Span.Slice(offset, 4), value);
    /// <summary>유효 기록과 비진행 객체만 선택해 현재 투영과 화면 위치를 갱신한다.</summary>
    public static void Update(ClientChallengeGlobals challenge, MetaProjectionState projection, Func<MetaProjectionView> currentView, uint screenFlags, uint battle, NativeMetaBattleHooks hooks)
    {
        Memory<byte> record = challenge.Battle(battle); if ((record.Span[0] & 1) == 0) return;
        uint sid = Read(record, 0x20); Memory<byte> raw = hooks.Raw(sid); if ((raw.Span[0x28] & 8) != 0) return;
        bool placed = (raw.Span[0x0b] & 4) == 0;
        if (placed) hooks.Unpop(sid, 0); hooks.SetKind(sid, battle);
        BinaryPrimitives.WriteUInt16LittleEndian(raw.Span.Slice(8, 2), 0); Put(raw, 0x1a, 0); raw.Span[0x23] = 10;
        var point = NativeMetaProjection.ProjectObject(raw, projection, currentView(), screenFlags,
            BitConverter.UInt32BitsToSingle(Read(record, 0x10)), BitConverter.UInt32BitsToSingle(Read(record, 0x14)), 0, false);
        if (placed) hooks.Move(sid, point.X, point.Y, 0);
    }
}
