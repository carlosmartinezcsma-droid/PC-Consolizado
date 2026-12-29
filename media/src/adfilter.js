'use strict';
// Only browser sessions launched by Sala. No proxy, machine-wide filters or cookies.
const domains=new Set((
  'doubleclick.net doubleclick.com googleadservices.com googlesyndication.com googletagservices.com adservice.google.com pagead2.google.com adsystem.amazon.com amazon-adsystem.com ads-twitter.com ads.linkedin.com ads.pinterest.com adserver.yahoo.com advertising.com adroll.com adnxs.com adnxs-simple.com adform.net adform.com adtechus.com adsrvr.org adzerk.net adblade.com adbrite.com adcolony.com adfox.ru adgrx.com adkernel.com admanmedia.com admanmedia.net admixer.net admo.tv adnetworkperformance.com adnium.com adotmob.com adpushup.com adsafeprotected.com adsco.re adsmoloco.com adswizz.com adsymptotic.com adthrive.com adtelligent.com adup-tech.com adzerk.com atdmt.com bidswitch.net bidr.io bidvertiser.com bluekai.com bounceexchange.com casalemedia.com contextweb.com criteo.com criteo.net demdex.net dotomi.com doubleverify.com exoclick.com exosrv.com eyeota.net flashtalking.com freewheel.tv fwmrm.net gumgum.com ib.adnxs.com impact-ad.jp innovid.com intellitxt.com integralads.com kargo.com lijit.com liveintent.com mathtag.com media.net mediavine.com mediavoice.com mgid.com moatads.com pubmatic.com openx.net openx.com outbrain.com outbrainimg.com popads.net popcash.net prebid.org premiumads.com.br quantserve.com revcontent.com rfihub.com rubiconproject.com scorecardresearch.com servedbyadbutler.com sharethrough.com simpli.fi smartadserver.com smaato.net sonobi.com spotx.tv spotxchange.com stickyadstv.com taboola.com taboolasyndication.com tapad.com teads.tv tidaltv.com tremorhub.com triplelift.com turn.com undertone.com unrulymedia.com yieldlab.net yieldmo.com yieldoptimizer.com zemanta.com zedo.com'
).split(' ').filter(s=>/^[a-z0-9-]+(\.[a-z0-9-]+)+$/.test(s)));
function blocked(url){
 let h;try{h=new URL(url).hostname.toLowerCase().replace(/\.$/,'')}catch{return false}
 while(h.includes('.')){if(domains.has(h))return true;h=h.slice(h.indexOf('.')+1)}
 return false
}
const rules=[...domains].flatMap(h=>['MAP '+h+' ~NOTFOUND','MAP *.'+h+' ~NOTFOUND']).join(', ');
const applied=new WeakSet();
function attach(session){
 if(applied.has(session))return;
 applied.add(session);
 session.webRequest.onBeforeRequest({urls:['https://*/*','http://*/*']},(d,done)=>done({cancel:blocked(d.url)}));
}
module.exports={blocked,rules,attach};

