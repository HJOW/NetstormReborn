using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Core.Simulation;

// 일반 입력의 SetOwner와 편집 대상의 현재 Player Core 선택을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/ObjectOwnerCommands.cpp의 소유자 명령을 검사한다.</summary>
public sealed class ObjectOwnerCommandsTests
{
    /// <summary>같은 장기 소유자·선택과 실제 호출 기록이다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 10.78 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000, false);

        /// <summary>실제 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>Editor 모드 값이다.</summary>
        public uint Editor;

        /// <summary>미션 모드 값이다.</summary>
        public uint MissionPost;

        /// <summary>현재 선택 SID다.</summary>
        public uint Selected = 7;

        /// <summary>후보 슬롯을 미리 확보한다.</summary>
        public Scene()
        {
            // SID 5~12를 차례로 할당해 시험 객체 자리를 확보한다.
            for (int sid = 5; sid <= 12; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
        }

        /// <summary>같은 풀 슬롯의 TYPE·소유자를 기록한다.</summary>
        public void Put(int sid, int type, byte owner)
        {
            Span<byte> raw = Pool.AllocatedBytes(sid);
            raw[10] = unchecked((byte)type); raw[34] = owner;
        }

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public ObjectOwnerCommands.OwnerHooks Hooks() => new()
        {
            Editor = () => { Calls.Add("editor"); return Editor; },
            MissionPost = () => { Calls.Add("mission"); return MissionPost; },
            Selected = () => { Calls.Add("selected"); return Selected; },
            Owner = (sid, owner) => Calls.Add($"owner:{sid},{owner}"),
            Follow = sid => Calls.Add($"follow:{sid}"),
        };
    }

