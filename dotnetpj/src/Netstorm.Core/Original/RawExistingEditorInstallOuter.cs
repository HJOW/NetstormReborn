using System.Buffers.Binary;

// 기존 Fort 선택·파일 재선택·부분 checkpoint의 원문 부모를 담는다.
namespace Netstorm.Core.Original;

/// <summary>이 부모가 임의 성공으로 대체하지 않는 원문 다른 분기다.</summary>
public enum ExistingEditorInstallOutside
{
    /// <summary>빈 이름/점 시작 이름의 실제 기본 이름 선택이다.</summary>
    DefaultName,
    /// <summary>실제 파일이 없는 새 Fort 생성이다.</summary>
    NewFort,
    /// <summary>파일이 유효하지 않은 재선택이다.</summary>
    InvalidFile,
    /// <summary>파일 설치 뒤 현재 미션 요청이다.</summary>
    Mission,
}

/// <summary>현재 파일/Template/Subscriber/표시 장치를 빌리는004b5ca0의 기존 파일 경계다.</summary>
public sealed class ExistingEditorFileHooks
{
    /// <summary>존재 검사와 실제 읽기 전에 각각 조회하는 현재 경로다.</summary>
    public Func<string>? Path { get; set; }
    /// <summary>실제 파일 존재이며 비영이면 존재한다.</summary>
    public Func<string, int>? Exists { get; set; }
    /// <summary>각 하위 앞에서 다시 읽는 현재 Template 슬롯이다.</summary>
    public Func<uint>? Owner { get; set; }
    /// <summary>현재 슬롯/경로의 실제 파일 읽기·manager 설치다.</summary>
    public Action<uint, string>? Load { get; set; }
    /// <summary>현재 Template의 실제 서명/유효성 부모다.</summary>
    public Func<uint, int>? Valid { get; set; }
    /// <summary>고정 this에서 읽을 현재 첫 manager DWORD다.</summary>
    public Func<uint, uint>? Manager { get; set; }
    /// <summary>manager 부재 시 Template.cpp410 진단이다. 복귀해도 IsDemo 결과는0이다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>현재 State의 첫 BYTE를 직접 쓰는 같은 물리다.</summary>
    public RawBytesLookup? State { get; set; }
    /// <summary>State 쓰기 뒤 현재 슬롯으로 통지한다.</summary>
    public Action<uint>? Notify { get; set; }
    /// <summary>현재 실제 Subscriber/handle 읽기다.</summary>
    public Action<uint>? Subscriber { get; set; }
    /// <summary>Subscriber 복귀 뒤 현재 NUL 앞 handle이다.</summary>
    public Func<string>? Handle { get; set; }
    /// <summary>현재 fort.mySubHandle 설정 기록이다.</summary>
    public Action<string, string>? SetConfig { get; set; }
    /// <summary>설정 뒤·World 앞의 실제 제목 갱신이다.</summary>
    public Action? Title { get; set; }
    /// <summary>다른 분기의 실제 인계다. 복귀하면 이 한정 부모는 오류로 거부한다.</summary>
    public Action<ExistingEditorInstallOutside>? Outside { get; set; }
}

