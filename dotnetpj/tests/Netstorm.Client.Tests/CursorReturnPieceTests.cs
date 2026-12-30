using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 10.78 조각 반환의 보호 실행 파일 관측을 원문 자료로 재생한다.
namespace Netstorm.Client.Tests;

/// <summary>조각 반환의 현재 상태·효과 순서·내용물 바이트를 원본과 비교한다.</summary>
public sealed class CursorReturnPieceTests
{
    /// <summary>쉼표로 구분된 원문 DWORD 목록을 읽는다.</summary>
    private static uint[] Numbers(string text) => text.Split(',').Select(v => uint.Parse(v, CultureInfo.InvariantCulture)).ToArray();
    /// <summary>10.78의 반환 관측 528행을 같은 현재 내용물 생성기에서 재생한다.</summary>
    [Fact]
    public void ReturnMatchesOriginalRows()
    {
        string[][] rows = X86Fixture.Read("returnpiece").Where(r => r[0] == "originals" && r[1] == "Return").ToArray(); Assert.Equal(528, rows.Length);
        var pool = new RawSidPool(24000, false); int born = 0;
        // 원문 생성 경계의 결과 번호 100을 실제 풀에 확보한다.
        while (born < 100) born = pool.Allocate(SidAllocation.Client);
        // 입력마다 현재 전역과 동일한 주변 바이트를 다시 준비한다.
        foreach (string[] row in rows)
        {
            uint[] v = Numbers(row[2]); Assert.Equal(15, v.Length); var state = new CursorReturnPieceState { Type = v[0], KeepPieces = v[3], Fort = v[4], LifetimeIndex = (byte)v[5] };
            var containedState = new ContainedCreateState(); var random = new GameRandom(v[6]); var events = new List<string>();
            Span<byte> raw = pool.AllocatedBytes(born);
            // 원문의 주변 바이트 패턴과 할당된 객체 상태를 복원한다.
            for (int i = 0; i < raw.Length; i++) raw[i] = unchecked((byte)(i * 37 + 11));
            BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = (byte)v[9]; raw[11] = 4;
            // 각 외부 사건을 원본 관측의 십진수와 슬롯 16진수로 기록한다.
            void Event(string letter, params uint[] values) => events.Add(letter + string.Concat(values.Select(n => ":" + n.ToString(CultureInfo.InvariantCulture))));
            // 외부 호출의 이름과 인수를 기록 문자열로 남긴다.
            string Hex() => Convert.ToHexString(pool.Slot(born)).ToLowerInvariant();
            var contained = new RawContainedCreate(pool, containedState, new ContainedCreateHooks
            {
                Create = (type, flags) => { Event("C", type, flags); if (v[11] != 0) { containedState.BridgeType = 6; containedState.ContainedType = 7; state.BridgeType = 6; state.Type = 101; } return born; },
                NotifySurface = sid => { Event("N", (uint)sid); events[^1] += ":" + Hex(); if (v[12] != 0) { var bytes = pool.AllocatedBytes(sid); BinaryPrimitives.WriteUInt16LittleEndian(bytes[12..], 0x9876); BinaryPrimitives.WriteUInt16LittleEndian(bytes[20..], 0xffff); bytes[30] = 0xfe; } },
                Attach = (sid, parent, flags) => { Event("J", (uint)sid, (uint)parent, flags); events[^1] += ":" + Hex(); if (v[13] != 0) { state.KeepPieces ^= 1; state.Type = 102; } },
            });
            var hooks = new CursorReturnPieceHooks
            {
                AllocateTimer = size => { Event("A", size); if (v[14] != 0) { state.Fort ^= 1; state.LifetimeIndex = 2; } return v[10] != 0; },
                CreateTimer = (sid, ev, duration) => Event("T", ev, (uint)sid, BitConverter.SingleToUInt32Bits(duration)),
            };
            new RawCursorReturnPiece(contained, state, random, hooks).Return(v[1], 77, v[2]);
            Assert.Equal(row[3], string.Join(';', events)); Assert.Equal(row[4], Hex());
            Assert.Equal(Numbers(row[5]), new uint[] { state.Type, containedState.BridgeType, containedState.ContainedType, state.KeepPieces, state.Fort, random.State(), state.LifetimeIndex, 0 });
        }
    }
    /// <summary>생성과 할당 뒤 현재 옵션을 다시 읽으며 실패 지점 앞의 생성 결과를 보존한다.</summary>
    [Fact]
    public void LiveOptionsAreReadAfterCreationAndAllocation()
    {
        var pool = new RawSidPool(24000, false); int born = pool.Allocate(SidAllocation.Client); var state = new CursorReturnPieceState { Type = 100 };
        int optionReads = 0, allocated = 0, timers = 0; byte rate = 0;
        var contained = new RawContainedCreate(pool, new ContainedCreateState(), new ContainedCreateHooks
        {
            Create = (_, _) => born, NotifySurface = _ => throw new InvalidOperationException(), Attach = (_, _, _) => { },
        });
        var hooks = new CursorReturnPieceHooks
        {
            ProductTimers = () => ++optionReads == 1 ? 0u : 1u,
            AllocateTimer = _ => { allocated++; return true; }, CreateTimer = (_, _, _) => timers++,
        };
        var body = new RawCursorReturnPiece(contained, state, new GameRandom(17), hooks);
        body.Return(8, 77, 3); Assert.Equal(2, optionReads); Assert.Equal(0, allocated); Assert.Equal(0, timers);
        hooks.ProductTimers = () => 0; hooks.AllocateTimer = _ => { allocated++; rate = 2; return true; };
        hooks.FortMode = () => 0; hooks.UnitRate = () => rate; float duration = 0; hooks.CreateTimer = (_, _, d) => { timers++; duration = d; };
        body = new RawCursorReturnPiece(contained, state, new GameRandom(17), hooks); body.Return(8, 77, 3);
        Assert.Equal(1, allocated); Assert.Equal(1, timers); Assert.Equal(1f, duration);
        rate = 3; hooks.AllocateTimer = _ => true; body = new RawCursorReturnPiece(contained, state, new GameRandom(17), hooks);
        Assert.Throws<ArgumentOutOfRangeException>(() => body.Return(8, 77, 3));
        Assert.Equal((ushort)100, BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(born)[18..])); Assert.Equal(1, timers);
    }
}
