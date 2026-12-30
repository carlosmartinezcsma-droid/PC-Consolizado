'use strict';
// Executed only in the top frame of the separate Brave window.
module.exports=function salaNavigation(){
 if(top!==window||globalThis.salaNav)return;
 let lastBits=0,lastTime=0;
 function pollPad(now){
  requestAnimationFrame(pollPad);
  if(document.hidden||!document.hasFocus()){lastBits=0;return}
  let pads;try{pads=navigator.getGamepads()}catch{return}
  let bits=0,rx=0,ry=0;
  for(const p of pads){
   if(!p?.connected)continue;
   const sony=p.mapping!=='standard'&&/054c|sony|dualshock|dualsense|wireless controller/i.test(p.id);
   const masks=sony?[16384,4096,8192,32768,256,512,1024,2048,32,16,64,128]:
    [4096,8192,16384,32768,256,512,1024,2048,32,16,64,128,1,2,4,8];
   masks.forEach((bit,i)=>{if(p.buttons[i]?.pressed)bits|=bit});
   if(p.mapping!=='standard'&&Math.abs(p.axes[9])<=1)bits|=[1,9,8,10,2,6,4,5][Math.round((p.axes[9]+1)*3.5)]||0;
   const [x,y]=p.axes;const u=p.axes[2]||0,v=p.axes[sony?5:3]||0;if(Math.hypot(u,v)>.21&&Math.hypot(u,v)>Math.hypot(rx,ry)){rx=u;ry=v}
   if(!(bits&15)&&Math.max(Math.abs(x),Math.abs(y))>.57)bits|=Math.abs(x)>Math.abs(y)?(x<0?4:8):(y<0?1:2);
  }
  if(bits!==lastBits||(bits&&now-lastTime>52)||((rx||ry)&&now-lastTime>10)){
   lastBits=bits;lastTime=now;
   globalThis.__couchPad?.([bits,Math.round(rx*32767),Math.round(ry*32767)].join(","));
  }
 }
 requestAnimationFrame(pollPad);

 let anchor=null,selected=null,ring,raf,editing=false,manual=false;
 const selector='a[href],button,input:not([type=hidden]),textarea,select,summary,[contenteditable=true],[role=button],[role=link],[role=option],[role=menuitem],[role=tab],[role=checkbox],[onclick],[tabindex="0"],video,iframe';
 function field(a){return a?.isContentEditable||a?.matches?.('textarea,input:not([type=hidden]):not([type=submit]):not([type=button]):not([type=radio]):not([type=checkbox]):not([type=range]):not([type=file])')&&!a.readOnly}
 function keyboard(on){
  if(editing===on)return;
  editing=on;globalThis.__couchKb?.(on?'show':'hide');
 }
 function clear(){
  selected=null;ring?.remove();cancelAnimationFrame(raf);
 }
 function paint(){
  cancelAnimationFrame(raf);
  if(!selected?.isConnected||!document.hasFocus()){clear();return}
  if(!ring){
   ring=document.createElement('div');ring.setAttribute('aria-hidden','true');
   ring.style.cssText='all:initial;position:fixed!important;pointer-events:none!important;z-index:2147483647!important;border:4px solid #fff!important;border-radius:12px!important;box-shadow:0 0 0 4px #1485ff,0 0 26px #006dfa!important;box-sizing:border-box!important';
  }
  const root=document.querySelector('dialog[open]')||document.documentElement;
  if(ring.parentElement!==root)root.appendChild(ring);
  const r=selected.getBoundingClientRect();
  Object.assign(ring.style,{left:(r.left-3)+'px',top:(r.top-3)+'px',width:(r.width+6)+'px',height:(r.height+6)+'px'});
 }
 function redraw(){if(selected){cancelAnimationFrame(raf);raf=requestAnimationFrame(paint)}}
 addEventListener('scroll',redraw,true);addEventListener('resize',redraw);
 addEventListener('blur',()=>{if(!document.hasFocus()){keyboard(false);clear()}});
 addEventListener('pagehide',()=>{keyboard(false);clear()});
 document.addEventListener('visibilitychange',()=>{if(document.hidden){keyboard(false);clear()}});
 document.addEventListener('fullscreenchange',()=>{keyboard(false);clear()});
 document.addEventListener('focusin',e=>{if(field(e.target)&&document.hasFocus()){anchor=e.target;clear();keyboard(true)}},true);
 document.addEventListener('focusout',()=>setTimeout(()=>{if(!field(document.activeElement))keyboard(false)},35),true);
 document.addEventListener('click',e=>{if(field(e.target)&&document.hasFocus())keyboard(true)},true);
 function point(a){
  if(!a?.isConnected)return;
  const r=a.getBoundingClientRect(),l=Math.max(0,r.left),t=Math.max(0,r.top),w=Math.min(innerWidth,r.right)-l,h=Math.min(innerHeight,r.bottom)-t;
  if(w<9||h<9)return;
  for(const fy of [.5,.28,.74]){
   const x=l+w/2,y=t+h*fy,top=document.elementFromPoint(x,y);
   if(top&&a.contains(top))return {x,y};
  }
 }
 function move(k){
  if(document.fullscreenElement)return 'arrow';
  const root=[...document.querySelectorAll('dialog[open],[role=dialog],[aria-modal=true]')].filter(a=>a.clientWidth&&a.clientHeight).pop()||document;
  const v=k==='Up'||k==='Down',sign=k==='Left'||k==='Up'?-1:1;
  const origin=selected||anchor;const cur=point(origin)?origin.getBoundingClientRect():null;
  const x=cur?cur.left+cur.width/2:innerWidth*.18,y=cur?cur.top+cur.height/2:innerHeight*.34;
  let best=Infinity,pick;
  for(const a of root.querySelectorAll(selector)){
   if(a===origin||a.disabled||a.closest('[inert],[aria-hidden=true],[aria-disabled=true]')||a.contains(origin)||origin?.contains(a))continue;
   const r=a.getBoundingClientRect(),cx=r.left+r.width/2,cy=r.top+r.height/2;
   if(r.width<10||r.height<10||r.right<=0||r.left>=innerWidth||r.bottom<=0||r.top>=innerHeight||r.height>innerHeight*1.3)continue;
   const forward=sign*(v?cy-y:cx-x),side=Math.abs(v?cx-x:cy-y);
   if(cur&&forward<Math.max(6,Math.min(v?r.height:r.width,v?cur.height:cur.width)*.35))continue;
   const gap=cur?Math.max(0,side-(v?cur.width+r.width:cur.height+r.height)*.5):0;
   const score=cur?forward+side*1.45+gap*3:Math.hypot(cx-x,cy-y);
   if(score>=best||!point(a)||getComputedStyle(a).opacity==='0')continue;
   pick=a;best=score;
  }
  if(!pick){
   if(!v)return 'arrow';
   const before=scrollY;scrollBy({top:sign*innerHeight*.48,behavior:'instant'});
   if(before!==scrollY){anchor=null;clear();return}
   return 'arrow';
  }
  anchor=selected=pick;
  if(pick.getBoundingClientRect().top<64||pick.getBoundingClientRect().bottom>innerHeight-24)
   pick.scrollIntoView({block:'center',inline:'nearest',behavior:'instant'});
  paint();return 'selected';
 }
 globalThis.salaNav=k=>{
  if(!document.hasFocus()||document.hidden)return null;
  if(k==='mouse'){manual=true;anchor=null;clear();return 'ok'}
  if(k==='blur'){keyboard(false);document.activeElement?.blur();return 'ok'}
  if(k==='back'){clear();if(document.fullscreenElement){document.exitFullscreen().catch(()=>{});return 'exit'}return 'back'}
  if(k==='info'){globalThis.salaMeter?.toggle(()=>new Promise(resolve=>{
    const finish=v=>{if(globalThis.salaVideoReply!==finish)return;delete globalThis.salaVideoReply;clearTimeout(timer);resolve(v||globalThis.salaMeter.measure())};
    const timer=setTimeout(()=>finish(null),850);
    globalThis.salaVideoReply=finish;
    globalThis.__couchPad?.('measureVideo');
   }));return 'ok'}
  if(k==='A'){
   if(manual)return 'mouse';
   const p=point(selected);if(p){clear();return p}
   return document.fullscreenElement?'Space':'Enter';
  }
  manual=false;
  return move(k)||'ok';
 };
};
