// ============================================================
//  Couch Launcher - proceso principal (main process)
//  El menu/teclado/ajustes viven en la ventana (index.html).
//  Cada servicio de streaming se muestra con un WebContentsView
//  (vista nativa de Chromium), que reemplaza al viejo <webview>:
//  este ultimo tenia bugs conocidos de render (mitad negra / pagina
//  en blanco hasta redimensionar). Electron recomienda WebContentsView.
// ============================================================

const { app, BrowserWindow, WebContentsView, ipcMain, screen } = require("electron");
const path = require("path");
const fs = require("fs");
const { spawn, spawnSync } = require("child_process");
const CDP = require("chrome-remote-interface");

let crReady=0,plainMode=false;
const adfilter=require('./adfilter');
const adRules="--host-resolver-rules="+adfilter.rules;
const plain={previous:null,dir:0,next:0,scroll:0,pointer:false};
function resetPlain(){
 Object.assign(plain,{previous:null,dir:0,next:0,scroll:0,pointer:false});
}
function sendPlainKey(code){
 if(code==="Enter"){mouseCmd("K 13");hideKeyboardWindow()}
 if(code==="Backspace")mouseCmd("K 8")
}
let crTimer,crMiss=0;
function trackCrunchy(pid){
 clearInterval(crTimer);crMiss=0;
 const helper=ensureMouseHelper();
 const probe=()=>{if(!plainMode||!browserPid){clearInterval(crTimer);return}mouseCmd("Probe")};
 crTimer=setInterval(()=>{if(!browserPid||!plainMode){clearInterval(crTimer);return}if(!mouseHelper)ensureMouseHelper();try{process.kill(browserPid,0)}catch{probe()}},1800);
 setTimeout(()=>{if(plainMode&&browserPid===pid)probe()},2400)
}
function crWindow(id){
 if(!plainMode||!browserPid||!Number.isInteger(id))return;
 if(id>0){
  crMiss=0;
  if(id!==browserPid){browserPid=id;mouseCmd('C '+id+' 1');resetPlain()}
 }else if(++crMiss>=2){
  clearInterval(crTimer);browserPid=0;plainMode=false;mouseCmd('C 0');cleanupKeyboardAndCdp()
 }
}

function plainPad([b,x,y,v]){
 const now=Date.now();
 const hit=b&~(plain.previous===null?(b&4096):plain.previous);plain.previous=b;
 const kb=kbWindow&&!kbWindow.isDestroyed()&&kbWindow.isVisible();
 if(hit&32768){hideKeyboardWindow();mouseCmd("Exit");return}
 if(hit&32){if(kb)hideKeyboardWindow();else mouseCmd("K 120");return}
 if(hit&16384){if(kb)routeKbAction('kbBack');else mouseCmd('K 32');return}
 const d=b&15;
 if(!d)plain.dir=0;
 if(d&&(plain.dir!==d||now>=plain.next)){
  plain.next=now+(d!==plain.dir?(kb?245:380):(kb?65:145));plain.dir=d;plain.pointer=false;
  if(kb)routeKbAction(d&1?'kbUp':d&2?'kbDown':d&4?'kbLeft':'kbRight');
  else mouseCmd("K "+(d&1?38:d&2?40:d&4?37:39));
 }
 if(kb){
  if(hit&4096)routeKbAction('kbPress');
  if(hit&8192)hideKeyboardWindow();
  if(hit&256)routeKbAction('kbBack');
  if(hit&512)routeKbAction('kbSpace');
  if(hit&16)routeKbAction('kbEnter');
  return
 }
 const axis=n=>Math.sign(n)*Math.round(27*Math.pow(Math.max(0,Math.abs(n)-6500)/26268,1.6));
 const dx=axis(x),dy=axis(y);
 if(!d&&(dx||dy)){plain.pointer=true;mouseCmd("M "+dx+" "+dy)}
 if(Math.abs(v)>10500&&now>=plain.scroll){plain.scroll=now+78;mouseCmd(v>0?"W -120":"W 120")}
 if(hit&4096)mouseCmd(plain.pointer?"L":"K 13");
 if(hit&(64|2048))mouseCmd("L");
 if(hit&8192)mouseCmd("K 27");
 if(hit&16)showKeyboardWindow();
 if(hit&256)mouseCmd("K 37");
 if(hit&512)mouseCmd("K 39");
}
let CDP_PORT=0, browserPid=0;
let webFocus=false, webPrev=0, webHeld=0, webNext=0, webMouse=false, webTicket=0;
function webForeground(on){
 webFocus=on;sourcePad='';sourceAt=0;webPrev=webHeld=0;webMouse=false;
 if(!on){hideKeyboardWindow();activeCdp=null}
}
async function webCommand(k){
 const pid=browserPid;
 if(!webFocus||!braveWeb||!pid)return;
 for(const [id,c] of Object.entries(cdpClients)){
  const ctx=c.salaCtx;
  if(!ctx)continue;
  try{
   const r=await c.Runtime.evaluate({contextId:ctx,expression:'globalThis.salaNav?.('+JSON.stringify(k)+')',returnByValue:true,userGesture:k==='A'});
   const a=r.result?.value;
   if(!a)continue;
   if(pid!==browserPid||ctx!==c.salaCtx||!webFocus)return;
   if(a==='back'){
    const {currentIndex,entries}=await c.Page.getNavigationHistory();
    if(currentIndex>0&&entries[currentIndex-1].url.startsWith('https://'))await c.Page.navigateToHistoryEntry({entryId:entries[currentIndex-1].id});
    else await autoCloseChrome(c,id);
   }else if(a==='arrow'||a==='Enter'||a==='Space')await cdpSendKey(c,PAD_KEYS[a==='arrow'?k:a]);
   else if(a==='mouse')mouseCmd('L');
   else if(Number.isFinite(a.x)&&Number.isFinite(a.y)){
    const pos={x:a.x,y:a.y,button:'left',clickCount:1};
    await c.Input.dispatchMouseEvent({type:'mousePressed',...pos});
    await c.Input.dispatchMouseEvent({type:'mouseReleased',...pos});
   }
   return;
  }catch{}
 }
}
let sourcePad='',sourceAt=0;
function takePad(source,a){
 if(!webFocus)return;
 const now=Date.now(),moving=a[1]||a[2],bits=a[0];
 if(sourcePad!==source){
  if(sourcePad&&now-sourceAt<160)return;
  if(!bits&&!moving)return;
  sourcePad=source;webPrev=webHeld=0;
 }
 if(bits||webPrev||moving)sourceAt=now;
 webPad(a);
}
function webPad([b,x,y,v]){
 const hit=b&~webPrev;webPrev=b;
 if(!webFocus)return;
 const kb=kbWindow?.isVisible()&&activeCdp,now=Date.now();
 if(hit&32768){hideKeyboardWindow();mouseCmd('Exit');return}
 if(hit&8192){if(kb){hideKeyboardWindow();webCommand('blur')}else webCommand('back');return}
 const d=b&15;
 if(!d)webHeld=0;
 if(d&&(d!==webHeld||now>=webNext)){
  webNext=now+(d!==webHeld?(kb?245:345):(kb?65:150));webHeld=d;webMouse=false;
  const dir=d&1?'Up':d&2?'Down':d&4?'Left':'Right';
  if(kb){routeKbAction('kb'+dir);}else webCommand(dir);
 }
 if(kb){
  if(hit&4096)routeKbAction('kbPress');
  if(hit&16)routeKbAction('kbEnter');
  if(hit&(16384|256))routeKbAction('kbBack');
  if(hit&512)routeKbAction('kbSpace');
  return;
 }
 const mag=Math.hypot(x,y)/32768;
 if(!d&&mag>.21){
  if(!webMouse)webCommand('mouse');
  webMouse=true;
  const mul=28*Math.pow((Math.min(1,mag)-.16)/.84,1.5)/(mag*32768);
  mouseCmd('M '+Math.round(x*mul)+' '+Math.round(y*mul));
 }
 if(!d&&Math.abs(v)>9500)mouseCmd('W '+Math.round(-v/1200));
 if(hit&4096){if(webMouse)mouseCmd('L');else webCommand('A')}
 if(hit&(2048|64))mouseCmd('L');
 if(hit&1024)mouseCmd('R');
 if(hit&32)webCommand('info');
 if(hit&16)mouseCmd('K 70');
 if(hit&16384){
  mouseCmd('Exit');
  if(alive(mainWindow?.webContents))setTimeout(()=>{if(alive(mainWindow?.webContents)&&!browserPid)mainWindow.webContents.executeJavaScript("if(mode==='launcher')openApp(APPS.find(a=>a.id==='web'))").catch(()=>{})},650);
 }
}

const dataPath=path.resolve(__dirname,'../../../Perfil');
fs.mkdirSync(dataPath,{recursive:true});app.setPath('userData',dataPath);
let braveWeb=false,profile=path.join(app.getPath("userData"),"ext-browser");
const world="SalaCtrl";
if(!app.requestSingleInstanceLock())app.quit();
app.on('second-instance',()=>{if(mainWindow){mainWindow.show();mainWindow.focus()}});
app.commandLine.appendSwitch("disable-features","HardwareMediaKeyHandling");
 // puerto de depuracion del Chrome externo (DRM)

// --- Widevine / DRM (opcional) -------------------------------
// Si instalaste el fork de castlabs (ver README > DRM), este
// bloque activa Widevine para que Netflix/Disney+/Prime reproduzcan.
// Con el Electron normal simplemente se ignora sin romper nada.
let widevineComponents = null;
try {
  widevineComponents = require("electron").components;
} catch (_) {
  widevineComponents = null;
}

const SERVICE_PRELOAD = path.join(__dirname, "service-preload.js");
const MAX_OPEN = 2; // servicios vivos a la vez (LRU: el 3ro cierra el mas viejo)

