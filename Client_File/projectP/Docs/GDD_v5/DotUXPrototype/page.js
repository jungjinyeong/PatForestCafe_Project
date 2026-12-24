{
const $=i=>document.getElementById(i),e=t=>String(t).replace(/[&<>"]/g,c=>'&#'+c.charCodeAt(0)+';')
const fit=$('fit'),game=$('game'),wrap=$('wrap')
let nums=false,sel=1,cur='',k=1
function size(){const w=wrap.clientWidth,W=Math.max(736,Math.min(w,1920,Math.max(736,(innerHeight-(document.fullscreenElement?0:40))*16/9)));k=W/640;fit.style.width=W+'px';fit.style.height=W*9/16+'px';game.style.transform=`scale(${k})`;G.setK(k)}
$('tabs').innerHTML=SCREENS.map(s=>`<button data-s="${s.id}">${s.name}</button>`).join('')
const scr=()=>SCREENS.find(s=>s.id===cur)
function spec(){
 const s=scr(),el=s.el.find(v=>v[0]===sel)||s.el[0];sel=el[0]
 $('spec').hidden=!nums;if(!nums)return
 $('sname').textContent=s.name;$('ssum').textContent=s.sum
 $('list').innerHTML=s.el.map(v=>`<button data-n="${v[0]}" aria-pressed="${v[0]===sel}"><b>${v[0]}</b>${e(v[1])}</button>`).join('')
 $('body').innerHTML=`<h3>${el[0]}. ${e(el[1])}</h3>${el[2]?`<p><b>보여 줄 정보</b> ${e(el[2])}</p>`:''}<table class="stack"><thead><tr><th>조건</th><th>화면 표시</th><th>누르면</th></tr></thead><tbody>${el[3].map(r=>`<tr><td data-l="조건">${e(r[0])}</td><td data-l="화면 표시">${e(r[1])}</td><td data-l="누르면">${e(r[2])}</td></tr>`).join('')}</tbody></table><p><b>바뀌는 값</b> ${e(el[4])}</p>`
}
function pins(){
 game.querySelectorAll('.pin').forEach(p=>p.remove());if(!nums)return
 const seen=new Set
 const at=[...game.querySelectorAll('[data-p]')].filter(x=>{const p=x.dataset.p;if(seen.has(p)||!scr().el.some(v=>v[0]===+p))return false;
  if(!G.pinok(x))return false;seen.add(p);return true}).map(x=>[x.dataset.p,G.rect(x)])
 for(const [p,r] of at)game.insertAdjacentHTML('beforeend',`<button class="pin" style="left:${Math.max(9,Math.min(631,r.x+4))}px;top:${Math.max(9,Math.min(351,r.y+4))}px" aria-pressed="${+p===sel}" aria-label="${p}번 설명" data-n="${p}"><i>${p}</i></button>`)
}
G.onrender=()=>{const id=G.screen();if(id!==cur){cur=id;sel=1;for(const b of $('tabs').children){const on=b.dataset.s===id;b.setAttribute('aria-pressed',on);if(on)$('tabs').scrollLeft=b.offsetLeft-$('tabs').clientWidth/2+b.offsetWidth/2}spec()}pins()}
const pick=n=>{sel=+n;spec();pins()}
game.onclick=v=>{const p=v.target.closest('.pin');p?pick(p.dataset.n):G.click(v)}
addEventListener('keydown',v=>{if(v.target.closest('#game')||v.target===document.body)G.key(v)})
$('tabs').onclick=v=>{const s=v.target.dataset.s;if(s){cur='';G.open(s)}}
$('list').onclick=v=>{const b=v.target.closest('button');if(b){pick(b.dataset.n);$('list').querySelector(`[data-n="${sel}"]`).focus()}}
$('num').onclick=()=>{nums=!nums;$('num').setAttribute('aria-pressed',nums);$('num').textContent=nums?'번호 숨기기':'번호와 설명 보기';spec();pins()}
$('reset').onclick=()=>{cur='';G.open('cafe')}
const rows=(id,a)=>{const l=[...$(id).parentNode.rows[0].cells].map(c=>c.textContent);$(id).innerHTML=a.map(r=>'<tr>'+r.map((c,i)=>`<td data-l="${l[i]}">${e(c)}</td>`).join('')+'</tr>').join('')}
rows('railmap',RAILMAP);rows('diff',DIFF);rows('look',LOOK);rows('feel',FEEL);rows('keys',KEYS)
$('emos').innerHTML=EMO.map(([a,t])=>`<div><span class="em ${a.length>1?'y':''}">${a.map(n=>ART[n]?`<img src="${ART[n][0]}" width="${ART[n][1]*2}" height="${ART[n][2]*2}" alt="">`:`<b>${n}</b>`).join('')}</span>${e(t)}</div>`).join('')
$('full').onclick=()=>wrap.requestFullscreen?.()
addEventListener('resize',()=>{size();pins()})
size();G.open('cafe');setInterval(G.tick,200)
document.fonts?.ready.then(()=>{size();cur='';G.open('cafe')})
}
