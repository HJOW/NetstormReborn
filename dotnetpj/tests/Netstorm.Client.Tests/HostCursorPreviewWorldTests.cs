using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 세션 공장과 같은 커서 목록을 사용해 미리보기 연결을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>생성·재사용과 반납 뒤 거부를 실제 세션 경계에서 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>생성한 객체는 같은 풀에 남고 두 번째 호출은 같은 SID를 재사용한다.</summary>
    [Fact]
    public void CursorPreviewUsesSessionFactoryAndReusesCurrentSid()
    {
        var (session, types) = Scene();
        session.BuildIslandPostPopDevices(types, session.WorldFrames);
        session.BuildPlayerWorldHooks();
        var placement = new CursorPlacementHooks
        {
            Describe = (ref string text, float x, float y, uint type, uint owner) => { text = ""; return 1; },
            Walk = (query, visit) => { _ = visit(new CursorCanonCell(0, query.X, query.Y)); },
            Image = (_, _) => new CursorCostImage(1, 16, 11, 0, 0), GumpAt = (_, _) => 0,
            MayPlace = _ => 1, Project = (x, y) => new ScreenPoint((int)x, (int)y), Invalidate = (_, _) => { },
        };
        session.BuildCursorDevices(types, placement: placement);
        var lifeHooks = (CursorLifecycleHooks)typeof(RawCursorLifecycle).GetField("_hooks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session.CursorLifecycle)!;
        var drop = session.Gameplay.Cursor; var life = session.Gameplay.CursorGlobals.Lifecycle;
        drop.Type = life.AbstractType = 70; drop.Argument = 7; drop.LocalPlayer = 1; drop.X = 3; drop.Y = 4;
        lifeHooks.CreatePreviews!();
        Assert.Equal(1, life.PreviewCount); int sid = RawCursorLifecycle.PreviewSid(life.Previews[0]);
        ReadOnlySpan<byte> raw = session.Pool.AllocatedBytes(sid);
        Assert.Equal(70, raw[10]); Assert.Equal(7, BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]));
        Assert.Equal(1, raw[34]); Assert.Equal(8, raw[40] & 8);
        Assert.Equal(3f, BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw[14..])));
        drop.X = 8; lifeHooks.CreatePreviews!();
        Assert.Equal(1, life.PreviewCount); Assert.Equal((uint)sid, life.Previews[0]);
        Assert.Equal(8f, BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.AllocatedBytes(sid)[14..])));
        session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => lifeHooks.CreatePreviews!());
        session.ReleasePlayerRecordViews();
    }
}
