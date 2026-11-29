using Netstorm.Core.Original;

// 신규 Fort 자료도 현재 Session의 실제 Template·Subscriber·SP·Core·난수를 사용한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignNewFort.inc의 신규 자료 부모와 실제 저장 장치 연결이다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Client의 같은 ID에 등록 마감을 실행하며 별도 Subscriber 사본을 만들지 않는다.</summary>
    private void RegisterEditorSubscriber(FortSubscriberLoadHooks registration) =>
        RawFortSubscriberLoad.FinishFortSubscriberRegistration(new()
        {
            GetSubscriber = () => WorldGlobals.MySubscriber, SetSubscriber = value => WorldGlobals.MySubscriber = value,
        }, registration);

    /// <summary>등록 이후의 현재 manager와 반환 당시 stream에 캡처 ID·같은 물리 handle을 저장한다.</summary>
    private void WriteNewEditorSubscriber(uint slot, uint id, ReadOnlySpan<byte> handle, FortSubscriberLoadHooks registration)
    {
        if (!handle.Overlaps(HandleBuffer.AsSpan(), out int offset) || offset != 0 || handle.Length != HandleBuffer.Length)
            throw new ArgumentException("신규 Subscriber의 같은 실제 handle64BYTE 필요", nameof(handle));
        TemplateWriteStream? stream = null;
        RawFortSubscriberWrite.SaveFortSubscriber(slot, id, HandleBuffer, new()
        {
            Manager = EditorTemplateManager,
            Assertion = line => throw new InvalidOperationException("신규 Subscriber 원문 Template 진단:" + line),
            RegisterSubscriber = () => RegisterEditorSubscriber(registration),
            Create = (manager, section) => { stream = Templates.CreateManagerSection(manager, section); return 1; },
            Write = (token, bytes) =>
            {
                if (token != 1 || stream is null) throw new InvalidOperationException("신규 Subscriber 고정 stream 누락");
                Templates.WriteSection(stream.Value, bytes);
            },
        });
    }

    /// <summary>새 자료의 로컬120BYTE를 실제 Territory 부모와 같은 현재 manager/일반 writer에 저장한다.</summary>
    private void WriteNewEditorTerritory(uint slot, ReadOnlySpan<byte> records)
    {
        List<TemplateWriteStream> streams = [];
        // Span 대리자의 로컬 배열은 외부에 공개되지 않으며 일반 writer의 동기 호출 동안만 보관한다.
        byte[] input = records.ToArray();
        RawFortTerritoryRecover.WriteFortTerritoryRecords(slot, input, new()
        {
            Manager = EditorTemplateManager,
            Assertion = line => throw new InvalidOperationException("신규 Territory 원문 Template 진단:" + line),
            Create = (manager, name) =>
            {
                if (manager != EditorTemplateManager(slot)) throw new InvalidOperationException("신규 Territory 현재 manager 불일치");
                Templates.CreateSection(slot, name);
            },
            Current = manager =>
            {
                if (manager != EditorTemplateManager(slot)) throw new InvalidOperationException("신규 Territory 현재 manager 불일치");
                streams.Add(Templates.CurrentWriteStream(slot)); return checked((uint)streams.Count);
            },
            Write = (token, bytes, length) =>
            {
                if (token == 0 || token > streams.Count) throw new ArgumentOutOfRangeException(nameof(token), "신규 Territory 실제 stream 범위");
                Templates.AccessSection(streams[(int)token - 1], (fields, memory) =>
                    RawMemStream.Write(fields, bytes is null ? ReadOnlySpan<byte>.Empty : bytes, length, memory));
            },
        });
    }

    /// <summary>004b3920을 현재 실제 저장소에 실행한다. 파일 부재 외곽의 State bit0/alternate·최종 공개는 호출자가 담당한다.</summary>
    public void CreateEditorFortData(NativeFortSnapshot snapshot, ClientSpGlobals sp, UIntBox coreSeed,
        FortSubscriberLoadHooks registration, Func<string, string> translate, Action<string, string> configure, Action title)
    {
        RequireEditorFileLifetime(); ArgumentNullException.ThrowIfNull(snapshot); ArgumentNullException.ThrowIfNull(sp);
        ArgumentNullException.ThrowIfNull(coreSeed); ArgumentNullException.ThrowIfNull(registration);
        ArgumentNullException.ThrowIfNull(translate); ArgumentNullException.ThrowIfNull(configure); ArgumentNullException.ThrowIfNull(title);
        if (!ReferenceEquals(snapshot.Surface.Storage, _surfaceStorage) || !ReferenceEquals(snapshot.Surface.Gameplay, Gameplay)
            || !ReferenceEquals(snapshot.Templates, Templates) || !ReferenceEquals(sp.Store, Sp) || !ReferenceEquals(sp.Random, Game))
            throw new ArgumentException("신규 Fort의 같은 실제 Surface/Template/SP/난수 owner 필요");
        RawNewFort.CreateNewFortData(new()
        {
            Subscriber = () => WorldGlobals.MySubscriber, SetSubscriber = value => WorldGlobals.MySubscriber = value,
            Handle = () => HandleBuffer, Editor = () => WorldGlobals.Editor,
            PlayerKnown = () => MissionPlayer.PlayerKnown, LocalOwner = () => MissionPlayer.BattleOwner,
            TemplateOwner = () => MissionPlayer.TemplateOwner, SetCoreActive = value => Gameplay.CoreData.Active = value,
            CoreSeed = () => coreSeed.Value, SetCoreSeed = value => coreSeed.Value = value,
        }, new()
        {
            Translate = translate, Configure = configure, Title = title, RegisterSubscriber = () => RegisterEditorSubscriber(registration),
            Sp = owner => BitConverter.UInt32BitsToSingle(Sp.Get(owner)), AddSp = delta => Reward.AddSp(MissionPlayer.BattleOwner, delta),
            CoreData = () => Gameplay.CoreData.Read(MissionPlayer, snapshot.Surface.Storage.OwnerMode.Challenge ? 1u : 0u,
                new() { Assertion = line => throw new InvalidOperationException("신규 Fort 현재 Core 진단:" + line) }).Span,
            CoreWrite = slot => snapshot.CoreData(slot, sp, coreSeed), PrepareRandom = () => sp.Reseed(), NextRandom = Game.Next,
            Subscriber = (slot, id, handle) => WriteNewEditorSubscriber(slot, id, handle, registration),
            Territory = WriteNewEditorTerritory, Money = slot => snapshot.Money(slot, Game),
            State = slot => CurrentPlayerTemplateState(slot).Span, Notify = NotifyPlayerTemplateState,
        });
    }
}
