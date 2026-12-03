using System.Buffers.Binary;
using Netstorm.Core.Original;

// 원본 State19의 상태 선택·현재 전역·실패 접두를 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/NativeMetaState.cpp의 메타 진입 순서를 검사한다.</summary>
public sealed class ClientNativeMetaStateTests
{
    /// <summary>같은 상태 블록과 호출 순서를 기록하는 실제 장치 묶음이다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 현재 상태와 선택된 전역이다.</summary>
        public readonly ClientNativeMetaStateGlobals Globals;
        /// <summary>실제 효과의 원문 도달 순서다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>서로 다른 실제 상태 블록과 현재 전역을 준비한다.</summary>
        public Scene()
        {
            var state = new LocalMissionStateStorage { Current = new byte[144], Immediate = new byte[144] };
            BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span, 19);
            state.Immediate.Span.Fill(0xaa);
            Globals = new()
            {
                State = state, Background = new byte[] { 7, 9 }, CdPresent = new(), OwnerMode = new(),
                Authority = new(), Pending = new() { Value = 77 }, Player = new() { TemplateOwner = 3, PlayerKnown = 4 },
                HudCommand = new() { Value = 0x1234 }, Ambient = new(), Challenge = new(),
            };
        }

        /// <summary>실제 호출값과 현재 값을 기록하는 선택 장치다.</summary>
        public ClientNativeMetaStateHooks Hooks() => new()
        {
            FortPalette = () => { Calls.Add("palette"); return "fort.pal"; },
            ApplyPalette = value => Calls.Add("apply:" + value), Cleanup = value => Calls.Add("cleanup:" + value),
            CheckCd = () => { Calls.Add("cd"); return 2; },
            InitializeRenderer = () => { Assert.Equal(77u, Globals.Pending.Value); Calls.Add("renderer"); },
            Assertion = value => Calls.Add("assert:" + value), Request = value => Calls.Add("request:" + value),
            SelectCore = (owner, template) => Calls.Add($"select:{owner}:{template}"),
            CurrentFortPath = () => { Calls.Add("path"); return "fort.fort"; },
            LoadFort = (owner, path) => { Calls.Add($"fort:{owner}:{path}"); Globals.Player.TemplateOwner = 6; },
            LoadCore = (owner, minimum) => Calls.Add($"core:{owner}:{minimum}"),
            Hud = (command, mode, a, b) => { Assert.Equal(4u, Globals.Player.PlayerKnown); Calls.Add($"hud:{command}:{mode}:{a}:{b}"); },
            WallSeconds = () => { Calls.Add("clock"); return 12; }, LoadNewsTime = () => Calls.Add("news"),
            BattleChannel = value => Calls.Add("channel:" + value), InputVisible = value => Calls.Add("visible:" + value),
        };
    }

    /// <summary>세 다음 상태 분기와 실제 전역·호출 순서를 함께 확인한다.</summary>
    [Theory]
    [InlineData(1u, 0u, 25u)]
    [InlineData(0u, uint.MaxValue, 34u)]
    [InlineData(0u, 7u, 21u)]
    public void InstallsInOriginalOrder(uint source, uint selection, uint next)
    {
        var scene = new Scene(); var state = scene.Globals.State;
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x40..], source);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Current.Span[0x44..], selection);
        Assert.Equal(LocalMissionParentResult.Commit, ClientNativeMetaState.Install(scene.Globals, scene.Hooks()));
        Assert.Equal(new[] { "palette", "apply:fort.pal", "cleanup:0", "cd", "renderer", $"request:{next}",
            "select:1:1", "path", "fort:3:fort.fort", "core:6:0", "hud:4660:4:0:1", "clock", "news", "channel:0", "visible:1" }, scene.Calls);
        Assert.Equal(new byte[] { 0, 9 }, scene.Globals.Background.ToArray()); Assert.Equal(2u, scene.Globals.CdPresent.Value);
        Assert.True(scene.Globals.OwnerMode.Challenge); Assert.False(scene.Globals.Authority.Server); Assert.False(scene.Globals.Authority.Boss);
        Assert.Equal(0u, scene.Globals.Pending.Value); Assert.Equal(0u, scene.Globals.Player.PlayerKnown);
        Assert.NotEqual(0u, scene.Globals.Challenge.Current); Assert.Equal(22d, scene.Globals.Ambient.Deadline);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(state.Immediate.Span[0x40..])); Assert.Equal(0xaa, state.Immediate.Span[0x44]);
    }

    /// <summary>재사용 CS의 미초기화 진단이 복귀하면 같은 할당을 초기화한 뒤 계속한다.</summary>
    [Fact]
    public void ReusesChallengeAfterReturningDiagnostic()
    {
        var scene = new Scene(); Assert.True(scene.Globals.Challenge.Prepare()); uint original = scene.Globals.Challenge.Current;
        scene.Globals.Challenge.Geometry.Initialized = 0;
        Assert.Equal(LocalMissionParentResult.Commit, ClientNativeMetaState.Install(scene.Globals, scene.Hooks()));
        Assert.Equal(original, scene.Globals.Challenge.Current); Assert.Contains("assert:1322", scene.Calls);
    }

    /// <summary>팔레트 적용이 실패해도 앞서 지운 배경만 남기고 후속 정리는 실행하지 않는다.</summary>
    [Fact]
    public void FailureKeepsOnlyReachedPrefix()
    {
        var scene = new Scene(); var hooks = new ClientNativeMetaStateHooks
        {
            FortPalette = () => "fort.pal", ApplyPalette = _ => throw new InvalidOperationException("팔레트 실패"),
        };
        Assert.Throws<InvalidOperationException>(() => ClientNativeMetaState.Install(scene.Globals, hooks));
        Assert.Equal(new byte[] { 0, 9 }, scene.Globals.Background.ToArray()); Assert.False(scene.Globals.OwnerMode.Challenge);
        Assert.True(scene.Globals.Authority.Server); Assert.Equal(77u, scene.Globals.Pending.Value); Assert.Equal(0u, scene.Globals.Challenge.Current);
    }
}
