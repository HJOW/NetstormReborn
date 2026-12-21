"""기존 부분 적재 복구 파일을 보존한 격리 프로필에서 실제 Fort 재읽기를 검사한다."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil

from cpp_deck_reactivation_smoke import protection,snapshots
from cpp_native_early_host_probe import ROOT,fort_copy,reload_client


def main():
    """새 extracted 경로의 사본만 실행하고 원래 프로필·복구 파일·제품 자료는 보존한다."""
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',type=Path,required=True,help='host/user와 bot/user가 있는 이전 격리 실행 폴더')
    parser.add_argument('--output',type=Path,required=True)
    args=parser.parse_args();source=args.source.resolve();output=args.output.resolve()
    if not source.is_relative_to(ROOT/'extracted') or not output.is_relative_to(ROOT/'extracted'):parser.error('입력과 출력은 extracted 내부여야 합니다')
    output.mkdir(parents=True,exist_ok=False);data=output/'game';shutil.copytree(ROOT/'assets/game-data',data)
    before=protection();source_before={role:snapshots(source/role/'user') for role in ('host','bot')}
    result={'passed':False,'source':str(source),'exeSha256':hashlib.sha256((ROOT/'cpppj/build/bin/Release/Netstorm.exe').read_bytes()).hexdigest(),'roles':{}}
    try:
        for role in ('host','bot'): # 자신의 새 사본만 정상 메뉴를 통해 열고 실제 현재 Core와 디스크를 대조한다.
            folder=output/role;folder.mkdir();shutil.copytree(source/role/'user',folder/'user')
            checkpoint=folder/'user/Saves/!state.dat';assert checkpoint.is_file(),'과거 복구 파일이 없는 입력은 검사 대상이 아닙니다'
            saved=snapshots(folder/'user/Saves');fort=fort_copy(output,role,'before')
            assert any(bytes.fromhex(fort['corePrefix'])[:5]),'비영 통계 Fort가 필요합니다'
            loaded=reload_client(output,data,role,27380);after=fort_copy(output,role,'after')
            retained={path:value for path,value in saved.items() if path.startswith('!state.dat')}
            current=snapshots(folder/'user/Saves');checkpoint_same=all(current.get(path)==value for path,value in retained.items())
            passed=(loaded['exit']==0 and loaded['page']==[['mission']] and bool(loaded['core']) and loaded['core'][0][0]==fort['corePrefix'] and
                    after['corePrefix']==fort['corePrefix'] and checkpoint_same)
            result['roles'][role]={'before':fort,'after':after,'loaded':loaded,'checkpointSame':checkpoint_same,'checkpointFiles':retained,'passed':passed}
        result['passed']=all(row['passed'] for row in result['roles'].values())
    except Exception as error:result['error']=repr(error)
    finally:
        result['protectedUnchanged']=before==protection();result['sourceUnchanged']=source_before=={role:snapshots(source/role/'user') for role in ('host','bot')}
        result['passed']=result['passed'] and result['protectedUnchanged'] and result['sourceUnchanged']
        (output/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False),flush=True)
    return 0 if result['passed'] else 1


if __name__=='__main__':raise SystemExit(main())
