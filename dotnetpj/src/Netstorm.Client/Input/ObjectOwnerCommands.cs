using Netstorm.Core.Original;

// 일반 입력의 SetOwner와 편집 대상의 현재 Player Core 선택을 복원한다.
namespace Netstorm.Client.Input;

// UI 명령과 현재 월드의 가상 소유자 변경 사이의 경계다.
public static class ObjectOwnerCommands
{
    /// <summary>보호 542a24와 SetOwner 스크립트가 공유하는 실제 명령이다.</summary>
    /// <remarks>사용법은 SetOwner 명령 식별 때 비교한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const uint SetObjectOwnerCommand = 0x020000ccu;

    /// <summary>원문 각 조회 시점의 현재 전역과 선택된 실제 하위만 공급한다.</summary>
    public sealed class OwnerHooks
    {
        /// <summary>5c85a4 현재 Editor 모드 DWORD다.</summary>
        /// <remarks>사용법은 Editor·미션 분기 판정 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Func<uint>? Editor { get; init; }

        /// <summary>594fa4 현재 미션 모드 DWORD다.</summary>
        /// <remarks>사용법은 Editor·미션 분기 판정 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Func<uint>? MissionPost { get; init; }

        /// <summary>5caea0의 현재 선택 SID다.</summary>
        /// <remarks>사용법은 보관된 선택을 읽을 때 호출한다. 원문 ESI에 보관하므로 가상74 뒤 현재 선택으로 바꾸지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Func<uint>? Selected { get; init; }

        /// <summary>선택 시 보관한 SID의 가상74이며 새 owner 전체 DWORD를 받는다.</summary>
        /// <remarks>사용법은 보관 선택의 소유자를 바꿀 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Action<uint, uint>? Owner { get; init; }

        /// <summary>owner 변경 뒤 현재 Editor가 참이면 보관 SID로 실행하는 4d5290이다.</summary>
        /// <remarks>사용법은 owner 변경 뒤 Editor 모드일 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Action<uint>? Follow { get; init; }
    }

    /// <summary>일반 좌클릭의 Select 뒤 현재 선택과 소유자를 지연 조회하는 4da2e8..357의 하위다.</summary>
    public sealed class EditorPrimarySelectionHooks
    {
        /// <summary>현재 Editor 모드 DWORD다.</summary>
        /// <remarks>사용법은 편집 후처리 진입 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Func<uint>? Editor { get; init; }

        /// <summary>현재 선택 SID다.</summary>
        /// <remarks>사용법은 편집 후처리 진입 때 읽는다. 선택이 0이면 owner·로컬 Player·TYPE을 읽지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Func<uint>? Selected { get; init; }

        /// <summary>현재 로컬 Player DWORD다.</summary>
        /// <remarks>사용법은 Ctrl 소유자 비교 때 한 번 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Func<uint>? LocalOwner { get; init; }

        /// <summary>같은 보관 SID의 unsigned owner BYTE다.</summary>
        /// <remarks>사용법은 Ctrl 소유자 비교 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Func<uint, uint>? ReadOwner { get; init; }

        /// <summary>같은 보관 SID의 현재 TYPE flags2다.</summary>
        /// <remarks>사용법은 같은 소유자 다리의 순환 판정 때 읽는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Func<uint, uint>? Flags2 { get; init; }

        /// <summary>다른 소유자의 가상74에 로컬 Player 전체 DWORD를 전달한다.</summary>
        /// <remarks>사용법은 Ctrl로 다른 소유자를 가져올 때 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Action<uint, uint>? AssignOwner { get; init; }

        /// <summary>같은 소유자 다리의 422640 순환이다.</summary>
        /// <remarks>사용법은 같은 소유자를 Ctrl로 고르고 다리 TYPE이면 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Action<uint>? CycleBridge { get; init; }

        /// <summary>보관 SID의 4d5290 따라가기다.</summary>
        /// <remarks>사용법은 후처리 끝에서 항상 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
        public Action<uint>? Follow { get; init; }
    }