let mainWindow = null;

// --- Estado del gestor de servicios ---
const views = {}; // id -> WebContentsView
const order = []; // ids del mas antiguo -> mas reciente
let activeId = null;
let insets = { top: 0, bottom: 0 }; // espacio reservado para barra/teclado
let fsOverride = false; // true mientras un video esta en fullscreen HTML5
let zoomFactor = 1;

function createWindow() {
  mainWindow = new BrowserWindow({
    fullscreen: true,
    backgroundColor: "#080B14",
    autoHideMenuBar: true,
    webPreferences: {
      preload: path.join(__dirname, "preload-host.js"),additionalArguments:process.argv.filter(a=>/^--sala=(youtube|max|crunchyroll|web)$/.test(a)),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: false, // el preload lee config.json con fs/path
    },
  });

  ensureMouseHelper();
  mainWindow.setMenu(null);
  mainWindow.webContents.on("will-navigate",e=>e.preventDefault());
  mainWindow.webContents.setWindowOpenHandler(()=>({action:"deny"}));
  mainWindow.loadFile(path.join(__dirname, "index.html"));

  mainWindow.on("resize", () => layoutActiveView());
  mainWindow.on("enter-full-screen", () => layoutActiveView());
  mainWindow.on("leave-full-screen", () => layoutActiveView());

  // Al cerrar el launcher, cerrar tambien el teclado y las conexiones CDP;
  // si no, la ventana-teclado impediria que la app termine.
  mainWindow.on("closed", () => {
    cleanupKeyboardAndCdp();
    mainWindow = null;
  });

  // F11 alterna pantalla completa; F12 abre DevTools del launcher.
  mainWindow.webContents.on("before-input-event", (event, input) => {
    if (input.type !== "keyDown") return;
    if (input.key === "F11") {
      mainWindow.setFullScreen(!mainWindow.isFullScreen());
    } else if (input.key === "F12") {
      mainWindow.webContents.toggleDevTools();
    }
  });
}

// ============================================================
//  Gestor de servicios (WebContentsView)
// ============================================================
function contentSize() {
  const [w, h] = mainWindow.getContentSize();
  return { w, h };
}

// Coloca la vista activa respetando la barra superior y el teclado.
function layoutActiveView() {
  if (!mainWindow || !activeId) return;
  const view = views[activeId];
  if (!view) return;
  const { w, h } = contentSize();
  if (fsOverride) {
    // Video en pantalla completa: ocupa TODO (tapa la barra superior).
    view.setBounds({ x: 0, y: 0, width: w, height: h });
    return;
  }
  const top = activeId==='web'&&!fsOverride?64:0;
  const bottom = Math.min(insets.bottom, h - top);
  view.setBounds({
    x: 0,
    y: top,
    width: w,
    height: Math.max(0, h - top - bottom),
  });
}

function alive(wc){return !!wc&&!wc.isDestroyed()}
function lostView(id,view){
  if(views[id]!==view)return;
  const wasActive=activeId===id;
  delete views[id];
  const i=order.indexOf(id);
  if(i!==-1)order.splice(i,1);
  try{mainWindow?.contentView.removeChildView(view)}catch{}
  if(!wasActive)return;
  activeId=null;fsOverride=false;insets={top:0,bottom:0};
  if(alive(mainWindow)&&alive(mainWindow.webContents))padBackToLauncher();
}
function webTarget(raw){
  const s=String(raw||'').trim();
  if(!s||s.length>8192)return null;
  if(/^https:\/\//i.test(s)||/^[^\s/:?#]+\.[^\s/:?#]+(?::\d+)?(?:[/?#]|$)/.test(s)){
    try{
      const u=new URL(/^https:/i.test(s)?s:"https://"+s);
      if(u.protocol==="https:"&&!u.username&&!u.password)return u.href;
    }catch{}
    return null;
  }
  if(/^[a-z][\w+.-]*:/i.test(s))return null;
  return 'https://search.brave.com/search?q='+encodeURIComponent(s.toWellFormed?.()??s);
}
ipcMain.handle('web:go',(e,text)=>{
  const wc=views.web?.webContents;
  if(e.sender!==mainWindow?.webContents||activeId!=='web'||!alive(wc))return false;
  wc.focus();
  if(text===null)return true;
  const url=webTarget(text);
  if(!url)return false;
  wc.loadURL(url).catch(()=>{});
  return true;
});
function freeze(view) {
  if(!alive(view?.webContents))return;
  if (!view) return;
  const wc = view.webContents;
  adfilter.attach(wc.session);
  try {
    wc.setAudioMuted(true);
  } catch (_) {}
  try {
    wc.executeJavaScript(
      "document.querySelectorAll('video,audio').forEach(function(m){try{m.pause()}catch(e){}});"
    ).catch(() => {});
  } catch (_) {}
}

function destroyService(id) {
  const view=views[id];
  if(!view)return;
  const wc=view.webContents;
  if(activeId===id)activeId=null;
  lostView(id,view);
  if(alive(wc))wc.close();
}

