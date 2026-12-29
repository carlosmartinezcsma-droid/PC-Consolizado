// Adapted for Sala from VacuumTube src/preload/modules/adblock.js,
// commit 522593f7cd650ece0567c6b6c749db92ee49e992. MIT, see VacuumTube-LICENSE.txt.
function salaTVFilter(){
  const has=(o,k)=>Object.prototype.hasOwnProperty.call(o,k);
  const tags=['adPlacements','adSlots','playerAds'];
  const isPromo=item=>!!(item?.adSlotRenderer || item?.promoShelfRenderer ||
      item?.tileRenderer?.contentType==='TILE_CONTENT_TYPE_VIDEO_AD' ||
      item?.command?.reelWatchEndpoint?.adClientParams?.isAd ||
      item?.command?.reelWatchEndpoint?.videoType==='REEL_VIDEO_TYPE_AD');
  function clean(obj){
    if(!obj||typeof obj!=='object')return obj;
    try{
      const stack=[obj];const seen=new WeakSet();
      while(stack.length){
        const node=stack.pop();
        if(seen.has(node))continue;
        seen.add(node);
        if(Array.isArray(node)){
          for(let i=node.length-1;i>=0;i--){
            const t=node[i];
            if(isPromo(t))node.splice(i,1);
            else if(t&&typeof t==='object')stack.push(t);
          }
        }else{
          for(const k of tags)if(has(node,k)&&node[k])node[k]=[];
          for(const k of Object.keys(node)){
            const t=node[k];
            if(t&&typeof t==='object')stack.push(t);
          }
        }
      }
    }catch{}
    return obj;
  }
  const markers=/"(?:adPlacements|adSlots|playerAds|adSlotRenderer|promoShelfRenderer|adClientParams|TILE_CONTENT_TYPE_VIDEO_AD|REEL_VIDEO_TYPE_AD)"/;
  const parse=JSON.parse;
  JSON.parse=function(text,...args){
    const o=parse.call(this,text,...args);
    return typeof text==='string'&&markers.test(text)?clean(o):o;
  };
  if(typeof Response!=='undefined'){
    const original=Response.prototype.json;
    Response.prototype.json=function(...args){
      const body=original.apply(this,args);
      return this.url.startsWith(location.origin+'/youtubei/')?body.then(clean):body;
    };
  }
  if(typeof XMLHttpRequest!=='undefined'){
    const proto=XMLHttpRequest.prototype, desc=Object.getOwnPropertyDescriptor(proto,'response');
    if(desc?.get&&desc.configurable)Object.defineProperty(proto,'response',{...desc,get(){
      const value=desc.get.call(this);
      if(value&&this.responseType==='json'&&this.readyState===4&&this.responseURL.startsWith(location.origin+'/youtubei/'))return clean(value);
      return value;
    }});
  }
}
if(location.origin==='https://www.youtube.com'&&/^\/tv(?:\/|$)/.test(location.pathname)&&window===window.top){
  try{require("electron").contextBridge.executeInMainWorld({func:salaTVFilter})}
  catch(e){console.warn("Sala: filtro de YouTube no disponible",e.message)}
}

function salaPad(pads) {
 const real=Array.from(pads).filter(Boolean);
 const active=real.find(p=>p.buttons.some(b=>b.pressed)||p.axes.some((a,i)=>i<4&&Math.abs(a)>.22));
 if(active)return active;
 const data=globalThis.salaNative;
 if(!data||performance.now()-data.time>220)return real[0];
 const [b,x,y,v]=data.values;
 return {mapping:'standard',id:'Xbox XInput',axes:[0,v/32768,x/32768,y/32768],buttons:[4096,8192,16384,32768,256,512,1024,2048,32,16,64,128,1,2,4,8,0,0].map(mask=>({pressed:!!(b&mask),value:b&mask?1:0}))};
}
// ============================================================
//  Preload inyectado DENTRO de cada servicio (Netflix, YouTube...).
//  Corre en el WebContentsView del servicio. Su tarea: avisar al
//  proceso principal cuando el usuario entra o sale de un campo de
//  texto, para que el launcher muestre/oculte el teclado en pantalla.
// ============================================================

const { ipcRenderer } = require("electron");

