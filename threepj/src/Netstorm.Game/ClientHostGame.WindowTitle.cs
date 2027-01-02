using System.Buffers.Binary;

// 같은 실제 Fort/Template/대본과 MonoGame OS 창의 제목을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>UberGump.cpp::RefreshWindowTitle의 실제 장기 저장소 대여다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 모드·Fort 이름과 필요한 Template 헤더만 읽고 같은 실제 미션 title을 선택한다.</summary>
    public void RefreshNativeWindowTitle()
    {
        var startup = _startup ?? throw new InvalidOperationException("실제 창 제목의 시작 설정 없음");
        string fort = _stateResources.FortNames.Current(); bool editor = _gameplay.World.Editor != 0, mission = _gameplay.World.MissionPost;
        var guide = CurrentMissionGuide; var script = _nativeGuideOwner?.Mission ?? CurrentMissionScript;
        if (script is not null && mission && guide?.Guided != true) fort = script.FortName();
        bool present = false, readOnly = false;
        if (!editor && !mission && fort.Length != 0)
        {
            uint owner = _gameplay.Player.TemplateOwner; var headers = _stateResources.Templates.Headers;
            if (owner >= 9 || (ulong)headers.Length < ((ulong)owner + 1) * 20) throw new ArgumentOutOfRangeException(nameof(owner), "일반 Fort 제목의 현재 Template 헤더 범위");
            ReadOnlySpan<byte> header = headers.Span.Slice((int)owner * 20, 20); present = BinaryPrimitives.ReadUInt32LittleEndian(header) != 0; readOnly = BinaryPrimitives.ReadUInt32LittleEndian(header[8..]) != 0;
        }
        WindowTitle.Refresh(new() { FortName = fort, Editor = editor, Mission = mission, TemplatePresent = present, TemplateReadOnly = readOnly, Demo = (guide?.Gate.Demo ?? 0) != 0, TestBattle = (guide?.Mode ?? 0) != 0 },
            new() { PathSpec = (key, argument) => startup.Configuration.PathSpec(key, argument), MissionTitle = () => script?.Get("title") ?? "", SetTitle = title => Window.Title = title });
    }
}
