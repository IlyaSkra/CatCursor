(() => {
  'use strict';
  const post=(type,value)=>window.webkit.messageHandlers.cat.postMessage(JSON.stringify({type,value}));
  let lastDraw=-Infinity,lastId=-1,lastPanel=false;
  let state,points,prev,px,py,last=0,idleSince=0,side=-1,pose='idle',start=0,end=0,id=0;
  let path=0,nextHunt=0,hop=0,turns=0,extreme=0,sweep=0,shakeTime=0,jump=false;
  let drag=null,drop=null,stroke=0,petAt=0,strike=null;
  const clamp=(v,min,max)=>Math.max(min,Math.min(max,v));
  const ease=n=>{n=clamp(n,0,1);return n*n*(3-2*n)};
  const dist=(a,b)=>Math.hypot(a.x-b.x,a.y-b.y);
  window.chrome={webview:{postMessage(m){points=m.points}}};
  const play=(name,now,time=0)=>{
    if(pose===name&&!time)return;
    pose=name;start=now;end=now+time;id++;
    jump=false;
  };
  window.configure=s=>{
    if(!state || s.coat!==state.coat || s.profiles[s.coat].hat!==state.profiles[state.coat].hat){
      points=null;prev=null;lastFit='';end=hop=nextHunt=0;drop=drag=null;
      play('idle',performance.now(),10);
    }
    state=s;
    lastDraw=-Infinity;
    canvas.style.opacity=String(s.opacity/100);
    idleSince=performance.now();
  };
  window.action=name=>{
    const ms={roll:1280,meow:1100,purr360:2600}[name];
    if(typeof ms==='number')play(name,idleSince=performance.now(),ms);
  };
  function anchor(i){
    const n=(side>0?10:0)+i*2;
    return points?[points[n],points[n+1]]:[.5+side*(i===1?.17:.24),i<2?.47:.74];
  }
  function tick(p){
    if(!state)return;
    const now=performance.now(),dt=clamp(now-last,1,80);
    const {size:w,coat,mode,gap,volume,sound}=state;
    const {nature,hat,neck}=state.profiles[coat];
    const hunter=mode==='hunter',lazy=nature==='lazy',cling=nature==='clingy';
    const reset=!prev||prev.left!==p.left||prev.top!==p.top||now-last>700||prev.panel&&!p.panel;
    if(reset){prev=p;px=p.x-w*.5;py=p.y-w*.5;idleSince=now;path=0;drag=drop=null}
    const distance=dist(p,prev), pressed=p.down&~prev.down;
    const over=Math.abs(p.x-px-w*.5)<w*.36&&Math.abs(p.y-py-w*.50)<w*.34;
    const maxX=Math.max(p.left,p.right-w),maxY=Math.max(p.top,p.bottom-w);
    last=now;prev=p;
    if(distance||p.down||p.shift||p.panel)idleSince=now;
    if(!drag&&p.shift&&over&&(pressed&1)&&!p.panel){
      drag={x:p.x-px,y:p.y-py};play('idle',now,1);drop=null;hop=0;
    }
    if(drag&&!(p.down&1)){drag=null;drop=p;idleSince=now}
    if(drop&&(dist(p,drop)>w*.76||p.down||p.panel))drop=null;
    if(drag){
      px=clamp(p.x-drag.x,p.left,maxX);py=clamp(p.y-drag.y,p.top,maxY);
    }else if(pressed&&!p.panel){
      const both=p.down>=3;
      strike=p;play(both?'pawBoth':pressed===1?'pawLeft':'pawRight',now,both?520:420);hop=0;
    }else if(distance&&(pose==='sleep'||pose==='lieDown'))play('wake',now,2800);
    if(p.shift&&over&&!p.down&&!p.panel){
      stroke+=Math.min(distance,w*.09);
      if(stroke>w*.45&&now>=petAt){play('purr360',now,2600);petAt=now+2700;stroke=0}
    }else stroke=0;
    const idle=now-idleSince,sleep=state.seconds*1000;
    const still=p.shift||!!drag;
    let crouch=0,wiggle=0;
    if(hunter&&!still&&!drop&&!p.panel&&!p.down&&now>=end&&now>=nextHunt){
      if(distance){
        path+=Math.min(distance,w);
        if(now-shakeTime>680||!turns){shakeTime=now;turns=1;extreme=p.x;sweep=0}
        const delta=p.x-extreme;
        if(Math.sign(delta)===sweep)extreme=p.x;
        else if(Math.abs(delta)>.48*w){
          extreme=p.x;sweep=Math.sign(delta);
          if(++turns>=5){hop=now+370;turns=0;nextHunt=now+3500;play('idle',now,370)}
        }
      }else if(idle>1250)path=0;
      else if(path>=w*(lazy?2.2:cling?1.3:.85)&&idle>=260){
        const f=(idle-260)/(lazy?740:500);
        if(f<1){crouch=ease(f*2.1);wiggle=crouch*Math.sin(f*4*Math.PI)}
        else {play('pawBoth',now,520);jump=true;strike=p;nextHunt=now+(lazy?22000:cling?10500:5800);path=0}
      }
    }else {path=turns=0}
    const paw=now<end&&pose.startsWith('paw')&&strike;
    if(paw&&hunter&&dist(p,strike)>w*.6)end=now;
    const bed=state.sleepAtBar&&idle>=sleep-1450&&now>=end;
    if(!still&&!bed&&(!paw||pressed)){
      const dx=p.x-px-w*.5;
      if(Math.abs(dx)>w*.05)side=Math.sign(dx);
      if(p.x-p.left<gap+w*.78)side=-1;
      else if(p.right-p.x<gap+w*.78)side=1;
    }
    const sitAfter=drop?120:mode==='free'?5500:(hunter?1350:2100)+(lazy?-250:cling?950:0);
    let direction=side,settle=now>=end&&!bed?ease((idle-sitAfter)/300):0;
    const a=anchor(0),b=anchor(1);
    let tx=p.x-side*gap-w*(a[0]+(b[0]-a[0])*settle),ty=p.y-w*(a[1]+(b[1]-a[1])*settle);
    const stroll=mode==='free'&&!drop&&idle>=2500&&idle<5500&&now>=end&&!bed;
    if(stroll){
      const k=(idle-2500)/3000;
      tx-=side*w*1.12*ease(1-Math.abs(2*k-1));
      if(k<.48)direction=-side;
    }
    let reach=0;
    if(crouch)tx-=side*w*.17*crouch;
    if(paw&&hunter&&now<end){
      const phase=(now-start)/(end-start),toe=anchor(pose==='pawLeft'?2:pose==='pawRight'?3:4);
      reach=ease(phase/.4)*(1-ease((phase-.54)/.46))*(1-ease(dist(p,strike)/(w*.45)));
      tx+=(strike.x-toe[0]*w-tx)*reach;ty+=(strike.y-toe[1]*w-ty)*reach;
      if(jump&&phase<.4){tx-=side*w*.17*(1-reach);ty-=w*.16*Math.sin(Math.PI*phase/.4)}
    }
    tx=clamp(tx,p.left,maxX);ty=clamp(ty,p.top,maxY);
    if(!still&&now<hop){
      const f=(hop-now)/370;
      tx=clamp(p.x-sweep*w*.95,p.left,maxX);ty=clamp(p.y-w*(.5+1.45*f*(1-f)),p.top,maxY);
    }
    if(still||drop){tx=px;ty=py}
    if(bed){tx=px;ty=p.bottom-w*.79;if(ty-py>w*.15)direction=0}
    const error=Math.hypot(tx-px,ty-py);
    const lag=(hunter?58:mode==='companion'?105:78)*(1-.55*ease((error-18)/145));
    let mix=1-Math.exp(-dt*state.followSpeed*(lazy?.62:cling?1.4:1)/(lag*100));
    if(bed)mix=clamp(dt/Math.max(1,sleep-idle),0,1);
    if(reset||error<1.25)mix=1;
    if(pose==='wake'&&now<end){
      if(now-start<780)mix=0;
      else if(error>60)end=now;
    }
    mix=Math.max(mix,reach);
    px+=(tx-px)*mix;py+=(ty-py)*mix;
    if(now>=end){
      const next=idle>=sleep+2100?'sleep':idle>=sleep?'lieDown':
        drag||crouch?'idle':!bed&&!stroll&&idle>=sitAfter?'sit':
        error>(pose==='run'?26:49)?'run':error>(pose==='walk'?1.7:3.5)?'walk':'idle';
      play(next,now);
    }
    const nose=anchor(pose==='sit'?1:0);
    const interval=p.panel&&!drag?160:pose==='sleep'?120:
      idle>900&&(pose==='idle'||pose==='sit')&&!crouch?60:0;
    if(lastId!==id||p.panel!==lastPanel||now-lastDraw>=interval){
      lastId=id;lastDraw=now;lastPanel=p.panel;
      window.renderCat({name:pose,ms:now-start,id,coat,hat,neck,direction,stalk:hunter,settle,carrying:!!drag,
      wiggle,crouch,gazeX:clamp((p.x-px-w*nose[0])/(.48*w),-1,1),
      gazeY:clamp((p.y-py-w*nose[1])/(.42*w),-1,1),volume,sound,pawSounds:state.pawSounds,soft:false});
    }
    canvas.style.visibility=p.panel&&!drag?'hidden':'visible';
    post('frame',[Math.round(px),Math.round(py),w,!!drag||!!(p.shift&&over&&!p.panel)]);
  }
  window.tick=p=>{
    try{tick(p)}catch(e){post('error',String(e).slice(0,220))}
  };
  post(window.bootError?'error':'pet',window.bootError||'');
})();