ipcRenderer.on('sala:input',(_e,values)=>globalThis.salaNative={values,time:performance.now()});
function isEditable(el) {
  if (!el) return false;
  const tag = el.tagName ? el.tagName.toLowerCase() : "";
  if (tag === "textarea") return true;
  if (el.isContentEditable) return true;
  if (tag === "input") {
    const type = (el.getAttribute("type") || "text").toLowerCase();
    const noKeyboard = [
      "button",
      "submit",
      "reset",
      "checkbox",
      "radio",
      "range",
      "color",
      "file",
      "image",
      "hidden",
    ];
    return !noKeyboard.includes(type);
  }
  return false;
}

// focusin/focusout burbujean (a diferencia de focus/blur), asi que un
// solo listener en document captura todos los campos de la pagina.
document.addEventListener("focusin", (e) => {
  if (isEditable(e.target)) {
    ipcRenderer.send("host:keyboard", true);
  }
});

document.addEventListener("focusout", (e) => {
  if (isEditable(e.target)) {
    // Pequeno retraso: si el foco salta a otro campo, se cancela.
    setTimeout(() => {
      if (!isEditable(document.activeElement)) {
        ipcRenderer.send("host:keyboard", false);
      }
    }, 60);
  }
});

// ============================================================
//  Lector de mando DENTRO del servicio embebido.
//  Cuando el foco esta en el servicio (p. ej. un video en PANTALLA COMPLETA),
//  el launcher deja de recibir la Gamepad API; este lector, que corre en el
//  contexto del servicio, mantiene el mando vivo: mueve el cursor real (via
//  el auxiliar del main), hace click/rueda, navega el video con el D-pad y
//  permite salir con ○/PS. Mismo mapeo adaptativo Xbox / DS4 (standard/raw).
// ============================================================
(function () {
  var prev = {}, prevHat = null;
  function isSony(gp) {
    var id = (gp.id || "").toLowerCase();
    return /054c|0ce6|sony|dualshock|dual shock|dualsense|wireless controller/.test(id);
  }
  function map(gp) {
    if (isSony(gp) && gp.mapping !== "standard")
      return { confirm: 1, back: 2, square: 0, triangle: 3, l1: 4, r1: 5, l2: 6, r2: 7, l3: 10, options: 9, ps: 12, touchpad: 13, up: null, down: null, left: null, right: null };
    return { confirm: 0, back: 1, square: 2, triangle: 3, l1: 4, r1: 5, l2: 6, r2: 7, l3: 10, options: 9, ps: 16, touchpad: 17, up: 12, down: 13, left: 14, right: 15 };
  }
  function isDown(gp, i) { if (i == null) return false; var b = gp.buttons[i]; return !!(b && b.pressed); }
  function edge(gp, i) { if (i == null) return false; var now = isDown(gp, i); var was = prev[i] || false; prev[i] = now; return now && !was; }
  function hat(v) { if (v == null || v < -1.05 || v > 1.05) return null; var idx = Math.round((v + 1) * 3.5); return ({ 0: "Up", 2: "Right", 4: "Down", 6: "Left" })[idx] || null; }

  let active=false;
  function loop(){
   if(document.hasFocus()&&!document.hidden){
    const gp=salaPad(navigator.getGamepads?.()||[]);
    if(gp){
     const buttons=Array.from(gp.buttons,b=>({pressed:b.pressed,value:b.value}));
     const axes=Array.from(gp.axes);
     const any=buttons.some(b=>b.pressed)||axes.slice(0,4).some(n=>Math.abs(n)>.17);
     if(any||active)ipcRenderer.send("sala:servicePad",{id:gp.id,mapping:gp.mapping,buttons,axes});
     active=any;
    }
   }
   requestAnimationFrame(loop);
  }
  requestAnimationFrame(loop);
})();

