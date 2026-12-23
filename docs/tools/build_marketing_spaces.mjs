// Live Spaces presentation callback / source: 1159_마케팅_계획서_20261130_Ver01.md
import {readFileSync} from 'node:fs';
const IMG='C:/Project/Cat_Tang/docs/images/';
const C={bg:'#17131F',fg:'#F3EDE2',muted:'#B7ACC5',gold:'#E0A63A',purple:'#3B2D5C',teal:'#70B8C8',red:'#DD626A'};
function text(s,t,x,y,w,h,size=25,color=C.fg,bold=false){
 const z=s.shapes.add({geometry:'textbox',position:{left:x,top:y,width:w,height:h},fill:'none',line:{fill:'none',width:0}});
 z.text=t;z.text.style={typeface:'Malgun Gothic',fontSize:size,color,bold,insets:0,verticalAlignment:'top'};return z;
}
function rect(s,x,y,w,h,fill){return s.shapes.add({geometry:'rect',position:{left:x,top:y,width:w,height:h},fill,line:{fill:'none',width:0}});}
function image(s,p,x,y,w,h,fit='cover'){return s.images.add({blob:new Uint8Array(readFileSync(IMG+p)),contentType:p.endsWith('.jpg')?'image/jpeg':'image/png',alt:p,position:{left:x,top:y,width:w,height:h},fit});}
function base(p,n,title,sub=''){
 const s=p.slides.add({width:1280,height:720});s.background.fill=C.bg;
 text(s,title,64,48,1152,68,42,C.fg,true);
 if(sub) text(s,sub,66,124,1148,48,21,C.muted);
 text(s,'11:59 / 마케팅 계획서',64,674,800,24,15,C.muted);
 text(s,String(n).padStart(2,'0'),1160,672,55,28,17,C.muted);
 s.speakerNotes.text='원문: C:/Project/Cat_Tang/docs/마케팅/1159_마케팅_계획서_20261130_Ver01.md\n데모 공개 범위: 2장까지 확정. SNS 플랫폼, 일정, 목표, 가격, 예산은 제안값. 텀블벅 비교 조사와 제조사 견적은 후속 실행 과제.';
 return s;
}
function rows(s,items,x=66,y=212,w=1120,gap=96){items.forEach(([head,body],i)=>{text(s,head,x,y+i*gap,w,36,27,C.gold,true);text(s,body,x,y+42+i*gap,w,52,23,C.fg);});}
function table(s,values,widths,x=64,y=200,h=340,size=23){
 const t=s.tables.add({rows:values.length,columns:values[0].length,left:x,top:y,width:widths.reduce((a,b)=>a+b,0),height:h,columnWidths:widths,values});
 t.borders.assign({fill:'#554760',width:0.8,style:'solid'});
 for(let r=0;r<values.length;r++) for(let c=0;c<values[r].length;c++){
  const z=t.getCell(r,c);z.fill=r===0?C.purple:C.bg;
  z.text.style={typeface:'Malgun Gothic',fontSize:size,color:r===0?C.gold:C.fg,bold:r===0||c===0,insets:{left:16,right:12,top:14,bottom:12},verticalAlignment:'middle'};
 }
 return t;
}
export async function build({presentation:p,input}){
 const {start,end}=input;
 if(p.slides.items.length!==start-1) throw new Error(`Expected ${start-1} slides, found ${p.slides.items.length}`);
 for(let n=start;n<=end;n++){
  let s;
  switch(n){
   case 2:
    s=base(p,n,'목차','게임과 IP의 반응을 확보하고, 상품화와 창업지원의 근거로 활용');
    [['01','추진 전략','게임 / IP / 고객'],['02','채널 운영','SNS 2개 / itch.io / 커뮤니티'],['03','굿즈 사업화','텀블벅 조사 / 가격 / 발주'],['04','성과 관리','지표 / 목표 / 실행 일정'],['05','창업지원 연계','예산 / 증빙 / 다음 실행']].forEach((a,i)=>{text(s,a[0],70,207+i*82,72,48,34,C.gold,true);text(s,a[1],167,210+i*82,355,44,28,C.fg,true);text(s,a[2],600,214+i*82,550,42,24,C.muted);});
    break;
   case 3:
    s=base(p,n,'마케팅 추진 전략','개발 기록과 캐릭터 콘텐츠를 함께 운영하는 단계별 검증');
    [['01','SNS 운영','개발 쇼츠 / 순수 IP'],['02','게임 체험','데브로그 / 2장 데모'],['03','상품 검증','시장 조사 / 샘플'],['04','사업화','판매 / 창업지원']].forEach((a,i)=>{let x=64+i*294;text(s,a[0],x,230,230,90,65,C.gold,true);text(s,a[1],x,342,260,48,31,C.fg,true);text(s,a[2],x,406,265,84,23,C.muted);});
    text(s,'게임 체험 수요와 굿즈 구매 수요를 구분하여 측정',65,560,1140,62,30,C.teal,true);
    break;
   case 4:
    s=base(p,n,'홍보 대상과 핵심 메시지','멈춘 시간 속 고양이 사수 / 시계판에 총탄을 배치하는 로그라이크 액션');
    image(s,'03_turnaround.png',740,198,475,390,'contain');
    rows(s,[['액션 / 로그라이크 이용자','빌드 조합 / 타격감 / 극한 회피'],['인디 게임 관심층','개선 전후 / 제작 과정 / 개발자의 선택'],['캐릭터 / 굿즈 관심층','모자 / 붉은 스카프 / 회중시계 / 꼬리']],66,210,645,132);
    text(s,'홍보 초기에는 캐릭터와 전투 중심 / 반전과 결말 공개 제외 제안',66,615,1145,38,20,C.muted);
    break;
   case 5:
    s=base(p,n,'전용 SNS 2개 운영','역할별 계정 2개 / 플랫폼과 운영 주기는 제안');
    table(s,[['구분','개발 로그 계정','순수 IP 계정'],['플랫폼 가안','YouTube Shorts','Instagram'],['주요 콘텐츠','플레이 / 개선 전후 / 제작','일상 / 표정 / 짧은 만화'],['게시 주기','주 3회','주 2회'],['유도 행동','데모 / 데브로그 확인','저장 / 공유 / 상품 선호 응답']],[230,461,461],64,196,370,23);
    text(s,'공통 게임명과 이미지 사용 / 계정별 링크 구분 / 초기 게시물 3개씩 준비',66,606,1130,45,22,C.teal,true);
    break;
   case 6:
    s=base(p,n,'개발 로그 쇼츠','15~40초를 초기 실험 범위로 설정 / 주 3회 제안');
    image(s,'ui_cap/tut_dodge.png',65,200,650,365,'contain');
    rows(s,[['첫 장면','완성된 액션 / 개선 결과 제시'],['본문','한 가지 개발 문제와 차이 설명'],['마무리','데모 / 다음 개발 로그 안내']],770,208,445,126);
    text(s,'소재: 극한 회피 / 궁극기 / 총탄 조합 / 가시성 개선 전후',66,601,1135,46,23,C.gold,true);
    break;
   case 7:
    s=base(p,n,'순수 IP 콘텐츠','게임 개발 설명과 구분하여 캐릭터의 매력과 선호 축적');
    image(s,'marketing/merch_concept_v01.png',64,196,640,360,'contain');
    rows(s,[['정기 시리즈','고양이 사수의 일상 / 감정 / 짧은 상황극'],['일관된 식별 요소','모자 / 스카프 / 시계 / 줄무늬 꼬리'],['수요 조사 연결','도안 선호 / 상품 종류 / 가격 제시 설문']],750,207,466,126);
    text(s,'이미지는 굿즈 콘셉트 시안 / 실제 제작품 아님',65,579,650,42,18,C.muted);
    text(s,'저장과 공유는 팬 반응 / 구매 의향과 실제 결제는 별도 집계',66,620,1135,38,22,C.teal,true);
    break;
   case 8:
    s=base(p,n,'itch.io와 커뮤니티 홍보','데모 공개 범위 확정: 1장~2장 / 2장까지 플레이 가능');
    image(s,'ch2/ch2_room.jpg',740,199,475,300,'contain');
    rows(s,[['itch.io 중심 페이지','소개 / 조작법 / 지원 환경 / 데모 / 피드백'],['데브로그 주 1회 제안','변경점 / 화면 / 플레이 차이 / 의견 요청'],['커뮤니티 2곳 우선 운영','후보 3곳의 규칙 확인 / 관심사별 내용 편집']],66,199,645,128);
    text(s,'배포 점검: 2장까지 진행 / 데모 완료 안내 / 3장 이후 진입 차단',66,611,1140,40,22,C.gold,true);
    text(s,'2장 비주얼 콘셉트',742,519,470,32,17,C.muted);
    s.speakerNotes.text+='\nitch.io 공개와 색인은 별도. 빈 소개 페이지만으로 게임 검색 노출을 전제하지 않으며 공개 데브로그부터 운영 가능. 공식 안내: https://itch.io/docs/creators/getting-indexed';
    break;
   case 9:
    s=base(p,n,'텀블벅 시장 조사','비교 프로젝트 20건 / 조사 미실시 / 성공 사례와 미달 사례 포함');
    table(s,[['조사 범위','비교 내용'],['대상','고양이 캐릭터 / 창작 IP / 인디 게임 굿즈'],['기간','최근 12개월 우선 / 부족 시 24개월'],['가격','일반 리워드 / 세트 / 배송비 / 얼리버드 구분'],['성과 및 조건','후원자 / 모금액 / 기존 팬층 / 제작과 배송 일정']],[265,887],64,198,360,23);
    text(s,'결과물: 원문 링크 20건 / 유사 품목별 가격 중앙값과 범위 / 사례 차이',66,588,1140,42,23,C.gold,true);
    text(s,'총모금액과 후원자 수로 개별 상품 판매가나 신규 IP 매출을 추정하지 않는 기준',66,637,1140,30,18,C.muted);
    break;
   case 10:
    s=base(p,n,'굿즈 후보와 가격 가설','설문용 제안 가격 / 배송비 별도 / 시장 조사와 제조사 견적 후 수정');
    table(s,[['구성','상품 후보','가격 가설'],['입문','스티커 / 엽서 묶음','5,000~8,000원'],['대표','고양이 사수 아크릴 키링','10,000~15,000원'],['세트','키링 + 스티커 + 엽서','20,000~30,000원']],[195,620,337],64,208,300,24);
    text(s,'유효 설문 30건',66,548,500,56,37,C.gold,true);
    text(s,'상품 이미지와 가격을 함께 제시 / 지인 및 유입 채널 구분',565,553,650,72,23,C.fg);
    text(s,'호감 투표와 구매 의향 구분 / 소규모 설문만으로 생산 수량 확정 제외',66,633,1140,30,18,C.muted);
    break;
   case 11:
    s=base(p,n,'샘플 제작과 본생산 발주','조사 / 견적 / 품질 / 수익성 / 재원을 확인한 뒤 생산 진행');
    [['1','상품 선정','시장 조사 / 가격 설문'],['2','견적 비교','제조사 2~3곳 / MOQ / 납기'],['3','샘플 확인','인쇄 / 색상 / 내구성 / 포장'],['4','판매 및 발주','판매 방식 / 결제 / 생산 자금']].forEach((a,i)=>{let y=207+i*94;text(s,a[0],66,y,66,58,40,C.gold,true);text(s,a[1],166,y+6,294,42,28,C.fg,true);text(s,a[2],514,y+8,700,42,25,C.muted);});
    text(s,'본생산 조건: 품질 승인 / 양수의 기여액 / MOQ 충족 / 제작 및 배송 재원',66,615,1140,42,22,C.teal,true);
    s.speakerNotes.text+='\nMOQ=최소 주문 수량. 펀딩 진행 시 모집액 / 결제액 / 정산액 구분. 제조사 지급 시점과 정산 시점을 비교. 텀블벅 시장 조사가 실제 펀딩 진행을 확정하는 것은 아님. 공식 도움말: https://help.tumblbug.com/ko';
    break;
   case 12:
    s=base(p,n,'마케팅 지표와 수집 방식','매주 같은 요일 집계 / 게시물 비교는 게시 후 7일 기준');
    table(s,[['단계','핵심 지표','확인할 내용'],['인지','조회 / 도달 / 시청 유지','어떤 소재가 관심을 유도하는가'],['관심','저장 / 공유 / 링크 클릭','추가 탐색이 발생하는가'],['체험','다운로드 / 유효 피드백','게임 체험 반응이 있는가'],['수요 / 판매','가격 설문 / 결제 / 정산 / 기여액','지출 의향과 실제 수익성']],[170,490,492],64,196,360,22);
    text(s,'다운로드와 실제 플레이 구분 / 계정 팔로워 합계와 고유 고객 수 구분',66,584,1140,40,22,C.gold,true);
    text(s,'유입을 연결해 측정할 수 없으면 채널별 다운로드 전환율 산출 제외',66,632,1140,35,20,C.muted);
    s.speakerNotes.text+='\n채널별 UTM 규칙과 링크 클릭 기록. UTM 자동 집계 지원 여부 확인. 광고 / 자연 유입 / 지인 응답 분리. 원본 / 수집 기간 / 중복 기준 보관. 공식 대시보드 안내: https://itch.io/docs/creators/getting-started';
    break;
   case 13:
    s=base(p,n,'첫 8주 운영 목표','실적이나 업계 기준이 아닌 초기 운영 가안');
    [['24','개발 쇼츠'],['16','IP 게시물'],['8','데브로그']].forEach((a,i)=>{let x=64+i*392;text(s,a[0],x,211,325,120,90,C.gold,true);text(s,a[1],x+3,342,325,48,28,C.fg,true);});
    table(s,[['검증 항목','초기 목표'],['체험','다운로드 100회 / 유효 피드백 10건'],['상품 조사','비교 프로젝트 20건 / 견적 2~3곳 / 설문 30건']],[245,907],64,442,154,22);
    text(s,'조회 / 팔로워 목표는 첫 2주 측정 후 설정 / 데모 목표는 배포일부터 측정',66,626,1140,38,20,C.muted);
    break;
   case 14:
    s=base(p,n,'실행 일정','초안 검수와 준비 완료 후 첫 게시 주를 1주차로 설정');
    table(s,[['기간','주요 실행','결과물'],['준비','계정 / 소개 페이지 / 초기 콘텐츠','계정 2개 / 기록 양식'],['1~2주','정기 게시 / 홍보 시험 / 데모 준비','초기 반응 / 실제 운영 시간'],['3~4주','데모 개선 / 텀블벅 비교 조사','피드백 반영 / 사례 20건'],['5~6주','상품 시안 / 설문 / 견적 / 샘플','가격 및 제작 조건'],['7~8주','샘플 확인 / 운영 결과 / 판매 검토','8주 보고 / 사업화 증빙'],['9주 이후','조건 충족 시 판매 / 생산 / 지원 신청','실제 결제 / 정산 / 배송']],[155,530,467],64,190,416,21);
    text(s,'샘플과 펀딩 납기에 따라 조정 / 창업지원 공고 확인은 1주차부터 병행',66,631,1140,35,20,C.muted);
    break;
   case 15:
    s=base(p,n,'초기 검증 예산과 가격 검토','첫 8주 현금 예산 상한 제안 / 실제 견적 및 집행 승인액 아님');
    table(s,[['항목','배정 가안'],['콘텐츠 보조 / 촬영 소품','10만원'],['굿즈 샘플 / 배송','20만원'],['소액 광고 테스트','10만원'],['예비비','20만원'],['합계','60만원']],[490,200],64,202,355,23);
    text(s,'건당 기여액',810,212,390,45,29,C.gold,true);
    text(s,'판매가 + 수취 배송비\n제작 / 포장 / 배송비 차감\n수수료 / 기타 변동비 차감',810,281,395,170,24,C.fg);
    text(s,'손익분기 수량',810,478,390,40,27,C.gold,true);
    text(s,'고정비 ÷ 양수의 건당 기여액\n소수점 올림 / MOQ 별도 검토',810,533,395,92,23,C.fg);
    text(s,'인건비 / 신규 장비 / 외주 / 본생산비 별도 / 광고는 측정 경로 확보 후 검토',66,635,1140,32,18,C.muted);
    break;
   case 16:
    s=base(p,n,'창업지원 연계','게임과 캐릭터 IP의 사업화 가능성을 실제 검증 자료로 설명');
    table(s,[['설명할 내용','축적할 증빙'],['고객과 수요','콘텐츠 반응 / 설문 원본 / 플레이 피드백'],['제품 경쟁력','실제 화면 / 데모 / 개발 개선 이력'],['고객 확보','채널별 링크 클릭 / 체험 / 구매 측정'],['수익 모델','제조사 견적 / 가격 검증 / 결제 / 정산 / 기여액'],['실행 역량','정기 운영 / 피드백 반영 / 제작 및 납기 관리']],[255,897],64,195,373,22);
    text(s,'사업자 상태와 해당 연도 공고 기준으로 신청 사업 / 자격 / 제출 양식 확인',66,598,1140,44,22,C.gold,true);
    text(s,'발표용 PPT와 실제 지원사업의 지정 신청서는 구분하여 준비',66,643,1140,26,18,C.muted);
    s.speakerNotes.text+='\n특정 사업의 선정 가능성이나 접수일은 확정하지 않음. 예비창업패키지: https://www.kised.or.kr/menu.es?mid=a10205010000 / 초기창업패키지: https://www.kised.or.kr/menu.es?mid=a10205020000';
    break;
   case 17:
    s=base(p,n,'다음 실행','데모 공개 범위는 2장까지 확정 / 운영 세부안은 실행 시 조정');
    rows(s,[['계정과 담당 확정','YouTube 개발 로그 / Instagram IP 계정 가안 검토'],['홍보 자료 준비','초기 게시물 3개씩 / 소개 페이지 / 2장 데모 배포 점검'],['측정과 조사 시작','주간 기록 / 커뮤니티 규칙 확인 / 텀블벅 사례 수집'],['상품화와 지원사업 준비','견적 / 샘플 / 자금 계획 / 사업자 상태와 공고 확인']],66,204,1130,106);
    break;
   case 18:
    s=base(p,n,'참고 자료와 적용 기준','외부 자료 확인일 2026.11.30 / 운영 수치와 가격은 제안값');
    rows(s,[['프로젝트 원문','11:59 마케팅 계획서 Ver01 / 기존 컨셉 기획서 / 개발 자료'],['itch.io 공식 안내','검색 노출과 공개 데브로그 / 대시보드의 조회 및 다운로드 분석'],['텀블벅 공식 도움말','프로젝트 개설 시 요금제 / 수수료 / 정산 조건 재확인'],['창업진흥원 공식 안내','예비창업패키지 / 초기창업패키지 / 해당 연도 공고 확인']],66,201,1130,105);
    s.speakerNotes.text+='\nhttps://itch.io/docs/creators/getting-indexed\nhttps://itch.io/docs/creators/getting-started\nhttps://help.tumblbug.com/ko\nhttps://www.kised.or.kr/menu.es?mid=a10205010000\nhttps://www.kised.or.kr/menu.es?mid=a10205020000\n굿즈 콘셉트 이미지: built-in image_gen 생성. 실제 제작품이 아닌 시안. 참고 캐릭터: docs/images/01_keyart.png. 이미지 프롬프트: docs/images/marketing/image_prompt.txt';
    break;
   default: throw new Error('Unknown slide '+n);
  }
 }
 return {slideCount:p.slides.items.length,added:[start,end]};
}
