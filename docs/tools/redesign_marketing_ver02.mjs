import fs from 'node:fs/promises';
import {readFileSync} from 'node:fs';
import path from 'node:path';
import {fileURLToPath, pathToFileURL} from 'node:url';

const R='C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt/dependencies';
process.env.RUNTIME_NODE_MODULES=R+'/node/node_modules';
const SK='C:/Users/user/.codex/plugins/cache/openai-primary-runtime/presentations/26.1123.11515/skills/presentations';
const ROOT=path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), IMG=ROOT+'/docs/images/';
const BUILD=ROOT+'/.codex-marketing-v02';
const OUT=BUILD+'/final/1159_마케팅_계획서_20261130_정승운_Ver02.pptx';
const {PresentationFile,FileBlob}=await import(pathToFileURL(R+'/node/node_modules/@oai/artifact-tool/dist/artifact_tool.mjs').href);
await fs.mkdir(BUILD,{recursive:true});
await fs.mkdir(BUILD+'/final',{recursive:true});
const p=await PresentationFile.importPptx(await FileBlob.load(ROOT+'/docs/마케팅/1159_마케팅_계획서_20261130_정승운_Ver01.pptx'));
const notes=p.slides.items.map(s=>s.speakerNotes.text);
p.slides.delete(p.slides.items.map((_,i)=>i));
const P={ink:'#18191B',red:'#E5483B',gray:'#737476',light:'#F2F3F3',white:'#FFFFFF',pink:'#FBE7E4',mint:'#D4EBE4'};
let seq=0;
function tx(s,t,x,y,w,h,size=24,c=P.ink,b=false){
 const q=s.shapes.add({geometry:'textbox',name:'editorial-'+(++seq),position:{left:x,top:y,width:w,height:h},fill:'none',line:{fill:'none',width:0}});
 q.text=t;q.text.style={typeface:'Malgun Gothic',fontSize:size,bold:b,color:c,insets:0,verticalAlignment:'top'};return q;
}
function box(s,x,y,w,h,c,geo='rect'){return s.shapes.add({geometry:geo,position:{left:x,top:y,width:w,height:h},fill:c,line:{fill:'none',width:0}});}
function pic(s,f,x,y,w,h,fit='cover'){return s.images.add({blob:new Uint8Array(readFileSync(IMG+f)),contentType:f.endsWith('.jpg')?'image/jpeg':'image/png',position:{left:x,top:y,width:w,height:h},fit,alt:f});}
function page(n,bg=P.white){let s=p.slides.add({width:1280,height:720});s.background.fill=bg;s.speakerNotes.text=notes[n-1]||'';let color=(bg===P.red||bg===P.ink)?P.white:P.gray;tx(s,'11:59   /   MARKETING PLAN',58,675,900,22,13,color);tx(s,String(n).padStart(2,'0'),1170,673,55,25,15,color);return s;}
function title(s,t,sub='',color=P.ink){tx(s,t,58,42,1164,76,46,color,true);if(sub)tx(s,sub,60,126,1158,48,20,color===P.white?'#F2D6D2':P.gray);}
function para(s,head,body,x,y,w=510,headSize=27,c=P.ink){tx(s,head,x,y,w,45,headSize,c,true);tx(s,body,x,y+55,w,88,22,c);}
function rule(s,x,y,w,c='#D5D6D7'){box(s,x,y,w,1,c);}