function createService(appInfo) {
  const view = new WebContentsView({
    webPreferences: {
      preload: SERVICE_PRELOAD,additionalArguments:appInfo.id==='web'?['--sala-web']:[],
      partition: "persist:" + appInfo.id, // sesion persistente (login)
      contextIsolation: true,
      sandbox: true,
      // Evita que el fullscreen HTML5 saque a la ventana de pantalla completa.
      disableHtmlFullscreenWindowResize: true,
      backgroundThrottling: false,
    },
  });
  // WebContentsView nace con fondo blanco; lo ponemos transparente/oscuro.
  try {
    view.setBackgroundColor("#00000000");
  } catch (_) {}

  const wc = view.webContents;
  adfilter.attach(wc.session);
  wc.once('destroyed',()=>lostView(appInfo.id,view));
  wc.once('render-process-gone',()=>{lostView(appInfo.id,view);if(alive(wc))wc.close()});
  if(appInfo.id==='web'){
    wc.session.setPermissionRequestHandler((_wc,_p,done)=>done(false));
    wc.session.setPermissionCheckHandler(()=>false);
    const report=text=>{if(activeId==='web'&&views.web===view&&alive(mainWindow?.webContents))mainWindow.webContents.send('web:url',text)};
    wc.on('will-redirect',(ev,url)=>{if(!url.startsWith('https://'))ev.preventDefault()});
    wc.on('did-navigate',(_,url)=>report(url));
    wc.on('did-navigate-in-page',(_,url,top)=>{if(top)report(url)});
    wc.on('did-fail-load',(_,code,desc,url,top)=>{if(top&&code!==-3)report('No se pudo abrir la página · Pulsa X para buscar')});
  }
  if(appInfo.id==='youtube')wc.setUserAgent("Mozilla/5.0 (SMART-TV; Linux; Tizen 7.0) AppleWebKit/537.36 (KHTML, like Gecko) SamsungBrowser/5.0 Chrome/108.0.5359.128 TV Safari/537.36");
  wc.on("will-navigate",(e,url)=>{if(!url.startsWith("https://"))e.preventDefault()});

  // El preload del servicio avisa al main cuando el usuario entra/sale de
  // un campo de texto; lo reenviamos al launcher para mostrar el teclado.
  // (se maneja global por ipcMain mas abajo, filtrando por sender)

  // Fullscreen HTML5 (p.ej. video en YouTube): expandir la vista a toda la
  // pantalla mientras dure, y restaurar el layout al salir.
  wc.on("enter-html-full-screen", () => {
    fsOverride = true;
    layoutActiveView();
  });
  wc.on("leave-html-full-screen", () => {
    fsOverride = false;
    layoutActiveView();
  });

  // Abrir popups (logins de Google, etc.) en la misma vista.
  wc.setWindowOpenHandler(({ url }) => {
    if(/^https:\/\//i.test(url)) wc.loadURL(url).catch(()=>{});
    return { action: "deny" };
  });

  wc.loadURL(appInfo.url).catch(()=>{});
  try {
    wc.setZoomFactor(zoomFactor);
  } catch (_) {}
  return view;
}

function openService(appInfo) {
  if (!mainWindow) return;
  let view = views[appInfo.id];
  if(view&&!alive(view.webContents)){destroyService(appInfo.id);view=null}
  if (!view) {
    view = createService(appInfo);
    views[appInfo.id] = view;
  }

  // Marcar como reciente y aplicar limite LRU.
  const i = order.indexOf(appInfo.id);
  if (i !== -1) order.splice(i, 1);
  order.push(appInfo.id);
  while (Object.keys(views).length > MAX_OPEN) {
    const victim = order.find((id) => id !== appInfo.id);
    if (!victim) break;
    destroyService(victim);
  }

  // Congelar los demas (corta su audio) y quitarlos de pantalla.
  Object.entries(views).forEach(([id, v]) => {
    if (id !== appInfo.id) {
      freeze(v);
      try {
        mainWindow.contentView.removeChildView(v);
      } catch (_) {}
    }
  });

  // Mostrar este arriba de todo.
  mainWindow.contentView.addChildView(view);
  activeId = appInfo.id;
  fsOverride = false;
  try {
    view.webContents.setAudioMuted(false);
  } catch (_) {}
  try {
    view.webContents.setZoomFactor(zoomFactor);
  } catch (_) {}
  layoutActiveView();
  view.webContents.focus();
}

function closeService() {
  if(activeId==="web"){destroyService("web");fsOverride=false;return}
  if (!activeId) return;
  const view = views[activeId];
  if (view) {
    freeze(view);
    try {
      mainWindow.contentView.removeChildView(view);
    } catch (_) {}
  }
  activeId = null;
  fsOverride = false;
}

// ============================================================
//  Servicios con DRM -> navegador externo (Chrome/Edge)
//  Netflix/Disney+/Prime/HBO/Paramount/AppleTV exigen VMP y solo
//  reproducen en un navegador certificado por Google. En vez de VMP-firmar
//  la app, lanzamos el Chrome (o Edge) del usuario en modo app a pantalla
//  completa: su Widevine ya esta certificado, asi que reproducen sin mas.
// ============================================================
// ============================================================
//  Raton emulado con el stick del mando (cursor REAL de Windows)
//  Electron no mueve el cursor del SO, asi que lanzamos un proceso
//  auxiliar de PowerShell que hace P/Invoke a user32 (SetCursorPos /
//  mouse_event) y recibe ordenes por stdin. Al mover el cursor REAL,
//  funciona igual sobre el launcher, los servicios embebidos y el
//  Chrome externo de los DRM, e integra el hover/click ya existentes.
//  Protocolo (una linea por orden): "M dx dy" mueve relativo, "L"/"R"
//  click izq/der, "W delta" rueda, "Q" salir.
// ============================================================

let mouseHelper=null;
function ensureMouseHelper(){
 if(mouseHelper)return mouseHelper;
 const h=spawn(path.join(__dirname,'..','SalaPad.exe'),[String(process.pid)],{windowsHide:true,stdio:['pipe','pipe','ignore']});
 mouseHelper=h;
 h.on('error',()=>{mouseHelper=null});h.on('exit',()=>{mouseHelper=null});h.stdin.on('error',()=>{});
 if(browserPid)h.stdin.write("C "+browserPid+(plainMode?" 1":"")+"\n");
 const lines=require('readline').createInterface({input:h.stdout});
 lines.on('line',line=>{
  if(line.startsWith('Foreground:')){if(braveWeb)webForeground(line==='Foreground:1');return}
  if(line==='CrKeyboard'){if(plainMode&&browserPid)showKeyboardWindow();return}
  if(line==='CrReady'){if(plainMode&&browserPid&&crReady!==browserPid){crReady=browserPid;fs.writeFile(path.join(app.getPath("temp"),"Sala-Crunchy-ready.txt"),String(browserPid),()=>{})}return}
  if(line.startsWith('Crunchy:')){if(plainMode&&browserPid)crWindow(Number(line.slice(8)));return}
  const a=line.split(',').map(Number);
  if(a.length!==4||!a.every(Number.isFinite)||!mainWindow||mainWindow.isDestroyed())return;
  if(braveWeb&&browserPid&&webFocus){takePad('windows',a);return}
  if(plainMode&&browserPid&&kbWindow?.isVisible()){plainPad(a);return}
  if(mainWindow.isFocused()){
   const view=views[activeId];
   const service=view?.webContents;
   if(view&&!alive(service)){lostView(activeId,view);return}
   const wc=service?.isFocused()?service:mainWindow.webContents;
   if(alive(wc))wc.send('sala:input',a);
  }else if(!plainMode&&!braveWeb)for(const client of Object.values(cdpClients)){
   if(client.salaCtx)client.Runtime.evaluate({contextId:client.salaCtx,expression:'globalThis.salaNative={values:'+JSON.stringify(a)+',time:performance.now()};void 0'}).catch(()=>{});
  }
 });
 return h
}
function mouseCmd(line) {
  const h = ensureMouseHelper();
  if (!h || !h.stdin || !h.stdin.writable) return;
  try {
    h.stdin.write(line + "\n");
  } catch (_) {}
}
function stopMouseHelper() {
  if (!mouseHelper) return;
  try {
    mouseHelper.stdin.write("Q\n");
  } catch (_) {}
  try {
    mouseHelper.kill();
  } catch (_) {}
  mouseHelper = null;
}

function findBrowser() {
  const pf = process.env["ProgramFiles"] || "C:\\Program Files";
  const pf86 =
    process.env["ProgramFiles(x86)"] || "C:\\Program Files (x86)";
  const local = process.env["LOCALAPPDATA"] || "";
  const candidates = [
    path.join(pf, "Google\\Chrome\\Application\\chrome.exe"),
    path.join(pf86, "Google\\Chrome\\Application\\chrome.exe"),
    local && path.join(local, "Google\\Chrome\\Application\\chrome.exe"),
    ...[pf,pf86,local].filter(Boolean).map(base=>path.join(base,'BraveSoftware','Brave-Browser','Application','brave.exe')),
    ...[pf,pf86,local].filter(Boolean).map(base=>path.join(base,'Microsoft','Edge','Application','msedge.exe')),
  ].filter(Boolean);
  return candidates.find((p) => {
    try {
      return fs.existsSync(p);
    } catch (_) {
      return false;
    }
  });
}

function registeredBrave(){
  const reg=path.join(process.env.SystemRoot,'System32','reg.exe');
  for(const hive of ['HKCU','HKLM'])for(const bits of ['64','32']){
    const key=hive+'\\Software\\Microsoft\\Windows\\CurrentVersion\\App Paths\\brave.exe';
    const r=spawnSync(reg,['query',key,'/ve','/reg:'+bits],{encoding:'utf8',windowsHide:true,timeout:1500});
    const m=r.stdout?.match(/REG_(?:EXPAND_)?SZ\s+"?([A-Z]:\\[^\r\n"]+\\brave\.exe)"?\s*$/i);
    if(m&&fs.existsSync(m[1]))return m[1];
  }
}
// Solo el perfil dedicado de Sala, antes de iniciar Brave.
function prepareWebProfile(dir){
 const file=path.join(dir,'Default','Preferences');
 try{
  fs.mkdirSync(path.dirname(file),{recursive:true});
  const before=fs.existsSync(file)?fs.readFileSync(file,'utf8'):'{}';
  const prefs=JSON.parse(before);
  if(prefs.brave?.enable_window_closing_confirm===false)return;
  prefs.brave??={};
  prefs.brave.enable_window_closing_confirm=false;
  const tmp=file+'.sala-'+process.pid;
  fs.writeFileSync(tmp,JSON.stringify(prefs),{flag:'wx'});
  if(!fs.existsSync(file)||fs.readFileSync(file,'utf8')===before)fs.renameSync(tmp,file);
  else fs.unlinkSync(tmp);
 }catch{ /* Si el perfil está bloqueado, conservar las preferencias. */ }
}
function launchExternal(url, opts = {}) {
  const browser = opts.web ? ['ProgramW6432','ProgramFiles','ProgramFiles(x86)','LOCALAPPDATA'].map(k=>process.env[k]).filter(Boolean)
    .map(p=>path.join(p,'BraveSoftware','Brave-Browser','Application','brave.exe')).find(p=>fs.existsSync(p)) || registeredBrave() : findBrowser();
  if (!browser) return { ok: false, error: "no-browser" };
  // Perfil dedicado: mantiene tus logins de streaming aparte de tu Chrome
  // normal y evita chocar con una instancia ya abierta.
  braveWeb=!!opts.web;
  const dataDir=profile=path.join(app.getPath("userData"),braveWeb?'BraveWeb':'ext-browser');
  if(braveWeb)prepareWebProfile(dataDir);
  let args;
  if(opts.plain){
   args=["--force-renderer-accessibility","--user-data-dir="+path.join(app.getPath("userData"),"Crunchyroll"),"--no-first-run","--no-default-browser-check","--disable-background-mode","--start-fullscreen","--new-window","https://www.crunchyroll.com/"];
  }else if (opts.browser) {
    // Modo navegador (tile "Google Chrome"): ventana normal de Chrome con su
    // barra de direcciones y pestanas, maximizada. Sin --app ni auto-cierre.
    args = [
      url,
      "--start-maximized",
      `--user-data-dir=${dataDir}`,
      "--no-first-run",
      "--no-default-browser-check",
    ];
  } else {
    args = [
      ...(opts.web?["--new-window",url]:[`--app=${url}`]),
      "--start-fullscreen",
      `--user-data-dir=${dataDir}`,
      "--no-first-run",
      "--no-default-browser-check",
      // Puerto de depuracion para que nuestro teclado (CDP) detecte el foco
      // obligatorio desde Chrome 111 para que un cliente CDP pueda conectarse.
      "--remote-debugging-port="+(opts.webPort||0),"--remote-debugging-address=127.0.0.1","--disable-background-mode",
    ];
  }
  try {
    const child = spawn(browser, args, { detached: true, stdio: "ignore" });
    // spawn emite los errores de forma ASINCRONA como evento 'error'; sin
    // este handler, un fallo tumbaria todo el proceso principal.
    child.on("error", (e) => console.warn("[external] error:", e.message));
    if(!opts.browser){
     if(!child.pid)return {ok:false,error:"launch"};
     plainMode=!!opts.plain;resetPlain();
     browserPid=child.pid;mouseCmd("C "+browserPid+(plainMode?" 1":""));
     if(plainMode){crReady=0;createKeyboardWindow();trackCrunchy(child.pid)}
     child.on('exit',()=>{if(opts.plain&&browserPid===child.pid){mouseCmd('Probe');return}if(browserPid===child.pid){browserPid=0;mouseCmd('C 0');cleanupKeyboardAndCdp()}});
    }
    child.unref();
    return { ok: true, browser };
  } catch (e) {
    return { ok: false, error: e.message };
  }
}

// Teclado en pantalla de Windows (osk.exe). Escribe en la ventana que
// tenga el foco (Chrome) y se maneja con el mouse.
// IMPORTANTE: osk.exe es una app de accesibilidad protegida (uiAccess) y
// NO se puede lanzar con spawn/CreateProcess directo (da EACCES / "Acceso
// denegado"). Hay que lanzarla por el shell de Windows (ShellExecute), que
// es justo lo que hace PowerShell Start-Process.
function launchOsk() {
  const win = process.env["WINDIR"] || "C:\\Windows";
  const osk = path.join(win, "System32", "osk.exe");
  try {
    if (!fs.existsSync(osk)) return { ok: false, error: "no-osk" };
    const child = spawn(
      "powershell.exe",
      [
        "-NoProfile",
        "-WindowStyle",
        "Hidden",
        "-Command",
        "Start-Process '" + osk + "'",
      ],
      { detached: true, stdio: "ignore", windowsHide: true }
    );
    child.on("error", (e) => console.warn("[osk] error:", e.message));
    child.unref();
    return { ok: true };
  } catch (e) {
    return { ok: false, error: e.message };
  }
}

