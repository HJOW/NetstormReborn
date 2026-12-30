using Netstorm.Client.Gump;

// 진행 안내의 원본 본문과 같은 HTML serial·갱신 깊이를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>MissionLoadingMessage.cpp의 선택된 현재 창과 실패 접두를 검사한다.</summary>
public sealed class ClientMissionLoadingTests
{
    /// <summary>기본 버튼이 필요한 본문에서만 현재 Cancel을 읽는다.</summary>
    [Fact]
    public void BuildsConditionalCancelAndKeepsByteBoundaries()
    {
        // 취소 문구 요청 횟수를 세고 NUL이 섞인 문자열을 돌려준다.
        int calls = 0; string Cancel() { calls++; return "Cancel\0ignored"; }
        Assert.Equal("Loading\n$ButtonInstant=Cancel,LeaveBattle,3", ClientMissionLoading.BuildBody("Loading", Cancel));
        Assert.Equal(1, calls); Assert.Equal("~.Loading\n", ClientMissionLoading.BuildBody("~.Loading", null));
        Assert.Equal("$Button=x\n", ClientMissionLoading.BuildBody("$Button=x", null));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientMissionLoading.BuildBody(new string('a', 1024), null));
        Assert.Throws<InvalidOperationException>(() => ClientMissionLoading.BuildBody("message", null));
    }

    /// <summary>기존 창은 메타·본문 뒤 변경된 현재 깊이를 다시 읽고 현재 serial을 보관한다.</summary>
    [Fact]
    public void ExistingWindowRechecksDepthAndCurrentSerial()
    {
        var state = new HtmlWindowGumpState { TransientSerial = 10 }; var node = new HtmlWindowGumpNode { UpdateDepth = 5, Serial = 11 };
        var calls = new List<string>();
        var hooks = new ClientMissionLoadingHooks
        {
            FindSerial = serial => { Assert.Equal(10u, serial); calls.Add("find"); return 7; }, Node = id => { Assert.Equal(7u, id); return node; },
            Metadata = (id, source) => { Assert.Equal(6u, node.UpdateDepth); calls.Add("metadata"); node.UpdateDepth = 12; return "new\0ignored"; },
            Body = (id, source) => { Assert.Equal("new", source); calls.Add("body"); node.Serial = 99; },
        };
        Assert.Equal(99u, ClientMissionLoading.Show(state, "~.old", hooks));
        Assert.Equal(["find", "metadata", "body"], calls); Assert.Equal(11u, node.UpdateDepth); Assert.Equal(99u, state.TransientSerial);
    }

    /// <summary>새 창 반환 serial과 콜백이 변경한 현재 생성 serial을 구분한다.</summary>
    [Fact]
    public void NewWindowReturnsCreatedSerialButUpdatesCurrentCreatedNode()
    {
        var state = new HtmlWindowGumpState(); var node = new HtmlWindowGumpNode(); var calls = new List<string>();
        var hooks = new ClientMissionLoadingHooks
        {
            FindSerial = serial => { calls.Add("find" + serial); return serial == 77 ? 9u : 0u; }, Node = _ => node,
            Create = (source, flags, width, height) => { Assert.Equal("~.x\n", source); Assert.Equal(0u, flags); Assert.Equal(400, width); Assert.Equal(30, height); state.CreatedSerial = 77; calls.Add("create"); return 88; },
            Metadata = (_, source) => { calls.Add("metadata"); return source; }, Body = (_, _) => calls.Add("body"),
        };
        Assert.Equal(88u, ClientMissionLoading.Show(state, "~.x", hooks));
        Assert.Equal(["find0", "create", "find77", "metadata", "body"], calls); Assert.Equal(88u, state.TransientSerial); Assert.Equal(0u, node.UpdateDepth);
    }

    /// <summary>메타 처리 실패 시 증가한 실제 깊이와 기존 serial을 원문처럼 남긴다.</summary>
    [Fact]
    public void FailedMetadataKeepsReachedDepthAndSerial()
    {
        var state = new HtmlWindowGumpState { TransientSerial = 10 }; var node = new HtmlWindowGumpNode { UpdateDepth = 5 };
        var hooks = new ClientMissionLoadingHooks { FindSerial = _ => 7, Node = _ => node, Metadata = (_, _) => throw new InvalidOperationException("metadata") };
        Assert.Throws<InvalidOperationException>(() => ClientMissionLoading.Show(state, "~.x", hooks));
        Assert.Equal(6u, node.UpdateDepth); Assert.Equal(10u, state.TransientSerial);
    }
}
