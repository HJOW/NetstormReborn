using Netstorm.Client.Host;
using Netstorm.Core.Original;
using static Netstorm.Client.Tests.TemplateStorageTestSupport;
using System.Buffers.Binary;

// 원격 이미지의 재진입·빈 섹션·실패 접두를 실제 manager에서 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>수신 이미지 상위 부모의 원문 관측 가능한 수명과 부분 효과를 검증한다.</summary>
public sealed class CampaignTemplateRemoteImageTests
{
    /// <summary>빈 State는 현재 manager의 기존 내용을 보존하고 서명 this는 재진입으로 바뀐 헤더와 구별된다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SignatureOwnerAndCurrentMergeStayDistinct(bool replaceCurrent)
    {
        var storage = new CampaignTemplateStorage();
        FortTemplate first = EmptyFort(), second = EmptyFort(), incoming = EmptyFort();
        SetSection(first, "State", [5, 6, 7]); SetSection(second, "State", [8, 9, 10]);
        SetSection(incoming, "Subscriber", [0x71, 0x72]);
        storage.Install(0, first, "first.fort"); storage.Borrow(2, 0); storage.Install(3, second, "second.fort");
        uint signatureManager = Header(storage, 0), nextManager = Header(storage, 60);
        byte[] image = new RawFortImage(OriginalEdition.Patch1078, incoming, new FortImageHooks { TypeCount = () => 188 }).Save().Bytes().ToArray();
        bool changed = false;
        storage.ReadImage(2, image, () => true, new()
        {
            TypeCount = () => 256,
            TooManyTypes = () => { if (replaceCurrent) storage.Borrow(2, 3); },
            Changed = () =>
            {
                Assert.Equal(new byte[] { 0x71, 0x72 }, storage.Template(2).Section("Subscriber").ToArray()); changed = true;
            },
        });
        Assert.True(changed);
        Assert.Equal(replaceCurrent ? nextManager : signatureManager, Header(storage, 40));
        Assert.Equal(replaceCurrent ? new byte[] { 8, 9, 10 } : new byte[] { 5, 6, 7 }, storage.Template(2).Section("State").ToArray());
        Assert.Equal(0x46u, BinaryPrimitives.ReadUInt32LittleEndian(storage.ManagerBytes(signatureManager)[0x10c..]));
        Assert.NotEqual(0x46u, BinaryPrimitives.ReadUInt32LittleEndian(storage.ManagerBytes(nextManager)[0x10c..]));
        Assert.Equal(new byte[] { 5, 6, 7 }, storage.Template(0).Section("State").ToArray());
        storage.ClearAll();
    }

    /// <summary>잘린 이미지가 첫 섹션을 이미 붙였으면 예외 뒤에도 그 변경을 공개하고 Changed는 실행하지 않는다.</summary>
    [Fact]
    public void TruncatedImagePreservesCompletedPrefix()
    {
        var storage = new CampaignTemplateStorage(); var initial = EmptyFort();
        SetSection(initial, "State", [5, 6, 7]); storage.Install(2, initial, "remote.fort");
        byte[] partial = [(byte)'F', 0, 4, 0, 0x31, 0x32]; bool changed = false;
        Assert.Throws<ArgumentOutOfRangeException>(() => storage.ReadImage(2, partial, () => true, new()
        {
            TypeCount = () => 188, Changed = () => changed = true,
        }));
        Assert.False(changed);
        Assert.Equal(new byte[] { 0x31, 0x32 }, storage.Template(2).Section("Subscriber").ToArray());
        Assert.Equal(new byte[] { 5, 6, 7 }, storage.Template(2).Section("State").ToArray());
        storage.ClearAll();
    }

    /// <summary>서명 거부는 같은 manager 파일 요청과 valid 진단까지 실행하며 진단 예외 뒤 본문·Changed를 실행하지 않는다.</summary>
    [Fact]
    public void InvalidSignatureStopsAtActualDiagnostic()
    {
        var storage = new CampaignTemplateStorage(); storage.Install(2, EmptyFort(), "rejected.fort");
        string? rejected = null; bool changed = false;
        var error = Assert.Throws<InvalidDataException>(() => storage.ReadImage(2, new byte[] { (byte)'X', 0xfe }, () => true, new()
        {
            TypeCount = () => 188, RejectFile = name => rejected = name,
            Assertion = kind => throw new InvalidDataException(kind.ToString()), Changed = () => changed = true,
        }));
        Assert.Equal(nameof(TemplateImageAssertion.InvalidImage), error.Message); Assert.Equal("rejected.fort", rejected); Assert.False(changed);
        Assert.Equal((uint)'X', BinaryPrimitives.ReadUInt32LittleEndian(storage.ManagerBytes(Header(storage, 40))[0x10c..]));
        storage.ClearAll();
    }
}