// ============================================================
//  Teclado propio dentro de Chrome (via CDP)
//  Conecta al Chrome externo por su puerto de depuracion, inyecta un
//  detector de foco en campos de texto, y muestra NUESTRO teclado (una
//  ventana always-on-top). Cada tecla se inyecta con Input.insertText /
//  Input.dispatchKeyEvent en la pestana que tiene el foco.
// ============================================================
let kbWindow = null; // ventana-teclado (BrowserWindow)
const cdpClients = {}; // targetId -> client CDP
let activeCdp = null; // cliente donde ocurrio el ultimo foco (donde escribir)
let cdpPollTimer = null;
let kbEnabled = true; // mostrar el teclado propio al enfocar (ajuste ⚙)

// Script que se inyecta en cada pagina de Chrome: avisa cuando el foco
// entra/sale de un campo editable, llamando al binding __couchKb.
const FOCUS_SCRIPT = `
(function(){
  if (window.__couchKbInstalled) return;
  window.__couchKbInstalled = true;
  function editable(el){
    if(!el) return false;
    var tag = el.tagName ? el.tagName.toLowerCase() : "";
    if(tag === "textarea") return true;
    if(el.isContentEditable) return true;
    if(tag === "input"){
      var t = (el.getAttribute("type")||"text").toLowerCase();
      return ["button","submit","reset","checkbox","radio","range","color","file","image","hidden"].indexOf(t) === -1;
    }
    return false;
  }
  document.addEventListener("focusin", function(e){
    if(editable(e.target)){
      window.__couchField = true; // el lector de mando entra en modo teclado
      if(window.__couchKb) window.__couchKb("show");
    }
  }, true);
  document.addEventListener("focusout", function(e){
    if(editable(e.target)) setTimeout(function(){
      if(!editable(document.activeElement)){
        window.__couchField = false;
        if(window.__couchKb) window.__couchKb("hide");
      }
    }, 80);
  }, true);
})();
`;

