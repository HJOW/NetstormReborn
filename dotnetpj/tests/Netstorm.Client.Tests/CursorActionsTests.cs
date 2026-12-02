using System.Globalization;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 보호 원본의 커서 동작 실행 결과와 재진입 전역을 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>잠금·해제·회전의 독립 입력과 실패 접두를 검증한다.</summary>
public sealed class CursorActionsTests
{
    /// <summary>원문 DWORD 목록의 unsigned 비트를 그대로 읽는다.</summary>
    private static uint[] Numbers(string value) => value.Split(',').Select(cell => uint.Parse(cell, CultureInfo.InvariantCulture)).ToArray();
    /// <summary>원본 289행의 호출 순서와 같은 현재 전역을 비교한다.</summary>
    [Fact]
    public void ActionsMatchOriginal289Rows()
    {
        string[][] rows = X86Fixture.Read("cursor-actions"); Assert.Equal(289, rows.Length);
        // 각 원본 행은 독립 TYPE 표와 커서 전역에서 시작한다.
        foreach (string[] row in rows)
        {
            uint[] input = Numbers(row[0]); Assert.Equal(14, input.Length);
            var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            types[100].Group = unchecked((int)input[5]); types[101].Group = 1;
            var drop = new CursorDropState { LockDepth = input[1], Direction = input[3], LegalGump = input[4], Type = input[6], CursorGump = 2 };
            var life = new CursorLifecycleState { AbstractType = 100 }; life.Previews[0] = 100;
            var special = new UIntBox { Value = input[7] }; var range = new UIntBox { Value = 51 }; var events = new List<string>();
            var hooks = new CursorActionHooks
            {
                Activate = force => { events.Add($"A:{force}"); if (input[8] == 1) drop.LockDepth = 3; if (input[8] == 2) drop.Direction = 0xfffffff9; if (input[8] == 3) { life.AbstractType = 101; drop.Type = special.Value; } },
                CreatePreviews = () => { events.Add("B"); if (input[9] == 1) drop.LegalGump = 9; if (input[9] == 2) drop.LockDepth = 5; if (input[9] == 3) { life.Previews[0] = 101; types[100].Group = 1; } },
                SelectCursor = cursor => { events.Add($"K:{cursor}"); if (input[12] != 0) life.AbstractType = 101; },
                Sound = text => { events.Add($"S:{text}:0:0:0:0:0"); if (input[10] == 1) drop.LockDepth = 1; if (input[10] == 2) life.AbstractType = 101; },
                RemoveRange = (parent, type) => { events.Add($"D:{parent}:{type}:0:1"); if (input[11] == 1) life.Previews[0] = 102; if (input[11] == 2) { life.AbstractType = 100; types[100].Group = 2; } },
                CreateRange = (parent, form) => { events.Add($"G:{parent}:{form}"); return input[13] != 0 ? 1u : 0u; },
            };
            var actions = new RawCursorActions(types, drop, life, () => special.Value, () => range.Value, hooks);
            if (input[0] == 0) actions.Lock(input[2]); else if (input[0] == 1) actions.Unlock(); else actions.Rotate(unchecked((int)input[2]));
            Assert.Equal(row[1], events.Count == 0 ? "-" : string.Join(';', events));
            uint[] actual = [drop.LockDepth, drop.Direction, drop.LegalGump, drop.Type, life.Previews[0], drop.CursorGump, life.AbstractType, unchecked((uint)types[100].Group), unchecked((uint)types[101].Group)];
            Assert.Equal(Numbers(row[2]), actual);
        }
    }
    /// <summary>누락된 효과는 앞선 활성화와 방향 변경을 되돌리지 않는다.</summary>
    [Fact]
    public void MissingEffectsPreserveReachedPrefix()
    {
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var drop = new CursorDropState(); var life = new CursorLifecycleState(); var events = new List<uint>();
        var actions = new RawCursorActions(types, drop, life, () => 0, () => 0, new() { Activate = events.Add });
        Assert.Throws<InvalidOperationException>(() => actions.Lock(0)); Assert.Equal(new uint[] { 0 }, events); Assert.Equal(0u, drop.LockDepth);
        actions = new RawCursorActions(types, drop, life, () => 0, () => 0, new() { Activate = _ => { }, SelectCursor = _ => { } });
        Assert.Throws<InvalidOperationException>(() => actions.Rotate(2)); Assert.Equal(1u, drop.LockDepth); Assert.Equal(2u, drop.Direction);
    }
    /// <summary>회전 중 바뀐 현재 특별 TYPE·프로세스 타입과 첫 미리보기를 재조회한다.</summary>
    [Fact]
    public void RotateReadsCurrentRolesAndPreviewAfterCallbacks()
    {
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); types[100].Group = 2;
        var drop = new CursorDropState { LockDepth = 1, Type = 77 }; var life = new CursorLifecycleState { AbstractType = 100 }; life.Previews[0] = 100;
        var special = new UIntBox { Value = 9 }; var range = new UIntBox { Value = 51 }; var calls = new List<string>();
        var actions = new RawCursorActions(types, drop, life, () => special.Value, () => range.Value, new()
        {
            Sound = _ => { special.Value = 77; range.Value = 91; },
            RemoveRange = (parent, type) => { calls.Add($"remove:{parent}:{type}"); life.Previews[0] = 101; },
            CreateRange = (parent, form) => { calls.Add($"create:{parent}:{form}"); return 42; },
        });
        actions.Rotate(2);
        Assert.Equal(new[] { "remove:100:91", "create:101:0" }, calls); Assert.Equal(42u, drop.CursorGump); Assert.Equal(1u, drop.LockDepth);
    }

}
