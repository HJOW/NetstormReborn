using System.Buffers.Binary;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 Template/장기 변환표/현재 TYPE/공유 깊이의 결선과 실패 부분 효과를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>기존 자산 장면의 실제 파일 reader 선행으로 TypeNames를 검증한다.</summary>
public sealed partial class HostSessionNewFortTests
{
    /// <summary>제품 writer/해시 함수를 빌리지 않고 원시 count와 저장 DWORD를 입력한다.</summary>
    private static byte[] TypeHashInput(params uint[] hashes)
    {
        byte[] bytes = new byte[1 + hashes.Length * 4]; bytes[0] = checked((byte)hashes.Length);
        // 지정한 원시 hash 필드만 little endian으로 저장한다.
        for (int index = 0; index < hashes.Length; index++) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(1 + index * 4), hashes[index]);
        return bytes;
    }

    /// <summary>최초 일치 저장칸·미일치0·signed char/하위BYTE NUL과 실제 깊이/난수 보존을 함께 확인한다.</summary>
    [Fact]
    public void FortTypeNamesUsesCurrentTypesAndActualClientAllocation()
    {
        using var scene = new Scene(true); var resources = new ClientStateResources();
        var types = scene.Snapshot.Surface.Storage.Types;
        types[71].Name = "\u01ffB\0ignored"; types[types.Count - 1].Name = "\u0100ignored";
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(0x41ff, 0x41ff, 0xdeadbeef, 0));
        uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value, random = scene.Session.Game.State(), crt = scene.Session.Crt.State();
        scene.Session.PrepareFortTypeNames(1, resources.FortTypeConversion);
        uint token = resources.FortTypeConversion.Current(); Assert.NotEqual(0u, token);
        Assert.Equal(71, resources.FortTypeConversion.Bytes(token)[0]); Assert.Equal(0, resources.FortTypeConversion.Bytes(token)[1]);
        Assert.Equal(0, resources.FortTypeConversion.Bytes(token)[2]); Assert.Equal((byte)(types.Count - 1), resources.FortTypeConversion.Bytes(token)[3]);
        Assert.Equal(255, resources.FortTypeConversion.Bytes(token).Length); Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
        Assert.Equal(random, scene.Session.Game.State()); Assert.Equal(crt, scene.Session.Crt.State()); Assert.False(scene.Session.NativeLoaded);
        Assert.Same(resources.FortTypeConversion, resources.FortTypeConversion); Assert.NotSame(resources.FortTypeConversion, new ClientStateResources().FortTypeConversion);
    }

    /// <summary>지역 Template을 명시하면 그 고정this를 읽고 같은 Client 변환표를 사용하며 전역 섹션은 건드리지 않는다.</summary>
    [Fact]
    public void LocalFortTypeNamesKeepsSourceStorageSeparateAndConversionShared()
    {
        using var scene = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion;
        var local = new CampaignTemplateStorage();
        NewFortManagerDevices.CreateNewEditorFortManager(local, scene.Workspace.Files, 2, scene.Workspace.Files.ResolvePath("local.fort"), 0);
        scene.Snapshot.Surface.Storage.Types[73].Name = "AB";
        local.WriteSection(local.CreateSection(2, "TypeNames"), TypeHashInput(0x4241));
        scene.Session.PrepareFortTypeNames(2, conversion, local);
        Assert.Equal(73, conversion.Bytes(conversion.Current())[0]); Assert.Empty(scene.Section("TypeNames"));
        Assert.Equal(TypeHashInput(0x4241), local.Template(2).Section("TypeNames").ToArray());
        Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>빈 선택은 현재pointer만0으로 만들며 이전 할당의 반납을 앞당기지 않는다.</summary>
    [Fact]
    public void EmptyFortTypeNamesDropsCurrentPointerWithoutFreeingAllocation()
    {
        using var scene = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion;
        uint token = conversion.Allocate(255); conversion.Bytes(token).Fill(0x9b); conversion.Current() = token;
        scene.Session.PrepareFortTypeNames(1, conversion);
        Assert.Equal(0u, conversion.Current()); Assert.All(conversion.Bytes(token).ToArray(), value => Assert.Equal(0x9b, value));
        Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>기존pointer 진단은 count BYTE 소비 이후이며 기존 표/새 할당 전 상태를 보존하고 깊이만 복구한다.</summary>
    [Fact]
    public void ExistingFortConversionAssertionKeepsCurrentPointerAndConsumedCount()
    {
        using var scene = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion;
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(1));
        uint token = conversion.Allocate(255); conversion.Bytes(token).Fill(0x8c); conversion.Current() = token;
        uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value;
        var error = Assert.Throws<InvalidOperationException>(() => scene.Session.PrepareFortTypeNames(1, conversion));
        Assert.Contains("608", error.Message); Assert.Equal(token, conversion.Current()); Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
        uint position = 0; scene.Session.Templates.AccessSection(scene.Session.Templates.CurrentWriteStream(1), (fields, _) => position = BinaryPrimitives.ReadUInt32LittleEndian(fields[4..]));
        Assert.Equal(1u, position); Assert.All(conversion.Bytes(token).ToArray(), value => Assert.Equal(0x8c, value));
    }

    /// <summary>선택된 TYPE 이름 조회 실패는 이미 할당/zero한 현재표와 소비한count를 보존하며 깊이만 반납한다.</summary>
    [Fact]
    public void FortTypeNamesTypeFailureKeepsAllocatedCurrentTableAfterCleanup()
    {
        using var scene = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion;
        scene.Session.Templates.WriteSection(scene.Session.Templates.CreateSection(1, "TypeNames"), TypeHashInput(1));
        scene.Snapshot.Surface.Storage.Types[0].Name = null!;
        uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value;
        Assert.Throws<NullReferenceException>(() => scene.Session.PrepareFortTypeNames(1, conversion));
        Assert.NotEqual(0u, conversion.Current()); Assert.Equal(255, conversion.Bytes(conversion.Current()).Length);
        Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value); Assert.False(scene.Session.NativeLoaded);
    }

    /// <summary>잘못된 슬롯과 반납한 Session은 기존 현재표와 깊이를 효과 전에 보존한다.</summary>
    [Fact]
    public void FortTypeNamesRejectsInvalidSlotAndReleasedSessionBeforeEffects()
    {
        using var scene = new Scene(true); var conversion = new ClientStateResources().FortTypeConversion;
        uint token = conversion.Allocate(255); conversion.Current() = token; uint depth = scene.Snapshot.Surface.Storage.LoadingDepthBox.Value;
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Session.PrepareFortTypeNames(9, conversion));
        scene.Session.ReleasePlayerRecordViews(); Assert.Throws<InvalidOperationException>(() => scene.Session.PrepareFortTypeNames(1, conversion));
        Assert.Equal(token, conversion.Current()); Assert.Equal(depth, scene.Snapshot.Surface.Storage.LoadingDepthBox.Value);
    }
}
