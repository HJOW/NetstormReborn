// CPP1370이 지원하는 구 AI5모듈 입력 위에서 현행 월드·게임 상태·Renderer를 독립 오라클에 대조한다.
// 제품 기본 AI의 E1436/CP1460/D12 정책은 별도 단위·실제 실행으로 검증하며 여기서 원문으로 되돌리지 않는다.
const {test,expect}=require('@playwright/test');
const fs=require('node:fs'),path=require('node:path');
const {runL3}=require('./l3-common'),{installAllyAi}=require('./ally-ai-test-control');
const {legacyAiComparison}=require('./legacy-ai-comparison');
// 기존225553df의 일반 미션 오라클과 다른 실제 테스트 AI 실행 자료다.
const ORACLE=path.join(__dirname,'..','tests','fixtures','cpppj','product-1370-ai','campaign1-1-ai-l3');
// 모든 실제 수집물을 명시해 누락과 자료 추적 목록의 소비 경계를 함께 확인한다.
const FILES=['steps.json','oracle.json','report.tsv','ai1000.png','ai1000.tsv','ai6000.png','ai6000.tsv','ai7000.png','ai7000.tsv','ai8000.png','ai8000.tsv','ai9000.png','ai9000.tsv','ai10000.png','ai10000.tsv','ai12000.png','ai12000.tsv'];
test('구 AI 정책 L3:현행 월드의7시점 덤프와7화면이 CPP1370 x64 입력에서 일치',async({browser})=>{
 test.setTimeout(900000);
 const plan=JSON.parse(fs.readFileSync(path.join(ORACLE,'steps.json'),'utf8')),meta=JSON.parse(fs.readFileSync(path.join(ORACLE,'oracle.json'),'utf8'));
 // 출처 파일의 누락과 외부 입력으로 달라진 Native 카메라 자료를 거부한다.
 for(const file of FILES)expect(fs.existsSync(path.join(ORACLE,file)),file).toBe(true);
 const cameras=fs.readFileSync(path.join(ORACLE,'report.tsv'),'utf8').split(/\r?\n/).filter(line=>line.startsWith('camera\t')).map(line=>line.split('\t').slice(1));
 expect(cameras).toHaveLength(7);expect(cameras.every(value=>value[0]==='976'&&value[1]==='793')).toBe(true);
 expect(meta.productUnit).toBe(1370);expect(meta.sha256).toBe('c3daa5bfbebfbcb91ab1b95965f9cecb745e17ec1110e9b574080229227249b7');expect(meta.windowsHide).toBe(true);
 const legacy=legacyAiComparison(browser);
 const {results,errors}=await runL3({browser:legacy.browser,plan,oracleDir:ORACLE,compare:false,snapshotPhase:'frameEnd',sessionDumpOptions:{includeAi:true},batchIdleFrames:true,prepareMission:async(page)=>{
  // CPP1370 오라클은 20차 개선 전략 이전의 테스트 아군 AI이므로 기존 전략으로 고정한다(cpppj --test-ally-policy legacy 와 같다, 2026-12-24 E3011).
  // 자료의 난이도 배율은 11차 다섯 단계(E2817) 전의 어려움0.5배·쉬움4배라 지금의 아주 어려움·아주 쉬움으로 준다(2026-12-26 E3027).
  await installAllyAi(page,'thewarbegins',{allyPolicy:'legacy',levels:{ally:5,enemy:4}});
  // 자료의 cpppj 1370은 AI 워크샾 업그레이드 비용을 요청과 완료에서 두 번 청구했다. 제품은 E2849에서 한 번으로 고쳤으므로 이 비교에서만 완료 청구를 되살린다(2026-12-26 E3027).
  await page.evaluate(async()=>{const {RawAiFactoryProduction}=await import(new URL('./core/raw-ai-factory-production.js',location.href)),upgraded=RawAiFactoryProduction.prototype.upgraded;RawAiFactoryProduction.prototype.upgraded=function(token,factory){return upgraded.call(this,token,factory,false);};});
  // 물리 Canvas 출력만 미루고 Kernel·Screen·Renderer는 원래 모든 프레임을 실행한다.
  await page.evaluate(()=>{window.netstorm._presenter.present=()=>{};});
 }});
 legacy.assertLoaded();
 expect(errors).toEqual([]);
 const {compareSessionDumps}=await import('../tools/session-dump-compare.mjs'),{readPng,indexedToRgb}=await import('../tools/image-files.mjs'),{compareImages}=await import('../tools/screen-compare.mjs');
 const diagnostic=[];
 expect(Object.keys(results).filter((key)=>key.startsWith('session-dump:'))).toHaveLength(7);
 expect(Object.keys(results).filter((key)=>key.startsWith('snapshot:'))).toHaveLength(7);
 // 소유자0 SP와 주소 잔재 Player만 제외하며 실제1~8 SP·난수·프로세스·객체·AI 행은 모두 비교한다.
 for(const [key,value] of Object.entries(results))if(key.startsWith('session-dump:')){
  const name=key.slice(13),expected=fs.readFileSync(path.join(ORACLE,name+'.tsv'),'utf8'),difference=compareSessionDumps(expected,value,{ignoreSpOwnerZero:true});
  expect(value.split('\n').filter(line=>line.startsWith('ai\t')),name+' 실제 두 AI').toHaveLength(2);
  expect(difference.differences.filter(item=>!item.key.startsWith('player:')).map(item=>item.key),name+' 실제 본문·AI·SP').toEqual([]);
 }
 // 모든 시점의 전체 화면을 대조한다. 건설 색 표 입력도 같아졌으므로 허용 영역이나 알려진1픽셀을 두지 않는다.
 for(const [key,shot] of Object.entries(results))if(key.startsWith('snapshot:')){
  const name=key.slice(9),palette=new Uint8Array(768);
  // 실제 BGRX 팔레트를 비교 도구의 RGB 순서로 바꾼다.
  for(let index=0;index<256;index++){palette[index*3]=shot.palette[index*4+2];palette[index*3+1]=shot.palette[index*4+1];palette[index*3+2]=shot.palette[index*4];}
  const actual=indexedToRgb({width:shot.width,height:shot.height,pixels:Uint8Array.from(shot.pixels)},palette),difference=compareImages(readPng(fs.readFileSync(path.join(ORACLE,name+'.png'))),actual,[]);
  expect(difference.outside,name+' 전체 화면').toBe(0); diagnostic.push({name,pixels:difference.outside,box:difference.outsideBox});
 }
 await test.info().attach('AI7시점 전체 화면 대조',{body:JSON.stringify(diagnostic,null,2),contentType:'application/json'});
 console.log('AI7화면 대조 '+JSON.stringify(diagnostic));
});