// Script que se inyecta en cada pagina de Chrome (DRM): lee el MANDO desde
// dentro de Chrome (que es la ventana con foco, asi que la Gamepad API si
// entrega eventos) y avisa al main via el binding __couchPad. El main
// traduce cada accion a teclas reales por CDP, que Netflix/Disney obedecen.
// Con un campo de texto enfocado (window.__couchField) cambia a "modo
// teclado" y las acciones navegan el teclado en pantalla en vez de la pagina.
const SALA_METER="(()=>{\n if(globalThis.salaMeter)return;\n function measure(){\n  if(document.hidden)return null;\n  let best=null;\n  function visit(root){\n   for(const v of root.querySelectorAll('video')){\n    if(!v.videoWidth||!v.videoHeight||v.readyState<1||v.ended||v.checkVisibility&&!v.checkVisibility({opacityProperty:true,visibilityProperty:true}))continue;\n    const r=v.getBoundingClientRect(),x=Math.min(innerWidth,r.right)-Math.max(0,r.left),y=Math.min(innerHeight,r.bottom)-Math.max(0,r.top);\n    if(x<48||y<30)continue;\n    const rank=x*y*(v.paused?1:2);\n    if(!best||rank>best.rank)best={w:v.videoWidth,h:v.videoHeight,rank}\n   }\n   if(!best)for(const a of root.querySelectorAll('video-js,media-player,media-controller,video-player,shaka-player,[id*=player i],[class*=player i]'))if(a.shadowRoot)visit(a.shadowRoot)\n  }\n  visit(document);return best\n }\n function format(v){\n  if(!v)return ['Sin datos','Resolución no disponible'];\n  const {w,h}=v;\n  const tag=w>=7680&&h>=4320?'8K':w>=3840&&h>=2160?'4K UHD':w>=3840?'Ancho 4K · formato panorámico':w===2560&&h===1440?'QHD':w===1920&&h===1080?'Full HD':w===1280&&h===720?'HD':'';\n  return [w+' × '+h,tag||'Vídeo']\n }\n let box,stop,timer,line,badge;\n function close(){clearTimeout(stop);clearInterval(timer);box?.remove();box=null}\n function toggle(read=measure){\n  if(box?.isConnected){close();return}\n  close();\n  const host=box=document.createElement('div');\n  host.setAttribute('popover','manual');\n  host.style.cssText='all:initial!important;display:block!important;position:fixed!important;inset:4vh 3vw auto auto!important;z-index:2147483647!important;pointer-events:none!important;background:transparent!important;width:max-content!important;height:max-content!important';\n  const root=host.attachShadow({mode:'closed'});\n  const card=document.createElement('div');\n  card.style.cssText='font:600 clamp(18px,1.7vw,42px) \"Segoe UI\",sans-serif;color:white;display:grid;gap:.25em;background:linear-gradient(115deg,#101c33f7,#090e1cf5);border:1px solid #ffffff42;border-radius:.65em;padding:.62em .95em;box-shadow:0 .3em 1em #0006';\n  const title=document.createElement('div');title.style.cssText='font-size:.49em;letter-spacing:.16em;color:#a9ccff';title.textContent='SALA   /   VÍDEO';\n  line=document.createElement('div');badge=document.createElement('div');badge.style.cssText='font-size:.63em;color:#7eeaff';\n  card.append(title,line,badge);root.append(card);document.documentElement.append(host);\n  try{host.showPopover()}catch{host.removeAttribute('popover')}\n  async function refresh(){\n   let v;try{v=await read()}catch{}\n   if(host!==box)return;\n   const [size,kind]=format(v);line.textContent=size;badge.textContent=kind;\n  }\n  refresh();timer=setInterval(refresh,1000);stop=setTimeout(close,6500)\n }\n globalThis.salaMeter={measure,format,toggle,close};\n document.addEventListener('visibilitychange',()=>{if(document.hidden)close()});\n window.addEventListener('pagehide',close);\n})();\r\n";
const SALA_QUALITY="function salaMedia(){\n if(window!==window.top||window.__salaMedia||!/(^|\\.)(netflix\\.com|hbomax\\.com|max\\.com|primevideo\\.com|disneyplus\\.com|twitch\\.tv|paramountplus\\.com|tv\\.apple\\.com|plex\\.tv|pluto\\.tv|tubitv\\.com)$/.test(location.hostname))return;\n const label=a=>[a.getAttribute('aria-label'),a.title,a.innerText].filter(Boolean).map(s=>s.trim().toLowerCase());\n const visible=a=>{const r=a.getBoundingClientRect();return r.width>0&&r.height>0&&r.bottom>0&&r.right>0&&r.top<innerHeight&&r.left<innerWidth&&getComputedStyle(a).visibility==='visible'};\n const controls=root=>Array.from(root.querySelectorAll('button,[role=menuitem],[role=menuitemradio],[role=radio],[role=button],[role=option],label,[data-a-target=player-settings-menu-item-quality]')).filter(a=>visible(a)&&!a.disabled&&a.getAttribute('aria-disabled')!=='true');\n function video(){return Array.from(document.querySelectorAll('video')).find(v=>visible(v)&&v.clientWidth>=innerWidth*.64&&v.clientHeight>=innerHeight*.44)}\n function score(s){\n  if(s.length>56||/premium|upgrade|suscri|trial|[$€]|auto/.test(s))return 0;\n  const m=s.match(/\\b(4320|2160|1440|1080|900|720|540|480|360|240|160|144)p(?:\\d+)?\\b/);\n  if(m)return +m[1]===2160?10000:+m[1];\n  if(/^(4k|uhd|ultra hd)\\b/.test(s))return 10000;\n  return /^(source|fuente|original|reproducir original|play original|best|highest|best available|óptima|óptimo|máxima|la mejor|mejor|más alta)(\\s|$)/.test(s)?5000:0\n }\n const wait=ms=>new Promise(ok=>setTimeout(ok,ms));\n let user=0,busy=false,done='';\n for(const k of ['pointerdown','keydown','wheel'])document.addEventListener(k,()=>user++,true);\n async function choose(){\n  const v=video();if(!v||busy||v.paused||document.hidden||v.readyState<2)return;\n  const key=location.href+' '+v.currentSrc;\n  if(done===key)return;\n  let root=v.closest('[data-a-target=video-player],.video-player,.atvwebplayersdk-player-container,[class*=PlayerContainer],[class*=player-container],[data-testid*=player],.video-js')||v.parentElement?.parentElement?.parentElement;\n  if(!root)return;\n  const specific=v.closest('.video-player,.atvwebplayersdk-player-container,[data-a-target=video-player],.video-js');\n  if(specific)root=specific;\n  const gear=controls(root).filter(a=>!/(^|\\.)(netflix\\.com|hbomax\\.com|max\\.com|disneyplus\\.com|tv\\.apple\\.com)$/.test(location.hostname)||label(a).some(s=>/quality|calidad/.test(s))).find(a=>a.matches('[data-a-target=player-settings-button],.atvwebplayersdk-settings-button')||label(a).some(s=>/^(player settings|playback settings|configuración de reproducción|ajustes de reproducción|video quality|calidad de video|calidad de vídeo|settings|ajustes|configuración)$/.test(s)));\n  if(!gear||gear.getAttribute('aria-expanded')==='true'||root.querySelector('[role=menu]:not([hidden])')?.offsetWidth)return;\n  busy=true;done=key;const start=user;\n  const valid=()=>start===user&&v.isConnected&&gear.isConnected&&!document.hidden&&location.href+' '+v.currentSrc===key;\n  try{\n   gear.click();await wait(390);if(!valid())return;\n   const quality=controls(root).find(a=>a!==gear&&(a.matches('[data-a-target=player-settings-menu-item-quality]')||label(a).some(s=>/^(?:video quality|quality|calidad(?: de v[ií]deo)?)(?:$|[\\s:])/.test(s))));\n   if(quality&&!quality.matches(\"label,[role=radio],[role=menuitemradio]\")){quality.click();await wait(380)}\n   if(!valid())return;\n   const choices=controls(root).filter(a=>a!==gear&&a!==quality&&(quality||a.closest('[role=menu],[role=radiogroup],[class*=quality i],[data-testid*=quality i],[role=listbox]')||label(gear).some(s=>/quality|calidad/.test(s))));\n   const best=choices.map(a=>({a,n:Math.max(0,...label(a).map(score))})).sort((a,b)=>b.n-a.n)[0];\n   if(best?.n&&!best.a.matches('[aria-checked=true],[aria-selected=true]')&&!best.a.querySelector('input:checked'))best.a.click();\n   await wait(240);\n   if(valid()&&(gear.getAttribute('aria-expanded')==='true'||root.querySelector('[role=menu]')?.offsetWidth||quality&&visible(quality)&&quality.isConnected||best?.n&&visible(best.a)&&best.a.isConnected))gear.click()\n  }finally{busy=false}\n }\n function schedule(){for(const ms of [650,2600,7000])setTimeout(()=>choose().catch(()=>{}),ms)}\n document.addEventListener('playing',schedule,true);schedule();\n window.__salaMedia={video,back(){\n  const v=video();if(!v||document.fullscreenElement||document.querySelector('[role=dialog],[aria-modal=true]'))return false;\n  const back=controls(document).find(a=>a.matches('[data-uia=player-back-to-browse]')||label(a).some(s=>/^(back to browse|volver a explorar|volver al catálogo|back to details|volver a los detalles|salir del reproductor|exit player)$/.test(s)));\n  if(back){back.click();return true}\n  const nav=window.navigation,prev=nav?.entries()[nav.currentEntry?.index-1];\n  if(prev?.url&&new URL(prev.url).origin===location.origin&&new URL(prev.url).pathname!==location.pathname){history.back();return true}\n  return false\n }};\n}\nsalaMedia();";
const PAD_SCRIPT = `
(function(){
  if(window.top !== window) return; // solo el frame superior (evita duplicados)
  if(window.__couchPadInstalled) return;
  window.__couchPadInstalled = true;
function salaPad(pads) {
 const real=Array.from(pads).filter(Boolean);
 const active=real.find(p=>p.buttons.some(b=>b.pressed)||p.axes.some((a,i)=>i<4&&Math.abs(a)>.22));
 if(active)return active;
 const data=globalThis.salaNative;
 if(!data||performance.now()-data.time>220)return real[0];
 const [b,x,y,v]=data.values;
 return {mapping:'standard',id:'Xbox XInput',axes:[0,v/32768,x/32768,y/32768],buttons:[4096,8192,16384,32768,256,512,1024,2048,32,16,64,128,1,2,4,8,0,0].map(mask=>({pressed:!!(b&mask),value:b&mask?1:0}))};
}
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
 for(const a of root.querySelectorAll('a[href],button:not([disabled]),input:not([disabled]),[role=button],[role=link],[role=option],[role=tab],[role=menuitem],[data-uia="title-card-container"],[tabindex="0"]')){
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

  globalThis.salaActivate=()=>{const a=salaItem;if(!a?.isConnected||!document.hasFocus())return;unfocusSala();a.focus();a.click()};var prev = {}, heldDir = null, nextRep = 0;
  function isSony(gp){ var id=(gp.id||"").toLowerCase();
    return /054c|0ce6|sony|dualshock|dual shock|dualsense|wireless controller/.test(id); }
  function map(gp){
    if(isSony(gp) && gp.mapping!=="standard")
      return {confirm:1,back:2,square:0,triangle:3,l1:4,r1:5,l2:6,r2:7,l3:10,options:9,ps:12,touchpad:13,up:null,down:null,left:null,right:null};
    return {confirm:0,back:1,square:2,triangle:3,l1:4,r1:5,l2:6,r2:7,l3:10,options:9,ps:16,touchpad:17,up:12,down:13,left:14,right:15};
  }
  function down(gp,i){ if(i==null) return false; var b=gp.buttons[i]; return !!(b&&b.pressed); }
  function edge(gp,i){ if(i==null) return false; var now=down(gp,i); var was=prev[i]||false; prev[i]=now; return now&&!was; }
  function hat(v){ if(v==null||v<-1.05||v>1.05) return null;
    var idx=Math.round((v+1)*3.5); return ({0:"Up",2:"Right",4:"Down",6:"Left"})[idx]||null; }
  // Direccion discreta: solo D-pad o hat. El stick derecho es el raton.
  function dirNow(gp,M){
    if(M.up!=null){ if(down(gp,M.up))return"Up"; if(down(gp,M.down))return"Down";
      if(down(gp,M.left))return"Left"; if(down(gp,M.right))return"Right"; return null; }
    return hat(gp.axes[9]);
  }
  function send(a){ try{ if(window.__couchPad) window.__couchPad(a); }catch(e){} }
  function loop(ts){
    // Solo actuar si ESTA pagina (Chrome) tiene el foco; si esta de fondo
    // manda el launcher. Evita que dos superficies lean el mando a la vez.
    if(!document.hasFocus()){ requestAnimationFrame(loop); return; }
    var pads=[];try{pads=navigator.getGamepads()}catch{}
    var gp=salaPad(pads);
    if(gp){
      var M=map(gp);
      var field = !!window.__couchField;
      var pre = field ? "kb" : "";
      var d = dirNow(gp,M);
      if(d){ mouseMode=false;if(d!==heldDir){ heldDir=d; nextRep=ts+(field?245:380); if(field||!stepSala(d))send(pre+d); }
             else if(ts>nextRep){ nextRep=ts+(field?65:140); if(field||!stepSala(d))send(pre+d); } }
      else heldDir=null;
      // Raton: stick derecho mueve el cursor real (via el auxiliar del main).
      var mx=gp.axes[2]||0, my=gp.axes[gp.mapping==="standard"?3:5]||0, mmag=Math.sqrt(mx*mx+my*my);
      if(!field&&!d&&mmag>0.21){mouseMode=true; unfocusSala();var scl=Math.pow((mmag-0.15)/0.85,1.6), kk=(scl/mmag)*22;
        send("M "+Math.round(mx*kk)+" "+Math.round(my*kk)); }
      // Stick izquierdo: rueda (DS4 raw usa axes[5]; standard axes[3]).
      var ry=gp.axes[1]||0;
      if(Math.abs(ry)>0.25) send("W "+Math.round(-ry*24));
      // Clicks: R2 / L3 = izquierdo, L2 = derecho.
      if(edge(gp,M.r2)||edge(gp,M.l3)) send("L");
      if(edge(gp,M.l2)) send("R");
      if(edge(gp,M.confirm)||edge(gp,M.touchpad)) {if(field)send("kbPress");else if(salaItem?.isConnected){if(globalThis.salaBrave)send("ActivateWeb");else{const a=salaItem;unfocusSala();a.focus();a.click()}}else send(mouseMode?"L":window.__salaMedia?.video()?"Space":"Enter")}
      if(edge(gp,M.back)){mouseMode=false;unfocusSala();if(field)send("kbClose");else if(!window.__salaMedia?.back())send("Esc")}
      if(edge(gp,M.square)) send(field?"kbBack":"Space");
      if(edge(gp,M.triangle)) send("Home");
      if(edge(gp,M.l1) && field) send("kbBack");
      if(edge(gp,M.r1) && field) send("kbSpace");
      if(edge(gp,8))globalThis.salaMeter?.toggle(()=>{const main=globalThis.salaMeter.measure();if(main)return main;send("Sample");return globalThis.salaChildVideo?.time>performance.now()-1450?globalThis.salaChildVideo.video:null});
      if(edge(gp,M.options)) send(field?"kbEnter":"KeyF");
      if(edge(gp,M.ps)) send("Home");
    }
    requestAnimationFrame(loop);
  }
  requestAnimationFrame(loop);
})();
`;

// Teclas reales que enviamos a Chrome por CDP segun la accion del mando.
const PAD_KEYS = {
  Up: { key: "ArrowUp", code: "ArrowUp", windowsVirtualKeyCode: 38 },
  Down: { key: "ArrowDown", code: "ArrowDown", windowsVirtualKeyCode: 40 },
  Left: { key: "ArrowLeft", code: "ArrowLeft", windowsVirtualKeyCode: 37 },
  Right: { key: "ArrowRight", code: "ArrowRight", windowsVirtualKeyCode: 39 },
  Enter: { key: "Enter", code: "Enter", windowsVirtualKeyCode: 13 },
  Escape: { key: "Escape", code: "Escape", windowsVirtualKeyCode: 27 },
  Space: { key: " ", code: "Space", windowsVirtualKeyCode: 32 }, // play/pausa
  KeyF: { key: "f", code: "KeyF", windowsVirtualKeyCode: 70 }, // pantalla completa
};

