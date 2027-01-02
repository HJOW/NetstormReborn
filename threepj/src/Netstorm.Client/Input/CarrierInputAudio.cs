// 운반체 이동·하역 확인 음향의 TYPE별 핸들 표를 실제 자산 정의와 소리 이름표에 연결한다.
using Netstorm.Core.Original;

// 키보드와 마우스 입력을 다루는 네임스페이스다. 이 파일에는 CarrierInputAudio 형식이 있다.
namespace Netstorm.Client.Input;

// 원문 MakeCarrierInput 앞부분의 자산 순회와 같은 TYPE 번호 체계를 사용한다.
public static class CarrierInputAudio
{
    /// <summary>내장 TYPE 수이며 자산 TYPE는 이 뒤에 붙는다.</summary>
    /// <remarks>사용법은 음향표 크기·자산 TYPE 번호 계산 때 쓴다. cpppj RawCampaignCarrierInput.inc의 70과 같은 값이며 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public const int BuiltinTypeCount = 70;

    /// <summary>원문 자산 순회의 음향 핸들 표다.</summary>
    /// <param name="definitions">실제 최초 자산 정의이며 index+70이 실제 TYPE다.</param>
    /// <param name="typeCount">현재 전체 TYPE 수다.</param>
    /// <param name="lookup">실제 소리 이름표 조회다.</param>
    /// <returns>TYPE 번호로 조회하는 음향표다.</returns>
    /// <remarks>사용법은 운반체 입력 본체를 만들기 전에 한 번 호출한다. 빈 이름은 등록하지 않고 0을 두며 표 밖 자산 TYPE는 건너뛴다. cpppj client/RawCampaignCarrierInput.inc와 같고 2026-12-07 H-1f3a3c에서 추가됐다.</remarks>
    public static IReadOnlyList<CarrierInputType> Build(IReadOnlyList<RiftTypeDefinition> definitions, int typeCount, Func<string?, uint> lookup)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(lookup);
        if (typeCount < 0) throw new ArgumentOutOfRangeException(nameof(typeCount), "운반체 음향표 TYPE 수 범위");
        var audio = new CarrierInputType[typeCount];
        // TYPE 수만큼 빈 음향 항목을 만든다.
        for (int index = 0; index < audio.Length; index++) audio[index] = new CarrierInputType();
        // 정의된 타입마다 이동·하역 확인 소리를 음향표에 채운다.
        for (int index = 0; index < definitions.Count; index++)
        {
            int type = BuiltinTypeCount + index;
            if (type < 0 || type >= audio.Length) continue;
            string? move = definitions[index].String("moveSound");
            string? drop = definitions[index].String("dropSound");
            audio[type] = new CarrierInputType
            {
                MoveSound = string.IsNullOrEmpty(move) ? 0 : lookup(move),
                DropSound = string.IsNullOrEmpty(drop) ? 0 : lookup(drop),
            };
        }

        return audio;
    }
}
