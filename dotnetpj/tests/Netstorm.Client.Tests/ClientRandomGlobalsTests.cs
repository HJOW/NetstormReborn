using System.Buffers.Binary;
using System.Text;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 등록 서비스/Session 교체와 Seed/CRT의 실제 공유 상태를 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>Client 수명의 단일 난수와 Subscriber 최초시드 DWORD를 검증한다.</summary>
public sealed class ClientRandomGlobalsTests
{
    /// <summary>같은 실제 노드에 원본 ID DWORD·길이WORD·이름을 검사 입력으로 설치한다.</summary>
    private static void Install(HostSession session, string name)
    {
        byte[] text = Encoding.Latin1.GetBytes(name), bytes = new byte[text.Length + 6];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, uint.MaxValue); BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(4), (short)text.Length);
        text.CopyTo(bytes, 6); session.Templates.Install(1, new FortTemplate(), "random.fort");
        session.Templates.WriteSection(session.Templates.CreateSection(1, "Subscriber"), bytes);
    }

    /// <summary>소유자 조립으로 상태를 바꾸지 않고 외부 DWORD 변경/CRT Next가 양쪽에서 즉시 보인다.</summary>
    [Fact]
    public void AssemblyBorrowsExistingOwnersWithoutInitializingOrReseeding()
    {
        var game = new GameRandom(55); var crt = new UIntBox { Value = 9 }; var mode = new UIntBox { Value = 7 }; var seed = new UIntBox { Value = 0xface1234 };
        var owner = new ClientRandomGlobals(game, crt, mode, seed);
        Assert.Same(game, owner.Game); Assert.Same(crt, owner.CrtState); Assert.Same(mode, owner.GameMode); Assert.Same(seed, owner.FortCoreSeed);
        Assert.Equal(55u, game.State()); Assert.Equal(9u, owner.Crt.State()); Assert.Equal(0u, owner.SubscriberIdInitialized.Value);
        crt.Value = 17; uint expected = unchecked(17u * 214013u + 2531011u);
        Assert.Equal((expected >> 16) & 32767, owner.Crt.Next()); Assert.Equal(expected, crt.Value);
        owner.Crt.SetState(71); Assert.Equal(71u, crt.Value); Assert.Equal(7u, mode.Value); Assert.Equal(0xface1234u, seed.Value);
    }

    /// <summary>서비스와 실제 Session을 다시 만들어도 최초시드1회와 원문 연속 ID·같은 CRT를 보존한다.</summary>
    [Fact]
    public void SuccessiveSessionRegistrationsShareInitializationAndCrt()
    {
        var owner = new ClientRandomGlobals(new(55), new() { Value = 9 }, new(), new());
        var gameplay = new ClientGameplayGlobals(new()); var config = new ConfigInterface(null); config.Set("registeredSubId", "-1");
        int times = 0, clocks = 0;
        // 실제 Config와 같은 원문 시각/clock 선택 횟수를 두 서비스에서 함께 관측한다.
        FortSubscriberLoadHooks Registration() => ClientFortSubscriberRegistration.Build(config, owner.SubscriberIdInitialized, owner.Crt,
            () => { times++; return 0; }, () => { clocks++; return 0; }, (_, _) => throw new IOException("예상 밖 ID 소진"));
        var first = new HostSession(new(), owner.Game, owner.Crt, sharedGameplay: gameplay, sharedCrtBox: owner.CrtState);
        try
        {
            Install(first, "First"); first.ReadExistingEditorSubscriber(1, Registration());
            Assert.Equal(128150324u, first.WorldGlobals.MySubscriber); Assert.Equal(4058565956u, owner.CrtState.Value);
            Assert.Equal((1, 1), (times, clocks)); Assert.Equal(1u, owner.SubscriberIdInitialized.Value);
        }
        finally { first.ReleasePlayerRecordViews(); }
        var second = new HostSession(new(), owner.Game, owner.Crt, sharedGameplay: gameplay, sharedCrtBox: owner.CrtState);
        try
        {
            Assert.Equal(128150324u, second.WorldGlobals.MySubscriber); Install(second, "Second"); second.ReadExistingEditorSubscriber(1, Registration());
            Assert.Same(owner.Crt, second.Crt); Assert.Same(owner.CrtState, second.TerrainCrt);
            Assert.Equal(87100601u, second.WorldGlobals.MySubscriber); Assert.Equal(2294671304u, owner.CrtState.Value);
            Assert.Equal((1, 1), (times, clocks)); Assert.Equal("87100601", config.Configuration.Get("registerdSubId"));
        }
        finally { second.ReleasePlayerRecordViews(); }
    }

    /// <summary>기존 SP Reseed의103회 CRT 소비 뒤 같은 wrapper가 정확히 다음 값을 소비한다.</summary>
    [Fact]
    public void LegacySpSeedAndSubscriberCrtContinueTheSameDword()
    {
        var owner = new ClientRandomGlobals(new(55), new() { Value = 9 }, new() { Value = 7 }, new() { Value = 0xface1234 });
        owner.SubscriberIdInitialized.Value = 1; int times = 0;
        var sp = new ClientSpGlobals(owner.Game, owner.CrtState, owner.GameMode, () => { times++; return 1760000000; });
        sp.Reseed(); uint expected = 1760000000;
        // 원문의100회 폐기와 세 곱 인자의 소비 횟수를 독립 CRT 식으로 계산한다.
        for (int index = 0; index < 103; index++) expected = unchecked(expected * 214013u + 2531011u);
        Assert.Equal(expected, owner.Crt.State()); Assert.Equal(1, times); Assert.Equal(7u, owner.GameMode.Value);
        expected = unchecked(expected * 214013u + 2531011u); Assert.Equal((expected >> 16) & 32767u, owner.Crt.Next());
        Assert.Equal(expected, owner.CrtState.Value); Assert.Equal(1u, owner.SubscriberIdInitialized.Value); Assert.Equal(0xface1234u, owner.FortCoreSeed.Value);
    }
}
