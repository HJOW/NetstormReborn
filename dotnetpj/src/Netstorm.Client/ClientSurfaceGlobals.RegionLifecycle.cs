using System.Runtime.InteropServices;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 현재 Player/목록/적재 깊이를 공유하는 신전 삭제와 실제 지역 장치를 연결한다.
namespace Netstorm.Client;

/// <summary>ClientMain BindRegionLifecycle의 실제 장기 신전 전처리 조립이다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>World 교체 후에도 같은 목록/현재 Player getter를 빌리는 신전 전처리다.</summary>
    private RawVortexPreDestroy? _nativeVortexPre;
    /// <summary>지역 하위 효과를 선택한 동안 실제 현재 Runtime의 수명을 유지한다.</summary>
    private T SelectRegionSession<T>(Func<HostSession, T> action)
    {
        HostSession session = Gameplay.RequireSession(); using IDisposable pin = Gameplay.PinCurrentRuntime(session);
        return action(session);
    }
    /// <summary>현재 장기 Player의 실제 배열을 복사 없이 빌린다. 미초기화/다른 폭은 주소 소비 시 거부한다.</summary>
    private byte[] NativeVortexPlayers()
    {
        var memory = Gameplay.PlayerRecords.Records;
        if (!MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)memory, out ArraySegment<byte> bytes)
            || bytes.Offset != 0 || bytes.Count != 9 * 180 || bytes.Array is null || bytes.Array.Length != bytes.Count)
            throw new InvalidOperationException("장기 신전 전처리의 현재 실제 Player 물리 필요");
        return bytes.Array;
    }
    /// <summary>첫 World 전에 같은 장기 본체·목록을 설치하고 실제 섬/지역/생산만 현재 Session에 분배한다.</summary>
    public void BindNativeRegionLifecycle(Action refreshProduction)
    {
        ArgumentNullException.ThrowIfNull(refreshProduction);
        if (_nativeVortexPre is not null) throw new InvalidOperationException("장기 신전 전처리 중복 연결");
        var pre = new RawVortexPreDestroy(Storage.Pool, NativeVortexPlayers, Storage.SidLists.Temples,
            Storage.SidLists.Residences, Storage.SidLists.Outposts, new() { CurrentLoading = () => Storage.LoadingDepth }, new()
            {
                IslandNumber = (x, y) => SelectRegionSession(session => session.ExistingFortRegionAt(x, y)),
                IslandExists = island => SelectRegionSession(session => session.TerrainBinding!.Islands.Exists(island) != 0),
                IslandTemple = island => SelectRegionSession(session => session.TerrainBinding!.Islands.Temple(island)),
                ClearIslandTemple = island =>
                {
                    SelectRegionSession(session =>
                    {
                        var islands = session.TerrainBinding!.Islands;
                        if (islands.Exists(island) == 0) throw new InvalidOperationException("신전 삭제의 실제 섬 부재 진단");
                        islands.Temple(island, 0); refreshProduction(); return 0;
                    });
                },
                IslandOwner = (island, owner) => { _ = SelectRegionSession(session => { session.TerrainBinding!.Islands.Owner(island, owner); return 0; }); },
                RegionOwnership = (x, y) => { _ = SelectRegionSession(session => { session.RegionOwnership.Update(x, y); return 0; }); },
                DamageablePre = (sid, flags) => Storage.DamageablePre().PreDestroy(sid, flags), RefreshProduction = refreshProduction,
                Assertion = line => Storage.AssertDisplay(line == 0x2ab ? "exists(island)" : "temple(island) == id", @"\Ns\O\Vortex.cpp", line),
            });
        Storage.BindRegionLifecycle(
            (sid, owner) => { _ = SelectRegionSession(session => { session.SetFortObjectOwner(sid, owner); return 0; }); },
            pre.PreDestroy,
            (x, y) => { _ = SelectRegionSession(session => { session.RegionOwnership.Update(x, y); return 0; }); });
        _nativeVortexPre = pre;
    }
}