function createKeyboardWindow() {
  if (kbWindow && !kbWindow.isDestroyed()) return kbWindow;
  const { width, height } = screen.getPrimaryDisplay().size;
  // Alto suficiente para el teclado COMPLETO: preview + 5 filas + margenes
  // (~446px de contenido fijo). Con 340px se cortaban las filas de arriba en
  // los servicios DRM. Es alto fijo (las teclas no escalan), limitado al alto
  // de la pantalla por si acaso.
  const kbH = Math.min(height, 480);
  kbWindow = new BrowserWindow({
    width,
    height: kbH,
    x: 0,
    y: height - kbH,
    frame: false,
    transparent: true,
    resizable: false,
    movable: false,
    minimizable: false,
    maximizable: false,
    skipTaskbar: true,
    focusable: false, // NO roba el foco: Chrome mantiene el campo enfocado
    alwaysOnTop: true,
    show: false,
    webPreferences: {
      preload: path.join(__dirname, "keyboard-preload.js"),
      contextIsolation: true,
      sandbox: false,
    },
  });
  kbWindow.setAlwaysOnTop(true, "screen-saver");
  kbWindow.loadFile(path.join(__dirname, "keyboard-window.html"));
  kbWindow.on("closed", () => (kbWindow = null));
  return kbWindow;
}

function showKeyboardWindow() {
  const ticket=++webTicket;
  const w = createKeyboardWindow();
  if (w.webContents.isLoading()) {
    w.webContents.once("did-finish-load", () => {if(ticket===webTicket)reallyShow(w)});
  } else {
    reallyShow(w);
  }
}
function reallyShow(w) {
  if(!alive(w)||!browserPid||(braveWeb&&!webFocus))return;
  if(plainMode)mouseCmd("KB 1");
  try {
    w.webContents.send("kbwin:reset");
  } catch (_) {}
  w.showInactive(); // mostrar sin robar el foco de Chrome
  w.setAlwaysOnTop(true, "screen-saver");
}
function hideKeyboardWindow() {
  webTicket++;
  if(plainMode&&browserPid)mouseCmd("KB 0");
  if (kbWindow && !kbWindow.isDestroyed() && kbWindow.isVisible()) {
    kbWindow.hide();
  }
}

// Cierra la ventana-teclado y todas las conexiones CDP. Necesario para que
// la app pueda terminar (una ventana-teclado abierta bloquea el cierre).
function cleanupKeyboardAndCdp() {
  webForeground(false);
  clearInterval(cdpPollTimer);
  Object.values(cdpClients).forEach((c) => {
    try {
      c.close();
    } catch (_) {}
  });
  for (const id of Object.keys(cdpClients)) delete cdpClients[id];
  activeCdp = null;
  if (kbWindow && !kbWindow.isDestroyed()) {
    kbWindow.destroy();
  }
  kbWindow = null;
}

// Conecta (o reintenta) al Chrome externo por CDP y engancha el teclado.
function startCdp() {
  let attempts = 0;
  createKeyboardWindow(); // precargar la ventana-teclado (aparece al instante)
  clearInterval(cdpPollTimer);
  const tryConnect = async () => {
    attempts++;
    let targets = [];
    try {
      if(!browserPid||plainMode)return;
      if(!braveWeb)CDP_PORT=Number(fs.readFileSync(path.join(profile,'DevToolsActivePort'),'utf8').split('\n')[0]);
      if(!Number.isInteger(CDP_PORT)||CDP_PORT<1024)return;
      targets = await CDP.List({ port: CDP_PORT });
    } catch (_) {
      if (attempts > 40&&!braveWeb) clearInterval(cdpPollTimer); // ~20s sin Chrome
      return;
    }
    for (const t of targets) {
      if (!t.url.startsWith("https://") || t.type !== "page" || cdpClients[t.id]) continue;
      attachTarget(t);
    }
  };
  cdpPollTimer = setInterval(tryConnect, braveWeb?750:500);
  tryConnect();
}

function setupBraveMeter(client){
 const sessions=new Set();
 const options={autoAttach:true,waitForDebuggerOnStart:false,flatten:true,filter:[{type:'iframe'},{exclude:true}]};
 let enabled=false,stop;
 const attach=sid=>client.send('Target.setAutoAttach',options,sid).catch(()=>{});
 client.on('Target.attachedToTarget',({sessionId,targetInfo})=>{
  if(!enabled||targetInfo.type!=='iframe')return;
  sessions.add(sessionId);attach(sessionId);
 });
 client.on('Target.detachedFromTarget',({sessionId})=>sessions.delete(sessionId));
 client.on('disconnect',()=>{clearTimeout(stop);sessions.clear();enabled=false});
 async function sampleSession(sid){
  const send=(name,args)=>client.send(name,args,sid);
  const {frameTree}=await send('Page.getFrameTree',{});
  const frames=[];
  function add(t){frames.push(t.frame.id);for(const f of t.childFrames||[])add(f)}
  add(frameTree);
  return Promise.all(frames.map(async frameId=>{
   try{
    const {executionContextId}=await send('Page.createIsolatedWorld',{frameId,worldName:'SalaVideoSize'});
    const expression='('+SALA_METER.slice(SALA_METER.indexOf('function measure()'),SALA_METER.indexOf('function format('))+')()';
    return (await send('Runtime.evaluate',{contextId:executionContextId,expression,returnByValue:true,timeout:250})).result.value;
   }catch{return null}
  }));
 }
 client.readVideo=async()=>{
  clearTimeout(stop);
  stop=setTimeout(()=>{
   enabled=false;sessions.clear();
   client.send('Target.setAutoAttach',{autoAttach:false,waitForDebuggerOnStart:false,flatten:true}).catch(()=>{});
  },2200);
  if(!enabled){enabled=true;await attach();await new Promise(r=>setTimeout(r,90))}
  const results=await Promise.all([undefined,...sessions].map(s=>sampleSession(s).catch(()=>[])));
  return results.flat().filter(v=>v&&v.w>0&&v.h>0).sort((a,b)=>b.rank-a.rank)[0]||null;
 };
}

async function attachTarget(target) {
  const pid=browserPid;
  let client;
  try {
    client = await CDP({ port: CDP_PORT, target });
  } catch (_) {
    return;
  }
  if(!pid||pid!==browserPid||cdpClients[target.id]){client.close();return}
  cdpClients[target.id] = client;
  const { Page, Runtime } = client;
  try {

    if(braveWeb)setupBraveMeter(client);
    client.meterFrames=new Set();
    Runtime.on("executionContextCreated",({context})=>{if(context.name===world)client.meterFrames.add(context.id)});
    Runtime.on("executionContextDestroyed",e=>client.meterFrames.delete(e.executionContextId));
    Runtime.on("executionContextsCleared",()=>{if(braveWeb&&activeCdp===client){hideKeyboardWindow();activeCdp=null}client.salaCtx=null;client.meterFrames.clear()});
    Runtime.on("executionContextCreated",({context})=>{if(context.name===world && context.auxData?.frameId===client.salaFrame)client.salaCtx=context.id});
    Page.on("frameNavigated",({frame})=>{if(!frame.parentId)client.salaFrame=frame.id});
    await Page.enable();client.salaFrame=(await Page.getFrameTree()).frameTree.frame.id;
    await Runtime.enable();
    for(const name of ["__couchKb","__couchPad"])await Runtime.addBinding({name,executionContextName:world});
    await Page.addScriptToEvaluateOnNewDocument({source:braveWeb?"("+require("./brave-pad").toString()+")();"+SALA_METER:SALA_METER+";"+FOCUS_SCRIPT+";"+PAD_SCRIPT+";"+SALA_QUALITY,worldName:world,runImmediately:true});
  } catch (_) {}

  Runtime.on("bindingCalled", (ev) => {
    if(ev.executionContextId!==client.salaCtx||pid!==browserPid||(braveWeb&&!webFocus))return;
    if (ev.name === "__couchKb") {
      activeCdp = client;
      if (ev.payload === "show") {
        if (kbEnabled) showKeyboardWindow();
      } else if (ev.payload === "hide") {
        hideKeyboardWindow();
      }
      return;
    }
    if (ev.name === "__couchPad") {
      if(braveWeb&&ev.payload==='measureVideo'){
        const ctx=client.salaCtx;
        client.readVideo().then(video=>{
         if(ctx!==client.salaCtx||pid!==browserPid||!webFocus)return;
         return client.Runtime.evaluate({contextId:ctx,expression:'globalThis.salaVideoReply?.('+JSON.stringify(video)+');void 0'});
        }).catch(()=>{});
        return;
      }
      if(braveWeb){const p=ev.payload.split(",").map(Number);if(p.length===3&&p.every(Number.isInteger)&&p[0]>=0&&p[0]<=65535&&Math.max(Math.abs(p[1]),Math.abs(p[2]))<=32768)takePad("brave",[...p,0]);return}
      activeCdp = client; // el tab con foco es donde escribimos/tecleamos
      handlePadAction(client, target.id, ev.payload);
      return;
    }
  });

  // --- Auto-cierre al salir de pantalla completa (estando en el menu) ---
  // Sondeamos el estado de la VENTANA de Chrome. Si pasa de 'fullscreen' a
  // una ventana normal/maximizada, el usuario salio de pantalla completa a
  // proposito (desde el menu) -> cerramos y volvemos al launcher.
  // Salir del fullscreen de un VIDEO no cambia el estado de la ventana (la
  // ventana sigue en --start-fullscreen), asi que viendo una serie NO cierra.
  let winId = null;
  try {
    const r = await client.Browser.getWindowForTarget({ targetId: target.id });
    winId = r.windowId;
    if(r.bounds?.windowState!=="fullscreen"){
      if(r.bounds?.windowState==="maximized")await client.Browser.setWindowBounds({windowId:winId,bounds:{windowState:"normal"}});
      await client.Browser.setWindowBounds({windowId:winId,bounds:{windowState:"fullscreen"}});
    }
  } catch (_) {}
  let prevState = null;
  const stateTimer = setInterval(async () => {
    if (!winId) return;
    let st;
    try {
      const b = await client.Browser.getWindowBounds({ windowId: winId });
      st = b.bounds.windowState;
    } catch (_) {
      clearInterval(stateTimer);
      return;
    }
    if (!braveWeb && prevState === "fullscreen" && (st === "normal" || st === "maximized")) {
      clearInterval(stateTimer);
      autoCloseChrome(client, target.id);
    }
    prevState = st;
  }, 500);

  client.on("disconnect", () => {
    clearInterval(stateTimer);
    if(cdpClients[target.id]!==client)return;
    delete cdpClients[target.id];
    if (activeCdp === client){hideKeyboardWindow();activeCdp=null}
    if (Object.keys(cdpClients).length === 0) {
      // Chrome cerrado: recoger el teclado y dejar de reintentar.
      if(!braveWeb)clearInterval(cdpPollTimer);
      hideKeyboardWindow();
    }
  });
}