// 01 / landscape cover: full-width key art and editorial title baseline.
{
 const s=page(1);pic(s,'01_keyart.png',0,0,1280,425);
 tx(s,'11:59',57,465,355,113,88,P.red,true);
 tx(s,'마케팅 계획서',458,478,752,80,59,P.ink,true);
 tx(s,'SNS 운영 / 데브로그 홍보 / 굿즈 사업화 / 창업지원',462,578,720,40,21,P.gray);
 tx(s,'데모 공개 범위 2장까지',58,610,350,34,21,P.ink,true);
 tx(s,'2026.11.30 / 정승운 / Ver02',756,675,460,24,15,P.gray);
}
// 02 / large typographic contents with index on the right.
{
 const s=page(2);tx(s,'목차',58,76,370,115,90,P.ink,true);
 tx(s,'관심 확보\n수요 검증\n사업화 근거',64,305,400,230,42,P.red,true);
 const a=[['01','추진 전략','게임과 IP / 홍보 대상'],['02','채널 운영','SNS / itch.io / 커뮤니티'],['03','굿즈 사업화','시장 조사 / 가격 / 발주'],['04','성과 관리','지표 / 목표 / 일정 / 예산'],['05','창업지원 연계','사업화 증빙 / 다음 실행']];
 a.forEach((v,i)=>{let y=91+i*109;tx(s,v[0],525,y,92,52,35,P.red,true);tx(s,v[1],637,y,550,49,30,P.ink,true);tx(s,v[2],639,y+49,550,39,20,P.gray);if(i<4)rule(s,526,y+93,675);});
}
// 03 / red statement and sequential strategy.
{
 const s=page(3,P.red);tx(s,'마케팅 추진 전략',60,52,1100,47,28,P.white,true);
 tx(s,'게임의 관심을\n사업화 근거로',58,177,760,240,66,P.white,true);
 tx(s,'게임 체험 수요와 굿즈 구매 수요를\n구분하여 측정',63,493,690,100,28,P.white);
 [['SNS 운영','개발 쇼츠 / 순수 IP'],['게임 체험','데브로그 / 2장 데모'],['상품 검증','시장 조사 / 샘플'],['사업화','판매 / 창업지원']].forEach((v,i)=>{let y=175+i*111;tx(s,'0'+(i+1),872,y,75,44,26,P.white,true);tx(s,v[0],965,y,250,45,28,P.white,true);tx(s,v[1],872,y+49,345,48,21,P.white);});
}
// 04 / hero message with character turnaround across bottom-left.
{
 const s=page(4);tx(s,'홍보 대상과 메시지',60,46,1100,58,38,P.ink,true);
 tx(s,'멈춘 시간 속\n고양이 사수',57,151,747,170,62,P.red,true);
 tx(s,'시계판에 총탄을 배치하며 빌드를 완성하는\n로그라이크 액션',62,337,730,87,25,P.ink);
 pic(s,'03_turnaround.png',60,446,640,192,'contain');
 para(s,'액션 / 로그라이크 이용자','빌드 조합 / 타격감 / 극한 회피',820,157,394,25);
 para(s,'인디 게임 관심층','개선 전후 / 제작 과정',820,318,394,25);
 para(s,'캐릭터 / 굿즈 관심층','모자 / 붉은 스카프 / 회중시계',820,479,394,25);
 tx(s,'캐릭터와 전투 중심 공개 / 반전과 결말 공개 제외 제안',60,636,1100,30,18,P.gray);
}
// 05 / full two-tone platform comparison, no table grid.
{
 const s=page(5,P.ink);box(s,0,0,640,720,P.red);
 tx(s,'개발 로그 계정',59,59,520,53,30,P.white,true);tx(s,'순수 IP 계정',699,59,520,53,30,P.white,true);
 tx(s,'YouTube\nShorts',57,158,530,180,63,P.white,true);tx(s,'Instagram',696,191,530,100,61,P.white,true);
 [['주 3회','플레이 / 개선 전후 / 제작 과정','데모 / 데브로그 확인'],['주 2회','일상 / 표정 / 짧은 만화','저장 / 공유 / 상품 선호 응답']].forEach((v,i)=>{let x=60+i*640;tx(s,v[0],x,386,515,55,38,P.white,true);tx(s,v[1],x,469,516,68,24,P.white);tx(s,v[2],x,557,515,66,22,P.white);});
 tx(s,'플랫폼과 운영 주기는 제안 / 공통 게임명 / 계정별 링크 / 초기 게시물 3개씩',60,635,1156,32,17,P.white);
}
// 06 / screenshot and huge duration, horizontal three-beat storyboard.
{
 const s=page(6);title(s,'개발 로그 쇼츠');pic(s,'ui_cap/tut_dodge.png',60,155,560,315,'contain');
 tx(s,'15~40',706,174,506,108,91,P.red,true);tx(s,'초 / 초기 실험 범위',714,296,480,45,28,P.ink,true);
 tx(s,'주 3회 제안\n극한 회피 / 궁극기 / 빌드 / 가시성 개선',714,367,490,86,22,P.gray);
 [['01','첫 장면','완성된 액션 / 개선 결과'],['02','본문','개발 문제 한 가지 / 변화'],['03','마무리','데모 / 다음 개발 로그 안내']].forEach((v,i)=>{let x=60+i*394;tx(s,v[0],x,511,67,42,28,P.red,true);tx(s,v[1],x+78,511,290,42,27,P.ink,true);tx(s,v[2],x,573,365,59,22,P.ink);});
}
// 07 / merchandising image as editorial photograph, content in a white column.
{
 const s=page(7);pic(s,'marketing/merch_concept_v01.png',0,0,800,450,'cover');
 tx(s,'순수 IP\n콘텐츠',853,63,365,160,52,P.red,true);
 tx(s,'캐릭터의 매력과\n선호 축적',856,277,360,106,29,P.ink,true);
 tx(s,'굿즈 콘셉트 시안 / 실제 제작품 아님',60,459,725,25,15,P.gray);
 para(s,'일상과 감정','짧은 상황극 / 반복 가능한 시리즈',60,491,555,27);
 para(s,'상품 수요 조사','도안 / 상품 종류 / 가격 제시 설문',665,491,550,27);
 tx(s,'모자 / 스카프 / 시계 / 줄무늬 꼬리의 일관된 표현',60,628,1140,30,19,P.gray);
 s.speakerNotes.text+='\n굿즈 이미지는 콘셉트 시안이며 실제 제작품이 아님. 저장과 공유는 팬 반응, 구매 의향 및 실제 결제는 별도 집계.';
}
// 08 / demo number as the primary visual.
{
 const s=page(8);title(s,'itch.io와 커뮤니티 홍보');
 tx(s,'2',52,141,420,330,280,P.red,true);tx(s,'장까지 공개',78,475,400,62,38,P.ink,true);
 tx(s,'1장~2장 플레이 가능\n데모 범위 확정',81,558,410,75,24,P.gray);
 para(s,'itch.io 중심 페이지','소개 / 조작법 / 지원 환경 / 데모 / 피드백',579,173,630,27);
 para(s,'데브로그 주 1회 제안','변경점 / 실제 화면 / 플레이 차이 / 의견 요청',579,322,630,27);
 para(s,'커뮤니티 2곳 우선 운영','후보 3곳의 규칙 확인 / 관심사별 내용 편집',579,471,630,27);
 tx(s,'배포 점검: 2장 진행 / 데모 완료 안내 / 3장 이후 진입 차단',578,622,630,43,18,P.red,true);
}
// 09 / research brief with large count and four comparison themes.
{
 const s=page(9);title(s,'텀블벅 시장 조사');tx(s,'20',52,161,430,205,174,P.ink,true);
 tx(s,'비교 프로젝트',65,384,455,63,36,P.red,true);tx(s,'최근 12개월 우선\n부족 시 24개월로 확대',66,475,450,100,27,P.gray);
 [['대상','고양이 / 창작 IP / 인디 게임 굿즈'],['가격','일반 리워드 / 세트 / 배송비 / 얼리버드'],['성과','후원자 / 모금액 / 기존 팬층'],['제작 조건','제작 및 배송 일정 / 성공과 미달 사례']].forEach((v,i)=>{let y=178+i*112;tx(s,v[0],589,y,620,41,27,P.red,true);tx(s,v[1],589,y+51,620,50,23,P.ink);});
 tx(s,'조사 미실시 / 결과물: 원문 링크 / 품목별 가격 중앙값과 범위 / 사례 차이',60,637,1150,28,18,P.gray);
}
// 10 / editable price comparison laid out like a product catalogue.
{
 const s=page(10);title(s,'굿즈 후보와 가격 가설','설문용 제안 가격 / 배송비 별도 / 시장 조사와 제조사 견적 후 수정');
 const vals=[['입문','대표','세트'],['스티커 / 엽서 묶음','고양이 사수 아크릴 키링','키링 + 스티커 + 엽서'],['5,000~8,000원','10,000~15,000원','20,000~30,000원']];
 const t=s.tables.add({rows:3,columns:3,left:60,top:224,width:1158,height:261,columnWidths:[386,386,386],values:vals});
 t.borders.assign({fill:P.white,width:0});
 for(let r=0;r<3;r++)for(let c=0;c<3;c++){let z=t.getCell(r,c);z.fill=P.white;z.text.style={typeface:'Malgun Gothic',fontSize:r===0?38:r===1?21:29,color:r===2?P.red:P.ink,bold:r!==1,insets:{left:4,right:15,top:12,bottom:10}};}
 rule(s,60,506,1158);tx(s,'30건',58,540,330,90,67,P.red,true);tx(s,'가격을 제시한 유효 설문',412,544,790,53,31,P.ink,true);
 tx(s,'상품 이미지와 가격 함께 제시 / 지인 및 유입 채널 구분\n호감 투표와 구매 의향 구분 / 소규모 설문만으로 발주 확정 제외',415,599,790,65,19,P.gray);
}
// 11 / black production staircase.
{
 const s=page(11,P.ink);title(s,'샘플 제작과 본생산 발주','조사 / 견적 / 품질 / 수익성 / 재원을 확인한 뒤 생산 진행',P.white);
 [['상품 선정','시장 조사\n가격 설문'],['견적 비교','제조사 2~3곳\nMOQ / 납기'],['샘플 확인','인쇄 / 색상\n내구성 / 포장'],['판매 및 발주','판매 방식 / 결제\n생산 자금']].forEach((v,i)=>{let x=61+i*295,y=203+i*64;tx(s,'0'+(i+1),x,y,250,83,58,P.red,true);tx(s,v[0],x,y+96,264,48,29,P.white,true);tx(s,v[1],x,y+155,264,91,22,P.white);});
 tx(s,'본생산 조건: 품질 승인 / 양수의 기여액 / MOQ 충족 / 제작 및 배송 재원',60,629,1160,35,20,P.white,true);
}
// 12 / measurement funnel with separate evidence descriptions.
{
 const s=page(12);title(s,'마케팅 지표와 수집 방식','매주 같은 요일 집계 / 게시물 비교는 게시 후 7일 기준');
 [['인지','조회 / 도달 / 시청 유지'],['관심','저장 / 공유 / 외부 링크 클릭'],['체험','다운로드 / 유효 피드백'],['수요 / 판매','가격 설문 / 결제 / 정산 / 기여액']].forEach((v,i)=>{let w=475-i*65,x=60+(475-w)/2,y=207+i*96;box(s,x,y,w,76,[P.red,'#EF7C71','#F4A99F','#F9D5CF'][i]);tx(s,v[0],x+24,y+19,w-48,45,27,i<2?P.white:P.ink,true);tx(s,v[1],605,y+18,605,57,25,P.ink);});
 tx(s,'다운로드와 실제 플레이 / 팔로워 합계와 고유 고객 수 구분',61,614,1155,32,22,P.red,true);
 tx(s,'유입을 연결해 측정하지 못하면 채널별 다운로드 전환율 산출 제외',61,646,1155,25,17,P.gray);
}
// 13 / full red target spread.
{
 const s=page(13,P.red);title(s,'첫 8주 운영 목표','실적이나 업계 기준이 아닌 초기 운영 가안',P.white);
 [['24','개발 쇼츠'],['16','IP 게시물'],['8','데브로그']].forEach((v,i)=>{let x=58+i*393;tx(s,v[0],x,207,350,170,143,P.white,true);tx(s,v[1],x+4,397,340,53,31,P.white,true);});
 tx(s,'다운로드 100회 / 유효 피드백 10건',62,506,1135,45,28,P.white,true);
 tx(s,'비교 프로젝트 20건 / 제조사 견적 2~3곳 / 유효 설문 30건',62,565,1140,42,24,P.white);
 tx(s,'조회와 팔로워 목표는 첫 2주 측정 후 설정 / 데모 목표는 배포일부터 측정',62,628,1140,30,18,P.white);
}
// 14 / horizontal roadmap, six phases with alternating blocks.
{
 const s=page(14);title(s,'실행 일정','준비 완료 후 첫 게시 주를 1주차로 설정 / 샘플과 펀딩 납기에 따라 조정');
 const a=[['준비','계정 / 소개 페이지\n초기 콘텐츠','계정 2개\n기록 양식'],['1~2주','정기 게시 / 홍보 시험\n데모 공개 준비','초기 반응\n실제 운영 시간'],['3~4주','데모 개선\n텀블벅 비교 조사','피드백 반영\n사례 20건'],['5~6주','상품 시안 / 설문\n견적 / 샘플','가격 및\n제작 조건'],['7~8주','샘플 확인 / 결과 정리\n판매 검토','8주 보고\n사업화 증빙'],['9주 이후','조건 충족 시 판매\n생산 / 지원 신청','결제 / 정산\n배송']];
 a.forEach((v,i)=>{let x=60+i*195;tx(s,v[0],x,221,183,53,29,P.red,true);box(s,x,299,177,8,i%2?P.ink:P.red);tx(s,v[1],x,347,178,101,21,P.ink,true);tx(s,v[2],x,496,178,92,21,P.gray);});
 tx(s,'창업지원 공고 확인과 증빙 축적은 1주차부터 병행',60,631,1150,33,22,P.ink,true);
}
// 15 / native doughnut for budget, financial method in notes and on slide.
{
 const s=page(15);title(s,'초기 검증 예산','첫 8주 현금 예산 상한 제안 / 실제 견적 및 집행 승인액 아님');
 s.charts.add('doughnut',{position:{left:40,top:195,width:540,height:410},title:'검증 예산 구성 (만원)',titleTextStyle:{typeface:'Malgun Gothic',fontSize:19,color:P.ink},categories:['콘텐츠 보조','샘플 / 배송','광고 테스트','예비비'],series:[{name:'배정 가안',values:[10,20,10,20],points:[{idx:0,fill:P.red},{idx:1,fill:P.ink},{idx:2,fill:'#B7D8CD'},{idx:3,fill:'#E7E8E8'}]}],doughnutOptions:{holeSize:69,firstSliceAngle:270},hasLegend:false,dataLabels:{showValue:false,showPercent:false},chartFill:P.white,chartLine:{fill:'none',width:0},plotAreaFill:P.white});
 tx(s,'60',200,359,220,99,71,P.ink,true).text.alignment='center';tx(s,'만원',200,450,220,39,25,P.gray).text.alignment='center';
 [['콘텐츠 보조 / 소품','10만원',P.red],['굿즈 샘플 / 배송','20만원',P.ink],['소액 광고 테스트','10만원','#B7D8CD'],['예비비','20만원','#E7E8E8']].forEach((v,i)=>{let y=223+i*73;box(s,662,y+8,22,22,v[2]);tx(s,v[0],707,y,344,40,24,P.ink);tx(s,v[1],1084,y,130,42,25,P.ink,true);});
 tx(s,'건당 기여액 = 수입 − (제작 + 포장 + 배송 + 수수료 + 변동비)',658,537,560,61,19,P.ink,true);
 tx(s,'손익분기 수량 = 고정비 ÷ 양수의 건당 기여액 / 올림 / MOQ 별도',658,602,560,59,18,P.gray);
 tx(s,'인건비 / 장비 / 외주 / 본생산비 별도',61,632,557,31,17,P.gray);
}
// 16 / evidence dossier, three distinct business cases.
{
 const s=page(16);tx(s,'창업지원\n연계',57,75,480,176,65,P.red,true);
 tx(s,'게임과 캐릭터 IP의\n사업화 가능성을\n검증 자료로 설명',63,343,465,167,31,P.ink,true);
 const a=[['시장','고객과 수요 / 고객 확보','콘텐츠 반응 / 유입 링크 / 설문 원본 / 플레이 피드백'],['제품','경쟁력 / 수익 모델','데모 / 개발 개선 / 견적 / 가격 검증 / 결제 / 기여액'],['실행','운영과 제작 역량','정기 운영 / 피드백 반영 / 제작 및 납기 관리']];
 a.forEach((v,i)=>{let y=105+i*170;tx(s,v[0],599,y,600,46,36,P.ink,true);tx(s,v[1],602,y+58,600,37,24,P.red,true);tx(s,v[2],602,y+105,610,64,21,P.gray);});
 tx(s,'사업자 상태 / 해당 연도 공고 / 신청 자격 / 지정 제출 양식 확인',61,632,1157,34,20,P.gray);
}
// 17 / closing action spread with short ordered tasks.
{
 const s=page(17,P.red);tx(s,'다음 실행',59,49,1120,53,30,P.white,true);
 tx(s,'계정 개설과\n측정 준비부터',56,158,742,212,72,P.white,true);
 tx(s,'데모 공개 범위는 2장까지 확정\n운영 세부안은 실행 시 조정',63,472,690,98,27,P.white);
 [['계정과 담당','YouTube / Instagram 가안'],['홍보 자료','초기 게시물 / 2장 데모 점검'],['측정과 조사','기록 / 커뮤니티 / 텀블벅'],['상품화와 지원','견적 / 샘플 / 자금 / 공고']].forEach((v,i)=>{let y=165+i*112;tx(s,'0'+(i+1),866,y,74,39,24,P.white,true);tx(s,v[0],964,y,251,42,25,P.white,true);tx(s,v[1],867,y+52,349,45,19,P.white);});
}
// 18 / references with ample editorial whitespace.
{
 const s=page(18);title(s,'참고 자료와 적용 기준','외부 자료 확인일 2026.11.30 / 운영 수치와 가격은 제안값');
 para(s,'프로젝트 원문','11:59 마케팅 계획서 Ver01\n기존 컨셉 기획서 / 개발 자료',60,225,535,30);
 para(s,'itch.io 공식 안내','검색 노출 / 공개 데브로그\n조회 및 다운로드 분석',670,225,545,30);
 para(s,'텀블벅 공식 도움말','개설 시 요금제 / 수수료\n정산 조건 재확인',60,437,535,30);
 para(s,'창업진흥원 공식 안내','예비창업 / 초기창업패키지\n해당 연도 공고 확인',670,437,545,30);
}

