// 직접 눌러 보는 도트 시안. 숫자는 예시이고 저장하지 않는다.
const G=(()=>{
const $=q=>document.querySelector(q),won=n=>Math.round(n).toLocaleString('ko-KR')+' G'
const im=(n,c='',s=1)=>{const a=ART[n];return `<img class="${c}" src="${a[0]}" width="${a[1]*s}" height="${a[2]*s}" alt="" draggable="false">`}
const P=p=>p?`data-p="${p}"`:''
const NAME='우유 달걀 꿀 밀 딸기 당근 커피콩 찻잎 카카오 버터 우유크림 치즈'.split(' ').concat('소금빵','치즈 소금빵','슈크림빵')
const FLOOR=['T3','T2','T1','1F','B1','B2','B3'],OPEN=['T1','1F','B1']
const PLACE=[['pot','조리실','kitchen'],['wheat','밭','farm'],['cow','목장','pasture']]
let S
const fresh=()=>({gold:428400,clock:870,day:12,phase:'open',place:'cafe',floor:'1F',win:null,card:null,talk:null,ask:null,
 cap:999,stock:[999,52,31,96,61,44,88,22,9,18,6,0,24,0,12],
 slot:{f1:{n:'1번',item:3,t:18,dur:30,y:1},f2:{n:'2번',item:4,t:9,dur:30,y:1},f3:{n:'3번',item:6,t:20,dur:60,y:3,care:40},f4:{n:'4번',item:null,t:0,dur:30,y:1},r1:{n:'1번',item:0,t:0,dur:30,y:1},r2:{n:'2번',item:0,t:0,dur:30,y:1},r3:{n:'3번',item:1,t:30,dur:30,y:1},r4:{n:'4번',item:2,t:23,dur:45,y:1}},
 staff:[{n:'하나',p:1,at:'f12',job:'밭'},{n:'두리',p:4,at:'f34',job:'밭'},{n:'세찌',p:3,at:'r12',job:'목장'},{n:'네찌',p:5,at:'butter',job:'조리실'}],
 bonus:true,butter:12,cheese:0,oven:{o1:42,o2:90},rack:[6,3],
 furn:[{id:'o1',im:'oven',n:'오븐 1',x:58,y:134},{id:'o2',im:'oven',n:'오븐 2',x:140,y:134},{id:'kio',im:'kiosk',n:'키오스크',x:372,y:118},{id:'k1',im:'rack',n:'진열대 1',x:70,y:222},{id:'k2',im:'rack',n:'진열대 2',x:150,y:222}],
 spare:1,ghost:null,sel:{item:0,slot:'f4',seed:7,staff:2,to:'cheese',shop:0,book:1,cv:0},tab:{tablet:'밭',storage:'원재료',shop:'재료',ttol:'가구',furn:'전체',mat:'일반재료',mc:'기본'},
 vend:6,cart:0,seen:{},mk:8,acc:[0],
 news:0,lab:{pick:[],hot:true,ticket:2,msg:''},from:null,bk:'재료',sk:null,skp:0,skin:{},own:{},rv:[],rvs:null,rlog:[],chat:[[0,'안녕! 오늘은 밭을 먼저 둘러봤어.'],[0,'밭 4번이 비어 있네. 뭘 심을까?']],
 cv:[{n:'다솜',p:0,job:'조리실',was:'동네 빵집 2년',say:'빵 냄새가 좋아서 지원했어요!'},{n:'여름',p:2,job:'밭',was:'텃밭 가꾸기 3년',say:'아침 일찍 일어나는 건 자신 있어요.'},{n:'이루',p:3,job:'목장',was:'처음이에요',say:'소를 정말 좋아해요. 배우면서 할게요!'}],
 mc:{add:{},done:[],sel:0,aim:false,order:0,drink:null,hot:false,bl:1,tp:1,pick:[],msg:''}})
const TO={f12:'밭 1, 2번',f34:'밭 3, 4번',r12:'목장 1, 2번',r34:'목장 3, 4번',cheese:'치즈공방',butter:'버터·크림 공방',rest:'쉬는 중'}
const who=k=>S.staff.find(s=>s.at===k),crew=id=>who(id[0]+(+id[1]<3?'12':'34'))
const st=id=>{const s=S.slot[id];return s.item==null?'empty':S.stock[s.item]>=S.cap?'full':s.t>=s.dur&&!crew(id)?'ready':'grow'}
const left=s=>'0:'+String(Math.max(0,Math.ceil((s.dur-s.t)/(s.care>0?2:1)))).padStart(2,'0')
const time=()=>String(Math.floor(S.clock/60)).padStart(2,'0')+':'+String(Math.floor(S.clock%60/10)*10).padStart(2,'0')
const btn=(t,a,c='',p='')=>`<button class="bt f-btn${c}" ${a?`data-a="${a}"`:''} ${P(p)}>${t}</button>`
const SKIN={counter:['계산대','counter'],oven:['오븐','oven'],stairs:['계단실','stairs'],door:['출입구','door'],post:['우편함','post'],desk:['연구대','desk'],kiosk:['키오스크','kiosk']}
const cus=(k,id=k)=>btn('커스텀',`skin:${k}:${id}`),sk=id=>S.skin[id]?'sk'+S.skin[id]:''
const xb=(p='')=>`<button class="x f-red" data-a="close" aria-label="닫기" ${P(p)}>${im('x')}</button>`
const rw=(a,b,c='')=>`<div class="rw"><span>${a}</span><b class="${c}">${b}</b></div>`
const bar=(id,v,c='')=>`<span class="bar ${c}"><i ${id?`data-bar="${id}"`:''} style="width:${Math.min(100,v*100)}%"></i></span>`
const emo=(h,c='bub')=>`<span class="emo f-${c}">${h}</span>`
// 바닥 위 물건: 그림, 말풍선 아이콘, 막대, 이름(마우스를 올리면)
const ob=(id,x,y,pic,n,o={})=>`<button class="ob ${o.c||''} ${S.card===id?'on':''}" style="left:${x}px;top:${y}px;z-index:${o.z||1}" data-a="${o.a||'card:'+id}" data-id="${id}" aria-label="${n}" ${P(o.p)}><span class="w"><span class="pic" style="display:block">${pic}</span>${o.e||''}${o.b||''}</span><span class="tip f-tag">${n}</span></button>`
const lockb=(x,y,w,h,t,a,p)=>`<button class="lockb" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px" data-a="${a}" ${P(p)}>${im('lock')}${t}</button>`
const hud=()=>`<button class="hud f-wood" data-a="card:lv" data-id="lv" style="left:4px" ${P(8)}>${im('star')}2${`<span style="width:42px">${bar('',.62,'y')}</span>`}</button>
<button class="hud f-wood" data-a="card:day" data-id="day" style="left:84px" ${P(9)}>${im('m_sun')}봄 ${S.day}일 <span id="clk">${time()}</span></button>
<button class="hud f-go" data-a="card:open" data-id="open" style="left:200px;color:#fffdf0" ${P(10)}>${im('cup')}영업 중 <span style="width:46px">${bar('day',(S.clock-540)/720)}</span></button>
<button class="hud f-wood" data-a="card:gold" data-id="gold" style="right:4px" ${P(11)}>${im('m_coin')}<span id="gold">${won(S.gold)}</span></button>`
const talk=()=>{const t=S.talk;return t?`<div class="talk f-bub" style="left:${t.x}px;top:${t.y}px">${t.h}</div>`:''}
// 어느 층에나 있는 고정 시설: 계산대, 계단실, 출입구, 우편함
const hole=(w,h)=>`<span style="display:block;width:${w}px;height:${h}px"></span>`
const place4=(a,edit,only)=>[['stairs',435,0,55,84,'계단실',16,2],['counter',186,65,145,26,'계산대',15,3],['door',206,338,0,0,'출입구',17,1],['post',14,262,0,0,'우편함',18,306]].filter(v=>!only||only.includes(v[0])).map(([id,x,y,w,h,n,p,z])=>ob(id,x,y,w&&!S.skin[id]?hole(w,h):im(id,sk(id)),n,{p:edit?'':p,z,...edit?{a}:{},e:id==='post'&&inbox().length&&!edit?emo(im('mail')):''})).join('')
const SCENE={
cafe(){const edit=S.win==='place';const f=S.furn.map(o=>{const i=+o.id[1]-1;let q={z:Math.round(o.y+ART[o.im][2])};if(o.id[0]==='o')q=i?{...q,p:'',e:S.stock[11]?'':emo(im('i11')+im('bang'),'buby'),b:S.stock[11]?bar('o2',S.oven.o2/90,'y'):''}:{...q,p:1,e:'',b:bar('o1',S.oven.o1/90,'y')};else if(o.im==='rack')q={...q,p:o.id==='k1'?3:'',b:bar('',(S.rack[i]??0)/6)};else q.p=2
 if(edit)q={z:q.z,p:o.id==='o1'?2:'',a:'grab:'+o.id};if(S.ghost?.id===o.id)return '';return ob(o.id,o.x,o.y,im(o.im,sk(o.id)),o.n,q)}).join('')
 const fix=place4('no:옮길 수 없는 시설이에요',edit)
 // 음료: 계산대에서 주문하고 옆 픽업대에서 받는다. 빵: 진열대에서 골라 키오스크에서 산다
 const ppl=edit?'':ob('pick',290,48,`<span class="pkup"><span id="pkc">${im('d1')}</span></span><span class="pkt f-tag">픽업</span>`,'음료 픽업대',{p:5,a:'card:counter',z:4,b:bar('mk',0,'y')})
 +ob('g3',212,72,im('p4'),'주문하는 손님',{p:4,a:'guest:g3',c:'idle',z:114})+ob('g2',328,74,im('p3'),'음료를 기다리는 손님',{a:'guest:g2',c:'idle',z:116,e:emo(im('d1'))})
 +ob('g1',405,124,im('p2'),'빵을 사는 손님',{a:'guest:g1',c:'idle',z:168,e:emo(im('i12'))})+ob('g4',278,232,im('p0'),'손님',{a:'guest:g4',z:274})
 return `background:url(bg_cafe.png)`+'|'+(edit?`<div class="cellg"></div><div class="bad" style="left:0;top:96px;width:491px;height:24px" ${P(3)}></div>`:'')+fix+f+ppl
 +[[300,246,'tbl'],[396,220,'tbl2'],[396,290,'tbl']].map(([x,y,n],i)=>`<div class="ob" style="left:${x}px;top:${y}px;z-index:${y+34}">${im(n)}</div>`).join('')
 +[[380,226],[444,226],[380,296],[444,296],[348,252]].map(([x,y])=>`<div class="ob" style="left:${x}px;top:${y}px;z-index:${y+20}">${im('chair')}</div>`).join('')+(edit?ghost():hud())},
terrace(){return 'background:url(bg_terrace.png)|'+ob('vend',90,120,im('vend'),'자판기',{p:1,b:bar('',S.vend/20)})+ob('cart',170,128,im('cart'),'포장마차',{p:2,e:S.cart?'':emo(im('m_box')+im('bang'),'buby'),b:bar('',S.cart/20,'rd')})+ob('t1',338,124,'<span style="display:block;width:128px;height:80px"></span>','테이블',{p:3})+ob('tg1',300,230,im('p2'),'손님',{p:4,a:'guest:tg1',c:'idle'})+ob('tg2',250,252,im('p5'),'손님',{a:'guest:tg2',c:'idle'})+hud()},
kitchen(){const b=who('butter'),c=who('cheese');return 'background:url(bg_kitchen.png)|'+place4('',0,['stairs'])
 +ob('butter',46,128,im('butter'),'버터·크림 공방',{p:1,z:188,a:'bonus',e:S.bonus?emo(im('i9')+'+2'+im('star'),'buby'):'',b:bar('butter',S.butter/45),c:S.bonus?'hop':''})+(b?ob('n1',112,146,im('p'+b.p),b.n,{z:189,a:'crew:'+b.n,c:'idle'}):'')
 +ob('cheese',182,128,im('cheese'),'치즈공방',{p:2,z:188,a:c?'card:cheese':'send:cheese',e:c?'':emo(im('who')+im('bang'),'buby'),b:c?bar('cheese',S.cheese/45):''})+(c?ob('n2',248,146,im('p'+c.p),c.n,{z:189,a:'crew:'+c.n,c:'idle'}):'')
 +ob('mill',330,128,im('mill','sil2'),'맷돌 공방',{p:3,z:188,e:emo(im('lock'))})
 +ob('desk',178,254,im('desk',sk('desk')),'레시피 연구 작업대',{p:4,z:310,e:emo(im('m_book')+S.lab.ticket)})+hud()},
farm(){const pos={f1:[46,88],f2:[198,88],f3:[352,80],f4:[46,206]};const tree=im('coffee')
 return 'background:url(bg_farm.png)|'+Object.keys(pos).map(k=>{const s=S.slot[k],z=st(k),t=['','','','wheat','berry','carrot','coffee','tea','cacao'][s.item],tr=s.item>=6
 const pic=s.item==null?im('soil'):tr?`<span style="display:grid;grid-template-columns:40px 40px;height:74px">${im(t).repeat(4)}</span>`:im(t)
 return ob(k,...pos[k],pic,s.item==null?'빈 밭':NAME[s.item],{p:k[1],a:z==='empty'?'plant:'+k:z==='ready'?'harvest:'+k:'card:'+k,c:s.item==null?'':'sway',e:z==='empty'?emo(im('plus')):z==='full'?emo(im('m_box')+im('bang'),'buby'):z==='ready'?emo(im('i'+s.item),'buby'):s.care>0?emo(im('up2')):'',b:z==='grow'?bar(k,s.t/s.dur):''})}).join('')
 +lockb(198,202,86,56,'250,000 G','buy:250000:밭 5번',5)+lockb(352,202,80,56,'','no:5번을 먼저 열어 주세요','')
 +[['f12',148,150,6],['f34',304,160,'']].map(([k,x,y,p])=>who(k)?ob('c'+k,x,y,im('p'+who(k).p),who(k).n,{p,a:'crew:'+who(k).n,c:'idle'}):'').join('')+hud()},
pasture(){const pos={r1:[90,120],r2:[186,150],r3:[332,112],r4:[106,226]},pic={r1:'cow',r2:'cow2',r3:'hen',r4:'hive'}
 return 'background:url(bg_pasture.png)|'+Object.keys(pos).map(k=>{const s=S.slot[k],z=st(k);return ob(k,...pos[k],im(pic[k]),['젖소','젖소','닭','벌통'][k[1]-1],{p:{r1:1,r3:2,r4:3}[k],a:z==='ready'?'harvest:'+k:'card:'+k,c:z==='ready'?'hop':z==='grow'?'idle':'',e:z==='full'?emo(im('m_box')+im('bang'),'buby'):z==='ready'?emo(im('i'+s.item)+'+1','buby'):!crew(k)?emo(im('who')):'',b:z==='grow'?bar(k,s.t/s.dur):''})}).join('')
 +lockb(310,210,96,60,'350,000 G','buy:350000:목장 5번',5)+[['r12',150,184,4],['r34',280,150,'']].map(([k,x,y,p])=>who(k)?ob('c'+k,x,y,im('p'+who(k).p),who(k).n,{p,a:'crew:'+who(k).n,c:'idle',e:k==='r12'&&st('r1')==='full'?emo(im('zzz')):''}):'').join('')+hud()}}
function ghost(){const g=S.ghost;if(!g)return '';const a=ART[g.im],ok=canPut(g)
 return `<div style="position:absolute;left:${g.x}px;top:${g.y}px;width:${Math.ceil(a[1]/24)*24}px;height:${Math.ceil(a[2]/24)*24}px;background:${ok?'#8fce4299':'#d8432f99'};z-index:380" ${P(1)}><div style="position:absolute;left:${(Math.ceil(a[1]/24)*24-a[1])/2|0}px;bottom:2px;translate:0 -3px">${im(g.im)}</div></div>
 <div class="card f-wood" style="left:${Math.min(300,Math.max(6,g.x-40))}px;top:${g.y>230?g.y-56:g.y+56}px;width:182px" ${P(4)}><h3>${g.n}</h3><div class="bs">${btn('여기에 놓기','put',ok?'g':'d')+btn('취소','drop')}</div></div>`}
const hit=(a,b)=>a.x<b.x+ART[b.im][1]&&a.x+Math.ceil(ART[a.im][1]/24)*24>b.x&&a.y<b.y+ART[b.im][2]&&a.y+Math.ceil(ART[a.im][2]/24)*24>b.y
const TBL=[{im:'post',x:14,y:262},{im:'door',x:206,y:338},{im:'tbl',x:300,y:246},{im:'tbl',x:396,y:220},{im:'tbl',x:396,y:290}]
const canPut=g=>g.y>=120&&g.x+ART[g.im][1]<=486&&g.y+ART[g.im][2]<=360&&![...S.furn.filter(f=>f.id!==g.id),...TBL].some(f=>hit(g,f))
// 카드 내용: [제목, 상태 한 줄, 나쁨 여부, 줄, 버튼, 핀]
const CARD={
o1:()=>['오븐 1',`소금빵 굽는 중 · <span data-t="o1"></span>`,0,[['한 번에','4개 (트레이 2/3)'],['버터',S.stock[9]+'개'],['판매가','3,500 G']],btn('빵 바꾸기','no:다음 굽기부터 바뀌어요','g')+btn('트레이 +1','buy:130000:트레이')+cus('oven','o1'),19],
o2:()=>['오븐 2',S.stock[11]?'치즈 소금빵 굽는 중':'치즈가 모자라서 쉬는 중',!S.stock[11],[['한 번에','4개 (트레이 2/3)'],['치즈',S.stock[11]+'개']],btn('조리실로 가기','go:kitchen','g')+cus('oven','o2')],
counter:()=>['계산대','<span data-t="mk"></span>',0,[['오늘 음료','96잔'],['매출','504,000 G'],['품절','없음']],btn('재료 보기','win:storage','g')+cus('counter')],
stairs:()=>['계단실','다른 층으로 갈 수 있어요',0,[['지금',S.place==='kitchen'?'조리실':S.floor]],btn('층 이동','win:move','g')+cus('stairs')],
door:()=>['출입구','손님이 드나드는 곳',0,[['지금 손님','4명']],cus('door')],
post:()=>['우편함',inbox().length?`새 배달 요청 ${inbox().length}건`:'새 편지가 없어요',0,[['진행 중',going().length+'건']],btn('배달 요청 보기','win:quest','g')+cus('post')],
desk:()=>['레시피 연구 작업대','새 음료를 찾는 곳',0,[['연구권',S.lab.ticket+'장']],(S.lab.ticket?btn('연구하기','full:lab','g'):btn('연구권 사기','tkt','g'))+cus('desk')],
kio:()=>['키오스크','빵을 자동으로 파는 중',0,[['오늘 빵','48개'],['매출','152,000 G'],['진열된 빵',S.rack.reduce((a,b)=>a+b,0)+'개']],btn('빵 보기','bread','g')+cus('kiosk','kio')],
vend:()=>['자판기','파는 중',0,[['재고',S.vend+'/20개'],['오늘','14개 · 14,000 G']],btn('재고 채우기','fill:vend','g')],
cart:()=>['포장마차',S.cart?'파는 중':'재고가 없어요',!S.cart,[['재고',S.cart+'/20개'],['기다리는 손님','2명']],btn('재고 채우기','fill:cart','g')],
t1:()=>['테이블 2개','2자리 비어 있음',0,[['좌석','4개'],['예약','1명']],btn('옮기기','win:place')],
butter:()=>['버터·크림 공방','버터 만드는 중',0,[['버터',S.stock[9]+' / 목표 40'],['우유',S.stock[0]+'개'],['담당',who('butter')?.n||'없음']],btn('만들 것','no:버터와 우유크림 중에 골라요','g')+btn('목표','no:10개씩 올리고 내려요'),5],
cheese:()=>['치즈공방','치즈 만드는 중',0,[['치즈',S.stock[11]+'개'],['우유',S.stock[0]+'개'],['담당',who('cheese')?.n||'없음']],btn('우유 보기','item:0','g')],
mill:()=>['맷돌 공방','아직 잠겨 있어요',0,[['만드는 것','팥앙금 외 2개'],['여는 비용','600,000 G']],btn('열기','buy:600000:맷돌 공방',S.gold<6e5?'d':'g')],
lv:()=>['카페 2단계','3단계까지 38%',0,[['다음에 열리는 것','오븐 1대 더']],''],
day:()=>[`봄 ${S.day}일`,'여름까지 '+(28-S.day)+'일',0,[['봄 효과','초기값 표를 따름']],''],
open:()=>['영업 중','21:00에 문을 닫아요',0,[['남은 시간',`${Math.floor((1260-S.clock)/60)}시간 ${Math.floor((1260-S.clock)%60)}분`]],btn('마감으로 넘기기 (시안용)','settle')],
gold:()=>['오늘의 골드',won(S.gold),0,[['오늘 매출','656,000 G'],['쌓인 급여','253,000 G','r'],['밀린 급여','없음']],'']}
function slotCard(k){const s=S.slot[k],z=st(k),c=crew(k),r=k[0]==='r';return [`${r?'목장':'밭'} ${s.n} · ${NAME[s.item]}`,z==='full'?'창고가 가득 차서 쉬는 중':`<span data-t="${k}"></span> 뒤 +${s.y*(c?2:1)}`,z==='full',[['창고',`<span data-n="${s.item}">${S.stock[s.item]}</span> / ${S.cap}`],['담당',c?c.n+' Lv2':'없음',c?'':'r']],z==='full'?btn('창고 보기','item:'+s.item,'g')+btn('바꾸기','slot:'+k):!c?btn('직원 배정','send:'+k[0]+(+k[1]<3?'12':'34'),'g')+btn('바꾸기','slot:'+k):s.care>0?btn(`<span data-t="care-${k}"></span>`,'','d')+btn('바꾸기','slot:'+k):btn(im('up2')+'돌보기','care:'+k,'g')+btn('바꾸기','slot:'+k),7]}
function card(){const k=S.card;if(!k)return '';const c=S.slot[k]?slotCard(k):CARD[k]?.();if(!c)return '';return `<div class="card f-wood" data-card="${k}" ${P(c[5])}><h3>${c[0]}</h3>${xb()}<div class="s ${c[2]?'r':'gn'}">${c[1]}</div>${c[3].map(r=>rw(...r)).join('')}${c[4]?`<div class="bs">${c[4]}</div>`:''}</div>`}
const settle=()=>{const d=i=>`style="animation-delay:${.3+i*.35}s"`;return `<div class="dim all"></div><div class="rec"><h3 style="text-align:center;margin-bottom:6px">숲속 카페 영수증</h3><p class="mu" style="text-align:center;margin:0 0 6px">봄 ${S.day}일 영업 끝!</p><button style="width:100%" data-a="skip" ${P(1)}><div class="pr1" ${d(0)}>${rw('음료 96잔','+504,000 G')}</div><div class="pr1" ${d(1)}>${rw('빵 48개','+152,000 G')}</div></button><button style="width:100%" class="pr1" ${d(2)} data-a="no:하나 138,000 · 두리 138,000 · 세찌 138,000 · 네찌 138,000" ${P(2)}>${rw('급여 4명, 48시간 ▾','−552,000 G','r')}</button><div class="pr1" ${d(3)}>${rw('어제 밀린 급여','없음')}</div><div class="pr1" ${d(4)} ${P(3)}><div class="rw" style="border-top:2px solid #482839;font:12px/18px g11"><span>오늘 남은 돈</span><b class="gn">+104,000 G</b></div></div><button class="pr1 f-buby" ${d(5)} data-a="tip" style="width:100%;padding:3px 4px!important;margin:6px 0 2px;animation-delay:2.1s" ${P(4)}><span class="fx">${im('f3')}<span>우유가 가득 차서 쉬었어요.<br>치즈공방에 가 볼까요? ▶</span></span></button><div class="bs" style="justify-content:center;margin:8px 0">${btn('가게 둘러보기','close','',5)+btn('다음 날 준비','next','g',6)}</div></div>`}
const RAW=[0,1,2,3,4,5,6,7,8]
// 배달 커피머신의 추가 재료. 누를 때마다 조금, 많이, 빼기
const EXTRA=[['salt','소금','salt'],['2','꿀','I2'],['4','딸기','I4'],['10','우유크림','I10']],AMT=['없음','조금','많이'],WANT=[{},{salt:1},{salt:1}],ODR=['딸기우유','아메리카노','딸기우유'],DRK=['아메리카노','카페라테','밀크티','딸기우유','허니라테']
// 배달 요청: 우편함(새 요청) → 수락(진행 중) → 보냄. 제한 시간은 없다
const inbox=()=>[0,1,2].filter(i=>!S.acc.includes(i)),going=()=>S.acc.filter(i=>!S.mc.done.includes(i))
const same=(a,b)=>EXTRA.every(([k])=>(a[k]||0)===(b[k]||0))
const FULL={
lab(){const L=S.lab;return `<div style="position:absolute;inset:0;background:url(bg_lab.png)"></div><div class="hud f-wood" style="left:4px">${im('m_book')}레시피 연구</div><div class="hud f-wood" style="right:30px" ${P(1)}>연구권 ${L.ticket}장</div><button class="x f-red" style="right:4px;top:5px;width:22px;height:22px" data-a="close" aria-label="닫기" ${P(7)}>${im('x')}</button>
 <div class="f-paper pinc" style="position:absolute;left:440px;top:44px;width:186px;height:150px;padding:6px 8px!important" ${P(3)}><h3>연구 노트</h3><div class="fx" style="height:44px;justify-content:center">${[0,1].map(i=>`<span class="it f-slot" style="width:42px;height:42px">${L.pick[i]!=null?im('I'+L.pick[i]):'?'}</span>`).join(im('plus'))}</div><p style="margin:7px 0 0;text-align:center">${L.msg||(L.pick.length<2?'재료 두 가지를 골라 주세요.':'어떤 맛일까…')}</p><p class="mu" style="margin:3px 0;text-align:center">${L.hot?'따뜻하게':'차갑게'}</p></div>
 <div style="position:absolute;left:300px;top:196px" class="${L.pick.length?'idle':''}"><span class="pic" style="display:block">${im(L.pick.length?'D1':'cup','',L.pick.length?1:2)}</span></div>
 <div class="f-wood" style="position:absolute;left:4px;top:270px;width:632px;height:86px;padding:4px!important;display:flex;gap:6px;align-items:center"><div style="display:grid;gap:3px" ${P(4)}>${btn(im('fire')+'HOT','hot:1',L.hot?'g':'')+btn(im('ice')+'ICE','hot:0',L.hot?'':'g')}</div><div class="sl" style="grid-template-columns:repeat(9,1fr);flex:1" ${P(2)}>${RAW.map(i=>`<button class="it f-slot${L.pick.includes(i)?'g':''}" style="height:62px" data-a="put2:${i}" aria-label="${NAME[i]}">${im('I'+i)}<span class="n">${S.stock[i]}</span></button>`).join('')}</div><div style="display:grid;gap:3px">${btn('비우기','clear','',5)+btn('만들기','brew',L.pick.length===2&&L.ticket?'g':'d',6)}</div></div>`},
machine(){const M=S.mc,O=[['딸기우유','ICE','없음','고소하게','d3'],['아메리카노','HOT','소금 조금','진하게','d0'],['딸기우유','ICE','소금 조금','향긋하게','d3']],DR=[['아메리카노',[6]],['카페라테',[6,0]],['밀크티',[7,0]],['딸기우유',[4,0]],['허니라테',[6,2]]],d=DR[M.drink],w=['약','중','강'],o=O[M.order]
 const run=going(),good=M.pick.length&&run.length,aim=good&&M.aim
 return `<div style="position:absolute;inset:0;background:url(bg_machine.png)"></div><div class="hud f-wood" style="left:4px">${im('dove')}둘기 딜리버리</div><button class="x f-red" style="right:4px;top:5px;width:22px;height:22px" data-a="close" aria-label="닫기" ${P(9)}>${im('x')}</button>
 <div style="position:absolute;left:150px;top:0;width:360px;height:5px;background:#5b5f72;border:1px solid #482839"></div><div ${P(1)} style="position:absolute;left:160px;top:4px;display:flex;gap:6px">${run.length?'':`<div class="f-paper" style="width:222px;padding:6px!important;text-align:center"><b>진행 중인 배달이 없어요</b><p class="mu" style="margin:3px 0 0">${inbox().length?'의뢰에서 요청을 수락해 주세요':'새 요청이 오면 우편함에 들어와요'}</p></div>`}${O.map((v,i)=>!run.includes(i)?'':`<button class="f-paper pinc" style="width:108px;height:90px;padding:3px 5px!important;${i===M.order?'translate:0 6px;outline:2px solid #ffe07a':''}" data-a="${aim?'give':'order'}:${i}" data-order="${i}"><span class="fx">${im(v[4])}<b>${v[0]}</b></span>${rw('온도',v[1],i===M.order&&M.hot===(v[1]==='HOT')?'gn':'')+rw('추가',v[2],i===M.order&&same(M.add,WANT[i])?'gn':'')}${aim?'<span class="put f-btng">여기로 보내기</span>':`<span class="mu">"${v[3]}"</span>`}</button>`).join('')}</div>
 <div class="f-wood" style="position:absolute;left:4px;top:34px;width:136px;padding:4px!important" ${P(2)}><h3 style="margin-bottom:3px">음료</h3><div class="sl">${DR.map((v,i)=>`<button class="ce f-slot${M.drink===i?'g':''} fx" style="display:flex;min-height:26px!important" data-a="drink:${i}">${im('d'+i)}<div>${v[0]}</div></button>`).join('')}</div></div>
 ${M.msg?`<div class="talk f-bub" style="left:262px;top:176px">${M.msg}</div>`:''}
 <div class="f-wood" style="position:absolute;left:4px;top:236px;width:430px;height:120px;padding:5px!important"><div class="fx" style="align-items:flex-start"><div style="flex:none;width:200px"><div class="mt"><h3>재료</h3><div class="tt" ${P(10)}>${['기본','추가'].map(t=>`<button class="${S.tab.mc===t?'on':''}" aria-pressed="${S.tab.mc===t}" data-a="tab:mc:${t}">${t}${t==='추가'&&Object.keys(M.add).length?' '+Object.keys(M.add).length:''}</button>`).join('')}</div></div><div class="sl" style="grid-template-columns:repeat(4,1fr)" ${P(3)}>${S.tab.mc==='기본'?[0,1,2,3].map(i=>{const q=d?.[1][i];return `<button class="it f-slot" data-a="no:${q!=null?`${NAME[q]} · 창고에 ${S.stock[q]}개`:d?'이 음료는 여기까지예요. 더 넣을 것은 추가 탭에 있어요':'음료를 고르면 재료가 채워져요'}" ${q!=null?`aria-label="${NAME[q]}"`:'aria-label="빈칸"'}>${q!=null?im('I'+q):d?'':im('plus')}</button>`}).join(''):EXTRA.map(([k,n,ic])=>`<button class="it f-slot${M.add[k]?'g':''}" data-a="madd:${k}" aria-label="${n} ${AMT[M.add[k]||0]}">${im(ic,k!=='salt'&&!S.stock[k]?'sil':'')}<span class="am ${M.add[k]?'on':''}">${M.add[k]?AMT[M.add[k]]:n}</span></button>`).join('')}</div><div class="bs" ${P(4)}>${btn(im('fire')+'HOT','mhot:1',M.hot?'g':'')+btn(im('ice')+'ICE','mhot:0',M.hot?'':'g')}</div></div>
 <div ${P(5)} style="flex:1"><h3>세기</h3>${[['블렌더','bl'],['탬핑','tp']].map(([t,k])=>`<div class="fx" style="margin-top:4px"><span style="width:38px">${t}</span><div style="display:flex;gap:2px">${w.map((x,i)=>btn(x,k+':'+i,M[k]===i?'g':'')).join('')}</div></div>`).join('')}<div class="bs" style="margin-top:12px">${btn('만들기','make',d&&M.pick.length<3?'g':'d',6)}</div></div></div></div>
 <div class="f-wood" style="position:absolute;left:440px;top:236px;width:196px;height:120px;padding:5px!important"><h3 ${S.rvs?'':P(11)}>픽업대</h3><div class="sl" style="grid-template-columns:repeat(3,1fr);margin-top:3px" ${P(7)}>${[0,1,2].map(i=>M.pick[i]?`<button class="it f-slotg ${M.sel===i?'cupon':''}" data-a="cup:${i}" data-cup="${i}" aria-label="${M.pick[i].n}">${im('D'+DRK.indexOf(M.pick[i].n))}</button>`:'<span class="it f-slotd"></span>').join('')}</div><p style="margin:2px 0 0;height:13px">${aim?'보낼 주문서를 눌러 주세요':M.pick[M.sel]?.n||'<span class="mu">비어 있어요</span>'}</p><div class="bs" ${P(8)}>${btn(im('dove')+'보내기','give:'+M.order,good?'g':'d')+btn('버리기','trash')}</div></div>`}}
// 사이드바. 좌표 단위는 1920×1080의 2px (높이 540). 아이콘 줄과 패널은 항상 보인다
const RAIL=[['bell','알림','news'],['box','창고','storage'],['shop','상점','shop'],['quest','의뢰','quest'],['staff','직원','staff'],['sofa','가구','place'],['book','책장','dogam'],['tab','태블릿','tablet'],['stairs','층 이동','move'],['gear','설정','set']]
const PANEL=RAIL.map(r=>r[2]).filter(k=>k!=='shop'&&k!=='tablet'),isPop=k=>k in POP
const hi=(n,c='',s=1)=>`<img class="${c}" src="${HI[n]}" width="${ART[n][1]*s}" height="${ART[n][2]*s}" alt="" draggable="false">`
const sb=(t,a,c='sb',p='')=>`<button class="sbt f-${c}" ${a?`data-a="${a}"`:''} ${P(p)}>${t}</button>`
const news=()=>{const N=[];if(S.stock[0]>=S.cap)N.push(['i0','우유 창고가 가득 찼어요','item:0',1]);if(!who('cheese'))N.push(['who','치즈공방에 직원이 없어요','send:cheese',1]);if(inbox().length)N.push(['mail','새 배달 요청이 왔어요','win:quest']);const l=S.rlog[0];if(l)N.push(['dove',`${l.d} 리뷰 ${l.n}.0점`,'']);N.push(['i12','소금빵 4개가 완성됐어요','goto:o1'],['m_box','재료 38개가 들어왔어요','']);return N.slice(0,5)}
const cnt={news:()=>news().filter(v=>v[2]).length,quest:()=>inbox().length,storage:()=>S.stock[0]>=S.cap&&!S.seen.storage?1:0,staff:()=>!who('cheese')&&!S.seen.staff?1:0,move:()=>S.seen.move?0:PLACE.filter(p=>stuck(p[2])).length}
const stuck=k=>k==='kitchen'?!who('cheese')||S.bonus:k==='pasture'?['r1','r3'].some(q=>['full','ready'].includes(st(q))):false
const tt=(k,l,p)=>`<div class="tt" ${P(p)}>${l.map(t=>`<button class="${S.tab[k]===t?'on':''}" data-a="tab:${k}:${t}">${t}</button>`).join('')}</div>`
const cell=(pic,o={})=>`<button class="cl f-${o.on?'son':o.off?'se':'sc'}" ${o.a?`data-a="${o.a}"`:'disabled'} ${o.n?`aria-label="${o.n}"`:''} ${P(o.p)} style="${o.s||''}">${pic}${o.c!=null?`<span class="n ${o.r?'f':''}" ${o.d!=null?`data-n="${o.d}"`:''}>${o.c}</span>`:''}</button>`
const empty=n=>Array(Math.max(0,n)).fill('<span class="cl f-se"></span>').join('')
const pr=(a,b,c='')=>`<div class="pr"><span>${a}</span><b class="${c}">${b}</b></div>`
const TITLE={place:['sofa','선택 가구'],quest:['quest','배달 요청']}
const SRC=['목장 1, 2번','목장 3번','목장 4번','밭 1번','밭 2번','','밭 3번','','','버터·크림 공방','버터·크림 공방','치즈공방','오븐 1','오븐 2','오븐'],USE=['카페라테 외','','허니라테','','딸기우유','','아메리카노 외','밀크티','','소금빵','우유식빵','치즈 소금빵','진열대 1','진열대','진열대 2']
const BODY={
news(){const PG=[['D1','오늘의 인기 음료','카페라테가 가장 많이 팔렸어요. 우유를 넉넉히 두세요.'],['I4','딸기 축제 소식','1F 매장에 축제 매대가 열려요. 날짜는 곧 알려 드려요.'],['f4','똘이의 한마디','"지하 매장을 넓히고 싶으면 언제든 불러 줘!"']],p=PG[S.news]
 return `<button class="wx f-sh" data-a="wx" ${P(2)}>${hi('m_sun','',2)}<span class="wt"><b>오늘 맑음</b><br><span class="mu">봄 ${S.day}일</span></span><span class="wd"><span class="mu">내일</span>${hi('w_rain')}</span></button>
 <div class="col ln" ${P(1)}>${news().map(v=>`<button class="li f-sh" data-a="${v[2]||'no:읽었어요'}"><span class="ic">${hi(v[0])}</span><span class="${v[3]?'r':v[2]?'':'mu'}">${v[1]}</span></button>`).join('')}</div>
 <div class="paper" ${P(3)}><div class="mast"><h3>마을 소식지</h3><span class="mu">봄 ${S.day}일</span></div><div class="pgx"><div class="pic2">${hi(p[0])}</div><b>${p[1]}</b><p>${p[2]}</p></div><div class="nav"><button data-a="flip:-1" aria-label="이전 소식">◀</button><span class="mu">${S.news+1} / 3</span><button data-a="flip:1" aria-label="다음 소식">▶</button></div></div>
 <button class="bx2 f-sh" style="width:100%" data-a="card:gold" ${P(4)}>${pr('오늘 판매','음료 96 · 빵 48')+pr('오늘 매출','656,000 G')}</button>`},
storage(){const i=S.sel.item,f=S.stock[i]>=S.cap,z=!S.stock[i],L=S.tab.storage,ids=NAME.map((_,k)=>k).filter(k=>L===(k<9?'원재료':k<12?'가공품':'빵'))
 return tt('storage',['원재료','가공품','빵'],1)
 +`<div class="gd" ${P(2)}>${ids.map(k=>cell(hi('I'+k,S.stock[k]?'':'sil'),{on:k===i,a:'item:'+k,n:NAME[k],c:S.stock[k],d:k,r:S.stock[k]>=S.cap||!S.stock[k]})).join('')+empty(16-ids.length)}</div><p class="mu" style="margin:4px 0 0;text-align:right" ${P(4)}>한 칸에 최대 999개</p>
 <div class="bx2 f-sh" ${P(3)}><div class="fx">${hi('I'+i)}<div><h3>${NAME[i]}</h3><span class="${f||z?'r':'mu'}"><span data-n="${i}">${S.stock[i]}</span> / ${S.cap}${f?' 가득 참':''}</span></div></div>${pr('들어오는 곳',SRC[i]||'없음',SRC[i]?'':'r')+pr(i>11?'놓인 곳':'쓰는 메뉴',USE[i]||'없음')}
 ${i===13?sb('오븐 2 보기','goto:o2','sk'):i>11?sb('오븐 보기','goto:o1','sk'):i===11?sb(who('cheese')?'치즈공방 가기':'직원 보내기',who('cheese')?'go:kitchen':'send:cheese','sk'):f?sb('치즈공방 보기','go:kitchen','sk'):!SRC[i]?sb('밭에 심기','plant:f4','sk'):sb('들어오는 곳 보기','go:'+(i>8?'kitchen':i<3?'pasture':'farm'),'sk')}</div>`},
quest(){const F=inbox(),D=going(),O=[['딸기우유','ICE','없음','d3'],['아메리카노','HOT','소금 조금','d0'],['딸기우유','ICE','소금 조금','d3']],bx=(i,b)=>{const v=O[i];return `<div class="bx2 f-sh"><div class="fx">${hi(v[3])}<h3>${v[0]}</h3></div>${pr('온도',v[1])+pr('추가',v[2])}${b}</div>`}
 return `<div ${P(1)}><h3 class="qh">진행 중 ${D.length}</h3>${D.map((i,n)=>bx(i,sb('만들러 가기','deli:'+i,'sk',n?'':2))).join('')||'<p class="mu ct">수락한 배달이 없어요</p>'}</div><div ${P(3)} style="margin-top:7px"><h3 class="qh">${im('mail')}새 요청 ${F.length}</h3>${F.map((i,n)=>bx(i,sb('수락하기','accept:'+i,'slotg',n?'':4))).join('')||'<p class="mu ct">영업 중에 새 요청이 와요</p>'}</div>`},
staff(){const s=S.staff[S.sel.staff],bad=k=>k==='r12'&&S.stock[0]>=S.cap,to=['cheese','butter','r34','r12','f34','f12'].filter(k=>k!==s.at).sort((a,b)=>!!who(a)-!!who(b)).slice(0,3).concat('rest');if(!to.includes(S.sel.to))S.sel.to=to[0]
 return `<div class="col">${S.staff.map((v,i)=>`<button class="li f-${i===S.sel.staff?'son':'sh'}" data-a="pick:${i}" ${P(i?'':1)}>${hi('f'+v.p)}<span><b>${v.n}</b> <span class="mu">Lv2</span><br><span class="${bad(v.at)?'r':'mu'}">${bad(v.at)?'창고가 차서 쉬는 중':TO[v.at]}</span></span></button>`).join('')}</div>
 <div class="bx2 f-sh"><h3>${s.n}, 어디로 보낼까요?</h3><div class="col" style="gap:2px;margin-top:4px" ${P(2)}>${to.map(k=>`<button class="op f-${S.sel.to===k?'son':'sb'}" data-a="to:${k}"><span>${k==='rest'?'쉬게 하기':TO[k]}</span><span class="mu">${k==='rest'?'':who(k)?'↔ '+who(k).n:'추천'}</span></button>`).join('')}</div>${sb('보내기','move','sk',3)+sb('레벨업 120,000 G','level','sb',4)}</div>
 <div class="r2" style="margin-top:5px">${sb('직원 뽑기','win:hire','sb',5)}<span class="mu" style="flex:1;text-align:right" ${P(6)}>오늘 급여<br><b class="r">253,000 G</b></span></div>`},
place(){const g=S.ghost,im0=g?g.im:'rack',B={rack:['진열대','2×2칸','매장'],oven:['오븐','3×3칸','매장'],kiosk:['키오스크','2×2칸','매장']}[im0]
 return `<div class="bx2 f-sh" ${P(7)}>${g?`<div class="fx"><span class="cl f-sc" style="width:56px;height:56px">${hi(im0,'',im0==='oven'?.9:1)}</span><div><h3>${g.n}</h3><span class="mu">크기</span> ${B[1]}<br><span class="mu">보유</span> ${S.furn.filter(f=>f.im===im0).length+(im0==='rack'?S.spare:0)}개</div></div><div style="margin:4px 0"><span class="mu">사용 장소</span> ${B[2]}</div>${sb('회수','keep','sk')}`:'<p class="mu ct" style="margin:14px 0">왼쪽에서 옮길 가구를<br>눌러 주세요.</p>'}</div><h3 style="margin:8px 0 4px">가진 가구</h3><div class="gd" ${P(5)}>${S.spare?cell(hi('rack','',.7),{a:'take',n:'진열대',c:S.spare}):''}${empty(16-(S.spare?1:0))}</div><div style="margin-top:8px">${sb('배치 끝내기','back','sk',6)}</div>`},
dogam(){return `<div class="shelf" ${P(1)}>${Object.entries(BOOK).map(([k,b])=>`<button class="spine ${S.win==='book'&&S.bk===k?'on':''}" style="--c:${b.c}" data-a="book:${k}"><span ${k.length>4?'class="ls"':''}>${k}</span></button>`).join('')}</div><p class="mu ct">읽을 책을 골라 주세요.</p>`},
move(){const here=S.place==='cafe'||S.place==='terrace',NM={T3:'테라스 3층',T2:'테라스 2층',T1:'테라스',['1F']:'메인 로비',B1:'지하 매장',B2:'지하 2층',B3:'지하 3층'}
 return `<div class="col" style="gap:3px" ${P(1)}>${FLOOR.map(f=>{const o=OPEN.includes(f),on=here&&S.floor===f;return `<button class="fr f-${on?'sk':o?'sh':'se'}" data-a="floor:${f}"><b>${f}</b><span>${NM[f]}</span>${o?'':hi('lock')}</button>`}).join('')}</div><h3 style="margin:9px 0 4px">특별층과 카페 뒤</h3><div class="gd g3x" ${P(2)}>${PLACE.map(([i,t,k])=>`<button class="pl f-${S.place===k?'son':'sh'}" data-a="go:${k}"><span class="ic">${hi({pot:'pot',wheat:'t_wheat',cow:'t_cow'}[i])}</span>${t}${stuck(k)?'<span class="bdg">!</span>':''}</button>`).join('')}</div>`},
set(){return `<div class="col" ${P(1)}><div class="bx2 f-sh" style="margin:0">${pr('소리',G.sound?'켜짐':'꺼짐')}${sb('소리 '+(G.sound?'끄기':'켜기'),'sound','sk')}</div><div class="bx2 f-sh" style="margin:0">${pr('저장','60초마다 자동')}${pr('화면','창 크기에 맞춤')}</div></div>`}}
// 책장의 책. 한 줄 = [그림, 이름(모르면 빈칸), 설명 줄]
const BOOK={
재료:{c:'#5d7d3a',n:()=>'12 / 12',l:()=>(S.tab.mat==='일반재료'?RAW:[9,10,11]).map(i=>['I'+i,NAME[i],[['나는 곳',SRC[i]||'아직 없음'],['쓰는 메뉴',USE[i]||'없음'],['창고',S.stock[i]+'개']]])},
디저트:{c:'#b8743c',n:()=>'3 / 11',l:()=>[['I12','소금빵',[['재료','버터'],['판매가','3,500 G']]],['I14','슈크림빵',[['재료','커스터드크림'],['판매가','1,500 G']]],['I13','치즈 소금빵',[['재료','치즈'],['판매가','3,500 G']]],...Array(8).fill(['I12'])]},
음료:{c:'#8a4a5c',n:()=>'5 / 37',l:()=>[['D0','아메리카노',[['재료','커피콩'],['판매가','4,500 G']]],['D1','카페라테',[['재료','커피콩, 우유'],['판매가','5,000 G']]],['D2','밀크티',[['재료','찻잎, 우유'],['판매가','5,000 G']]],['D3','딸기우유',[['재료','딸기, 우유'],['판매가','5,000 G']]],['D4','허니라테',[['재료','커피콩, 꿀'],['판매가','5,500 G']]],...Array(7).fill(['D5'])]},
시설:{c:'#4b6a86',n:()=>'8 / 9',l:()=>[['oven','오븐',[['하는 일','빵을 구움'],['놓은 수','2대']]],['kiosk','키오스크',[['하는 일','빵을 팖'],['놓은 수','1대']]],['counter','계산대',[['하는 일','음료 주문과 픽업']]],['vend','자판기',[['하는 일','테라스 판매']]],['cart','포장마차',[['하는 일','테라스 판매']]],['butter','버터·크림 공방',[['하는 일','버터, 크림']]],['cheese','치즈공방',[['하는 일','치즈']]],['desk','연구 작업대',[['하는 일','새 음료 찾기']]],['mill']]},
'단골 손님 일기':{c:'#6d5486',n:()=>'미정',l:()=>['f3','f2','f5','f0','f4','f1'].map(x=>[x])}}
// 팝업. 게임 화면 위에 뜨고 오른쪽 패널은 그대로 보인다
const APP=[['shop','찍찍이','zz'],['ttol','똘이','f4'],['hire','냥력사무소','n_staff'],['tablet','문자','mail']]
const fitp=(n,w,h,c='')=>{const a=ART[n],r=a[1]*2<=w&&a[2]*2<=h?2:Math.min(1,w/a[1],h/a[2]);return im(n,c,r)}
const tabt=(k,l,p)=>`<div class="tt" ${P(p)}>${l.map(t=>`<button class="${S.tab[k]===t?'on':''}" data-a="tab:${k}:${t}">${t}</button>`).join('')}</div>`
const pad=(app,face,say,h)=>`<div class="dim pdim" data-a="close"></div><div class="tabx f-dev" role="dialog" aria-label="태블릿"><div class="dock" ${P(9)}>${APP.map(([k,n,i])=>`<button class="${app===k?'on':''}" data-a="win2:${k}"><span>${fitp(i,30,28)}</span>${n}</button>`).join('')}</div><div class="scr"><div class="fx" style="height:30px;padding-right:24px">${fitp(face,30,28)}<div class="f-bub say2">${say}</div></div>${h}</div>${xb(8)}</div>`
// 상품: [그림, 이름, 값, 정보 줄, 한마디, 버튼 글자, 행동(없으면 꺼짐)]
const goods=(L,big)=>{const i=Math.min(S.sel.shop,L.length-1),v=L[i],pic=(x,w,h,c)=>x[0]==='#'?`<b class="flo">${x.slice(1)}</b>`:fitp(x,w,h,c);return `<div class="shopb"><div class="sl gl" ${P(2)}>${L.map((x,k)=>`<button class="it f-slot${k===i?'g':''}" data-a="goods:${k}" aria-label="${x[1]}">${pic(x[0],50,34,x[7]||'')}<span class="am ${k===i?'on':''}">${x[1]}</span></button>`).join('')}</div><div class="f-paper det" ${P(3)}><div class="dp">${pic(v[0],90,52,v[7]||'')}</div><h3>${v[1]}</h3>${rw('가격',v[2])+(v[3]?rw(...v[3]):'')}<p class="mu">${v[4]}</p><div class="bs" ${P(4)}>${btn(v[5],v[6]||'no:지금은 살 수 없어요',v[6]?'g':'d')}</div></div></div>`}
const NOP='가격 미정',LATER='no:가격이 정해지면 살 수 있어요'
const ZZ={
재료:()=>RAW.map(i=>['I'+i,NAME[i],NOP,['창고',`${S.stock[i]} / ${S.cap}`],'급할 때 한 묶음씩 사 가!','10개 사기','zbuy:'+i]),
'빵 레시피':()=>[['I12','소금빵','배움',,'벌써 배운 빵이야.','배움'],['I14','슈크림빵','배움',,'벌써 배운 빵이야.','배움'],['I13','치즈 소금빵','배움',,'벌써 배운 빵이야.','배움'],...['단팥빵','소보루빵','딸기 소금빵','우유식빵','바게트'].map(n=>['I12',n,NOP,['재료',{단팥빵:'팥앙금',소보루빵:'땅콩버터','딸기 소금빵':'딸기크림',우유식빵:'우유크림',바게트:'버터'}[n]],'사면 오븐에서 바로 고를 수 있어.','사기',LATER,'sil'])],
연구권:()=>[['book','연구권',NOP,['가진 연구권',S.lab.ticket+'장'],'새 음료를 연구할 때 한 장씩 써.','1장 사기','zticket']],
'밭 시설':()=>[['soil','밭 5번 칸','250,000 G',['지금','4 / 6칸'],'심을 자리가 한 칸 늘어나.','늘리기','buy:250000:밭 5번'],['cow','목장 5번 칸','350,000 G',['지금','4 / 6칸'],'동물 자리가 한 칸 늘어나.','늘리기','buy:350000:목장 5번'],['carrot','당근 씨앗',NOP,,'한 번 사면 계속 심을 수 있어.','사기',LATER],['tea','찻잎 씨앗',NOP,,'한 번 사면 계속 심을 수 있어.','사기',LATER]]}
const FURN=[['rack','진열대','진열대'],['tbl','빨간 테이블','테이블·의자'],['tbl2','초록 테이블','테이블·의자'],['chair','나무 의자','테이블·의자'],['lamp','스탠드 조명','조명'],['lamp2','걸이 조명','조명'],['plant','화분','장식'],['pic','액자','장식'],['flr','나무 바닥','바닥·벽지'],['wll','줄무늬 벽지','바닥·벽지']]
const TT={
가구:()=>FURN.filter(f=>S.tab.furn==='전체'||f[2]===S.tab.furn).map(f=>[f[0],f[1],NOP,['분류',f[2]],f[0]==='rack'?'사면 바로 자리를 정할 수 있어.':'손님들이 좋아할 거야.',f[0]==='rack'?'사서 놓기':'사기',f[0]==='rack'?'buyput':LATER]),
'시설 업그레이드':()=>[['oven','오븐 3번째 자리','700,000 G',['지금','2 / 2대'],'오븐을 한 대 더 놓게 해 줄게.','해금하기','buy:700000:오븐 3번째 자리']],
'층 해금':()=>['T2','T3','B2','B3'].map(f=>['#'+f,(f[0]==='T'?'테라스 ':'지하 ')+f[1]+'층',NOP,['필요한 단계','미정'],f[0]==='T'?'하늘이 더 잘 보이는 층이야.':'땅을 파서 매장을 넓혀 줄게.','해금하기',LATER])}
const SD={밭:[[3,30],[4,30],[5,30],[6,60],[7,60],[8,90]],목장:[[0,60],[1,60],[2,60]]},CN=['우유','달걀','꿀','밀','딸기','당근','커피나무','찻잎','카카오'],JOS=(w,a,b)=>w+((w.charCodeAt(w.length-1)-44032)%28?a:b)
const POP={
shop(){return pad('shop','zz','찍찍! 농장에 필요한 건 다 있어.',tabt('shop',Object.keys(ZZ),1)+goods(ZZ[S.tab.shop]()))},
ttol(){return pad('ttol','f4','뚝딱! 가게를 어떻게 바꿔 볼까?',tabt('ttol',Object.keys(TT),1)+(S.tab.ttol==='가구'?`<div class="chips" ${P(5)}>${['전체','진열대','테이블·의자','조명','장식','바닥·벽지'].map(t=>`<button class="${S.tab.furn===t?'on':''}" data-a="tab:furn:${t}">${t}</button>`).join('')}</div>`:'')+goods(TT[S.tab.ttol]()))},
hire(){const L=S.cv,i=Math.min(S.sel.cv,L.length-1),v=L[i];return pad('hire','n_staff',L.length?`새 이력서가 ${L.length}장 왔다냥.`:'오늘은 이력서가 없다냥.',v?`<div class="shopb hireb"><div class="col" ${P(1)}>${L.map((c,k)=>`<button class="f-slot${k===i?'g':''} cvb" data-a="cv:${k}">${im('f'+c.p)}<span><b>${c.n}</b><br><span class="mu">${c.job} 희망</span></span></button>`).join('')}</div><div class="f-paper det cvp"><h3 style="text-align:center">이력서</h3><div class="fx" ${P(2)}><span class="f-slot ph">${im('F'+v.p)}</span><div>${rw('이름',v.n)+rw('희망',v.job)+rw('레벨','Lv1')+rw('시급','10,320 G')}</div></div>${rw('경력',v.was)}<p class="f-bub" style="padding:2px 4px!important">"${v.say}"</p><div class="bs">${btn('채용 200,000 G','hireit','g',3)+btn('돌려보내기','pass','',4)}</div></div></div>`:`<p class="mu ct" style="margin-top:80px">새 이력서는 내일 아침에 와요.</p>`)},
tablet(){const T=S.tab.tablet,r=T==='목장',ks=r?['r1','r2','r3','r4']:['f1','f2','f3','f4'];if(!ks.includes(S.sel.slot))S.sel.slot=ks[r?0:3]
 const k=S.sel.slot,s=S.slot[k],seeds=SD[T];if(!seeds.some(v=>v[0]===S.sel.seed))S.sel.seed=s.item??seeds[0][0]
 return pad('tablet','f4','똘이 · 밭과 목장 관리',`<div class="shopb msgb"><div>${tabt('tablet',['밭','목장'],1)}<div class="col" style="gap:3px" ${P(2)}>${ks.map(q=>{const v=S.slot[q],z=st(q);return `<button class="f-slot${q===k?'g':''} slb" data-a="slot:${q}">${v.item==null?im('plus'):im('i'+v.item)}<span><b>${v.n}</b> ${v.item==null?'빈칸':CN[v.item]}<br>${z==='full'?'<span class="r">창고 가득</span>':z==='ready'?'<span class="r">수확 대기</span>':z==='empty'?'<span class="r">비었어요</span>':bar(q,v.t/v.dur)}</span></button>`}).join('')}</div></div>
 <div class="talkb"><div class="chat" ${P(3)}>${S.chat.map(([me,t])=>`<div class="${me?'me':''}"><span class="f-${me?'buby':'bub'}">${t}</span></div>`).join('')}</div><div class="sl" style="grid-template-columns:repeat(${seeds.length},1fr)" ${P(4)}>${seeds.map(([i])=>`<button class="it f-slot${S.sel.seed===i?'g':''}" style="height:32px" data-a="seed:${i}" aria-label="${CN[i]}">${im('i'+i)}</button>`).join('')}</div><div class="fx send"><span class="f-paper">${T} ${s.n}에 ${JOS(CN[S.sel.seed],'을','를')} ${r?'키워':'심어'} 줘</span>${btn('보내기','sow','g',5)}</div></div></div>`)},
book(){const b=BOOK[S.bk],L=b.l(),i=Math.min(S.sel.book,L.length-1),v=L[i];return `<div class="dim pdim" data-a="close"></div><div class="bookx" style="--c:${b.c}" role="dialog" aria-label="${S.bk}"><div class="pgl"><div class="fx"><h3 style="flex:1">${S.bk}</h3><span class="mu">${b.n()}</span></div>${S.bk==='재료'?tabt('mat',['일반재료','가공재료'],1):''}<div class="sl" style="grid-template-columns:repeat(4,1fr);margin-top:5px" ${P(2)}>${L.map((x,k)=>`<button class="it f-slot${k===i?'g':''}" data-a="page:${k}" aria-label="${x[1]||'아직 모름'}">${fitp(x[0],38,38,x[1]?'':'sil')}</button>`).join('')}</div></div><div class="pgr" ${P(3)}><div class="dp" style="height:90px">${fitp(v[0],150,64,v[1]?'':'sil')}</div><h3 style="text-align:center;margin-bottom:6px">${v[1]||'???'}</h3>${v[1]?v[2].map(r=>rw(...r)).join(''):`<p class="mu ct">${S.bk==='단골 손님 일기'?'[미정] 구현 미룸<br>단골 손님과 함께 나중에 만들어요.':'아직 찾지 못했어요.'}</p>`}</div>${xb(4)}</div>`},
skin(){const [k,id]=S.sk,[n,pic]=SKIN[k],own=[0,...S.own[k]||[]],i=S.skp,now=S.skin[id]||0;return `<div class="dim pdim" data-a="close"></div><div class="skx f-wood" role="dialog" aria-label="${n} 커스텀"><h3>${n} 커스텀</h3>${xb(4)}<div class="skp f-paper" ${P(1)}>${fitp(pic,170,70,i?'sk'+i:'')}</div><div class="sl" style="grid-template-columns:repeat(4,1fr)" ${P(2)}>${[0,1,2,3].map(q=>`<button class="it f-slot${q===i?'g':''}" style="height:58px" data-a="skpick:${q}" aria-label="${q?'테마 '+q:'기본'}">${fitp(pic,56,36,q?'sk'+q:'')}<span class="am ${q===i?'on':''}">${q===now?'쓰는 중':own.includes(q)?'가짐':'테마 '+q}</span></button>`).join('')}</div><div class="fx" style="margin-top:6px"><div><b>${i?'테마 '+i:'기본'}</b><br><span class="mu">${own.includes(i)?'가지고 있어요':NOP}</span></div><div class="bs" style="flex:none" ${P(3)}>${i===now?btn('쓰는 중','no:지금 쓰고 있는 테마예요','d'):btn(own.includes(i)?'바꾸기':'구입하기','skset','g')}</div></div></div>`}}
const star3=n=>[0,1,2].map(i=>im(i<n?'star':'star0')).join('')
const rev=()=>{const r=S.rvs;return r?`<button class="rvw f-paper ${S.win==='lab'||S.win==='machine'||S.win==='settle'?'full':''}" data-a="rvx" role="status" ${P(11)}><b>${im('dove')}리뷰가 도착했어요!</b><span class="fx" style="gap:1px">${star3(r.n)}<span style="margin-left:4px">평점 ${r.n}.0</span></span><span class="mu">"${r.m}"</span></button>`:''}
// 고른 메뉴가 없으면 알림을 보여 준다. 팝업이 떠 있으면 열기 전 패널을 그대로 둔다
const shown=()=>PANEL.includes(S.win)?S.win:isPop(S.win)&&S.from||'news'
function side(){const w=shown(),home=w==='news',r=RAIL.find(v=>v[2]===w),N=news()[0],pk=S.win==='tablet'?'tablet':['shop','ttol','hire'].includes(S.win)?'shop':w
 return `<div id="pnl" class="t-panel">${home?'':`<button class="nt f-sh" data-a="back"><span class="${N[3]?'r':''}">${N[1]}</span></button>`}<div class="hd f-sh">${hi('n_'+r[0])}<h3>${TITLE[w]?.[1]||r[1]}</h3>${home?'':`<button class="fold f-sb" data-a="back" aria-label="닫고 알림으로">${hi('x')}</button>`}</div><div class="bd">${BODY[w]()}</div></div>
 <div id="rail" class="t-rail" ${P(13)}>${RAIL.map(([i,t,k])=>{const c=k===w?0:cnt[k]?.()||0;return `<button class="rb ${pk===k?'on':''}" id="m-${k}" data-a="win:${k}" ${P({news:6,move:14}[k])}><span class="tl f-${pk===k?'rton':'rt'}">${hi('n_'+i)}</span>${t}${c?`<span class="bdg">${c}</span>`:''}</button>`}).join('')}</div>`}
let last='',k=1,pw=null
function render(){
 const g=$('#game');if(!g)return;const sc=S.win===G.pw?g.querySelector('.bd')?.scrollTop:0;G.pw=S.win
 const foc=document.activeElement?.closest?.('#game')&&document.activeElement.dataset.a
 const full=S.win==='lab'||S.win==='machine',[bg,h]=SCENE[S.place]().split(/\|([^]*)/)
 const key=[S.win,S.card,!!S.ask,S.place].join(),pop=key!==last;last=key
 g.innerHTML=full?`<div id="ov">${FULL[S.win]()}</div>`:`<div id="st" style="${bg}">${h+card()+talk()}</div><div id="side">${side()}</div><div id="ov">${S.win==='settle'?settle():isPop(S.win)?POP[S.win]():''}</div>`
 g.insertAdjacentHTML('beforeend',rev())
 if(S.ask)g.insertAdjacentHTML('beforeend',`<div class="ask f-wood"><p style="margin:2px 0 6px">${S.ask.t}</p><div class="bs">${btn('네','yes','g')+btn('아니요','nope')}</div></div>`)
 const c=g.querySelector('[data-card]')
 if(c){const o=g.querySelector(`[data-id="${S.card}"]`),r=o&&rect(o);if(r){const hud=r.y<20;let x=hud?r.x:r.x+r.w+8,y=hud?32:r.y-14;if(!hud&&x+158>485)x=r.x-166;x=Math.max(4,Math.min(329,x));y=Math.max(32,Math.min(354-c.offsetHeight,y));c.style.left=Math.round(x)+'px';c.style.top=Math.round(y)+'px'}}
 if(pw!==shown())g.querySelector('.bd')?.classList.add('sl-in');pw=shown();if(pop)g.querySelectorAll('.card,.ask,.tabx,.bookx,.skx').forEach(e=>e.classList.add('pop'));if(!pop)g.querySelectorAll('.pr1').forEach(e=>e.classList.remove('pr1'))
 g.querySelectorAll('.rec').forEach(e=>e.style.setProperty('--zig',`url(${ART.zig[0]})`))
 if(sc)g.querySelector('.bd').scrollTop=sc;const ch=g.querySelector('.chat');if(ch)ch.scrollTop=1e4;paint();if(foc)[...g.querySelectorAll('[data-a]')].find(e=>e.dataset.a===foc)?.focus({preventScroll:true})
 G.onrender?.()
}
function rect(e){const a=e.getBoundingClientRect(),b=$('#game').getBoundingClientRect();return {x:(a.x-b.x)/k,y:(a.y-b.y)/k,w:a.width/k,h:a.height/k}}
function paint(){const mk=S.mk;if($('#pkc'))$('#pkc').style.visibility=mk<7?'hidden':'';const t={mk:mk<2?'카페라테 주문 받는 중':mk<7?'카페라테 만드는 중 · '+Math.ceil(7-mk)+'초':'카페라테가 픽업대에 나왔어요',o1:'0:'+String(Math.ceil(90-S.oven.o1)).padStart(2,'0')};for(const q in S.slot){t[q]=left(S.slot[q]);t['care-'+q]='2배속 '+Math.ceil(S.slot[q].care||0)+'초'}
 document.querySelectorAll('#game [data-t]').forEach(e=>e.textContent=t[e.dataset.t]);document.querySelectorAll('#game [data-n]').forEach(e=>e.textContent=S.stock[e.dataset.n])
 const v={mk:mk<2?0:mk<7?(mk-2)/5:1,o1:S.oven.o1/90,o2:S.oven.o2/90,butter:S.butter/45,cheese:S.cheese/45,day:(S.clock-540)/720};for(const q in S.slot)v[q]=S.slot[q].t/S.slot[q].dur
 document.querySelectorAll('#game [data-bar]').forEach(e=>e.style.width=Math.min(100,v[e.dataset.bar]*100)+'%')
 for(const i of['#clk','#clk2'])if($(i))$(i).textContent=time();if($('#gold'))$('#gold').textContent=won(S.gold)}
// 소리: 짧은 사각파
let ac;const SND={ring:[[1319,.08],[1760,.22]],tap:[[660,.04]],open:[[520,.05],[780,.06]],close:[[600,.05],[400,.06]],get:[[784,.05],[1047,.09]],coin:[[988,.05],[1319,.12]],no:[[220,.07],[180,.09]],done:[[523,.08],[659,.08],[784,.08],[1047,.16]]}
function snd(n){if(!G.sound)return;try{ac??=new AudioContext;let t=ac.currentTime;for(const[f,d]of SND[n]){const o=ac.createOscillator(),g=ac.createGain();o.type='square';o.frequency.value=f;g.gain.setValueAtTime(.04,t);g.gain.setValueAtTime(0,t+d);o.connect(g).connect(ac.destination);o.start(t);o.stop(t+d);t+=d}}catch{}}
const calm=()=>matchMedia('(prefers-reduced-motion:reduce)').matches
function num(r,t){const e=document.createElement('div');e.className='num';e.textContent=t;e.style.cssText=`left:${r.x+r.w/2-8}px;top:${r.y-10}px`;$('#game').append(e);e.animate([{translate:'0 0'},{translate:'0 -16px'}],{duration:700,easing:'steps(8)'}).onfinish=()=>e.remove()}
function fly(r,icon,to){const T=$(to);if(!T||calm())return;const b=rect(T),e=document.createElement('div');e.className='fly';e.innerHTML=im(icon);$('#game').append(e);const x=r.x+r.w/2-8,y=r.y,X=b.x+b.w/2-8,Y=b.y+8,K=[...Array(13)].map((_,i)=>{const p=i/12;return{transform:`translate(${Math.round(x+(X-x)*p)}px,${Math.round(y+(Y-y)*p-Math.sin(p*3.14)*40)}px)`}});e.animate(K,{duration:520,easing:'steps(12)'}).onfinish=()=>{e.remove();T.animate([{translate:'0 0'},{translate:'0 -3px'},{translate:'0 0'}],{duration:200,easing:'steps(3)'})}}
function toast(t){$('#game .toast')?.remove();$('#game').insertAdjacentHTML('beforeend',`<div class="toast f-tag" role="status">${t}</div>`);const e=$('#game .toast');setTimeout(()=>e.remove(),2200)}
function wipe(){const e=document.createElement('div');e.className='wipe';$('#game').append(e);setTimeout(()=>e.remove(),420)}
let tm;const say=(el,h)=>{const r=rect(el);S.talk={x:Math.max(60,Math.min(415,r.x+r.w/2)),y:Math.max(40,r.y-4),h};clearTimeout(tm);tm=setTimeout(()=>{S.talk=null;render()},3000)}
const add=(i,n)=>{const g=Math.min(n,S.cap-S.stock[i]);S.stock[i]+=g;return g}
const pay=n=>{if(S.gold<n){snd('no');toast(`${won(n-S.gold)}가 모자라요`);return false}S.gold-=n;snd('coin');return true}
const ask=(t,f)=>{S.ask={t,f}}
const go=p=>{S.win=S.card=S.talk=S.ghost=null;if(S.place!==p){S.place=p;render();wipe()}}
const DUR={0:[30,1],1:[30,1],2:[45,1],3:[30,1],4:[30,1],5:[30,1],6:[60,3],7:[60,2],8:[90,3]}
const pop=w=>{snd('open');S.from=PANEL.includes(S.win)&&S.win!=='place'?S.win:isPop(S.win)?S.from:null;S.card=S.talk=S.ghost=S.ask=null;S.win=w}
const A={
 win2(w){if(S.win===w)return snd('tap');S.sel.shop=0;pop(w)},book(k){S.bk=k;S.sel.book=0;pop('book');S.from='dogam'},
 skin(k,id){S.sk=[k,id];S.skp=S.skin[id]||0;pop('skin')},skpick(i){S.skp=+i;snd('tap')},
 skset(){const [k,id]=S.sk,o=S.own[k]??=[];if(S.skp&&!o.includes(S.skp))o.push(S.skp);S.skin[id]=S.skp;snd('coin');S.fx=()=>toast('바꿨어요! (시안에서는 골드가 줄지 않아요)')},
 zbuy(i){const n=add(+i,10);if(!n)return A.no('창고가 가득 찼어요');snd('coin');S.fx=()=>toast(`${NAME[i]} ${n}개가 창고로 갔어요 (시안은 무료)`)},zticket(){S.lab.ticket++;snd('coin');S.fx=()=>toast('연구권을 1장 받았어요 (시안은 무료)')},
 tkt(){S.tab.shop='연구권';S.sel.shop=0;pop('shop')},cv(i){S.sel.cv=+i;snd('tap')},pass(){S.cv.splice(S.sel.cv,1);S.sel.cv=0;snd('close')},
 hireit(){const c=S.cv[S.sel.cv];ask(`200,000 G를 쓰고<br><b>${c.n}</b> 직원을 채용할까요?`,()=>{if(!pay(2e5))return;S.staff.push({n:c.n,p:c.p,at:'rest',job:c.job});S.cv.splice(S.sel.cv,1);S.sel.cv=0;setTimeout(()=>toast(c.n+' 채용! 직원 패널에서 보낼 곳을 정해요'))})},
 close(){snd('close');if(S.ask)S.ask=null;else if(S.ghost)S.ghost=null;else if(S.win==='lab'){S.win=null;S.lab.pick=[];S.lab.msg=''}else if(S.card)S.card=null;else if(S.mc.aim&&S.win==='machine')S.mc.aim=false;else if(S.win&&S.win!=='news'){if(S.win==='settle')S.clock=870;S.win=isPop(S.win)?S.from:null;S.from=null}else go('cafe')},
 back(){snd('close');S.win=S.ghost=S.ask=null},wx(){snd('tap');S.fx=()=>toast('오늘은 맑고, 내일은 비가 와요')},flip(d){S.news=(S.news+ +d+3)%3;snd('tap')},
 card(id){S.talk=null;S.card=S.card===id?null:id;snd(S.card?'open':'close')},
 win(w){if(isPop(w))return S.win===w||w==='shop'&&['ttol','hire'].includes(S.win)?A.close():pop(w);if(!isPop(S.win)&&shown()===w)return w==='news'?snd('tap'):A.back();snd('open');S.card=S.talk=S.ghost=S.ask=null;S.seen[w]=1;if(w==='place'){S.place='cafe';if(!OPEN.includes(S.floor)||S.floor==='T1')S.floor='1F';const f=S.furn.find(f=>f.id==='k2');S.ghost=f?{...f,x:216,y:288,n:'진열대 2'}:null}S.win=w},
 accept(i){i=+i;if(S.acc.includes(i))return;S.acc.push(i);if(going().length===1)S.mc.order=i;snd('get');S.fx=()=>toast('배달을 수락했어요. 제한 시간은 없어요')},deli(i){S.mc.order=+i;A.full('machine')},
 full(w){snd('open');S.win=w;S.card=null;if(w==='machine'){S.mc.msg=''}},
 floor(f){if(!OPEN.includes(f)){snd('no');toast(f+'는 아직 잠겨 있어요');return}if(S.floor===f&&(S.place==='cafe'||S.place==='terrace')&&!S.win)return;snd('tap');S.floor=f;const p=f[0]==='T'?'terrace':'cafe';if(S.place===p){S.win=S.card=S.ghost=null;render();wipe()}else go(p)},
 go(p){snd('tap');if(S.place===p&&(!S.win||PANEL.includes(S.win)))go(S.floor[0]==='T'?'terrace':'cafe');else go(p)},
 goto(id){S.floor='1F';go('cafe');S.card=id;snd('open')},
 item(i){S.sel.item=+i;S.tab.storage=i<9?'원재료':i<12?'가공품':'빵';if(S.win!=='storage'){S.card=null;snd('open')}else snd('tap');S.win='storage';S.seen.storage=1},
 tab(k,t){snd('tap');S.tab[k]=t;if(['shop','ttol','furn'].includes(k))S.sel.shop=0;if(k==='mat')S.sel.book=0;if(k==='storage')S.sel.item={원재료:0,가공품:9,빵:12}[t]},
 slot(q){S.tab.tablet=q[0]==='r'?'목장':'밭';S.sel.slot=q;if(S.slot[q].item!=null)S.sel.seed=S.slot[q].item;if(S.win==='tablet')snd('tap');else pop('tablet')},
 plant(q){S.sel.seed=7;A.slot(q)},seed(i){S.sel.seed=+i;snd('tap')},
 sow(){const q=S.sel.slot,s=S.slot[q],r=q[0]==='r',i=S.sel.seed,w=CN[i],f=()=>{[s.dur,s.y]=DUR[i];s.item=i;s.t=0;S.chat.push([1,`${r?'목장':'밭'} ${s.n}에 ${JOS(w,'을','를')} ${r?'키워':'심어'} 줘`],[0,`알겠어! ${JOS(w,'은','는')} 나한테 맡겨.`]);snd('get')};if(s.item===i){S.chat.push([1,`${r?'목장':'밭'} ${s.n}은 잘 자라고 있어?`],[0,st(q)==='full'?'창고가 가득 차서 잠깐 쉬고 있어.':`응, ${JOS(w,'이','가')} 잘 자라고 있어!`]);snd('tap');return}s.item==null?f():ask('자라던 1번 분량이 사라져요.<br>바꿀까요?',f)},
 care(q){S.slot[q].care=60;snd('get')},
 harvest(q,el){const s=S.slot[q],r=rect(el),n=add(s.item,s.y);s.t=0;S.fx=()=>{num(r,'+'+n);fly(r,'i'+s.item,'#m-storage')};snd('get')},
 bonus(id,el){if(S.bonus){const r=rect(el),n=add(9,2);S.bonus=false;S.fx=()=>{num(r,'+'+n);fly(r,'i9','#m-storage')};snd('get');S.card='butter'}else A.card('butter')},
 fill(k){if(S[k]>=20)return toast('벌써 가득해요');S[k]=20;snd('get');S.fx=()=>toast('재고를 가득 채웠어요')},
 send(to){const i=S.staff.findIndex(s=>s.at==='rest'||s.at==='r12'&&S.stock[0]>=S.cap);S.sel.staff=i<0?0:i;S.sel.to=to;S.card=null;S.win='staff';snd('open')},
 pick(i){S.sel.staff=+i;snd('tap')},to(q){S.sel.to=q;snd('tap')},
 move(){const s=S.staff[S.sel.staff],t=S.sel.to,o=t!=='rest'&&who(t);if(o)o.at=s.at;s.at=t;if(t==='cheese'&&S.stock[0]>=S.cap)S.stock[0]-=10;snd('get');S.fx=()=>toast(t==='rest'?s.n+'은(는) 쉬어요':`${s.n}, ${TO[t]}으로 출발!`)},
 level(){ask('120,000 G를 써서 레벨을 올릴까요?<br>시급도 함께 올라요.',()=>pay(12e4)&&(S.fx=()=>toast('레벨이 올랐어요!')))},
 buy(n,t){if(S.gold<n){snd('no');toast(`${won(n-S.gold)}가 모자라요`);return}ask(`${won(+n)}를 쓸까요?<br><b>${t}</b>`,()=>pay(+n)&&(S.fx=()=>toast(t+' 준비 완료! (시안은 여기까지)')))},
 yes(){const f=S.ask.f;S.ask=null;f()},nope(){S.ask=null;snd('close')},
 goods(i){S.sel.shop=+i;snd('tap')},buyput(){S.win=S.from=null;A.win('place');A.take()},
 page(i){S.sel.book=+i;snd('tap')},
 bread(){S.tab.storage='빵';S.sel.item=12;A.win('storage')},
 guest(id,el){snd('tap');say(el,{g1:im('i12')+' 소금빵 있어요?',g2:im('d1')+' 픽업 기다려요!',g3:'카페라테 한 잔 주세요.',g4:'조용해서 좋네요.',tg1:'포장마차에 갈래요.',tg2:'주스 하나 샀어요.'}[id].replace(/^(<img.*?>)(.*)/,'<span class="fx">$1<span>$2</span></span>'))},
 crew(n,el){snd('tap');const s=S.staff.find(v=>v.n===n),b=s.at==='r12'&&S.stock[0]>=S.cap;say(el,b?'우유를 넣을 곳이 없어서 쉬고 있어요…':TO[s.at]+' 맡고 있어요!')},
 no(t){snd('no');S.fx=()=>toast(t)},
 sound(){G.sound=!G.sound;snd('done')},
 settle(){S.card=null;S.win='settle';snd('done')},skip(){last=[S.win,S.card,!!S.ask,S.place].join()},
 tip(){S.win=null;S.clock=870;go('kitchen')},next(){S.day++;S.clock=540;S.win=null;S.place='cafe';S.floor='1F';snd('done');S.fx=wipe},
 grab(id){const f=S.furn.find(f=>f.id===id);if(id==='o1'){snd('no');S.fx=()=>toast('굽는 중에는 옮길 수 없어요');return}S.ghost={...f,x:Math.round(f.x/24)*24,y:Math.round(f.y/24)*24};snd('tap')},
 take(){if(!S.spare&&!S.ghost?.fresh){}S.ghost={id:'k'+(S.furn.filter(f=>f.im==='rack').length+1),im:'rack',n:'새 진열대',x:216,y:288,fresh:1};snd('tap')},
 put(){const g=S.ghost;if(!canPut(g)){snd('no');S.fx=()=>toast('다른 가구나 벽과 겹쳐요');return}const f=S.furn.find(f=>f.id===g.id);if(f)f.x=g.x+2,f.y=g.y;else{S.furn.push({id:g.id,im:g.im,n:'진열대 '+g.id[1],x:g.x+2,y:g.y});S.rack.push(0);S.spare=Math.max(0,S.spare-1)}S.ghost=null;snd('get')},
 keep(){const g=S.ghost;if(g.im!=='rack'){S.fx=()=>toast(g.im==='kiosk'?'빵을 팔려면 층마다 한 대는 있어야 해요':'이 가구는 시안에서 회수할 수 없어요');snd('no');return}if(!g.fresh){S.furn=S.furn.filter(f=>f.id!==g.id);S.spare++}S.ghost=null;snd('close')},drop(){S.ghost=null;snd('close')},
 hot(v){S.lab.hot=v==='1';snd('tap')},put2(i){i=+i;const p=S.lab.pick,x=p.indexOf(i);S.lab.msg='';if(x>=0)p.splice(x,1);else if(p.length<2)p.push(i);else return A.no('두 가지까지만 담아요');snd('tap')},clear(){S.lab.pick=[];S.lab.msg='';snd('close')},
 brew(){const L=S.lab,p=[...L.pick].sort().join();if(L.pick.length<2||!L.ticket)return A.no(L.ticket?'재료 두 가지를 골라 주세요':'연구권이 없어요');const known={'0,6':'카페라테','0,7':'밀크티','0,4':'딸기우유','2,6':'허니라테'}[p];if(known){L.msg=known+'! 벌써 아는 맛이에요.';snd('no');return}L.ticket--;L.pick.forEach(i=>S.stock[i]--);L.msg=p.includes('0')?'김이 빠졌어요… 힌트: 우유는 맞아요!':'김이 빠졌어요… 다른 재료를 섞어 볼까요?';L.pick=[];snd('no')},
 order(i){S.mc.order=+i;snd('tap')},drink(i){S.mc.drink=+i;snd('tap')},mhot(v){S.mc.hot=v==='1';snd('tap')},madd(k){const a=S.mc.add,n=((a[k]||0)+1)%3;if(!a[k]&&k!=='salt'&&!S.stock[k])return A.no('창고에 없어요');if(n)a[k]=n;else delete a[k];snd('tap')},bl(i){S.mc.bl=+i;snd('tap')},tp(i){S.mc.tp=+i;snd('tap')},
 make(){const M=S.mc;if(M.drink==null)return A.no('음료를 먼저 골라 주세요');if(M.pick.length>2)return A.no('픽업대를 먼저 비워 주세요');M.pick.push({n:DRK[M.drink],hot:M.hot,bl:M.bl,tp:M.tp,add:M.add});M.add={};S.tab.mc='기본';M.msg='';M.sel=M.pick.length-1;M.aim=false;snd('get')},
 // 조건이 맞지 않아도 보낼 수 있다. 10초 뒤에 리뷰가 온다
 cup(i){const M=S.mc;M.aim=M.sel===+i?!M.aim:true;M.sel=+i;snd('tap')},
 give(o){const M=S.mc,g=M.pick[M.sel]||M.pick[0];o=+o;if(!g)return A.no('보낼 음료가 없어요');if(!going().includes(o))return A.no('주문서를 골라 주세요');
  const n=g.n===ODR[o]&&g.bl===1&&g.tp===1?same(g.add,WANT[o])&&g.hot===(o===1)?3:2:1,t=g.n!==ODR[o]?'주문한 음료가 아니에요…':n===1?'맛이 조금 달라요.':n===2?'온도나 추가 재료가 달라요.':'딱 원하던 맛이에요!'
  M.pick.splice(M.pick.indexOf(g),1);M.sel=0;M.aim=false;M.done.push(o);S.rv.push({t:10,n,d:ODR[o],m:t});M.msg='구구! 다녀올게요!';M.order=going()[0]??0;snd('done')},
 rvx(){S.rvs=null;snd('close')},
 trash(){const M=S.mc;M.pick.splice(M.sel,1);M.sel=0;M.aim=false;snd('close')}}
function act(a,el){const [n,...v]=a.split(':');S.fx=null;if(n!=='guest'&&n!=='crew')S.talk=null;A[n]?.(...v.length>1||n==='tab'||n==='buy'?v:[v[0],el]);const f=S.fx;S.fx=null;render();f?.()}
function click(e){let t=e.target.closest('[data-a]');if(t){act(t.dataset.a,t);return}
 if(S.win==='place'&&S.ghost&&e.target.closest('#st')&&!e.target.closest('.card')){const b=$('#game').getBoundingClientRect();S.ghost.x=Math.max(0,Math.min(432,Math.floor((e.clientX-b.x)/k/24)*24));S.ghost.y=Math.max(96,Math.min(312,Math.floor((e.clientY-b.y)/k/24)*24));snd('tap');render()}
 else if(S.card&&e.target.closest('#st')&&!e.target.closest('.card'))act('close')}
const KEYS={1:'win:news',2:'win:storage',3:'win:shop',4:'win:quest',5:'win:staff',6:'win:place',7:'win:dogam',8:'win:tablet',9:'win:move',0:'win:set',q:'go:kitchen',e:'go:farm',r:'go:pasture'}
function key(e){if(e.ctrlKey||e.metaKey||e.altKey||/INPUT|TEXTAREA/.test(e.target.tagName))return;const x=e.key.toLowerCase();if(x==='escape'){act('close');return}if(S.win==='settle'||S.win==='lab'||S.win==='machine')return
 if(x==='w'||x==='s'){const i=OPEN.indexOf(S.floor)+(x==='w'?-1:1);if(OPEN[i])act('floor:'+OPEN[i])}else if(KEYS[x])act(KEYS[x])}
let t0=0,sig=''
function tick(){const now=performance.now(),dt=Math.min(1,(now-t0)/1e3);t0=now;if(!S||G.hold)return
 for(const q in S.slot){const s=S.slot[q],z=st(q);if(z!=='grow')continue;s.t+=dt*(s.care>0?2:1);if(s.care>0)s.care=Math.max(0,s.care-dt);if(s.t>=s.dur){if(crew(q)){const n=add(s.item,s.y*2);s.t=0;const el=$(`#game [data-id="${q}"]`);if(el&&S.win!=='settle')num(rect(el),'+'+n)}else s.t=s.dur}}
 if(who('butter')){S.butter+=dt;if(S.butter>=45){S.butter=0;add(9,2)}}if(who('cheese')){S.cheese+=dt;if(S.cheese>=45){S.cheese=0;add(11,2)}}
 if(S.win!=='lab'&&S.win!=='machine'&&S.win!=='settle'){S.mk=(S.mk+dt)%10;S.oven.o1+=dt;if(S.oven.o1>=90){S.oven.o1=0;add(12,4)}if(S.stock[11]){S.oven.o2+=dt;if(S.oven.o2>=90){S.oven.o2=0;S.stock[11]--;add(13,4)}}S.clock+=dt;if(S.clock>=1260){S.clock=1260;S.card=S.ask=null;S.win='settle';render()}}
 let rr=0;for(const r of S.rv)r.t-=dt;if(S.rvs&&(S.rvs.left-=dt)<=0){S.rvs=null;rr=1}if(!S.rvs&&S.rv[0]?.t<=0){S.rvs={...S.rv.shift(),left:6};S.rlog.unshift(S.rvs);snd('ring');rr=1}if(rr){render();if(S.rvs)$('#game .rvw')?.classList.add('ding')}
 const n=JSON.stringify([Object.keys(S.slot).map(q=>[st(q),S.slot[q].care>0]),S.stock[0]>=S.cap,!S.stock[11]]);if(n!==sig){sig=n;render()}else paint()}
// 가이드의 화면 버튼이 여는 상태
function open(id){S=fresh();last='';S.talk=null
 if(['terrace','kitchen','farm','pasture'].includes(id)){S.place=id;if(id==='terrace')S.floor='T1'}
 if(id==='cafe')S.card='o1';if(id==='terrace')S.card='vend';if(id==='kitchen')S.card='butter';if(id==='farm')S.card='f1';if(id==='pasture')S.card='r1'
 if(id==='book'){S.from='dogam';S.win='book'}else if(id==='skin'){S.sk=['oven','o1'];S.skp=1;S.win='skin'}else if(isPop(id)||[...PANEL,'settle','lab','machine'].includes(id)&&id!=='place')S.win=id
 if(id==='place')A.win('place');render()}
const screen=()=>S.win||S.place
// 픽업대의 컵을 끌어서 주문서에 놓기
let dg=null
addEventListener('pointerdown',e=>{const c=e.target.closest?.('#game [data-cup]');dg=c?{i:+c.dataset.cup,x:e.clientX,y:e.clientY,src:c.querySelector('img').src}:null})
addEventListener('pointermove',e=>{if(!dg)return;if(!dg.el){if(Math.hypot(e.clientX-dg.x,e.clientY-dg.y)<6)return;dg.el=document.createElement('img');dg.el.src=dg.src;dg.el.className='dragc';$('#game').append(dg.el)}const b=$('#game').getBoundingClientRect();dg.el.style.left=(e.clientX-b.x)/k-14+'px';dg.el.style.top=(e.clientY-b.y)/k-16+'px'})
addEventListener('pointerup',e=>{const d=dg;dg=null;if(!d?.el)return;d.el.remove();const o=document.elementFromPoint(e.clientX,e.clientY)?.closest('#game [data-order]');if(o){S.mc.sel=d.i;act('give:'+o.dataset.order)}})
addEventListener('pointercancel',()=>{dg?.el?.remove();dg=null})
// 번호를 붙일 수 있는 곳인지. 팝업이 떠 있으면 팝업 안만
const pinok=x=>{const w=S.win,p=x.closest('#pnl'),r=x.closest('#rail'),o=x.closest('#ov'),t=x.closest('#st');return !w?!p:PANEL.includes(w)?w==='place'?!r:!!p:w==='settle'||isPop(w)?!!o:true}
return{open,screen,pinok,click,key,tick,rect,setK:v=>k=v,close:()=>act('close'),sound:false,hold:false,get S(){return S}}
})()
