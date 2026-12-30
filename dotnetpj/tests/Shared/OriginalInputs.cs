using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 OriginalInputs 형식이 있다.
namespace Netstorm.Tests;

/// <summary>
/// 원본 게임 자료를 읽는 시험의 공용 위치다. 10.78 자료는 저장소에 담긴 사본에서 읽고,
/// 저장소에 담지 않는 CD판 10.72는 <c>originalCD</c>가 있을 때만 읽는다. 없으면 그 시험을 건너뛴다. 파일은 읽기만 한다.
/// (2026-12-27 D15 사용자 결정: 원본 폴더가 없는 새 체크아웃에서도 시험을 돌리려고 추가)
/// </summary>
internal static class OriginalInputs
{
    /// <summary>실행 출력 폴더에서 위로 올라가며 찾은 저장소 루트다.</summary>
    public static string Repository
    {
        get
        {
            // 공통 게임 자료가 있는 첫 상위 폴더가 저장소 루트다
            for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "assets", "game-data", "netstorm.tarc")))
                {
                    return directory.FullName;
                }
            }
            throw new DirectoryNotFoundException("저장소 루트(assets/game-data/netstorm.tarc)를 찾지 못했다");
        }
    }

    /// <summary>10.78 게임 자료 폴더다. 아카이브(netstorm.tarc)·SHP·소리는 원본과 바이트가 같다. 원본과 다른 것은 단가를 조정한 낱개 TYPE(sunArcher·sunBlocker), 본문 줄바꿈, 옛 TEST02라서, 그 파일의 원본 바이트가 필요하면 <see cref="PatchMaps"/>나 아카이브를 읽는다.</summary>
    public static string Patch => Path.Combine(Repository, "assets", "game-data");

    /// <summary>원본 편집 맵과 대본의 사본 폴더다.</summary>
    public static string PatchMaps => Path.Combine(Repository, "assets", "original-maps", "d");

    /// <summary>CD판 자료 폴더다. 없으면 현재 시험을 건너뛴다.</summary>
    public static string Cd
    {
        get
        {
            Require(OriginalEdition.Cd1072);
            return Path.Combine(Repository, "originalCD");
        }
    }

    /// <summary>판본의 자료 폴더를 돌려준다. CD판이 없으면 현재 시험을 건너뛴다.</summary>
    /// <param name="edition">원본 판본.</param>
    public static string Root(OriginalEdition edition) => edition == OriginalEdition.Patch1078 ? Patch : Cd;

    /// <summary>
    /// 판본 자료가 없으면 현재 시험을 건너뛴다. 예외를 모으는 반복문이나 <see cref="Lazy{T}"/> 안에서는 건너뛰기가 실패로 바뀌므로
    /// 그런 시험은 본문 첫 줄에서 이 함수를 부른다.
    /// </summary>
    /// <param name="edition">필요한 원본 판본.</param>
    public static void Require(OriginalEdition edition) =>
        Assert.SkipUnless(edition == OriginalEdition.Patch1078 || File.Exists(Path.Combine(Repository, "originalCD", "NETSTORM.TARC")), "CD판 원본 자료(originalCD)가 없습니다");

    /// <summary>비교표의 판본 이름(<c>originals</c>/<c>originalCD</c>)으로 자료 유무를 확인한다.</summary>
    /// <param name="edition">비교표 첫 칸의 판본 이름.</param>
    public static void Require(string edition) => Require(edition == "originals" ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072);
}
