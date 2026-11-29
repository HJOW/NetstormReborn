using Netstorm.Core.Original;

// 실제 현재 모드 조회가 지역 fallback 필드와 다를 때 Money의 원문 순서를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>공유 모드와 진단/표시 callback 뒤 재조회 경계를 확인한다.</summary>
public sealed class FortMoneySharedModeTests
{
    /// <summary>현재 battle·editor 모드를 사용하고 로컬 표시 callback이 바꾼 editor를 다음 owner가 재조회한다.</summary>
    [Fact]
    public void CurrentBattleAndEditorOverrideFallbackAndRereadAfterRefresh()
    {
        var editor = new UIntBox(); var random = new GameRandom(17); var store = new RawSpStore(random, () => 42u); store.Initialize();
        var reward = new SquidRewardState { SharedHalfHealth = () => true, SharedFixedSpA = () => false, SharedFixedSpB = editor };
        var players = new RawPostPopState { LocalOwner = 1 }; var state = new FortMoneyState { ClientActive = true, Difficulty = 1 };
        byte[] records = new byte[9 * 180];
        // 원문 Player flags 입력으로 owner1/2만 시작SP 지정에 참여한다.
        for (int owner = 3; owner < 9; owner++) records[owner * 180 + 0x50] = 0x20;
        uint depth = 7; int refreshes = 0;
        var money = new RawFortMoneyLoad(OriginalEdition.Patch1078, reward, players, records, () => depth, value => depth = value, state, store, new()
        {
            Assertion = _ => throw new InvalidOperationException("정상 공유 Money의 미선택 진단"), LoadingDepthChanged = _ => { },
            RefreshSp = () => { refreshes++; Assert.Equal(8u, depth); editor.Value = 1; },
        });
        money.Load(new() { End = 4 });
        Assert.Equal(6500f, BitConverter.UInt32BitsToSingle(store.Get(1))); Assert.Equal(194162f, BitConverter.UInt32BitsToSingle(store.Get(2)));
        Assert.Equal(1, refreshes); Assert.Equal(99u, state.SpCheckCount); Assert.Equal(7u, depth); Assert.Equal(1u, editor.Value);
    }

    /// <summary>실제 선택이 바꾼 fort를 본문에서 재조회하고 지역 battle=true보다 공유 false를 우선한다.</summary>
    [Fact]
    public void CurrentFortIsReadAfterSelectionAndSharedBattleFalseSkipsStartingSp()
    {
        bool fort = false; var store = new RawSpStore(new(17), () => 42u); store.Initialize();
        var reward = new SquidRewardState { HalfHealthMode = true, SharedHalfHealth = () => false, SharedFixedSpA = () => fort };
        var state = new FortMoneyState { SpCheckCount = 17, Difficulty = 255 }; uint depth = 3;
        var money = new RawFortMoneyLoad(OriginalEdition.Patch1078, reward, new() { LocalOwner = 1 }, new byte[9 * 180],
            () => depth, value => depth = value, state, store, new()
            {
                Assertion = _ => throw new InvalidOperationException("공유 false의 미선택 진단"), LoadingDepthChanged = _ => { },
                RefreshSp = () => throw new InvalidOperationException("fort 직접 지정은 표시를 호출하지 않는다"),
            });
        money.LoadSelected(() => { Assert.Equal(4u, depth); fort = true; return new() { End = 4 }; });
        Assert.Equal(194162f, BitConverter.UInt32BitsToSingle(store.Get(1))); Assert.Equal(17u, state.SpCheckCount); Assert.Equal(3u, depth);
    }

    /// <summary>독립 cursor의0쓰기도 실제 선택 위치에서 수행한다. Template 진단 전에는 pos를 보존하고 깊이 통지 뒤에는0부터 읽는다.</summary>
    [Fact]
    public void CursorResetOccursAfterDepthAndTemplateDiagnostic()
    {
        var stream = new FortMoneyCursor { Position = 9, End = 4 }; var state = new FortMoneyState { TemplatePresent = false };
        bool mutate = false; uint depth = 3; var store = new RawSpStore(new(17), () => 42u); store.Initialize();
        var money = new RawFortMoneyLoad(OriginalEdition.Patch1078, new(), new(), new byte[9 * 180], () => depth, value => depth = value, state, store, new()
        {
            Assertion = reason => throw new InvalidOperationException(reason.ToString()),
            LoadingDepthChanged = value => { if (mutate && value == 4) stream.Position = 12; },
            RefreshSp = () => throw new InvalidOperationException("미선택 SP UI"),
        });
        Assert.Contains("MissingTemplate", Assert.Throws<InvalidOperationException>(() => money.Load(stream)).Message);
        Assert.Equal(9u, stream.Position); Assert.Equal(3u, depth);
        state.TemplatePresent = true; mutate = true; money.Load(stream);
        Assert.Equal(4u, stream.Position); Assert.Equal(3u, depth);
    }
}