console.log('Redesigned',p.slides.items.length,'slides');
const candidate=BUILD+'/candidate.pptx';await(await PresentationFile.exportPptx(p)).save(candidate);
const renderOnly=process.env.RENDER_SLIDES?.split(',').map(Number);
for(let i=0;i<p.slides.items.length;i++){if(renderOnly&&!renderOnly.includes(i+1))continue;const b=await p.export({slide:p.slides.items[i],format:'png',scale:1.25});await fs.writeFile(BUILD+`/slide-${String(i+1).padStart(2,'0')}.png`,new Uint8Array(await b.arrayBuffer()));}
const {finalizePresentation}=await import(pathToFileURL(SK+'/container_tools/artifact_tool_utils.mjs').href);
const result=await finalizePresentation({workspaceDir:ROOT,candidatePath:candidate,finalPath:OUT,pythonExecutable:R+'/python/python.exe',integrityValidatorPath:SK+'/container_tools/inspect_presentation_package_integrity.py',layoutValidatorPath:SK+'/container_tools/inspect_presentation_layout_geometry.py',layoutArgs:['--expected-slide-size-emu','12192000,6858000','--validate-heading-fit','--require-native-table-slide','10'],explicitTotalSlideCount:18,requiredNativeTableOwnerSlides:[10],requiredNativeChartOwnerSlides:[15],materializeLiteralChartWorkbooks:true,fontPolicy:{basis:'design',families:['Malgun Gothic']},verifyArtifactToolImport:true,receiptPath:BUILD+'/validation_revision2.json'});
console.log(JSON.stringify({finalPath:result.finalPath,bytes:result.byteCount,integrity:result.packageIntegrity.status,findings:result.presentationLayout.findingCount,chart:result.nativeChartValidation},null,2));
await fs.copyFile(OUT,ROOT+'/docs/마케팅/1159_마케팅_계획서_20261130_정승운_Ver02.pptx');
