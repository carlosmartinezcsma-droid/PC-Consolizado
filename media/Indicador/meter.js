(()=>{
 if(globalThis.salaMeter)return;
 function measure(){
  if(document.hidden)return null;
  let best=null;
  function visit(root){
   for(const v of root.querySelectorAll('video')){
    if(!v.videoWidth||!v.videoHeight||v.readyState<1||v.ended||v.checkVisibility&&!v.checkVisibility({opacityProperty:true,visibilityProperty:true}))continue;
    const r=v.getBoundingClientRect(),x=Math.min(innerWidth,r.right)-Math.max(0,r.left),y=Math.min(innerHeight,r.bottom)-Math.max(0,r.top);
    if(x<48||y<30)continue;
    const rank=x*y*(v.paused?1:2);
    if(!best||rank>best.rank)best={w:v.videoWidth,h:v.videoHeight,rank}
   }
   if(!best)for(const a of root.querySelectorAll('video-js,media-player,media-controller,video-player,shaka-player,[id*=player i],[class*=player i]'))if(a.shadowRoot)visit(a.shadowRoot)
  }
  visit(document);return best
 }
 function format(v){
  if(!v)return ['Sin datos','Resolución no disponible'];
  const {w,h}=v;
  const tag=w>=7680&&h>=4320?'8K':w>=3840&&h>=2160?'4K UHD':w>=3840?'Ancho 4K · formato panorámico':w===2560&&h===1440?'QHD':w===1920&&h===1080?'Full HD':w===1280&&h===720?'HD':'';
  return [w+' × '+h,tag||'Vídeo']
 }
 let box,stop,timer,line,badge;
 function close(){clearTimeout(stop);clearInterval(timer);box?.remove();box=null}
 function toggle(read=measure){
  if(box?.isConnected){close();return}
  close();
  const host=box=document.createElement('div');
  host.setAttribute('popover','manual');
  host.style.cssText='all:initial!important;display:block!important;position:fixed!important;inset:4vh 3vw auto auto!important;z-index:2147483647!important;pointer-events:none!important;background:transparent!important;width:max-content!important;height:max-content!important';
  const root=host.attachShadow({mode:'closed'});
  const card=document.createElement('div');
  card.style.cssText='font:600 clamp(18px,1.7vw,42px) "Segoe UI",sans-serif;color:white;display:grid;gap:.25em;background:linear-gradient(115deg,#101c33f7,#090e1cf5);border:1px solid #ffffff42;border-radius:.65em;padding:.62em .95em;box-shadow:0 .3em 1em #0006';
  const title=document.createElement('div');title.style.cssText='font-size:.49em;letter-spacing:.16em;color:#a9ccff';title.textContent='SALA   /   VÍDEO';
  line=document.createElement('div');badge=document.createElement('div');badge.style.cssText='font-size:.63em;color:#7eeaff';
  card.append(title,line,badge);root.append(card);document.documentElement.append(host);
  try{host.showPopover()}catch{host.removeAttribute('popover')}
  async function refresh(){
   let v;try{v=await read()}catch{}
   if(host!==box)return;
   const [size,kind]=format(v);line.textContent=size;badge.textContent=kind;
  }
  refresh();timer=setInterval(refresh,1000);stop=setTimeout(close,6500)
 }
 globalThis.salaMeter={measure,format,toggle,close};
 document.addEventListener('visibilitychange',()=>{if(document.hidden)close()});
 window.addEventListener('pagehide',close);
})();
