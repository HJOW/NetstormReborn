using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 작업 파일/manager/State/Subscriber와 현재 Config를 함께 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>Editor 파일의 실제 저장소 연결과 등록·부분 실패·반납 경계다.</summary>
public sealed class HostSessionEditorFileTests
{
    /// <summary>검사 입력의 ID와 문자열을 원본 Subscriber 노드 형식으로 구성한다.</summary>
    private static byte[] Subscriber(uint id, string name)
    {
        byte[] text = Encoding.Latin1.GetBytes(name), bytes = new byte[text.Length + 6];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, id); BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(4), checked((short)text.Length)); text.CopyTo(bytes, 6); return bytes;
    }
    /// <summary>실제 reader가 읽을35섹션 파일 입력이다. 생성기는 제품 출력 기대를 계산하지 않는다.</summary>
    private static byte[] FileImage(byte[] subscriber)
    {
        List<byte> bytes = [(byte)'F', 0xfe];
        // Subscriber/State 외의 빈 섹션도 원문 길이WORD를 가진다.
        for (int section = 0; section < FortTemplate.SectionCount; section++)
        {
            byte[] payload = section == 0 ? subscriber : section == 1 ? new byte[28] : [];
            ushort size = checked((ushort)(payload.Length + 2)); bytes.Add((byte)size); bytes.Add((byte)(size >> 8)); bytes.AddRange(payload);
        }
        return [.. bytes];
    }
    /// <summary>독립 Session도 같은 실제 Template 저장소를 소비한다.</summary>
    private static HostSession Session(CampaignTemplateStorage? templates = null) => new(new Kernel(), new GameRandom(55), new CrtRandom(), sharedTemplates: templates);
    /// <summary>원본 노드 형식의 실제 입력을 저장소에 설치한다.</summary>
    private static void InstallSubscriber(HostSession session, uint slot, byte[] bytes)
    {
        session.Templates.Install(slot, new FortTemplate(), "file.fort");
        session.Templates.WriteSection(session.Templates.CreateSection(slot, "Subscriber"), bytes);
    }
    /// <summary>작업 파일을 읽어 State 통지와 같은 ID/handle·Config·두 제목 호출을 실제 외곽 순서로 실행한다.</summary>
    [Fact]
    public void ExistingFileUsesActualWorkspaceManagerStateAndSubscriber()
    {
        using var temp = new EditorTempRoot(); byte[] original = FileImage(Subscriber(731, "Real file")); string protectedFile = temp.Seed("d/Map.fort", original);
        var work = new EditorFiles(temp.Work, [temp.Source]); var config = new ConfigInterface(null); config.Set("fortSpec", "d/{local.1}.fort");
        int selections = 0, titles = 0; var files = new EditorFortFileDevices(work, new GameFileSystem(temp.Source, []), config,
            new() { CurrentName = () => "Map", SelectFileSpec = () => selections++, FileSpecKey = () => "fortSpec" });
        var session = Session(); session.MissionPlayer.TemplateOwner = 1;
        try
        {
            var load = new TemplateFileLoadHooks { WrongName = () => throw new InvalidOperationException("예상 밖 이름 진단"), TooManyTypes = () => throw new InvalidOperationException("예상 밖 TYPE 진단"), RejectFile = _ => throw new InvalidOperationException("예상 밖 파일 거부") };
            var types = new OriginalTypeRecord[188]; session.BuildTemplateSaveDevices(types, work.Writer());
            var hooks = session.BuildExistingEditorFileHooks(files, types, load, new(), (key, value) => config.Set(key, value), () => titles++);
            RawExistingEditorInstallOuter.InstallExistingEditorFile(hooks);
            Assert.Equal(731u, session.WorldGlobals.MySubscriber); Assert.Equal("Real file", Encoding.Latin1.GetString(session.HandleBuffer).Split('\0')[0]);
            Assert.Equal("Real file", config.Configuration.Get("fort.mySubHandle")); Assert.Equal(1, session.CurrentPlayerTemplateState(1).Span[0] & 1);
            Assert.Equal(2, titles); Assert.True(selections >= 2); Assert.False(session.NativeLoaded); Assert.Equal(original, File.ReadAllBytes(protectedFile));
            Assert.NotEqual(original, File.ReadAllBytes(work.ResolvePath("d/map.fort"))); Assert.Equal("State", session.Templates.CurrentSection(1));
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
    /// <summary>登録設定が異なると実際ReadIntだけがIDを変更し、時刻/CRT生成を選択しない。</summary>
    [Fact]
    public void RegistrationUsesActualConfigReadWithoutConsumingCrt()
    {
        var session = Session(); InstallSubscriber(session, 2, Subscriber(uint.MaxValue, "Configured")); var config = new ConfigInterface(null); config.Set("registeredSubId", "4000000000");
        var initialized = new UIntBox(); var crt = new CrtRandom(9);
        try
        {
            var registration = ClientFortSubscriberRegistration.Build(config, initialized, crt, () => throw new InvalidOperationException("선택되지 않은 time"), () => throw new InvalidOperationException("선택되지 않은 clock"), (_, _) => throw new InvalidOperationException("선택되지 않은 log"));
            session.ReadExistingEditorSubscriber(2, registration);
            Assert.Equal(4000000000u, session.WorldGlobals.MySubscriber); Assert.Equal(9u, crt.State()); Assert.Equal(0u, initialized.Value); Assert.Null(config.Configuration.Get("registerdSubId"));
            Assert.Equal("Subscriber", session.Templates.CurrentSection(2)); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
    /// <summary>같은-1 설정이면 실제 생성기/같은 CRT를 소비하고 원문 오탈자 키의 전체 설정식을 적용한다.</summary>
    [Fact]
    public void RegistrationGeneratesWithSharedCrtAndAppliesScriptExpression()
    {
        var session = Session(); InstallSubscriber(session, 1, Subscriber(uint.MaxValue, "Generated")); var config = new ConfigInterface(null); config.Set("registeredSubId", "-1");
        var initialized = new UIntBox(); var crtState = new UIntBox { Value = 9 }; CrtRandom crt = CrtRandom.Borrow(crtState); int times = 0, clocks = 0;
        var registration = ClientFortSubscriberRegistration.Build(config, initialized, crt, () => { times++; return 0; }, () => { clocks++; return 0; }, (_, _) => throw new InvalidOperationException("예상 밖 소진"));
        try
        {
            session.ReadExistingEditorSubscriber(1, registration);
            Assert.Equal(128150324u, session.WorldGlobals.MySubscriber); Assert.Equal(4058565956u, crtState.Value); Assert.Equal(1u, initialized.Value); Assert.Equal((1, 1), (times, clocks));
            Assert.Equal("128150324", config.Configuration.Get("registerdSubId")); Assert.Equal("-1", config.Configuration.Get("registeredSubId"));
            InstallSubscriber(session, 1, Subscriber(uint.MaxValue, "Again")); session.ReadExistingEditorSubscriber(1, registration);
            Assert.Equal(87100601u, session.WorldGlobals.MySubscriber); Assert.Equal(2294671304u, crtState.Value); Assert.Equal((1, 1), (times, clocks));
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
    /// <summary>이름이 실제 handle 폭을 넘으면 ID와 앞선 복사를 보존하고 등록 마감을 실행하지 않는다.</summary>
    [Fact]
    public void OversizedNamePreservesIdAndCopiedPrefix()
    {
        var session = Session(); InstallSubscriber(session, 1, Subscriber(347, new string('X', 68))); Array.Fill(session.HandleBuffer, (byte)0xee);
        try
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => session.ReadExistingEditorSubscriber(1, new()));
            Assert.Equal(347u, session.WorldGlobals.MySubscriber); Assert.All(session.HandleBuffer, value => Assert.Equal((byte)'X', value)); Assert.False(session.NativeLoaded);
        }
        finally { session.ReleasePlayerRecordViews(); }
    }
    /// <summary>반납한 Session은 다음 Subscriber/파일 조립을 현재 manager 조회 전에 거부한다.</summary>
    [Fact]
    public void ReleasedSessionRejectsSubscriberBeforeReadingManager()
    {
        var session = Session(); session.WorldGlobals.MySubscriber = 99; session.ReleasePlayerRecordViews();
        Assert.Throws<InvalidOperationException>(() => session.ReadExistingEditorSubscriber(99, new())); Assert.Equal(99u, session.WorldGlobals.MySubscriber);
    }
}
