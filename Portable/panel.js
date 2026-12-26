(() => {
  'use strict';
  const native=(type,value)=>window.webkit.messageHandlers.cat.postMessage(JSON.stringify({type,value}));
  const pets={black:'Уголёк',orange:'Рыжик',dog:'Бублик',pug:'Пончик',dachshund:'Ириска',hamster:'Семечко',rabbit:'Снежок'};
  const profiles={};
  for(const [k,name] of Object.entries(pets)) profiles[k]={name,hat:'',neck:'',nature:'playful'};
  const state={coat:'black',profiles,size:128,seconds:12,mode:'hunter',gap:12,sleepAtBar:true,hideFull:false,
    sound:true,volume:65,followSpeed:100,weather:'auto',language:'auto',opacity:100,pawSounds:true};
  const choices=(obj,k,v,list)=>{if(list.includes(v))obj[k]=v};
  function profile(key,m) {
    if(!Object.hasOwn(profiles,key)||!m)return;
    const p=profiles[key];
    if(m.renamed===true || (m.name&&m.name!==p.name))p.renamed=true;
    if(typeof m.name==='string' && m.name.trim())p.name=m.name.trim().slice(0,24);
    choices(p,'hat',m.hat,['',...Object.keys(Wardrobe.hats)]);
    choices(p,'neck',m.neck,['',...Object.keys(Wardrobe.collars)]);
    choices(p,'nature',m.nature,['playful','lazy','clingy']);
  }
  function settings(m){
    choices(state,'coat',m.coat,Object.keys(pets));
    choices(state,'mode',m.mode,['hunter','free','companion']);
    choices(state,'weather',m.weather,['auto','clear','rain','snow']);
    choices(state,'language',m.language,['auto','ru','en']);
    for(const k of ['sleepAtBar','sound','pawSounds'])if(typeof m[k]==='boolean')state[k]=m[k];
    for(const [k,min,max] of [['gap',4,48],['size',80,208],['seconds',6,60],['volume',0,100],['followSpeed',40,200],['opacity',20,100]])
      if(Number.isInteger(m[k]))state[k]=Math.min(max,Math.max(min,m[k]));
    if(m.profiles)for(const k of Object.keys(pets))profile(k,m.profiles[k]);
  }
  let listener,tab=0,error='',systemLanguage;
  const tabs=[...document.querySelectorAll('nav button')];
  const emit=data=>listener({data});
  function show(){
    tabs.forEach((b,i)=>b.setAttribute('aria-pressed',i===tab?'true':'false'));
    emit({type:'state',state,tab,pointerStyle:'system',error,systemLanguage});
  }
  tabs.forEach((b,i)=>b.onclick=()=>{tab=i;show()});
  window.chrome={webview:{
    addEventListener:(_,fn)=>{listener=fn},
    postMessage(m){
      switch(m.type){
        case 'action':case 'exit':case 'hide':native(m.type,m.key);return;
        case 'home':tab=0;show();return;
        case 'profile':profile(m.key,m);break;
        case 'choose':case 'settings':settings(m.type==='choose'?{coat:m.key}:m);break;
        default:return;
      }
      show();native('save',state);
    }
  }};
  window.openRoom=initial=>{systemLanguage=initial?.systemLanguage;settings(initial||{});show();native('configure',state)};
  window.showRoom=visible=>emit({type:'visibility',show:!!visible});
  window.reportError=message=>{error=message;show()};
})();
