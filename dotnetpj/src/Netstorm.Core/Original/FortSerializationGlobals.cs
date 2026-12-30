// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 FortSerializationGlobals 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>
/// Template 생성자와 객체 저장·로더가 같은 Client 수명으로 공유하는 원본 전역이다(cpppj <c>o/FortSerializationGlobals.h</c>).
/// 10.78의 005c89c0은 실제 DWORD 한 개이며, Storage/Session/목록이 값 사본 대신 같은 객체를 빌린다.
/// </summary>
/// <remarks>2026-11-01 0.128에서 추가했다.</remarks>
public sealed class FortSerializationGlobals
{
    /// <summary>
    /// 직렬화 버전이다. manager 생성자는 0, 전체 Objects 저장은 2를 쓰며 각 소비자는 현재 값을 읽는다.
    /// </summary>
    public uint Version { get; set; }

    /// <summary>005c89b0의 같은 장기 DWORD다. Territory와 Chaff가 각각1과2를 쓴다.</summary>
    public UIntBox ScopeBox { get; } = new();

    /// <summary>현재 객체 저장 범위를 같은 주소에서 읽고 쓴다.</summary>
    public uint Scope { get => ScopeBox.Value; set => ScopeBox.Value = value; }

    /// <summary>00542644의 현재 소유자 저장 마스크다. Session 교체로 초기화하지 않는다.</summary>
    public uint OwnerSavedMask { get; set; } = 0x5d77cf00u;

    /// <summary>0054263c의 현재 전투 저장 마스크다. FortKeepGenus와 별개다.</summary>
    public uint BattleSavedMask { get; set; } = 0x40480002u;

    /// <summary>실제 Template/Storage/World가 함께 읽고 쓰는005c89b8 로딩 깊이의 장기 owner다.</summary>
    public UIntBox LoadingDepthBox { get; } = new();

    /// <summary>현재 실제 로딩 깊이를 사본 동기화 없이 읽고 쓴다.</summary>
    public uint LoadingDepth { get => LoadingDepthBox.Value; set => LoadingDepthBox.Value = value; }
}
