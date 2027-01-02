using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;

// 같은 실제 Session의 현재 Template/handle/Subscriber와 파일 장치를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>기존 Editor 파일의 실제 읽기/State/Subscriber/설정/제목 결선이다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 고정 Template의 실제 첫 manager DWORD를 읽는다.</summary>
    private uint EditorTemplateManager(uint slot)
    {
        if (slot >= 9) throw new ArgumentOutOfRangeException(nameof(slot), "Editor 파일의 실제9슬롯 범위");
        return BinaryPrimitives.ReadUInt32LittleEndian(Templates.Headers.Span.Slice((int)slot * 20, 4));
    }
    /// <summary>반납/최종 공개 뒤에 설치 전 파일 본문을 재사용하지 않는다.</summary>
    private void RequireEditorFileLifetime()
    {
        if (_playerRecordsReleased || _nativeLoaded) throw new InvalidOperationException("반납/공개된 Session의 Editor 설치 전 파일 소비");
    }
    /// <summary>고정 슬롯의 실제 Subscriber 노드를 선택해 ID/handle과 등록을 같은 원문 부모로 읽는다. 설정 이름/제목은 외곽이 호출한다.</summary>
    public void ReadExistingEditorSubscriber(uint slot, FortSubscriberLoadHooks registration)
    {
        RequireEditorFileLifetime(); ArgumentNullException.ThrowIfNull(registration);
        List<TemplateWriteStream> streams = [];
        var hooks = new FortSubscriberLoadHooks
        {
            Assertion = registration.Assertion, ReadRegistered = registration.ReadRegistered, Generate = registration.Generate, Configure = registration.Configure,
            Manager = selected => EditorTemplateManager(unchecked((uint)selected)),
            Select = (manager, section, writable) =>
            {
                if (manager != EditorTemplateManager(slot)) throw new InvalidOperationException("Subscriber 현재 manager 불일치");
                streams.Add(Templates.SelectSection(slot, section, writable)); return checked((uint)streams.Count);
            },
            Access = (token, operation) =>
            {
                if (token == 0 || token > streams.Count) throw new ArgumentOutOfRangeException(nameof(token), "Subscriber 선택 반환 stream 범위");
                Templates.AccessSection(streams[(int)token - 1], (fields, memory) => operation(fields, memory));
            },
        };
        RawFortSubscriberLoad.LoadFortSubscriber(unchecked((int)slot), HandleBuffer,
            new() { GetSubscriber = () => WorldGlobals.MySubscriber, SetSubscriber = value => WorldGlobals.MySubscriber = value }, hooks);
    }

    /// <summary>같은 실제 파일·현재 TYPE·현재 owner/State/Subscriber로 설치 외곽을 조립한다. 신규/손상 파일 분기는 호출자가 전체 부모로 인계한다.</summary>
    public ExistingEditorFileHooks BuildExistingEditorFileHooks(EditorFortFileDevices files, IReadOnlyList<OriginalTypeRecord> types,
        TemplateFileLoadHooks load, FortSubscriberLoadHooks registration, Action<string, string> setConfig, Action title,
        Action<ExistingEditorInstallOutside>? outside = null)
    {
        RequireEditorFileLifetime(); ArgumentNullException.ThrowIfNull(files); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(load); ArgumentNullException.ThrowIfNull(registration);
        ArgumentNullException.ThrowIfNull(setConfig); ArgumentNullException.ThrowIfNull(title);
        return new()
        {
            Path = () => { RequireEditorFileLifetime(); return files.PrepareCurrent(); }, Exists = files.Exists,
            Owner = () => MissionPlayer.TemplateOwner,
            Load = (slot, path) =>
            {
                RequireEditorFileLifetime();
                Templates.LoadFile(slot, new FortTemplate(), path, files.BindLoad(load with
                { TypeCount = () => types.Count, CurrentSlot = () => MissionPlayer.TemplateOwner, RefreshTitle = title }));
            },
            Valid = slot => EditorFortFileDevices.ExistingEditorTemplateValid(Templates, slot), Manager = EditorTemplateManager,
            Assertion = line => throw new InvalidOperationException("Editor 파일 실제 Template 진단:" + line),
            State = slot => CurrentPlayerTemplateState(slot).Span, Notify = NotifyPlayerTemplateState,
            Subscriber = slot => ReadExistingEditorSubscriber(slot, registration),
            Handle = () =>
            {
                int end = Array.IndexOf(HandleBuffer, (byte)0);
                if (end < 0) throw new ArgumentOutOfRangeException(nameof(HandleBuffer), "Editor 현재 handle NUL 누락");
                return Encoding.Latin1.GetString(HandleBuffer, 0, end);
            },
            SetConfig = setConfig, Title = title, Outside = outside,
        };
    }
}