// Cierra la ventana de Chrome del servicio y trae el launcher al frente.
async function autoCloseChrome(client, targetId) {
  try {
    await client.Target.closeTarget({ targetId });
  } catch (_) {
    try {
      await client.Page.close();
    } catch (__) {}
  }
  if (mainWindow && !mainWindow.isDestroyed()) {
    try {
      mainWindow.setFullScreen(true);
      mainWindow.show();
      mainWindow.focus();
    } catch (_) {}
  }
}

// Inyecta caracteres / teclas especiales en la pestana con foco.
async function cdpType(ch) {
  if (!activeCdp) return;
  try {
    await activeCdp.Input.insertText({ text: ch });
  } catch (_) {}
}
async function cdpKey(code) {
  if (!activeCdp) return;
  const map = {
    Backspace: { key: "Backspace", code: "Backspace", windowsVirtualKeyCode: 8 },
    Enter: { key: "Enter", code: "Enter", windowsVirtualKeyCode: 13 },
  };
  const k = map[code];
  if (!k) return;
  try {
    await activeCdp.Input.dispatchKeyEvent({ type: "keyDown", ...k });
    await activeCdp.Input.dispatchKeyEvent({ type: "keyUp", ...k });
  } catch (_) {}
}

// ============================================================
//  Mando dentro de Chrome (DRM). El script inyectado (PAD_SCRIPT) lee el
//  gamepad y llama al binding __couchPad con una accion; aqui la ejecutamos.
// ============================================================
async function cdpSendKey(client, k) {
  if (!client || !k) return;
  try {
    await client.Input.dispatchKeyEvent({ type: "keyDown", ...k });
    await client.Input.dispatchKeyEvent({ type: "keyUp", ...k });
  } catch (_) {}
}

// Con un campo enfocado en Chrome, el mando navega el teclado en pantalla:
// enrutamos sus ordenes a la ventana-teclado (que ya escribe por CDP).
function routeKbAction(action) {
  if (!kbWindow || kbWindow.isDestroyed()) return;
  if (action==="kbEnter") return void kbWindow.webContents.send("kbwin:special","enter");
  if (action === "kbPress") return void kbWindow.webContents.send("kbwin:press");
  if (action === "kbClose") {
    hideKeyboardWindow();
    if (activeCdp) {
      activeCdp.Runtime.evaluate({
        expression: "document.activeElement && document.activeElement.blur()",
      }).catch(() => {});
    }
    return;
  }
  if (action === "kbBack") return void kbWindow.webContents.send("kbwin:special", "back");
  if (action === "kbShift") return void kbWindow.webContents.send("kbwin:special", "shift");
  if (action === "kbSpace") return void kbWindow.webContents.send("kbwin:special", "space");
  // kbUp / kbDown / kbLeft / kbRight -> mover el cursor del teclado.
  kbWindow.webContents.send("kbwin:nav", action.slice(2).toLowerCase());
}

function handlePadAction(client, targetId, action) {
  if (!action) return;
  if(action==="Sample"){
    const top=client.salaCtx;
    Promise.all([...client.meterFrames].filter(id=>id!==top).map(async contextId=>{
     try{return (await client.Runtime.evaluate({contextId,expression:"globalThis.salaMeter?.measure()",returnByValue:true})).result.value}catch{}
    })).then(rows=>{
      const v=rows.filter(Boolean).sort((a,b)=>b.rank-a.rank)[0];
      if(top&&top===client.salaCtx)client.Runtime.evaluate({contextId:top,expression:"globalThis.salaChildVideo={time:performance.now(),video:"+JSON.stringify(v||null)+"};void 0"}).catch(()=>{})
    });return
  }
  if (action === "Home") return autoCloseChrome(client, targetId); // PS -> launcher
  if (action.indexOf("kb") === 0) return routeKbAction(action);
  // Raton emulado dentro de Chrome: mueve el cursor real y hace click/rueda.
  if (/^(L|R|M -?[0-9]{1,2} -?[0-9]{1,2}|W -?[0-9]{1,2})$/.test(action)) {
    return mouseCmd(action);
  }
  // ○ = salir: un Escape sintetico NO saca de la pantalla completa HTML5 (eso
  // lo maneja el navegador, no la pagina), asi que llamamos a exitFullscreen()
  // y ademas mandamos Escape para el "atras" propio del servicio.
  if(braveWeb&&action==="ActivateWeb"&&client.salaCtx)return client.Runtime.evaluate({contextId:client.salaCtx,expression:"globalThis.salaActivate?.()",userGesture:true}).catch(()=>{});
  if(braveWeb&&action==="Esc"){
    client.Runtime.evaluate({contextId:client.salaCtx,expression:"!!document.fullscreenElement",returnByValue:true}).then(async r=>{
     if(r.result.value)return client.Runtime.evaluate({contextId:client.salaCtx,expression:"document.exitFullscreen()"});
     const {currentIndex,entries}=await client.Page.getNavigationHistory();
     if(currentIndex>0&&entries[currentIndex-1].url.startsWith('https://'))await client.Page.navigateToHistoryEntry({entryId:entries[currentIndex-1].id});
     else await autoCloseChrome(client,targetId);
    }).catch(()=>{});
    return;
  }
  if (action === "Esc") {
    try {
      client.Runtime.evaluate({
        expression:
          "document.fullscreenElement && document.exitFullscreen && document.exitFullscreen()",
      }).catch(() => {});
    } catch (_) {}
    return cdpSendKey(client, PAD_KEYS.Escape);
  }
  const k = PAD_KEYS[action];
  if (k) cdpSendKey(client, k);
}

// ============================================================
//  IPC: launcher (renderer) -> main
// ============================================================
ipcMain.handle("svc:openExternal", async (_e, info) => {
  if(_e.sender!==mainWindow?.webContents)return {ok:false};
  const plain=info.id==="crunchyroll";
  if(browserPid)return {ok:false,error:"busy"};
  const web=info.id==='web';
  const url=web?webTarget(info.url):info.url;
  if(web&&!url)return {ok:false,error:'url'};
  let webPort=0;
  if(web){
   webPort=await new Promise(resolve=>{
    const srv=require("net").createServer();
    srv.once("error",()=>resolve(0));
    srv.listen(0,"127.0.0.1",()=>{const p=srv.address().port;srv.close(()=>resolve(p))});
   });
   if(!webPort||browserPid)return {ok:false,error:"busy"};
   CDP_PORT=webPort;
  }
  const res = launchExternal(url, { browser: !web&&info.browser,plain,web,webPort });
  // El modo navegador usa Chrome normal (con barra): sin CDP ni teclado.
  if (res.ok && !info.browser && !plain) {
    // Conectar SIEMPRE por CDP: sirve para dos cosas, el teclado propio
    // (si esta activado) y el auto-cierre al salir de pantalla completa.
    kbEnabled = info.keyboard !== false;
    const externalPid=browserPid;setTimeout(()=>{if(!plainMode&&externalPid===browserPid)startCdp()},1200); // dar tiempo a que Chrome abra el puerto
  }
  return res;
});
// Teclado de respaldo (osk de Windows), por si se quiere manualmente.
ipcMain.handle("sys:openKeyboard", () => launchOsk());

// --- Auto-inicio: abrir la app al encender/iniciar sesion en el PC ---
// app.setLoginItemSettings no funciona bien con Electron sin empaquetar, asi
// que escribimos directo la clave Run del registro de Windows con reg.exe.
const RUN_KEY = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run";
const RUN_NAME = "CouchLauncher";
function autostartValue() {
  return `"${process.execPath}" "${app.getAppPath()}"`;
}
function autostartEnabled() {
  try {
    const r = spawnSync("reg", ["query", RUN_KEY, "/v", RUN_NAME], {
      windowsHide: true,
    });
    return r.status === 0;
  } catch (_) {
    return false;
  }
}
ipcMain.handle("sys:getAutostart", () => autostartEnabled());
ipcMain.handle("sys:setAutostart", (_e, on) => {
  try {
    if (on) {
      spawnSync(
        "reg",
        ["add", RUN_KEY, "/v", RUN_NAME, "/t", "REG_SZ", "/d", autostartValue(), "/f"],
        { windowsHide: true }
      );
    } else {
      spawnSync("reg", ["delete", RUN_KEY, "/v", RUN_NAME, "/f"], {
        windowsHide: true,
      });
    }
    return autostartEnabled();
  } catch (e) {
    return { error: e.message };
  }
});