// Prefer 2160p for this display. Keep all lower formats available to YouTube.
function salaTVQuality(){
  // VacuumTube media-capabilities.js, MIT (VacuumTube-LICENSE.txt)
//makes MediaSource.isTypeSupported behave like cobalt's
//on cobalt, isTypeSupported understands extra mime parameters (width, height, framerate, bitrate, eotf, channels, etc) and rejects values the device can't handle
//the player relies on this to find out what the device supports by checking that sane values are accepted and absurd ones (e.g. framerate=9999) are rejected
//chromium ignores these parameters and accepts everything, so every one of those checks fails, and the player falls back to assuming no hfr (capping videos at 720p30) and no hdr

const checks = {
    width: (value) => Number(value) > 0 && Number(value) <= 7680, //8k width
    height: (value) => Number(value) > 0 && Number(value) <= 4320, //8k height
    framerate: (value) => Number(value) > 0 && Number(value) <= 120, //120fps. youtube only does 60 at most, but for some reason returning 60 causes changing the playback speed to limit you to 480p on 60fps videos
    bitrate: (value) => Number(value) > 0 && Number(value) <= 200000000, //almost double avg bitrate of 8k video
    eotf: (value) => value === 'bt709' || ((value === 'smpte2084' || value === 'arib-std-b67') && isHdrDisplay()),
    channels: (value) => Number(value) > 0 && Number(value) <= 8, //audio channels
    cryptoblockformat: (value) => value === 'subsample',
    'decode-to-texture': (value) => value === 'true' || value === 'false'
}

function isHdrDisplay() {
    return window.matchMedia('(dynamic-range: high)').matches;
}

function isHdrCodec(codec) {
    let parts = codec.split('.')
    let transfer = parts[0] === 'vp09' ? parts[6] : (parts[0] === 'av01' ? parts[7] : undefined)
    return transfer === '16' || transfer === '18';
}

function setupTVFormats(){
    const isTypeSupported = MediaSource.isTypeSupported.bind(MediaSource)

    MediaSource.isTypeSupported = function (type) {
        let [ mimeType, ...params ] = String(type).split(';').map(p => p.trim())
        let kept = [ mimeType ]

        for (let param of params) {
            let [ key, ...rest ] = param.split('=')
            key = key.trim().toLowerCase()
            let value = rest.join('=').trim().replace(/^"|"$/g, '')

            if (key === 'codecs') {
                if (value.split(',').some(c => isHdrCodec(c.trim())) && !isHdrDisplay()) return false;
                kept.push(param)
            } else if (Object.prototype.hasOwnProperty.call(checks,key)) {
                if (!checks[key](value)) return false;
            } else {
                kept.push(param) //unknown to cobalt too, let chromium decide
            }
        }

        return isTypeSupported(kept.join('; '));
    }
}
  if(window.MediaSource?.isTypeSupported)setupTVFormats();
  const names={tiny:144,small:240,medium:360,large:480,highres:4320};
  function choose(levels){
    let best='',pixels=0;
    for(const q of levels){
      if(typeof q!=='string')continue;
      const m=/^hd(\d{3,4})$/.exec(q);
      const n=m?Number(m[1]):names[q];
      if(n===2160)return q;
      if(n>pixels){pixels=n;best=q}
    }
    return best;
  }
  let current=null,id='',wanted='',last=0,retries=0;
  function adjust(){
    try{
      if(document.hidden)return;
      const p=document.getElementById('ytlr-player__player-container-player')||document.getElementById('movie_player')||document.querySelector('video')?.closest('.html5-video-player');
      if(!p?.getAvailableQualityLevels||p.classList.contains('ad-showing'))return;
      const v=p.querySelector('video');
      if(!v||v.ended||v.readyState<1)return;
      const next=p.getVideoData?.()?.video_id||v.currentSrc;
      const q=choose(p.getAvailableQualityLevels()||[]);
      if(!q)return;
      const now=performance.now();
      if(p!==current||id!==next||q!==wanted){
        current=p;id=next;wanted=q;last=-Infinity;retries=0;
      }else if(p.getPlaybackQuality?.()===q){
        retries=0;return;
      }else if(v.paused||now-last<Math.min(30000,3000*Math.pow(2,retries)))return;
      last=now;retries++;
      if(typeof p.setPlaybackQualityRange==='function')p.setPlaybackQualityRange(q,q);
      if(typeof p.setPlaybackQuality==='function')p.setPlaybackQuality(q);
    }catch{}
  }
  for(const name of ['loadedmetadata','canplay','playing','resize','visibilitychange'])document.addEventListener(name,adjust,true);
  document.addEventListener('emptied',e=>{if(current?.contains(e.target))current=null},true);
  setInterval(adjust,4000);
}
if(location.origin==='https://www.youtube.com'&&/^\/tv(?:\/|$)/.test(location.pathname)&&window===window.top){
  try{require('electron').contextBridge.executeInMainWorld({func:salaTVQuality})}
  catch(e){console.warn('Sala: preferencia de calidad no disponible',e.message)}
}