    /// <summary>SetOwner가 아니면 소비하지 않는다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        var scene = new Scene();
        uint revision = 4;
        Assert.False(ObjectOwnerCommands.DispatchObjectOwner(new InputEvent(0x0200006b, 0, 0), ref revision, scene.Hooks()));
        Assert.Equal(4u, revision);
        Assert.Empty(scene.Calls);
    }

    /// <summary>뗌은 소비만 하고 효과를 내지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutEffect()
    {
        var scene = new Scene();
        uint revision = 4;
        Assert.True(ObjectOwnerCommands.DispatchObjectOwner(new InputEvent(0x020000cc | InputCode.Release, 0, 9), ref revision, scene.Hooks()));
        Assert.Equal(4u, revision);
        Assert.Empty(scene.Calls);
    }

    /// <summary>편집 모드에서는 보관 선택의 소유자를 바꾸고 따라간다.</summary>
    [Fact]
    public void EditorModeAssignsOwnerAndFollows()
    {
        var scene = new Scene { Editor = 1 };
        uint revision = 4;
        Assert.True(ObjectOwnerCommands.DispatchObjectOwner(new InputEvent(0x020000cc, 0, 9), ref revision, scene.Hooks()));
        Assert.Equal(["editor", "selected", "owner:7,9", "editor", "follow:7"], scene.Calls);
        Assert.Equal(5u, revision);
    }

    /// <summary>미션 모드에서는 따라가기 없이 소유자만 바꾼다.</summary>
    [Fact]
    public void MissionModeAssignsOwnerWithoutFollow()
    {
        var scene = new Scene { MissionPost = 2 };
        uint revision = 4;
        Assert.True(ObjectOwnerCommands.DispatchObjectOwner(new InputEvent(0x020000cc, 0, 9), ref revision, scene.Hooks()));
        Assert.Equal(["editor", "mission", "selected", "owner:7,9", "editor"], scene.Calls);
        Assert.Equal(5u, revision);
    }

    /// <summary>선택이 비어 있으면 반납만 하고 소유자를 건드리지 않는다.</summary>
    [Fact]
    public void EmptySelectionOnlyRetires()
    {
        var scene = new Scene { Editor = 1, Selected = 0 };
        uint revision = 4;
        Assert.True(ObjectOwnerCommands.DispatchObjectOwner(new InputEvent(0x020000cc, 0, 9), ref revision, scene.Hooks()));
        Assert.Equal(["editor", "selected"], scene.Calls);
        Assert.Equal(5u, revision);
    }

    /// <summary>편집도 미션도 아니면 반납 없이 소비만 한다.</summary>
    [Fact]
    public void NoModeConsumesWithoutEffect()
    {
        var scene = new Scene();
        uint revision = 4;
        Assert.True(ObjectOwnerCommands.DispatchObjectOwner(new InputEvent(0x020000cc, 0, 9), ref revision, scene.Hooks()));
        Assert.Equal(["editor", "mission"], scene.Calls);
        Assert.Equal(4u, revision);
    }

    /// <summary>소유자가 있으면 Core 선택과 반납 카운터를 진행한다.</summary>
    [Fact]
    public void OwnedSidSelectsCoreAndBumpsRevision()
    {
        var scene = new Scene();
        scene.Put(9, 1, 3);
        var selected = new List<(uint Owner, uint Template)>();
        uint revision = 4;
        ObjectOwnerCommands.FollowEditorObjectOwner(scene.Pool, 9, ref revision, (owner, template) => selected.Add((owner, template)));
        Assert.Equal([(3u, 1u)], selected);
        Assert.Equal(5u, revision);
    }

    /// <summary>0번과 빈 소유자는 조회만 하고 반납하지 않는다.</summary>
    /// <param name="sid">조회할 SID다.</param>
    [Theory]
    [InlineData(0u)]
    [InlineData(11u)]
    public void EmptyOwnerDoesNotSelect(uint sid)
    {
        var scene = new Scene();
        scene.Put(11, 1, 0);
        int calls = 0; uint revision = 4;
        ObjectOwnerCommands.FollowEditorObjectOwner(scene.Pool, sid, ref revision, (_, _) => calls++);
        Assert.Equal(0, calls);
        Assert.Equal(4u, revision);
    }

    /// <summary>물리 밖 SID는 거부한다.</summary>
    [Fact]
    public void OutOfRangeSidThrows()
    {
        var scene = new Scene();
        uint revision = 0;
        Assert.Throws<ArgumentOutOfRangeException>(() => ObjectOwnerCommands.FollowEditorObjectOwner(scene.Pool, 70000, ref revision, (_, _) => { }));
    }

    /// <summary>편집이 아니면 후처리 없이 돌아간다.</summary>
    [Fact]
    public void NonEditorSkipsPostSelection()
    {
        var calls = new List<string>();
        ObjectOwnerCommands.FinishEditorPrimarySelection(true, new ObjectOwnerCommands.EditorPrimarySelectionHooks { Editor = () => 0, Selected = () => { calls.Add("selected"); return 9; } });
        Assert.Empty(calls);
    }

    /// <summary>선택이 비면 장치 조회를 끝낸다.</summary>
    [Fact]
    public void EmptySelectionStopsEarly()
    {
        var calls = new List<string>();
        ObjectOwnerCommands.FinishEditorPrimarySelection(false, new ObjectOwnerCommands.EditorPrimarySelectionHooks { Editor = () => { calls.Add("editor"); return 1; }, Selected = () => { calls.Add("selected"); return 0; } });
        Assert.Equal(["editor", "selected"], calls);
    }

    /// <summary>Ctrl로 다른 소유자를 가져오면 할당·따라가기로 끝낸다.</summary>
    [Fact]
    public void DifferentOwnerAssignsAndFollows()
    {
        var calls = new List<string>();
        ObjectOwnerCommands.FinishEditorPrimarySelection(true, new ObjectOwnerCommands.EditorPrimarySelectionHooks
        {
            Editor = () => 1,
            Selected = () => 9,
            LocalOwner = () => { calls.Add("local"); return 2; },
            ReadOwner = sid => { calls.Add($"read:{sid}"); return 3; },
            Follow = sid => calls.Add($"follow:{sid}"),
            AssignOwner = (sid, owner) => calls.Add($"assign:{sid},{owner}"),
        });
        Assert.Equal(["read:9", "local", "assign:9,2", "follow:9"], calls);
    }

    /// <summary>같은 소유자 다리는 순환 뒤 따라간다.</summary>
    [Fact]
    public void SameOwnerBridgeCyclesThenFollows()
    {
        var calls = new List<string>();
        ObjectOwnerCommands.FinishEditorPrimarySelection(true, new ObjectOwnerCommands.EditorPrimarySelectionHooks
        {
            Editor = () => 1,
            Selected = () => 9,
            LocalOwner = () => 2,
            ReadOwner = _ => 2,
            Flags2 = _ => { calls.Add("flags"); return 4; },
            CycleBridge = sid => calls.Add($"cycle:{sid}"),
            Follow = sid => calls.Add($"follow:{sid}"),
        });
        Assert.Equal(["flags", "cycle:9", "follow:9"], calls);
    }

    /// <summary>Ctrl 없는 후처리는 바로 따라간다.</summary>
    [Fact]
    public void NoControlFollowsImmediately()
    {
        var calls = new List<string>();
        ObjectOwnerCommands.FinishEditorPrimarySelection(false, new ObjectOwnerCommands.EditorPrimarySelectionHooks
        {
            Editor = () => 1,
            Selected = () => 9,
            Follow = sid => calls.Add($"follow:{sid}"),
        });
        Assert.Equal(["follow:9"], calls);
    }
}
