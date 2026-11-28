using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using static Netstorm.Client.Tests.TemplateStorageTestSupport;

// 실제 Native 생산 내용물의 동일 Pool/Template와 대여 수명을 저장 어댑터에 연결한다.
namespace Netstorm.Client.Tests;

/// <summary>호스트 내용물 저장이 실제 Client/Runtime을 교체하거나 loaded를 합성하지 않는지 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 Session의 장기 Deck을 같은 저장 뷰로 재계산하고 원래 모듈과 저장 stream이 동일 메모리를 관측한다.</summary>
    [Fact]
    public void FortDeckSnapshotSharesActualNativeProductionDeckAndPlayerPointer()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        session.BuildFlareWorldDevices((_, _, _, _) => throw new InvalidOperationException("저장 중 선택되지 않은 소리"));
        session.BuildProductionWorldDevices(ProductionDevices());
        session.Templates.Install(1, EmptyFort(), "native-deck.fort");
        // 실제 자산의 Factory 부류와 해당 생성자 가상표가 일치하는 부모 입력을 선택한다.
        int type = Enumerable.Range(0, surface.Storage.Types.Count).First(kind =>
            (surface.Storage.Types[kind].Flags1 & 0x04000000) != 0 && (surface.Storage.Types[kind].Flags2 & 0x200) == 0
            && OriginalConstructors.Recipe(OriginalEdition.Patch1078, OriginalConstructors.Address(OriginalEdition.Patch1078, kind))?.Vtable is 0x509148 or 0x509210);
        uint table = OriginalConstructors.Recipe(OriginalEdition.Patch1078, OriginalConstructors.Address(OriginalEdition.Patch1078, type))!.Vtable;
        int parent = MakeWorldDeletionSlot(session, (uint)type, 0, 0, 1, table);
        int content = surface.Storage.FactoryExecutor().CreateContained(2);
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage))
        {
            surface.Storage.ContentForms().Attach(content, parent, 0);
            BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(content)[18..], 71);
            session.Pool.AllocatedBytes(content)[20] = 16;
            surface.Storage.SidLists.Factories.Append(parent); surface.Storage.OwnerMode.Battle = true;
            uint token = session.WorldProductionDeck.Get(1);
            Memory<byte> original = session.WorldProductionDeck.Bytes(token);
            var save = new NativeFortSnapshot(surface, session.Templates, _ => 0);
            Assert.Equal(token, save.Production.Get(1)); Assert.True(SameStorage(original.Span, save.Production.Bytes(token).Span));
            byte[] before = session.Pool.Slot(parent).ToArray(); save.Deck(1);
            Assert.Equal(new byte[] { 1, 71, 1, 1, 255 }, session.Templates.Template(1).Section("Deck").ToArray());
            Assert.Equal(token, session.WorldProductionDeck.Get(1)); Assert.True(SameStorage(original.Span, save.Production.Bytes(token).Span));
            Assert.Equal(71, original.Span[0]); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(original.Span[0x14c..]));
            Assert.Equal(before, session.Pool.Slot(parent).ToArray()); Assert.False(session.NativeLoaded);
            Assert.True(session.Gameplay.Borrowed()); Assert.True(surface.Storage.Borrowed());
            session.ReleasePlayerProcesses();
        }
        Assert.False(session.Gameplay.Borrowed()); Assert.False(surface.Storage.Borrowed());
    }

    /// <summary>실제 생성/부착된 Content를 현재 템플릿에 저장하고 Pool·Runtime·설치 관문을 보존한다.</summary>
    [Fact]
    public void FortContentSaveBorrowsActualNativeProductionPoolAndTemplate()
    {
        var (session, types, surface) = WorldDeletionRootScene(sharedNative: true);
        session.BuildFlareWorldDevices((_, _, _, _) => throw new InvalidOperationException("저장 중 선택되지 않은 소리"));
        session.BuildProductionWorldDevices(ProductionDevices());
        session.Templates.Install(1, EmptyFort(), "native-contents.fort");
        int parent = MakeWorldDeletionSlot(session, 74, 0, 0, 1, 0x509148);
        int form = surface.Storage.FactoryExecutor().CreateContained(2);
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage))
        {
            surface.Storage.ContentForms().Attach(form, parent, 0);
            // 원문 byte 쓰기와 부모 fallback을 독립 입력으로 고정하되 생성/종속 수명은 실제 장치를 쓴다.
            BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(form)[18..], 71);
            session.Pool.AllocatedBytes(form)[20] = 16;
            types[71].Flags1 = 0; types[71].ContentListFlags = 0; types[74].ContainerListFlags = 0;
            byte[] before = session.Pool.Slot(form).ToArray(), parentBefore = session.Pool.Slot(parent).ToArray();
            TemplateWriteStream stream = session.Templates.CreateSection(1, "Technology");
            Assert.False(session.NativeLoaded);
            NativeFortContentSave.Save(surface, session.Templates, (uint)parent, stream);
            Assert.Equal(new byte[] { 1, 71, 16 }, session.Templates.SectionBuffer(stream).ToArray());
            Assert.Equal(before, session.Pool.Slot(form).ToArray()); Assert.Equal(parentBefore, session.Pool.Slot(parent).ToArray());
            Assert.False(session.NativeLoaded); Assert.True(session.Gameplay.Borrowed()); Assert.True(surface.Storage.Borrowed());
            Assert.False(session.Gameplay.RuntimeCallActive(session));
            session.ReleasePlayerProcesses();
        }
        Assert.False(session.Gameplay.Borrowed()); Assert.False(surface.Storage.Borrowed());
    }
}
