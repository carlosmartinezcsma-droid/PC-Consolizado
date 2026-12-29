chrome.runtime.onMessage.addListener((msg,sender)=>{
 if(sender.tab?.id==null||!sender.url||!/^https:\/\/(?:[\w-]+\.)*crunchyroll\.com\//i.test(sender.url))return;
 const dispatch=(message,frameId)=>chrome.tabs.sendMessage(sender.tab.id,message,frameId==null?{}:{frameId}).catch(()=>{});
 if(msg==='go-back')dispatch('sala-back',0);
 if(msg==='vista')dispatch('toggle',0);
 if(msg==='read'&&sender.frameId===0)dispatch('sample');
 if(msg?.sample)dispatch({data:msg.sample},0);
});