/// <summary>cleanup/모드/UI/State 요청 복사 뒤004b72eb~004b743b가 선택할 실제 하위다.</summary>
public sealed class ExistingEditorFortHooks
{
    /// <summary>현재 Fort 이름이다. 선택/Guide 뒤 다시 조회한다.</summary>
    public Func<string>? CurrentName { get; set; }
    /// <summary>현재 pending Fort 이름이다. 최초 비교의 사본으로 뒤 호출을 대체하지 않는다.</summary>
    public Func<string>? PendingName { get; set; }
    /// <summary>원문 CRT 대소문자 무시 비교이며0이면 같은 이름이다.</summary>
    public Func<string, string, int>? Compare { get; set; }
    /// <summary>이름 비교 뒤와 파일 설치 뒤의 현재 미션 DWORD다.</summary>
    public Func<uint>? InMission { get; set; }
    /// <summary>미션 비영 때 선택하는 현재 pending의 미션 이름 판정이다.</summary>
    public Func<string, int>? MissionName { get; set; }
    /// <summary>실제 Guide 종료다. 뒤 pending을 다시 읽는다.</summary>
    public Action? CloseGuide { get; set; }
    /// <summary>이름의 실제 전체 선택 부모다. Snapshot/반납을 이 외곽에서 대신하지 않는다.</summary>
    public Action<string>? SetName { get; set; }
    /// <summary>빈/점 시작 이름 뒤 한 번 호출하는 현재 newFort 선택 부모다.</summary>
    public Action? DefaultName { get; set; }
    /// <summary>실제 파일 설치/State|1/Notify/Subscriber/설정/제목 부모다.</summary>
    public Action? File { get; set; }
    /// <summary>파일 뒤 현재 Mission 비영일 때 요청하고 편집 checkpoint 없이 반환한다.</summary>
    public Action? RequestMission { get; set; }
    /// <summary>같은 Session의 Player.Create→CoreData(0)→Recover→World(0) 전체다.</summary>
    public Action? World { get; set; }
    /// <summary>Deck/저장/State/Notify 앞에서 다시 읽는 현재 슬롯이다.</summary>
    public Func<uint>? Owner { get; set; }
    /// <summary>같은 변환표·실제 Deck 적재 부모다.</summary>
    public Action<uint>? Deck { get; set; }
    /// <summary>실제 사제 후반 부모다. 자연 생략도 해당 본체가 판정한다.</summary>
    public Action? Priests { get; set; }
    /// <summary>현재 카메라 재설정이다.</summary>
    public Action? Camera { get; set; }
    /// <summary>현재 생산 갱신이다.</summary>
    public Action? Production { get; set; }
    /// <summary>같은 현재 CoreData 쓰기 부모다.</summary>
    public Action<uint>? CoreWrite { get; set; }
    /// <summary>설치 중 실제 전체 Fort Snapshot 본문이다.</summary>
    public Action<uint>? Snapshot { get; set; }
    /// <summary>반환한 같은 State 주소의 첫 BYTE만 &fe한다.</summary>
    public RawBytesLookup? State { get; set; }
    /// <summary>State 쓰기 뒤 현재 슬롯을 다시 읽어 통지한다.</summary>
    public Action<uint>? Notify { get; set; }
    /// <summary>필수004b5ba0이며 반환값을 이 외곽에서 사용하지 않는다.</summary>
    public Action? StartupStateCheck { get; set; }
    /// <summary>startup 뒤의 현재 Editor DWORD다.</summary>
    public Func<uint>? Editor { get; set; }
    /// <summary>현재 curFort를 lastEditFort로 기록한다.</summary>
    public Action<string, string>? SetConfig { get; set; }
    /// <summary>004904b0과 마지막0046e980의 실제 본체다.</summary>
    public Action? EditorPlayers { get; set; }
    /// <summary>실제 다른 분기로의 인계이며 이 부모의 성공으로 복귀하지 않는다.</summary>
    public Action<ExistingEditorInstallOutside>? Outside { get; set; }
}

/// <summary>잘못된 파일의 반납·로그·현재 기본 이름/경로 재선택 장치다.</summary>
public sealed class InvalidEditorFileHooks
{
    /// <summary>+8 DWORD만 쓰는 현재20BYTE 헤더다.</summary>
    public RawBytesLookup? Header { get; set; }
    /// <summary>실제 Template 반납이다. 실패에서 저장 억제1을 복구하지 않는다.</summary>
    public Action<uint>? Clear { get; set; }
    /// <summary>29번 원문 진단이다.</summary>
    public Action<uint, string>? Log { get; set; }
    /// <summary>현재 newFort 조회/CRT 비교 결과다.</summary>
    public Func<int>? IsDefaultName { get; set; }
    /// <summary>기본 이름과 같을 때만 선택하는 현재 작업본 삭제다.</summary>
    public Action<string>? Erase { get; set; }
    /// <summary>현재 전체 기본 이름 선택이다. 복귀 뒤 최초 존재 검사부터 반복한다.</summary>
    public Action? DefaultName { get; set; }
}