    /// <summary>도달한 실제 하위만 요구한다.</summary>
    /// <typeparam name="T">요구할 대리자 종류다.</typeparam>
    /// <param name="callback">호출자가 묶은 실제 장치다.</param>
    /// <returns>같은 실제 장치다.</returns>
    /// <remarks>사용법은 실제 효과를 내기 직전에 호출한다. 미선택 효과는 요구하지 않는다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("객체 소유자 명령의 실제 하위 미연결");

    /// <summary>release는 일반 입력의 앞선 거부를 반영하고, 알 수 없는 명령만 caller에 돌려준다.</summary>
    /// <param name="input">현재 실제 입력 사건이다.</param>
    /// <param name="revision">0059a8b0의 같은 월드 다시 그리기 DWORD이며 호출자가 보관한다.</param>
    /// <param name="hooks">현재 전역과 선택된 실제 하위 장치다.</param>
    /// <returns>SetOwner 명령이면 참이고, 다른 명령이면 거짓이다.</returns>
    /// <remarks>사용법은 일반 입력 분배에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐고 cpppj/src/client/ObjectOwnerCommands.cpp와 같다.</remarks>
    public static bool DispatchObjectOwner(InputEvent input, ref uint revision, OwnerHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if ((input.Code & 0x03ffffffu) != SetObjectOwnerCommand) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        if (Need(hooks.Editor)() != 0 || Need(hooks.MissionPost)() != 0)
        {
            uint selected = Need(hooks.Selected)();
            if (selected != 0)
            {
                Need(hooks.Owner)(selected, unchecked((uint)input.Y));
                if (Need(hooks.Editor)() != 0) Need(hooks.Follow)(selected);
            }
            revision++;
        }
        return true;
    }

    /// <summary>0번·예약·free·dead도 원문 물리 안이면 읽으며 유효한 플레이어 범위는 실제 선택 하위가 판정한다.</summary>
    /// <param name="pool">같은 실제 10.78 풀이다.</param>
    /// <param name="sid">조회할 현재 DWORD SID다.</param>
    /// <param name="revision">0059a8b0의 같은 월드 다시 그리기 DWORD이며 호출자가 보관한다.</param>
    /// <param name="selectCore">실제 Player Core 선택 장치다.</param>
    /// <remarks>사용법은 보관 SID 따라가기에서 호출한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void FollowEditorObjectOwner(RawSidPool pool, uint sid, ref uint revision, Action<uint, uint> selectCore)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(selectCore);
        if (pool.Edition != OriginalEdition.Patch1078 || sid >= (uint)pool.Capacity || sid > ushort.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(sid), "편집 객체 owner 조회의 10.78 물리 SID 범위");
        uint owner = pool.Slot(unchecked((int)sid))[34];
        if (owner != 0)
        {
            Need(selectCore)(owner, 1);
            revision++;
        }
    }

    /// <summary>가상74가 Editor/선택을 바꿔도 최초 ESI의 같은 SID를 따라가며 일반 SetOwner 명령과 재조회 순서를 섞지 않는다.</summary>
    /// <param name="control">Ctrl 누름 여부다.</param>
    /// <param name="hooks">현재 Editor·선택·로컬 Player와 보관 SID 장치다.</param>
    /// <remarks>사용법은 일반 좌클릭 Select 뒤에 호출한다. 정지·선택 거부 뒤에도 현재 선택이 있으면 실행한다. 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static void FinishEditorPrimarySelection(bool control, EditorPrimarySelectionHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (Need(hooks.Editor)() == 0) return;
        uint selected = Need(hooks.Selected)();
        if (selected == 0) return;
        if (control)
        {
            uint owner = Need(hooks.ReadOwner)(selected);
            uint local = Need(hooks.LocalOwner)();
            if (owner != local)
            {
                Need(hooks.AssignOwner)(selected, local);
                Need(hooks.Follow)(selected);
                return;
            }
            if ((Need(hooks.Flags2)(selected) & 4u) != 0) Need(hooks.CycleBridge)(selected);
        }
        Need(hooks.Follow)(selected);
    }
}
