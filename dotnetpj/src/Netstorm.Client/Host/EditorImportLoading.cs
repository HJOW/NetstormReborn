// 최초 Edit 이관의 로딩 표시 경계다.
namespace Netstorm.Client.Host;

/// <summary>
/// 최초 Edit 이관 동안 보여 줄 로딩 창의 시작·진행·닫기 장치다.
/// 사용법: <see cref="HostEditorSelection"/>에 넘기면 이관이 필요할 때만 Start→Progress(0,분모)→…→Close를 호출한다.
/// 2026-12-05 1.792에서 DN-EDLOAD-2의 표시/진행 경계를 제품과 검사가 공유하려고 추가했다.
/// </summary>
/// <param name="Start">복사 전0% 창을 만들고 화면에 내보낸다.</param>
/// <param name="Progress">복사4개마다와 마지막 잔여에서 완료 수/분모를 받는다.</param>
/// <param name="Close">해당 로딩 창만 닫고 목록 표시로 돌아간다.</param>
public sealed record EditorImportLoading(Action Start, Action<int, int> Progress, Action Close);
