using Netstorm.Core.Original;

// 전체 저장 부모가 빌리는 실제 장기 소유자와 현재 Mission getter를 묶는다.
namespace Netstorm.Client.Host;

/// <summary>구성만으로 값/파일/시각/난수를 변경하지 않는 원문 전체 snapshot 장치다.</summary>
public sealed class NativeFortSnapshotDevices
{
    /// <summary>Template9·읽기 전용 설정·Core seed·Badges의 같은 Client 소유자다.</summary>
    public ClientStateResources State { get; }
    /// <summary>같은 게임 난수·CRT·실제 재시드 장치다.</summary>
    public ClientSpGlobals Sp { get; }
    /// <summary>보호 원본 밖의 실제 작업 파일 writer다.</summary>
    public EditorFiles Files { get; }
    /// <summary>현재 실제 Mission 토큰/이름/필드 getter다. 미연결 하위는 선택 시 실패한다.</summary>
    public FortMissionSaveHooks Mission { get; }
    /// <summary>기존 owner만 보관하며 게임 상태와 저장 내용을 초기화하지 않는다.</summary>
    public NativeFortSnapshotDevices(ClientStateResources state, ClientSpGlobals sp, EditorFiles files, FortMissionSaveHooks mission)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(sp);
        ArgumentNullException.ThrowIfNull(files); ArgumentNullException.ThrowIfNull(mission);
        State = state; Sp = sp; Files = files; Mission = mission;
    }
}