;(()=>{
function salaMedia(){
 if(window!==window.top||window.__salaMedia||!/(^|\.)(netflix\.com|hbomax\.com|max\.com|primevideo\.com|disneyplus\.com|twitch\.tv|paramountplus\.com|tv\.apple\.com|plex\.tv|pluto\.tv|tubitv\.com)$/.test(location.hostname))return;
 const label=a=>[a.getAttribute('aria-label'),a.title,a.innerText].filter(Boolean).map(s=>s.trim().toLowerCase());
 const visible=a=>{const r=a.getBoundingClientRect();return r.width>0&&r.height>0&&r.bottom>0&&r.right>0&&r.top<innerHeight&&r.left<innerWidth&&getComputedStyle(a).visibility==='visible'};
 const controls=root=>Array.from(root.querySelectorAll('button,[role=menuitem],[role=menuitemradio],[role=radio],[role=button],[role=option],label,[data-a-target=player-settings-menu-item-quality]')).filter(a=>visible(a)&&!a.disabled&&a.getAttribute('aria-disabled')!=='true');
 function video(){return Array.from(document.querySelectorAll('video')).find(v=>visible(v)&&v.clientWidth>=innerWidth*.64&&v.clientHeight>=innerHeight*.44)}
 function score(s){
  if(s.length>56||/premium|upgrade|suscri|trial|[$€]|auto/.test(s))return 0;
  const m=s.match(/\b(4320|2160|1440|1080|900|720|540|480|360|240|160|144)p(?:\d+)?\b/);
  if(m)return +m[1]===2160?10000:+m[1];
  if(/^(4k|uhd|ultra hd)\b/.test(s))return 10000;
  return /^(source|fuente|original|reproducir original|play original|best|highest|best available|óptima|óptimo|máxima|la mejor|mejor|más alta)(\s|$)/.test(s)?5000:0
 }
 const wait=ms=>new Promise(ok=>setTimeout(ok,ms));
 let user=0,busy=false,done='';
 for(const k of ['pointerdown','keydown','wheel'])document.addEventListener(k,()=>user++,true);
 async function choose(){
  const v=video();if(!v||busy||v.paused||document.hidden||v.readyState<2)return;
  const key=location.href+' '+v.currentSrc;
  if(done===key)return;
  let root=v.closest('[data-a-target=video-player],.video-player,.atvwebplayersdk-player-container,[class*=PlayerContainer],[class*=player-container],[data-testid*=player],.video-js')||v.parentElement?.parentElement?.parentElement;
  if(!root)return;
  const specific=v.closest('.video-player,.atvwebplayersdk-player-container,[data-a-target=video-player],.video-js');
  if(specific)root=specific;
  const gear=controls(root).filter(a=>!/(^|\.)(netflix\.com|hbomax\.com|max\.com|disneyplus\.com|tv\.apple\.com)$/.test(location.hostname)||label(a).some(s=>/quality|calidad/.test(s))).find(a=>a.matches('[data-a-target=player-settings-button],.atvwebplayersdk-settings-button')||label(a).some(s=>/^(player settings|playback settings|configuración de reproducción|ajustes de reproducción|video quality|calidad de video|calidad de vídeo|settings|ajustes|configuración)$/.test(s)));
  if(!gear||gear.getAttribute('aria-expanded')==='true'||root.querySelector('[role=menu]:not([hidden])')?.offsetWidth)return;
  busy=true;done=key;const start=user;
  const valid=()=>start===user&&v.isConnected&&gear.isConnected&&!document.hidden&&location.href+' '+v.currentSrc===key;
  try{
   gear.click();await wait(390);if(!valid())return;
   const quality=controls(root).find(a=>a!==gear&&(a.matches('[data-a-target=player-settings-menu-item-quality]')||label(a).some(s=>/^(?:video quality|quality|calidad(?: de v[ií]deo)?)(?:$|[\s:])/.test(s))));
   if(quality&&!quality.matches("label,[role=radio],[role=menuitemradio]")){quality.click();await wait(380)}
   if(!valid())return;
   const choices=controls(root).filter(a=>a!==gear&&a!==quality&&(quality||a.closest('[role=menu],[role=radiogroup],[class*=quality i],[data-testid*=quality i],[role=listbox]')||label(gear).some(s=>/quality|calidad/.test(s))));
   const best=choices.map(a=>({a,n:Math.max(0,...label(a).map(score))})).sort((a,b)=>b.n-a.n)[0];
   if(best?.n&&!best.a.matches('[aria-checked=true],[aria-selected=true]')&&!best.a.querySelector('input:checked'))best.a.click();
   await wait(240);
   if(valid()&&(gear.getAttribute('aria-expanded')==='true'||root.querySelector('[role=menu]')?.offsetWidth||quality&&visible(quality)&&quality.isConnected||best?.n&&visible(best.a)&&best.a.isConnected))gear.click()
  }finally{busy=false}
 }
 function schedule(){for(const ms of [650,2600,7000])setTimeout(()=>choose().catch(()=>{}),ms)}
 document.addEventListener('playing',schedule,true);schedule();
 window.__salaMedia={video,back(){
  const v=video();if(!v||document.fullscreenElement||document.querySelector('[role=dialog],[aria-modal=true]'))return false;
  const back=controls(document).find(a=>a.matches('[data-uia=player-back-to-browse]')||label(a).some(s=>/^(back to browse|volver a explorar|volver al catálogo|back to details|volver a los detalles|salir del reproductor|exit player)$/.test(s)));
  if(back){back.click();return true}
  const nav=window.navigation,prev=nav?.entries()[nav.currentEntry?.index-1];
  if(prev?.url&&new URL(prev.url).origin===location.origin&&new URL(prev.url).pathname!==location.pathname){history.back();return true}
  return false
 }};
}
salaMedia();
if(window!==window.top||!process.argv.includes("--sala-web")&&!/(^|\.)(twitch\.tv|plex\.tv)$/.test(location.hostname))return;
let salaItem=null,mouseMode=false;
function unfocusSala(){
 if(salaItem){salaItem.removeAttribute('data-couch-focus');salaItem=null}
}
function stepSala(dir){
 if(window.__salaMedia?.video()&&!document.querySelector("[role=dialog],[role=menu]")){unfocusSala();return false}
 const root=Array.from(document.querySelectorAll("dialog[open],[role=dialog],[aria-modal=true]")).filter(a=>a.clientWidth).pop()||document;
 const v=dir==='Up'||dir==='Down',sign=dir==='Left'||dir==='Up'?-1:1;
 const cur=salaItem?.isConnected?salaItem.getBoundingClientRect():null;
 const x=cur?cur.left+cur.width/2:innerWidth*.18,y=cur?cur.top+cur.height/2:innerHeight*.34;
 let pick,score=Infinity;
 for(const a of root.querySelectorAll('a[href],button:not([disabled]),input:not([disabled]),textarea,select,[contenteditable=true],[role=button],[role=link],[role=option],[role=tab],[role=menuitem],[data-uia="title-card-container"],[tabindex="0"]')){
  if(a===salaItem||a.closest('[inert],[aria-hidden=true]')||a.contains(salaItem)||salaItem?.contains(a))continue;
  const r=a.getBoundingClientRect(),cx=r.left+r.width/2,cy=r.top+r.height/2;
  if(r.width<14||r.height<12||r.height>innerHeight*.93||cx<0||cx>innerWidth||cy<0||cy>innerHeight)continue;
  const f=sign*(v?cy-y:cx-x),d=Math.abs(v?cx-x:cy-y);
  if(cur&&f<8)continue;
  const n=cur?f+2*d:Math.hypot(cx-x,cy-y);
  if(n>=score||!a.contains(document.elementFromPoint(cx,cy)))continue;
  score=n;pick=a
 }
 if(!pick){if(v&&document.body.scrollHeight>innerHeight){window.scrollBy(0,sign*innerHeight*.52);unfocusSala();return true}return false}
 unfocusSala();salaItem=pick;pick.setAttribute('data-couch-focus','1');pick.scrollIntoView({block:'nearest',inline:'nearest'});return true
}
function styleSala(){
 if(!document.documentElement)return;
 const s=document.createElement('style');s.textContent='[data-couch-focus]{outline:4px solid white!important;outline-offset:3px!important;box-shadow:0 0 0 8px #1987ef!important;border-radius:10px!important}';document.documentElement.append(s)
}
if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',styleSala);else styleSala();

ipcRenderer.on("sala:nav",(_,k)=>{if(k==="Escape"){unfocusSala();if(window.__salaMedia?.back())return}else if(k==="Return"){if(salaItem?.isConnected){const a=salaItem;unfocusSala();a.focus();a.click();return}if(window.__salaMedia?.video())k="Space"}else if(stepSala(k))return;ipcRenderer.send("sala:nativeKey",k)});
})();

;(()=>{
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

if(window===window.top)ipcRenderer.on("sala:info",()=>globalThis.salaMeter.toggle());