// --- Temporizador de apagado del PC (sleep timer) ---
// Programa un apagado del sistema tras X minutos. Es a nivel de Windows,
// asi que se apaga aunque cierres el launcher (util para dormir viendo algo).
ipcMain.handle("sys:scheduleShutdown", (_e, minutes) => {
  const win = process.env["WINDIR"] || "C:\\Windows";
  const sd = path.join(win, "System32", "shutdown.exe");
  // Cancelar cualquier apagado ya programado (sincronico y rapido).
  try {
    spawnSync(sd, ["/a"], { windowsHide: true });
  } catch (_) {}
  if (!minutes) return { ok: true, cancelled: true };
  const secs = Math.max(1, Math.round(minutes * 60));
  try {
    const c = spawn(
      sd,
      ["/s", "/t", String(secs), "/c", "Couch Launcher: apagado programado"],
      { windowsHide: true, detached: true }
    );
    c.on("error", (e) => console.warn("[shutdown] error:", e.message));
    c.unref();
    return { ok: true, minutes };
  } catch (e) {
    return { ok: false, error: e.message };
  }
});
// La ventana-teclado envia las teclas -> inyectar en Chrome via CDP.
ipcMain.on("kbwin:char", (e,ch)=>{if(e.sender!==kbWindow?.webContents||typeof ch!=="string"||ch.length!==1)return;if(plainMode)mouseCmd("U "+ch.charCodeAt(0));else cdpType(ch)});
ipcMain.on("kbwin:key", (e,code)=>{if(e.sender!==kbWindow?.webContents)return;if(plainMode)sendPlainKey(code);else {const c=activeCdp;cdpKey(code).then(()=>{if(code==="Enter"&&c===activeCdp){hideKeyboardWindow();c?.Runtime.evaluate({contextId:c.salaCtx,expression:"document.activeElement?.blur()"}).catch(()=>{})}})}});
ipcMain.on("kbwin:hide", () => {
  hideKeyboardWindow();
  // Quitar el foco del campo en Chrome para que no reaparezca enseguida.
  if (activeCdp) {
    activeCdp.Runtime.evaluate({
      expression: "document.activeElement && document.activeElement.blur()",
    }).catch(() => {});
  }
});
ipcMain.handle("svc:open", (_e, appInfo) => {
  openService(appInfo);
});
ipcMain.handle("svc:close", () => {closeService();mainWindow.webContents.focus()});
ipcMain.handle("svc:setInsets", (_e, top, bottom) => {
  insets = { top: Math.round(top) || 0, bottom: Math.round(bottom) || 0 };
  layoutActiveView();
});
ipcMain.handle("svc:refit", () => layoutActiveView());
ipcMain.handle("svc:sendChar", (_e, ch) => {
  const v = activeId && views[activeId];
  if (v) v.webContents.sendInputEvent({ type: "char", keyCode: ch });
});
ipcMain.handle("svc:sendKey", (_e, keyCode) => {
  const v = activeId && views[activeId];
  if (v) {
    if(!alive(v.webContents))return;
    if(activeId==='web'&&keyCode==='Escape'){
      const wc=v.webContents;
      if(fsOverride){for(const type of ['keyDown','keyUp'])wc.sendInputEvent({type,keyCode:'Escape'})}
      else if(wc.navigationHistory.getActiveIndex()>0)wc.navigationHistory.goToIndex(wc.navigationHistory.getActiveIndex()-1);
      else padBackToLauncher();
      return;
    }
    if(keyCode==="SalaInfo")return v.webContents.send("sala:info");
    if(["plex","twitch","web"].includes(activeId)&&["Up","Down","Left","Right","Escape","Return"].includes(keyCode))return v.webContents.send("sala:nav",keyCode);
    v.webContents.sendInputEvent({ type: "keyDown", keyCode });
    v.webContents.sendInputEvent({ type: "keyUp", keyCode });
  }
});
// --- Raton emulado (stick del mando) desde el launcher/servicios embebidos ---
// El renderer envia desplazamientos/clicks; los pasamos al auxiliar que mueve
// el cursor REAL de Windows (ver seccion "Raton emulado").
ipcMain.on("mouse:move", (_e, dx, dy) => mouseCmd(`M ${dx | 0} ${dy | 0}`));
ipcMain.on("mouse:click", (_e, btn) => mouseCmd(btn === "right" ? "R" : "L"));
ipcMain.on("mouse:scroll", (_e, dy) => mouseCmd(`W ${dy | 0}`));

// --- Mando desde DENTRO de un servicio embebido (lector de service-preload) ---
// D-pad/□ -> teclas dentro del video del servicio activo.
ipcMain.on("sala:servicePad",(e,gp)=>{
 if(activeId&&views[activeId]?.webContents===e.sender&&alive(mainWindow)&&mainWindow.isFocused()&&alive(e.sender)&&e.sender.isFocused())mainWindow.webContents.send("sala:servicePad",gp);
});
ipcMain.on("svc:padNav", (_e, key) => {
  const v = activeId && views[activeId];
  if (!v) return;
  try {
    v.webContents.sendInputEvent({ type: "keyDown", keyCode: key });
    v.webContents.sendInputEvent({ type: "keyUp", keyCode: key });
  } catch (_) {}
});
// ○: primero sale de la pantalla completa del video; si no hay, vuelve al inicio.
ipcMain.on("svc:padExit", () => {
  if (fsOverride) {
    const v = activeId && views[activeId];
    if (v)
      v.webContents
        .executeJavaScript("document.exitFullscreen && document.exitFullscreen()")
        .catch(() => {});
    return;
  }
  padBackToLauncher();
});
// PS: volver al inicio siempre (saliendo antes de la pantalla completa).
ipcMain.on("svc:padHome", () => {
  const v = activeId && views[activeId];
  if (fsOverride && v)
    v.webContents
      .executeJavaScript("document.exitFullscreen && document.exitFullscreen()")
      .catch(() => {});
  padBackToLauncher();
});
function padBackToLauncher() {
  if (!mainWindow || mainWindow.isDestroyed()) return;
  mainWindow.webContents.send("pad:back"); // el renderer hace backToLauncher
  try {
    mainWindow.focus();
    mainWindow.webContents.focus(); // devolver el foco al launcher (mando vivo)
  } catch (_) {}
}

// Scroll del contenido con el stick derecho del mando. dy>0 (stick abajo)
// desplaza hacia abajo. El signo/factor es facil de ajustar si hiciera falta.
ipcMain.handle("svc:scroll", (_e, dy) => {
  const v = activeId && views[activeId];
  if (!v) return;
  try {
    v.webContents.sendInputEvent({
      type: "mouseWheel",
      x: 20,
      y: 20,
      deltaX: 0,
      deltaY: -(Math.round(dy) || 0),
      canScroll: true,
    });
  } catch (_) {}
});
ipcMain.handle("svc:getActiveValue", async () => {
  const v = activeId && views[activeId];
  if (!v) return "";
  try {
    return (
      (await v.webContents.executeJavaScript(
        "(document.activeElement && document.activeElement.type!=='password' && document.activeElement.value) || ''"
      )) || ""
    );
  } catch (_) {
    return "";
  }
});
ipcMain.handle("svc:blur", () => {
  const v = activeId && views[activeId];
  if (v)
    v.webContents
      .executeJavaScript(
        "document.activeElement && document.activeElement.blur()"
      )
      .catch(() => {});
});
ipcMain.handle("svc:setZoom", (_e, factor) => {
  zoomFactor = Math.min(1.5, Math.max(0.5, Number(factor) || 1));
  Object.values(views).forEach((v) => {
    try {
      v.webContents.setZoomFactor(zoomFactor);
    } catch (_) {}
  });
});

// El preload del servicio manda "host:keyboard" (true/false) cuando el
// foco entra/sale de un campo de texto -> avisar al launcher.
ipcMain.on("host:keyboard", (_e, show) => {
  if(views[activeId]?.webContents!==_e.sender)return;
  if (mainWindow && !mainWindow.isDestroyed()) {
    mainWindow.webContents.send(show ? "kb:show" : "kb:hide");
  }
});

// --- Control de ventana desde Configuracion ---
ipcMain.handle("win:getState", () => {
  if (!mainWindow) return { fullscreen: true, size: [0, 0] };
  return { fullscreen: mainWindow.isFullScreen(), size: mainWindow.getSize() };
});
ipcMain.handle("win:setFullScreen", (_e, flag) => {
  if (!mainWindow) return null;
  mainWindow.setFullScreen(!!flag);
  if (flag) mainWindow.setResizable(true);
  layoutActiveView();
  return { fullscreen: mainWindow.isFullScreen(), size: mainWindow.getSize() };
});
ipcMain.handle("win:setSize", (_e, w, h) => {
  if (!mainWindow) return null;
  if (mainWindow.isFullScreen()) mainWindow.setFullScreen(false);
  mainWindow.setResizable(true);
  const width = Math.max(640, Math.round(w) || 1280);
  const height = Math.max(480, Math.round(h) || 720);
  mainWindow.setSize(width, height);
  mainWindow.center();
  layoutActiveView();
  return { fullscreen: false, size: mainWindow.getSize() };
});

// Algunos servicios validan el user-agent. Fingir un Chrome de escritorio
// evita pantallas de "navegador no soportado".
app.userAgentFallback = app.userAgentFallback.replace(/Electron\/[\d.]+ /, "");

async function boot() {
  if (widevineComponents) {
    try {
      await widevineComponents.whenReady();
      console.log("[widevine] listo");
    } catch (e) {
      console.warn("[widevine] no se pudo inicializar:", e.message);
    }
  }
  createWindow();
}

app.whenReady().then(boot);

app.on("before-quit", () => {
  cleanupKeyboardAndCdp();
  stopMouseHelper();
});

app.on("window-all-closed", () => {
  if (process.platform !== "darwin") app.quit();
});

app.on("activate", () => {
  if (BrowserWindow.getAllWindows().length === 0) createWindow();
});




ipcMain.on("sala:nativeKey",(e,keyCode)=>{if(!["plex","twitch","web"].includes(activeId)||views[activeId]?.webContents!==e.sender||!["Up","Down","Left","Right","Escape","Return","Space"].includes(keyCode))return;for(const type of ["keyDown","keyUp"])e.sender.sendInputEvent({type,keyCode})});
