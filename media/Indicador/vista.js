let results=[];
chrome.runtime.onMessage.addListener(msg=>{
 if(msg==='sample'&&window!==top){
  const sample=salaMeter.measure();if(sample)chrome.runtime.sendMessage({sample})
 }
 if(window!==top)return;
 if(msg?.data)results.push(msg.data);
 if(msg==='toggle')salaMeter.toggle(async()=>{
  const direct=salaMeter.measure();if(direct)return direct;
  results=[];chrome.runtime.sendMessage('read');await new Promise(r=>setTimeout(r,190));
  return results.sort((a,b)=>b.rank-a.rank)[0]
 });
});
window.addEventListener('keydown',e=>{
 if(e.isTrusted&&e.key==='F9'&&!e.repeat){
  if(e.shiftKey){e.preventDefault();e.stopImmediatePropagation();if(window===top)globalThis.salaGoBack();else chrome.runtime.sendMessage('go-back');return}
  globalThis.lastVista=performance.now();e.preventDefault();e.stopImmediatePropagation();chrome.runtime.sendMessage('vista');
 }
},true);

{
let salaItem=null, anchorX=null, lastPoint=null, ring=null;

const coverLink='a[href*="/watch/"],a[href*="/series/"],a[href*="/movie/"],a[href*="/musicvideo/"],a[href*="/artist/"]';
let selectedCover=null;
function buildTiles(root){
 const tiles=new Map(),groups=new Set(),seen=new Set();
 for(const img of root.querySelectorAll('img,picture,[data-t="poster"],[class*="poster-image"],[class*="thumbnail__image"]')){
  const r=img.getBoundingClientRect();
  if(r.width<80||r.height<55||r.width>innerWidth*.58||r.height>innerHeight*.9||r.right<0||r.left>innerWidth||r.top>innerHeight*1.8||r.bottom<0)continue;
  if(!img.checkVisibility({visibilityProperty:true,opacityProperty:true})||img.closest('header,nav,[inert]'))continue;
  const key=[r.left,r.top,r.width,r.height].map(n=>Math.round(n/4)).join(',');
  if(seen.has(key))continue;
  let group=null,a=null,node=img;
  for(let i=0;i<10&&node&&node!==root&&node!==document.body;i++,node=node.parentElement){
   const q=node.getBoundingClientRect();
   if(q.width>r.width*1.5+18||q.height>r.height*2.7+100)break;
   if(!q.width||!q.height)continue;
   const anchors=node.matches(coverLink)?[node]:Array.from(node.querySelectorAll(coverLink));
   if(!anchors.length)continue;
   const links=anchors.filter(el=>!el.closest('[inert]')&&el.getAttribute('aria-disabled')!=='true');
   if(!links.length)continue;
   if(!a){
    const weight=el=>{const b=el.getBoundingClientRect();return (el.contains(img)?500:0)+(b.width>=r.width*.7&&b.height>=r.height*.7?300:0)+(/\/watch\//.test(el.pathname)?100:0)+(el.checkVisibility({visibilityProperty:true})?10:0)};
    a=links.sort((a,b)=>weight(b)-weight(a))[0]
   }
   if(q.width>=r.width*.8)group=node;
   if(node.matches('article,li,[data-t=carousel-card],[data-t=content-card],[data-t=browse-card],[data-t=playable-card]'))break
  }
  if(!a||tiles.has(a))continue;
  seen.add(key);group=group||a;groups.add(group);tiles.set(a,{img,group,r});
 }
 return {tiles,inside(a){for(let p=a;p&&p!==root;p=p.parentElement)if(groups.has(p))return true;return false}}
}


function unfocusSala(){
 selectedCover=null;
 if(salaItem)salaItem.removeAttribute('data-couch-focus');
 salaItem=null;anchorX=null;ring?.remove();ring=null
}
function place(){
 if(!salaItem?.isConnected){ring?.remove();ring=null;return}
 const r=(selectedCover?.isConnected?selectedCover:salaItem).getBoundingClientRect();
 if(!ring){ring=document.createElement('div');ring.style.cssText='position:fixed;z-index:2147483646;pointer-events:none;border:3px solid white;box-shadow:0 0 0 4px #1687ee,0 0 20px #007fffbb;border-radius:10px;box-sizing:border-box;transition:top 90ms,left 90ms,width 90ms,height 90ms';document.documentElement.append(ring)}
 if(inPlayer())topLayer(ring);
 Object.assign(ring.style,{left:(r.left-3)+'px',top:(r.top-3)+'px',width:(r.width+6)+'px',height:(r.height+6)+'px'})
}
window.addEventListener('scroll',()=>{if(ring)requestAnimationFrame(place)},true);
window.addEventListener('resize',()=>{if(ring)place()});
function stepSala(dir){
 const root=Array.from(document.querySelectorAll('dialog[open],[role=dialog],[aria-modal=true],[role=menu]')).filter(a=>a.getClientRects().length&&getComputedStyle(a).visibility!=='hidden').pop()||document;
 const v=dir==='Up'||dir==='Down',sign=dir==='Left'||dir==='Up'?-1:1;
 const {tiles,inside}=buildTiles(root);
 const current=tiles.get(salaItem);
 const cur=current?.r||(salaItem?.isConnected&&root.contains(salaItem)&&salaItem.getClientRects().length?salaItem.getBoundingClientRect():null);
 const x=cur?cur.left+cur.width/2:lastPoint?.x??innerWidth*.24,y=cur?cur.top+cur.height/2:lastPoint?.y??innerHeight*.48;
 let pick,score=Infinity;
 const card='a[href*="/watch/"],a[href*="/series/"],a[href*="/movie/"],a[href*="/musicvideo/"]';
 for(const a of root.querySelectorAll('a[href],button:not([disabled]),input:not([disabled]),[role=button],[role=link],[role=option],[role=tab],[role=menuitem],[tabindex="0"]')){
  const tile=tiles.get(a);if(!tile&&inside(a))continue;
  if(a===salaItem||!tile&&a.closest('[inert],[aria-hidden=true],[aria-disabled=true]')||a.contains(salaItem)||salaItem?.contains(a))continue;
  const r=tile?.r||a.getBoundingClientRect(),cx=r.left+r.width/2,cy=r.top+r.height/2;
  if(r.width<16||r.height<14||r.height>innerHeight*.95||r.width>innerWidth*.97||r.right<10||r.left>innerWidth-10||r.bottom<0||r.top>innerHeight+(v&&sign>0?innerHeight*.7:0))continue;
  const isCard=!!tile||a.matches(card)&&r.width>85&&r.height>54;
  if(!tile&&tiles.size&&!a.closest('header,nav,dialog,[role=dialog],[role=menu]')){
   if(a.matches(card)&&r.height<50)continue;
   if(a.closest('h2,h3,h4,[class*="subtitle"],[data-t*="subtitle"],[class*="metadata"]'))continue;
   if(/^(subtitulado|doblado|subtitulos|subtítulos|sub|dub|sub[/]dub)$/i.test((a.innerText||'').trim()))continue
  }
  if(!tile&&!isCard&&a.closest('[data-t=carousel-card],[data-t=content-card],article')?.querySelector(card))continue;
  let n=Math.hypot(cx-x,cy-y)-(tile?260:isCard?120:0);
  if(cur){
   const f=sign*(v?cy-y:cx-x);
   if(f<Math.max(10,.35*Math.min(v?r.height:r.width,v?cur.height:cur.width)))continue;
   const overlap=Math.min(cur.bottom,r.bottom)-Math.max(cur.top,r.top);
   const sameRow=overlap>Math.min(cur.height,r.height)*.4;
   if(v&&sameRow||!v&&!sameRow)continue;
   if(!v){
    if(cx<0||cx>innerWidth)continue;
    n=f+Math.abs(cy-y)*1.6;
   }else{
    const ax=anchorX??x,offset=Math.abs(cx-ax),gap=Math.max(0,Math.max(r.left-ax,ax-r.right));
    n=f+gap*2.8+offset*.4;
    if(cy>=innerHeight)n+=25;
   }
   if(current&&!tile&&!a.closest("header,nav"))n+=v?320:1100;
  }
  if(n>=score||!tile&&!a.checkVisibility({opacityProperty:true,visibilityProperty:true}))continue;
  const px=Math.min(innerWidth-2,Math.max(2,cx)),py=Math.min(innerHeight-2,Math.max(2,cy));
  const front=document.elementFromPoint(px,py);
  if(cy<innerHeight&&!tile?.group.contains(front)&&!tile?.img.contains(front)&&!a.contains(front)&&!a.closest('article,[data-t=carousel-card],[data-t=content-card]')?.contains(front))continue;
  score=n;pick=a
 }
 if(!pick){
  if(v){window.scrollBy({top:sign*innerHeight*.45,behavior:'instant'});if(cur)place()}
  else if(cur){const rail=salaItem.closest('section,[data-t*=carousel],[class*=carousel]');const next=rail?.querySelector(sign>0?'button[aria-label*="iguiente"],button[aria-label*="Next"]':'button[aria-label*="nterior"],button[aria-label*="Previous"]');if(next&&!next.disabled)next.click()}
  return true
 }
 anchorX=v&&cur?(anchorX??x):null;
 salaItem?.removeAttribute('data-couch-focus');salaItem=pick;selectedCover=tiles.get(pick)?.img||null;pick.setAttribute('data-couch-focus','1');
 if(!selectedCover&&!pick.matches('input,textarea'))pick.focus({preventScroll:true});
 const visual=selectedCover||pick;const r=visual.getBoundingClientRect();
 if(r.bottom>innerHeight-12||r.top<60&&r.bottom>85)visual.scrollIntoView({block:'center',inline:'nearest',behavior:'instant'});
 else if(r.left<0||r.right>innerWidth)visual.scrollIntoView({block:'nearest',inline:'nearest',behavior:'instant'});
 place();lastPoint=null;return true
}

 const player=()=>document.fullscreenElement?.querySelector("video")||document.fullscreenElement?.closest("video")||/\/(watch|musicvideo|movie)\//.test(location.pathname)&&Array.from(document.querySelectorAll("video")).find(v=>v.clientWidth>innerWidth*.62&&v.clientHeight>innerHeight*.42);
 const modal=()=>Array.from(document.querySelectorAll("dialog[open],[role=dialog],[aria-modal=true],[role=menu]")).some(a=>a.clientWidth);
 const typing=()=>document.activeElement?.matches('input,textarea,[contenteditable=true]');

 const isEpisode=path=>/\/(watch|musicvideo|movie)\//i.test(path);
 const isCatalog=path=>/\/(discover|series|videos|search|watchlist|history|browse)(\/|$)/i.test(path)||/^\/(?:[a-z]{2}(?:-[a-z]{2})?\/?)?$/i.test(path);
 let remembered='',lastBack=-2000;
 function remember(){
  if(isCatalog(location.pathname)){
   remembered=location.href;
   try{sessionStorage.setItem('sala.lastCatalog',remembered)}catch{}
  }
 }
 if(window===top)remember();
 function returnFromEpisode(){
  if(!isEpisode(location.pathname))return false;
  const nav=window.navigation;
  const candidates=(nav?.entries?.()||[]).slice(0,nav?.currentEntry?.index||0).reverse().map(x=>x.url);
  let saved='';try{saved=sessionStorage.getItem('sala.lastCatalog')}catch{}
  const series=document.querySelector('a[href*="/series/"]')?.href;
  const list=[...candidates,remembered,saved,document.referrer,series];
  let dest='/';
  for(const s of list){
   if(!s)continue;
   try{const u=new URL(s);if(u.origin===location.origin&&isCatalog(u.pathname)){dest=u.href;break}}catch{}
  }
  for(const video of document.querySelectorAll('video'))video.pause();
  if(document.fullscreenElement)try{document.exitFullscreen().catch(()=>{})}catch{}
  location.replace(dest);
  return true
 }
 function back(){
  if(performance.now()-lastBack<600)return;
  lastBack=performance.now();
  if(returnFromEpisode())return;
  if(typing()){document.activeElement.blur();return}
  if(document.fullscreenElement){document.exitFullscreen().catch(()=>{});return}
  const nav=window.navigation;
  const prev=nav?.entries?.()[nav.currentEntry?.index-1]?.url;
  if(prev&&new URL(prev).origin===location.origin&&!isEpisode(new URL(prev).pathname)){history.back();return}
  if(location.pathname!=='/'&&!/\/discover\/?$/.test(location.pathname))location.assign('/');
 }
 chrome.runtime.onMessage.addListener(msg=>{if(msg==='sala-back')back()});


 globalThis.salaGoBack=back;

 function activeLayer(){
  const fs=document.fullscreenElement;
  return fs?fs.tagName!=='IFRAME':window===top||!!document.querySelector('video')&&document.hasFocus()&&innerWidth>500;
 }
 function inPlayer(){
  return !!document.fullscreenElement||isEpisode(location.pathname)&&!!player()||window!==top&&!!document.querySelector('video')
 }
 function topLayer(el){
  if(!el?.isConnected)return;
  if(el.matches(':popover-open'))return;
  el.setAttribute('popover','manual');
  Object.assign(el.style,{margin:'0',padding:'0',inset:'auto',backgroundColor:el===ring?'transparent':'#1183e8db'});
  if(el===cursor){el.style.left='0';el.style.top='0'}
  try{el.showPopover()}catch{el.removeAttribute('popover');const root=document.fullscreenElement;if(root&&root.tagName!=='VIDEO'&&el.parentNode!==root)root.append(el)}
 }
 let lastWake=-1000,navTimer=0;
 function wake(px,py){
  const now=performance.now();if(now-lastWake<85)return;lastWake=now;
  const target=document.elementFromPoint(px,py)||document.fullscreenElement;
  if(!target)return;
  const opts={clientX:px,clientY:py,view:window,bubbles:true,composed:true,movementX:1,pointerType:'mouse'};
  target.dispatchEvent(new PointerEvent('pointermove',opts));
  target.dispatchEvent(new MouseEvent('mousemove',opts))
 }

 let keepBar=0,barTimer=0,lastReveal=-9999;
 const marked=new Set();
 function resetBar(){
  clearTimeout(barTimer);
  for(const el of marked)el.removeAttribute('data-sala-revealed');
  marked.clear();
  if(inPlayer())unfocusSala()
 }
 function revealBar(){
  const root=document.fullscreenElement||document;
  if(!document.querySelector('style[data-sala-visibility]')){
   const style=document.createElement('style');style.dataset.salaVisibility='1';
   style.textContent='[data-sala-revealed]{opacity:1!important;visibility:visible!important;pointer-events:auto!important;transition:none!important}';
   document.documentElement.append(style)
  }
  for(const button of root.querySelectorAll('button,[role=button],[role=slider],input[type=range]')){
   const b=button.getBoundingClientRect();
   if(!b.width||!b.height||b.top<innerHeight*.68||b.top>innerHeight||button.closest('[role=menu],[role=listbox],[role=dialog],[hidden]'))continue;
   for(let el=button;el&&el!==root&&el!==document.body;el=el.parentElement){
    const cs=getComputedStyle(el);
    if(cs.opacity==='0'||cs.visibility==='hidden'||cs.pointerEvents==='none'){
     if(el.getBoundingClientRect().height>innerHeight*.45&&el.querySelector('video'))break;
     el.setAttribute('data-sala-revealed','');marked.add(el)
    }
   }
  }
  clearTimeout(barTimer);barTimer=setTimeout(resetBar,4000)
 }
 function summon(){
  lastReveal=performance.now();
  wake(innerWidth*.5,innerHeight*.73);
  revealBar();
 }


 function visibleControl(el){
  if(!el?.isConnected||!el.checkVisibility({opacityProperty:true,visibilityProperty:true})||el.closest('[hidden],[aria-hidden=true],[inert],[aria-disabled=true]')||el.disabled)return false;
  const r=el.getBoundingClientRect();
  if(r.width<10||r.height<10||r.height>innerHeight*.45||r.width>innerWidth*.94)return false;
  const mid=document.elementFromPoint(r.left+r.width/2,r.top+r.height/2);
  return !!mid&&el.contains(mid)
 }
 function navVideo(dir,retry=0){
  clearTimeout(navTimer);
  if(!activeLayer()||!inPlayer())return;
  if(!retry)summon();else revealBar();
  const fs=document.fullscreenElement||document;
  const root=Array.from(fs.querySelectorAll('[role=menu],[role=listbox],[role=dialog],[aria-modal=true]')).filter(a=>a.checkVisibility({opacityProperty:true,visibilityProperty:true})&&a.getBoundingClientRect().width>0).pop()||fs;
  const all=Array.from(root.querySelectorAll('button,[role=button],[role=menuitem],[role=option],[role=menuitemradio],[role=radio],[role=switch],[role=tab],input:not([type=range]),[tabindex="0"],a[href]')).filter(visibleControl);
  const items=all.filter(a=>!all.some(b=>a!==b&&a.contains(b)));
  if(root===fs&&!items.some(a=>a.getBoundingClientRect().top>innerHeight*.68)&&retry<5){navTimer=setTimeout(()=>navVideo(dir,retry+1),85);return}
  const cur=items.includes(salaItem)?salaItem.getBoundingClientRect():null;
  const vertical=dir==='Up'||dir==='Down',sign=dir==='Left'||dir==='Up'?-1:1;
  let best=Infinity,pick;
  for(const a of items){
   if(a===salaItem)continue;
   const r=a.getBoundingClientRect(),cx=r.left+r.width/2,cy=r.top+r.height/2;
   let cost;
   if(cur){
    const dx=cx-(cur.left+cur.width/2),dy=cy-(cur.top+cur.height/2);
    const row=Math.abs(dy)<Math.max(16,Math.min(cur.height,r.height)*.65);
    const f=sign*(vertical?dy:dx);
    if(f<7||vertical===row)continue;
    cost=f+(vertical?Math.abs(dx)*1.4:Math.abs(dy)*3);
   }else{
    cost=root===fs?Math.abs(cy-innerHeight*.95)*4+cx:cy+cx*.05;
   }
   if(cost<best){best=cost;pick=a}
  }
  if(!pick&&!cur&&retry<3){wake(innerWidth*.5,innerHeight*.86);navTimer=setTimeout(()=>navVideo(dir,retry+1),95);return}
  if(!pick&&!cur){unfocusSala();return}
  if(pick){salaItem?.removeAttribute('data-couch-focus');salaItem=pick;pick.setAttribute('data-couch-focus','1');pick.focus({preventScroll:true})}
  place()
 }
 document.addEventListener('fullscreenchange',()=>{
  clearTimeout(navTimer);resetBar();unfocusSala();
  if(!activeLayer()){clearCursor();if(document.fullscreenElement?.tagName==='IFRAME')document.fullscreenElement.focus({preventScroll:true});return}
  x=Math.min(innerWidth-4,Math.max(4,x));y=Math.min(innerHeight-4,Math.max(4,y));
  if(cursor){if(cursor.matches(':popover-open'))cursor.hidePopover();if(performance.now()-lastStick<3200)requestAnimationFrame(()=>{if(stickPointer)placeCursor()})}
 });


 function act(k){
  if(!activeLayer())return false;
  const video=player();
  if(k==='Escape'){
   if(typing()){document.activeElement.blur();return true}
   if(document.fullscreenElement){document.exitFullscreen().catch(()=>{});return true}if(modal())return false;
   unfocusSala();
   const nav=window.navigation,prev=nav?.entries()[nav.currentEntry?.index-1];
   if(prev?.url&&new URL(prev.url).origin===location.origin){history.back();return true}
   if(/\/(watch|series|musicvideo|movie)\//.test(location.pathname)){location.assign('/');return true}
   return false
  }
  if(typing())return false;
  if(inPlayer()){
   if(k.startsWith("Arrow")){navVideo(k.slice(5));return true}
   if(k==="Enter"&&stickPointer&&virtual)return aim();
   if(k==="Enter"&&salaItem){
    const a=salaItem;unfocusSala();
    if(visibleControl(a))a.click();else navVideo("Down");
    return true
   }
  }
  if(video&&!modal()){
   if(k==='Enter'&&virtual&&stickPointer)return aim();
   if(k==='Enter'||k===' '){if(video.paused)video.play().catch(()=>{});else video.pause();return true}
   if(k==='ArrowLeft'||k==='ArrowRight'){video.currentTime=Math.max(0,video.currentTime+(k==='ArrowLeft'?-10:10));return true}
  }
  if(k.startsWith('Arrow'))return stepSala(k.slice(5));
  if(k==='Enter'){
   if(virtual&&stickPointer)return aim();
   if(!salaItem?.isConnected)return stepSala('Down');
   const a=salaItem,cover=selectedCover;unfocusSala();if(!cover)a.focus({preventScroll:true});if(!a.matches('input,textarea'))a.click();return true
  }
  return false
 }
 let nativeUntil=0,previous=[],repeat=0,held='',href=location.href;
 window.addEventListener('keydown',e=>{
  if(!activeLayer()||!e.isTrusted||e.ctrlKey||e.altKey||e.metaKey)return;
  if(!['F8','F9','ArrowLeft','ArrowRight','ArrowUp','ArrowDown','Escape','Enter',' '].includes(e.key))return;
  sent.set(e.key,performance.now());if(e.key==="F8"){nativeUntil=performance.now()+800;}
  if(e.key.startsWith('Arrow')||e.key==='F8')clearCursor();
  if(e.key==='F8'||act(e.key)){e.preventDefault();e.stopImmediatePropagation()}
 },true);
 let physicalMove=-5000;
 const sent=new Map();
 function defer(k,f){
  const t=performance.now();setTimeout(()=>{
   if(!document.hasFocus()||document.hidden||performance.now()<nativeUntil)return;
   if((sent.get(k)??-999)<t-125)f()
  },85)
 }
 window.addEventListener('keydown',e=>{
  if(!e.isTrusted)return;
  sent.set(e.key,performance.now());
  if(e.key==='F8'){nativeUntil=performance.now()+800;}
  
 },true);

 let cursor=null,x=innerWidth/2,y=innerHeight/2,lastFrame=0,lastStick=-10000;
 let stickPointer=false,virtual=false;
 function clearCursor(){
  if(cursor)cursor.remove();cursor=null;stickPointer=false;virtual=false;lastStick=-10000
 }
 function placeCursor(){
  if(!cursor?.isConnected){
   cursor=document.createElement('div');
   cursor.style.cssText='position:fixed!important;top:0;left:0;z-index:2147483647;pointer-events:none;width:21px;height:21px;box-sizing:border-box;border:3px solid white;border-radius:50%;background:#1183e8db;box-shadow:0 0 0 2px #07142b,0 2px 9px #0009;will-change:transform;margin:0;padding:0';
   cursor.setAttribute('aria-hidden','true');
   cursor.setAttribute('popover','manual');
   document.documentElement.append(cursor);
   try{cursor.showPopover()}catch{cursor.removeAttribute('popover')}
  }
  if(inPlayer()){topLayer(cursor);if(virtual)wake(x,y)}
  cursor.style.transform='translate3d('+(x-10.5)+'px,'+(y-10.5)+'px,0)';
  cursor.style.opacity='1'
 }
 function aim(){
  if(!cursor||!stickPointer)return false;
  const target=document.elementFromPoint(x,y);
  const a=target?.closest('a,button,input,[role=button],[role=link],[tabindex]')||target;
  if(!a)return false;
  placeCursor();a.focus?.({preventScroll:true});a.click?.();return true
 }
 function movePointer(pad,now,dir){
  const dt=lastFrame?Math.min(32,Math.max(1,now-lastFrame)):12;lastFrame=now;
  if(dir){if(cursor)clearCursor();return}
  const dx=pad.axes[2]||0,dy=pad.axes[3]||0,m=Math.hypot(dx,dy);
  if(m<=.19){if(cursor&&now-lastStick>3200)cursor.style.opacity='0';return}
  lastStick=now;
  if(!stickPointer){unfocusSala();stickPointer=true}
  virtual=now-physicalMove>60;
  if(virtual){
   const distance=dt*1.26*Math.pow(Math.min(1,(m-.19)/.81),1.55);
   x=Math.max(3,Math.min(innerWidth-4,x+dx*distance/m));y=Math.max(3,Math.min(innerHeight-4,y+dy*distance/m));
  }
  lastPoint={x,y};if(!inPlayer()||virtual)placeCursor();else if(cursor)cursor.style.opacity="0";if(inPlayer()&&now-lastReveal>420){lastReveal=now;revealBar()}
 }
 window.addEventListener('blur',()=>{if(!document.fullscreenElement||document.hidden)clearCursor()});
 window.addEventListener('pointermove',e=>{
  if(!activeLayer()||!e.isTrusted||(!e.movementX&&!e.movementY))return;
  if(inPlayer()&&Math.abs(e.clientX-innerWidth*.5)<14&&Math.abs(e.clientY-innerHeight*.73)<14&&performance.now()-lastStick>120)return;
  x=e.clientX;y=e.clientY;physicalMove=performance.now();lastPoint={x,y};
  if(ring||salaItem)unfocusSala();
  if(inPlayer()&&activeLayer()){virtual=false;stickPointer=true;lastStick=physicalMove;if(cursor)cursor.style.opacity="0";if(physicalMove-lastReveal>420){lastReveal=physicalMove;revealBar()}}else if(physicalMove-lastStick<150){virtual=false;placeCursor()}
  else if(cursor)clearCursor()
 },true);
 window.addEventListener('pointerdown',e=>{if(e.isTrusted)sent.set('Enter',performance.now())},true);
 window.addEventListener('click',e=>{
  if(!e.isTrusted||!virtual||!stickPointer||performance.now()-lastStick>3200||Math.hypot(e.clientX-x,e.clientY-y)<15)return;
  e.preventDefault();e.stopImmediatePropagation();aim()
 },true);

 function poll(){
  if(document.hidden||!activeLayer()||!document.hasFocus())return;
  if(href!==location.href){resetBar();clearCursor();if(window===top)remember();unfocusSala();lastPoint=null;href=location.href}
  const now=performance.now();
  let connected;try{connected=navigator.getGamepads?.()}catch{return}const pads=Array.from(connected||[]).filter(p=>p&&p.mapping==='standard');
  const pad=pads.find(p=>p.buttons.some(b=>b.pressed)||p.axes.slice(0,4).some(n=>Math.abs(n)>.23))||pads[0];
  if(cursor&&now-lastStick>3200)cursor.style.opacity='0';if(!pad){previous=[];return}
  const down=pad.buttons.map(b=>b.pressed);
  const hit=i=>down[i]&&!previous[i];
  if(now>nativeUntil){
   const [lx,ly]=pad.axes;const stick=Math.max(Math.abs(lx),Math.abs(ly))>(held?0.38:0.52)?(Math.abs(lx)>Math.abs(ly)?(lx<0?'ArrowLeft':'ArrowRight'):(ly<0?'ArrowUp':'ArrowDown')):'';const dir=down[12]?'ArrowUp':down[13]?'ArrowDown':down[14]?'ArrowLeft':down[15]?'ArrowRight':stick;
   movePointer(pad,now,dir);
   if(dir&&(held!==dir||now>repeat)){defer(dir,()=>act(dir));repeat=now+(held!==dir?410:190)}
   held=dir;
   if((hit(0)||hit(7)||hit(11))&&stickPointer)defer('Enter',()=>aim());else if(hit(0)&&now-physicalMove>550)defer('Enter',()=>act('Enter'));
   if(hit(1))defer('Escape',()=>window===top?back():chrome.runtime.sendMessage('go-back'));
   if(hit(2))defer(' ',()=>act(' '));
   if(hit(8))defer('F9',()=>{if(performance.now()-(globalThis.lastVista||-999)>260)chrome.runtime.sendMessage('vista')});
  }
  previous=down
 }
 let lastTick=-1;function sample(){const n=performance.now();if(n-lastTick>=5){lastTick=n;poll()}}
 function frame(){requestAnimationFrame(frame);sample()}
 requestAnimationFrame(frame);setInterval(()=>{if(performance.now()-lastTick>13)sample()},12);
}

