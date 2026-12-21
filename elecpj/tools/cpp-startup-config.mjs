// 부팅 전의 실제 외부 설정/환경·CLI 원문을 검증한다. 시계·최종 cfg·checkpoint를 조회하지 않는다.
import {createHash} from 'node:crypto';
import {Config,ConfigRegistry,configParseLong} from '../../webpj/www/assets/config.js';
import {decodeOriginalText} from '../../webpj/www/assets/text-encoding.js';

// 같은 원시 설정 바이트의 독립 SHA-256이다.
function hash(bytes){return createHash('sha256').update(bytes).digest('hex');}
// 부팅 전/종료 후 파일의 존재·크기·해시가 동일한지 확인한다.
function stable(file){if(typeof file?.existed!=='boolean'||!file.after||['existed','bytes','sha256'].some(key=>file[key]!==file.after[key]))throw new Error('C++ 부팅 설정 전후 불변 관측 오류');if(file.existed){if(!Number.isSafeInteger(file.bytes)||file.bytes<0||!/^[a-f0-9]{64}$/u.test(file.sha256))throw new Error('C++ 부팅 설정 원문 크기/해시 오류');}else if(file.bytes!==null||file.sha256!==null||file.snapshot!==null)throw new Error('C++ 부팅 설정 부재 관측 오류');}

// 실제 Startup의 우선순위로 외부 입력을 구성한다. 엔진의 이후 Set/버전·화면 해석은 별도 효과다.
export function parseCppStartupConfig(text,read){
    if(typeof text!=='string'||typeof read!=='function')throw new TypeError('C++ 부팅 설정 원문/reader 필요');const snapshot=JSON.parse(text),command=snapshot.command,environment=snapshot.environment;
    if(snapshot.format!==2||snapshot.userDataExisted!==(snapshot.startupFort===true)||snapshot.verifiedUnchangedOnExit!==true||!Array.isArray(command)||command.length!==7||command.some(value=>typeof value!=='string'||value.includes('\0'))||command[0]!=='--run'||!command[1]||command.slice(2,6).join(',')!=='--mcp,--window,--no-audio,--set'||!command[6]||command[6].includes('@'))throw new Error('C++ 부팅 격리/실제 CLI 관측 오류');
    if(!environment||Object.keys(environment).sort().join(',')!=='IDENTITY,USER'||Object.values(environment).some(value=>value!==null&&(typeof value!=='string'||value.includes('\0'))))throw new Error('C++ 부팅 identity 환경 관측 오류');
    const identity=environment.IDENTITY||environment.USER||'';if(/[\\/:]/u.test(identity))throw new Error('C++ 부팅 identity 경로 미지원');const names=[...(identity?[identity+'.cfg']:[]),'user.cfg','options.cfg','dev.cfg','guild.cfg','setup.cfg']; // C++ Startup의 실제 읽기 우선순위이며 demo는 제외한다.
    if(!snapshot.files||Object.keys(snapshot.files).join('\0')!==names.join('\0'))throw new Error('C++ 부팅 설정 후보 순서/누락 오류');
    const registry=new ConfigRegistry({environment:key=>{if(!Object.hasOwn(environment,key))throw new Error('C++ 미관측 초기 환경:'+key);return environment[key];}}),config=new Config(registry),raw={}; // 외부 OS 환경으로 대체하지 않는 독립 조회 수명이다.
    try{
        config.assign('[args]\r\n');config.environmentEnabled=true;config.appendArguments(command[6]); // 원문 Startup의 환경 치환도 보관한 값만 사용한다.
        for(const [index,name] of names.entries()){ // 같은 실제 파일의 첫 키 우선순위와 암호/UTF-8 해독을 공유한다.
            const record=snapshot.files[name];stable(record);config.append('['+name+']');if(!record.existed)continue;if(record.snapshot!=='startup.'+index+'.cfg')throw new Error('C++ 부팅 설정 원문 파일명 오류');const bytes=read(record.snapshot);if(!(bytes instanceof Uint8Array)||bytes.length!==record.bytes||hash(bytes)!==record.sha256)throw new Error('C++ 부팅 설정 원문 해시 불일치');raw[name]=bytes.slice();config.loadBytes(bytes,decodeOriginalText);
        }
        if(!snapshot.files['setup.cfg'].existed)throw new Error('C++ 부팅 setup 원문 누락');
        const keys=['startupStateCheck','SCREENW','SCREENH','WelcomeGiven','autoDemo','tellTips','tracelevel','lanLobbyPort','gameServerPort','lanServerAddress','registeredSubId','lastMultiplayerFort','getTeleportTechFree','intro'],values={}; // 재생 준비에 필요한 실제 외부 초기 입력만 추출한다.
        for(const key of keys)values[key]=config.get(key); // 이후 게임이 저장한 값은 참조하지 않는다.
        const startupStateCheck=configParseLong(values.startupStateCheck??'');if(![0,1].includes(startupStateCheck))throw new Error('C++ 부팅 복구 확인0/1 범위 오류');return{snapshot,values,startupStateCheck,raw};
    }finally{config.dispose();}
}
