using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;

// 메타 LAN 검색 뒤 현재 주소와 같은 상태 블록을 연결한다.
namespace Netstorm.Client;

/// <summary>MetaConnectionRuntime.cpp의 로컬 검색 상태가 선택하는 실제 장치다.</summary>
public sealed class ClientMetaSearchHooks
{
    /// <summary>같은 Client의 검색 토큰·시간·UDP 장치다.</summary>
    public ClientLocalServerSearchHooks? Search { get; init; }
    /// <summary>검색이 쓰는 같은 CRT 난수다.</summary>
    public CrtRandom? Random { get; init; }
    /// <summary>현재 진행 메시지와 TCP/IP 치환 여부다.</summary>
    public Action<string, bool>? Progress { get; init; }
    /// <summary>같은 UDP 검색을 닫는다.</summary>
    public Action? CloseDiscovery { get; init; }
    /// <summary>현재 연결 번호를 반납한다.</summary>
    public Action<int>? Disconnect { get; init; }
    /// <summary>실제 로컬 엔드포인트에 접속한다.</summary>
    public Func<string, uint, uint, bool>? Connect { get; init; }
    /// <summary>현재 UDP의 20바이트 로컬 주소를 읽는다.</summary>
    public Func<byte[]>? LocalAddress { get; init; }
    /// <summary>같은 상태 저장소에 즉시 상태를 요청한다.</summary>
    public Action<uint>? Request { get; init; }
    /// <summary>실제 로컬 서버 시작 부모를 실행한다.</summary>
    public Func<LocalMissionParentResult>? LaunchServer { get; init; }
    /// <summary>
    /// 사용자가 IPv4[:포트]로 고른 직접 서버 접속이면 참을 돌려준다. 참이면 36의 진행 문구가 "Contacting multiplayer server."가 된다. 생략하면 원문 동작이다.
    /// </summary>
    /// <remarks>근거: cpppj client/MetaConnectionRuntime.cpp 36분기(CP1561). 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    public Func<bool>? Direct { get; init; }
}

/// <summary>메타 State34~38의 실제 검색·주소·예약 순서를 실행한다.</summary>
public static class ClientMetaSearchState
{
    /// <summary>State38이 자동 실행한 자기 서버에 접속할 주소다. cpppj CP1547·elecpj E2986과 같은 루프백이다. (2026-12-24 2.405, DN-CP1547-1)</summary>
    public const string SelfServerAddress = "127.0.0.1";
    /// <summary>선택한 위치에 도달한 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("메타 검색 상태의 실제 선택 장치 미연결");
    /// <summary>같은 상태 블록에서 선택한 비정렬 DWORD를 읽는다.</summary>
    private static uint Read(Memory<byte> bytes, int offset = 0) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span[offset..]);
    /// <summary>같은 상태 블록에서 선택한 DWORD만 쓴다.</summary>
    private static void Write(Memory<byte> bytes, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Span[offset..], value);

    /// <summary>현재 검색 번호를 실행하고 성공을 합성하지 않은 공통 확정 결과를 반환한다.</summary>
    /// <param name="selected">현재 상태 번호 34~38이다.</param>
    /// <param name="state">같은 Client의 실제 144바이트 상태들이다.</param>
    /// <param name="hooks">각 선택 위치에서 사용할 실제 장치다.</param>
    /// <returns>원문 부모가 돌려주는 확정 결과다.</returns>
    public static LocalMissionParentResult Run(uint selected, LocalMissionStateStorage state, ClientMetaSearchHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (Read(state.Current) != selected) throw new InvalidOperationException("메타 검색의 실제 current 계약");
        switch (selected)
        {
            case 34:
            case 35:
            {
                var search = Need(hooks.Search);
                if (!ReferenceEquals(search.State, state)) throw new InvalidOperationException("메타 검색의 같은 실제 상태 필요");
                if (selected == 34) ClientLocalServerSearch.Start(search, Need(hooks.Random));
                else ClientLocalServerSearch.Continue(search, Need(hooks.Random));
                break;
            }
            case 36:
            {
                // 직접 접속은 검색 결과가 아니라 사용자가 입력한 주소이므로 문구를 바꾼다(2026-12-24 DN 2.439 DN-MPIP-1).
                if (hooks.Direct?.Invoke() == true) Need(hooks.Progress)("Contacting multiplayer server.", false);
                else Need(hooks.Progress)("Local %s server found.", true);
                Need(hooks.CloseDiscovery)(); Need(hooks.Disconnect)(13);
                ReadOnlySpan<byte> address = state.Current.Span[8..]; int end = address.IndexOf((byte)0);
                if (end < 0) throw new ArgumentOutOfRangeException(nameof(state), "메타36 현재 주소의 실제 NUL 없음");
                string endpoint = Encoding.Latin1.GetString(address[..end]);
                _ = Need(hooks.Connect)(endpoint, Read(state.Current, 0x30), 1);
                Write(state.Next, 0, 26); Write(state.Next, 0x34, 1); break;
            }
            case 37: return Need(hooks.LaunchServer)();
            case 38:
            {
                byte[] address = Need(hooks.LocalAddress)();
                if (address.Length < 20) throw new ArgumentOutOfRangeException(nameof(hooks), "메타38 실제 주소20BYTE 부족");
                if (address[0] == 0 && address[1] == 0) { Need(hooks.Progress)("Root Server login failure.", false); Need(hooks.Request)(20); }
                else
                {
                    // 자기 서버는 루프백으로 접속한다. 다중 어댑터에서 hostname 첫 주소(예: WSL 가상 어댑터)와 R.exe의 LAN 주소가 달라
                    // 서버가 로그인 요청(1Ch)에 응답하지 않던 문제를 cpppj CP1547 `MetaConnectionRuntime.cpp` 38분기와 같게 막는다.
                    // 로컬 주소 조회와 family0 실패 분기·즉시26/zone1 쓰기 순서는 그대로다. (2026-12-24 2.405, DN-CP1547-1)
                    _ = Need(hooks.Connect)(SelfServerAddress, 0, 1); Write(state.Immediate, 0, 26); Write(state.Immediate, 0x34, 1);
                }
                break;
            }
            default: throw new InvalidOperationException("메타 검색 상태 34~38 밖은 미연결");
        }
        return LocalMissionParentResult.Commit;
    }
}
