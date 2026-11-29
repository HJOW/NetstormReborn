using Netstorm.Core.Original;
using Netstorm.Tests;

// 객체 적재가 같은 Template 직렬화 상태를 빌려 원문 위치에서 읽고 쓰는지 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>실제 객체/전체 적재 경계에서 장기 다섯 DWORD의 현재값과 부분 실패를 확인한다.</summary>
public sealed partial class FortObjectLoadTests
{
    /// <summary>상태 대여는 준비된 다섯 값을 초기화하지 않으며 독립 입력의 기존 기본값도 보존한다.</summary>
    [Fact]
    public void SerializationBorrowPreservesPreparedStateAndIndependentDefaults()
    {
        var globals = new FortSerializationGlobals { Version = 17, LoadingDepth = 19, Scope = 23, OwnerSavedMask = 29, BattleSavedMask = 31 };
        var state = new FortObjectLoadState(globals);
        Assert.Equal((17u, 19u, 23u, 29u, 31u), (state.Version, state.LoadingDepth, state.Scope, state.OwnerSavedMask, state.BattleSavedMask));
        var next = new FortObjectLoadState(globals); next.BattleSavedMask = 37;
        Assert.Equal(37u, state.BattleSavedMask); Assert.Equal(37u, globals.BattleSavedMask);
        var independent = new FortObjectLoadState();
        Assert.Equal((0u, 0u, 0u, 0x5d77cf00u, 0x40480002u), (independent.Version, independent.LoadingDepth, independent.Scope, independent.OwnerSavedMask, independent.BattleSavedMask));
        independent.Version = 41; Assert.Equal(17u, globals.Version);
        Assert.Throws<ArgumentNullException>(() => new FortObjectLoadState(null!));
    }

    /// <summary>전체 적재의 Terr/Chaff 쓰기와 깊이 반납은 후처리에서 변경된 현재 장기 값을 사용한다.</summary>
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ParentLoadSharesScopeVersionAndCurrentDepthOnSuccessOrFailure(bool fail)
    {
        var scene = new FortLoadScene(OriginalEdition.Patch1078, Inputs(X86Fixture.Read("fortobjectload")[0][2]));
        var globals = new FortSerializationGlobals { Version = 17, Scope = 23, LoadingDepth = 19 };
        scene.State = new FortObjectLoadState(globals) { ChaffMode = true, ChunksX = 0, ChunksY = 0 };
        var fort = new FortTemplate();
        fort.Territories[0] = new() { Present = true, Version = 2 };
        fort.Chaff = new() { Present = true, Version = 3 };
        var hooks = scene.Hooks(); List<uint> depths = [];
        hooks.LoadingDepthChanged = depth => { Assert.Equal(globals.LoadingDepth, depth); depths.Add(depth); };
        hooks.FinishOwner = owner =>
        {
            Assert.Equal(1u, owner); Assert.Equal(20u, globals.LoadingDepth);
            Assert.Equal(2u, globals.Scope); Assert.Equal(3u, globals.Version);
            globals.LoadingDepth = 29;
            if (fail) throw new IOException("후처리 실제 실패");
        };
        var loader = new RawFortObjectLoad(scene.Pool, scene.Hash, scene.Types, scene.Frames, scene.Random, scene.State, hooks);
        Assert.Equal((17u, 23u, 19u), (globals.Version, globals.Scope, globals.LoadingDepth));
        if (fail) Assert.Equal("후처리 실제 실패", Assert.Throws<IOException>(() => loader.Load(fort, 1, 0, 1)).Message);
        else loader.Load(fort, 1, 0, 1);
        Assert.Equal(new uint[] { 20, 28 }, depths);
        Assert.Equal((3u, 2u, 28u), (globals.Version, globals.Scope, globals.LoadingDepth));
        Assert.Equal(0, scene.Born);
    }

    /// <summary>Create 뒤 바뀐 실제 버전/소유자 마스크를 같은 객체에서 읽고 다음 객체도 현재 외부 값을 사용한다.</summary>
    [Fact]
    public void ObjectReadsCurrentSharedVersionAndMaskAfterCreate()
    {
        var values = Inputs(X86Fixture.Read("fortobjectload")[0][2]);
        values[(int)Field.Stored] = 100; values[(int)Field.FortTypeInput] = 100;
        values[(int)Field.Flags1] = 0; values[(int)Field.Flags2] = 0x40; values[(int)Field.OwnerInput] = 7;
        var scene = new FortLoadScene(OriginalEdition.Patch1078, values);
        var globals = new FortSerializationGlobals { OwnerSavedMask = 0 };
        scene.State = new FortObjectLoadState(globals) { Mission = true, OwnerClearedMask = 0 };
        var hooks = scene.Hooks(); var create = hooks.Create!; int calls = 0;
        hooks.Create = (type, flags) =>
        {
            int sid = create(type, flags);
            if (calls++ == 0) { globals.Version = 2; globals.OwnerSavedMask = 0x40; }
            return sid;
        };
        var loader = new RawFortObjectLoad(scene.Pool, scene.Hash, scene.Types, scene.Frames, scene.Random, scene.State, hooks);
        int first = loader.Object(Record(values), 16, 32, 3);
        Assert.Equal(7, scene.Pool.Slot(first)[34]);
        globals.OwnerSavedMask = 0;
        int second = loader.Object(Record(values), 16, 32, 3);
        Assert.Equal(3, scene.Pool.Slot(second)[34]); Assert.Equal(2u, globals.Version);
    }
}