/// <summary>기존/신규/손상 파일의 실제 부모와 부분 Editor 설치 checkpoint를 복원한다.</summary>
public static class RawExistingEditorInstallOuter
{
    /// <summary>실제로 선택한 경계에서만 장치를 요구한다.</summary>
    private static T Need<T>(T? effect) where T : class => effect ?? throw new InvalidOperationException("기존 Editor 외곽 실제 경계 미연결");
    /// <summary>다른 분기는 인계 뒤에도 이 한정 함수의 성공으로 복귀하지 않는다.</summary>
    private static void Outside(Action<ExistingEditorInstallOutside>? effect, ExistingEditorInstallOutside branch)
    { Need(effect)(branch); throw new InvalidOperationException("기존 Editor 외곽 한정 범위 밖 경로"); }
    /// <summary>현재 State 첫 BYTE의 물리만 검사하고 나머지 필드를 복제하지 않는다.</summary>
    private static Span<byte> State(RawBytesLookup? getter, uint slot)
    {
        Span<byte> bytes = Need(getter)(slot); if (bytes.IsEmpty) throw new ArgumentOutOfRangeException(nameof(getter), "기존 Editor 외곽 State 첫 BYTE 물리 범위"); return bytes;
    }
    /// <summary>유효성이 확정된 실제 파일의 State/통지/Subscriber/설정/제목 꼬리다.</summary>
    private static void CompletePresentEditorFile(ExistingEditorFileHooks hooks)
    {
        uint fixedOwner = Need(hooks.Owner)(); if (Need(hooks.Manager)(fixedOwner) == 0) Need(hooks.Assertion)(410);
        State(hooks.State, Need(hooks.Owner)())[0] |= 1; Need(hooks.Notify)(Need(hooks.Owner)());
        Need(hooks.Subscriber)(Need(hooks.Owner)()); Need(hooks.SetConfig)("fort.mySubHandle", Need(hooks.Handle)()); Need(hooks.Title)();
    }
    /// <summary>현재 헤더의 저장 억제 DWORD만 기록한다.</summary>
    private static void SetEditorReadOnly(InvalidEditorFileHooks hooks, uint slot, uint value)
    {
        Span<byte> header = Need(hooks.Header)(slot); if (header.Length != 20) throw new ArgumentOutOfRangeException(nameof(hooks), "잘못된 Editor 파일의20BYTE 헤더 범위");
        BinaryPrimitives.WriteUInt32LittleEndian(header.Slice(8, 4), value);
    }
    /// <summary>최초 파일 존재를 검사한 뒤 정상 기존 파일의 실제 꼬리를 설치한다.</summary>
    public static void InstallExistingEditorFile(ExistingEditorFileHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (Need(hooks.Exists)(Need(hooks.Path)()) == 0) Outside(hooks.Outside, ExistingEditorInstallOutside.NewFort);
        InstallPresentEditorFile(hooks);
    }
    /// <summary>앞 부모가 이미 한 존재 검사를 반복하지 않고 현재 경로를 다시 읽는다.</summary>
    public static void InstallPresentEditorFile(ExistingEditorFileHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        string path = Need(hooks.Path)(); Need(hooks.Load)(Need(hooks.Owner)(), path);
        if (Need(hooks.Valid)(Need(hooks.Owner)()) == 0) Outside(hooks.Outside, ExistingEditorInstallOutside.InvalidFile);
        CompletePresentEditorFile(hooks);
    }
    /// <summary>부재/유효 파일까지 실제 손상 파일을 반납·재선택한다. 임의 재시도 제한이나 성공을 추가하지 않는다.</summary>
    public static void InstallEditorFortFile(ref uint alternate, NewFortMissingFileHooks missing, ExistingEditorFileHooks present, InvalidEditorFileHooks invalid)
    {
        ArgumentNullException.ThrowIfNull(missing); ArgumentNullException.ThrowIfNull(present); ArgumentNullException.ThrowIfNull(invalid);
        // 손상 파일의 기본 이름 선택 뒤 현재 경로/존재부터 원문 순서로 다시 시도한다.
        for (;;)
        {
            if (RawNewFort.InstallMissingNewFort(ref alternate, missing)) return;
            string path = Need(present.Path)(); Need(present.Load)(Need(present.Owner)(), path);
            if (Need(present.Valid)(Need(present.Owner)()) != 0) { CompletePresentEditorFile(present); return; }
            uint fixedOwner = Need(present.Owner)(); SetEditorReadOnly(invalid, fixedOwner, 1); Need(invalid.Clear)(fixedOwner); SetEditorReadOnly(invalid, Need(present.Owner)(), 0);
            Need(invalid.Log)(29, "Game file was invalid.\n");
            if (Need(invalid.IsDefaultName)() != 0) { Need(invalid.Log)(29, "Killing game file.\n"); Need(invalid.Erase)(Need(present.Path)()); }
            Need(invalid.DefaultName)();
        }
    }
    /// <summary>004b743b의 편집 checkpoint까지만 설치한다. 미션 요청은 false이며 후반 UI/최종 loaded를 쓰지 않는다.</summary>
    public static bool InstallExistingEditorFort(ExistingEditorFortHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        string pending = Need(hooks.PendingName)(), current = Need(hooks.CurrentName)();
        if (Need(hooks.Compare)(current, pending) != 0)
        {
            if (Need(hooks.InMission)() != 0 && Need(hooks.MissionName)(Need(hooks.PendingName)()) == 0) Need(hooks.CloseGuide)();
            Need(hooks.SetName)(Need(hooks.PendingName)());
        }
        string name = Need(hooks.CurrentName)(); if (name.Length == 0 || name[0] == '.') Need(hooks.DefaultName)();
        Need(hooks.File)(); if (Need(hooks.InMission)() != 0)
        {
            if (hooks.RequestMission is null) Outside(hooks.Outside, ExistingEditorInstallOutside.Mission);
            Need(hooks.RequestMission)(); return false;
        }
        Need(hooks.World)(); Need(hooks.Deck)(Need(hooks.Owner)()); Need(hooks.Priests)(); Need(hooks.Camera)(); Need(hooks.Production)();
        Need(hooks.CoreWrite)(Need(hooks.Owner)()); Need(hooks.Snapshot)(Need(hooks.Owner)());
        State(hooks.State, Need(hooks.Owner)())[0] &= 0xfe; Need(hooks.Notify)(Need(hooks.Owner)()); Need(hooks.StartupStateCheck)();
        if (Need(hooks.Editor)() != 0) { Need(hooks.SetConfig)("lastEditFort", Need(hooks.CurrentName)()); Need(hooks.EditorPlayers)(); }
        return true;
    }
}
