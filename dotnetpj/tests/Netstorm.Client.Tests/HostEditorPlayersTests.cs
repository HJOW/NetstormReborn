using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Player/ContainedCreate와 명시 독립 World 준비 입력에서 EditorPlayers 결선을 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>Game 자동 checkpoint와 구별해 실제 Session Player 설치의 생성/이름/부분 실패를 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>독립 World 순서 입력으로 준비 경계를 끝내되 같은 실제 Native Player1을 생성한다.</summary>
    private static void EditorPlayersWorldInput(HostSession session)
    {
        var parent = HostSharedSurfaceStorageTests.EditorLoadParent(session, []);
        session.LoadExistingEditorWorld(parent, () => session.PlayerWorld.Create(1));
    }

    /// <summary>실제 World가 끝나기 전에는 번역/기술 생성과 이름 쓰기를 시작하지 않는다.</summary>
    [Fact]
    public void EditorPlayersRejectsBeforeWorldWithoutCallingTranslation()
    {
        var (session, _, _) = WorldDeletionRootScene(sharedNative: true);
        try
        {
            EditorObjectModes(session); uint free = session.Pool.FreeCount;
            Assert.Contains("World 완료 전", Assert.Throws<InvalidOperationException>(() => session.InstallExistingEditorPlayers(
                _ => throw new IOException("World 전 번역 금지"), null)).Message);
            Assert.Equal(free, session.Pool.FreeCount); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>Human 쓰기 뒤 Player 번역 실패는 앞선 실제 Player 이름을 남기며 handle/owner2 생성은 진행하지 않는다.</summary>
    [Fact]
    public void EditorPlayersKeepsHumanNameOnSelectedPlayerTranslationFailure()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        using var runtime = HostMissionRuntime.Create(session, surface.Storage, surface);
        try
        {
            EditorObjectModes(session); EditorPlayersWorldInput(session); uint free = session.Pool.FreeCount;
            Assert.Throws<IOException>(() => session.InstallExistingEditorPlayers(text => text == "Human Player" ? Encoding.ASCII.GetBytes("Actual Human\0") : throw new IOException("선택된 Player 번역 중단"), null));
            Assert.Equal("Actual Human", Encoding.ASCII.GetString(session.PlayerRecords.AsSpan(0xc0, 12)));
            Assert.Equal(free, session.Pool.FreeCount); Assert.True(session.EditorWorldLoaded); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }

    /// <summary>현재 TYPE 입력에서 한 기술만 허용해 실제 새 Player7개·내용물7개·현재 이름/flags와 마지막 실제 Graph를 검사한다.</summary>
    [Fact]
    public void EditorPlayersCreatesActualTechnologyParentsAndContainedForms()
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true);
        using var runtime = HostMissionRuntime.Create(session, surface.Storage, surface);
        try
        {
            EditorObjectModes(session); EditorPlayersWorldInput(session);
            // 실제 현재 표를 명시 검사 입력으로 바꾸고 사본 TypeCount나 기존 기술 부모 재사용은 제공하지 않는다.
            foreach (OriginalTypeRecord type in types) type.Group = 10;
            types[71].Group = 1; types[71].Theme = 0;
            var strings = new ClientStaticStrings();
            session.InstallExistingEditorPlayers(text => Encoding.ASCII.GetBytes(text + '\0'), strings.FormatInteger);
            Assert.Equal("Player", Encoding.ASCII.GetString(session.HandleBuffer.AsSpan(0, 6)));
            HashSet<uint> parents = [];
            // 각 owner의 현재 기술SID·이름/flags와 실제 내용물 한 개를 원문9×180BYTE에서 확인한다.
            for (int owner = 2; owner <= 8; owner++)
            {
                ReadOnlySpan<byte> record = session.PlayerRecords.AsSpan(owner * 180, 180);
                uint parent = BinaryPrimitives.ReadUInt32LittleEndian(record.Slice(0x9c, 4)); Assert.True(parents.Add(parent));
                Assert.Equal((uint)owner, BinaryPrimitives.ReadUInt32LittleEndian(record.Slice(0x2c, 4)));
                Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(record.Slice(0x50, 4)) & 0x103u);
                string name = Encoding.ASCII.GetString(record.Slice(12, 12)).TrimEnd('\0'); Assert.Equal($"Computer #{owner - 1}", name);
                int form = new RawContainedFinder(session.Pool, session.Gameplay.ProductionFinder).Begin((ushort)parent);
                Assert.NotEqual(0, form); Assert.Equal(71, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(form).Slice(18, 2)));
            }
            Assert.Equal(7, parents.Count); Assert.True(session.EditorWorldLoaded); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
}
