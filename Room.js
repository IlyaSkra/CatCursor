(() => {
    "use strict";
    const $ = id => document.getElementById(id);
    const t=Locale.t;
    $("language").onchange=()=>send("settings",{language:$("language").value});
    const send = (type,fields={}) => window.chrome.webview.postMessage({type,...fields});
    const animals={black:"Чёрный кот",orange:"Рыжий кот",dog:"Собака",pug:"Мопс",
        dachshund:"Такса",hamster:"Хомяк",rabbit:"Кролик"};
    const ranges={size:"",seconds:" с",followSpeed:"%",volume:"%",gap:" пикс.",opacity:"%"};
    const pointerImages=new Map(), pointerNames=new Map();
    let sample="", installed="system", personal="", pointerError="", aim=null, ledgeX=540, ledgeSide=-1;
    function cursorImage(m) {
        if(m.personal && personal) {
            $("patterns").querySelector("[data-personal]")?.remove();
            pointerImages.delete(personal);
            pointerNames.delete(personal);
        }
        const b=document.createElement("button"), picture=new Image();
        b.dataset.pointer=m.key;
        if(m.personal) { personal=m.key; b.dataset.personal="true"; }
        b.dataset.dim=m.width+" × "+m.height;
        picture.alt="";
        b.append(picture,document.createTextNode(m.label));
        $("patterns").append(b);
        b.onclick=()=>{
            sample=m.key;
            pointerError="";
            showPointers();
        };
        pointerNames.set(m.key,m.label);
        if(!sample || m.select) sample=m.key;
        picture.onload=()=>{
            if(!b.isConnected) return;
            // Keep the CSS preview within Chromium's cursor limit and scale the
            // click position along with the image, even for a 256px CUR.
            const canvas=document.createElement("canvas");
            const k=32/Math.max(m.width,m.height);
            canvas.width=Math.max(1,Math.round(m.width*k));
            canvas.height=Math.max(1,Math.round(m.height*k));
            const ctx=canvas.getContext("2d");
            ctx.imageSmoothingQuality="high";
            ctx.drawImage(picture,0,0,canvas.width,canvas.height);
            const x=Math.min(canvas.width-1,Math.round(m.x*k));
            const y=Math.min(canvas.height-1,Math.round(m.y*k));
            pointerImages.set(m.key,"url("+canvas.toDataURL()+") "+x+" "+y+", default");
            showPointers();
        };
        picture.onerror=()=>{ b.disabled=true; b.title=t("Не удалось открыть рисунок"); };
        picture.src="data:image/png;base64,"+m.png;
        showPointers();
    }
    function showPointers() {
        for(const b of document.querySelectorAll("[data-pointer]")){
            const label=t(pointerNames.get(b.dataset.pointer));
            b.lastChild.nodeValue=label;
            b.title=b.disabled?t("Не удалось открыть рисунок"):label+" · "+b.dataset.dim;
            b.setAttribute("aria-pressed",String(sample===b.dataset.pointer));
        }
        $("scene").style.cursor=tab===2 ? pointerImages.get(sample)||"default" : "";
        $("applyArrow").disabled=!pointerImages.has(sample) || installed===sample;
        $("saveCursor").disabled=!pointerImages.has(sample);
        $("restoreArrow").disabled=installed==="system";
        $("applied").classList.toggle("error",!!pointerError);
        $("applied").textContent=pointerError || (installed==="system"
            ? t("На рабочем столе пока обычная стрелка.")
            : t("До выхода из CatCursor — «")+t(pointerNames.get(installed)||"Предыдущий курсор")+t("»."));
    }
    $("openCursor").onclick=()=>send("openCursor");
    $("saveCursor").onclick=()=>send("saveCursor",{key:sample});
    $("applyArrow").onclick=()=>send("pointer",{key:sample});
    $("restoreArrow").onclick=()=>send("pointer",{key:"system"});
    for(const el of document.querySelectorAll("input[name=mode]"))
        el.onchange=()=>{ if(el.checked) send("settings",{mode:el.value}); };
    let state, tab=-1, art="", visible=true, editing="", action="", start=0, forecast="clear";
    let activeSlider="", lastTime=-1, lastPet="", lastMood="";
    const current = () => state.profiles[state.coat];
    const habits={
        lazy:"Плетётся следом и редко прыгает за мышью.",
        playful:"Быстро догоняет мышь и часто охотится.",
        clingy:"Сразу бежит за мышью и подольше стоит рядом."
    };
    $("nature").onchange=()=>{ if(state) updateProfile({nature:$("nature").value}); };
    const actor=$("actor").getContext("2d"), sky=$("sky").getContext("2d");
    const drop=Array.from({length:100},(_,i)=>({x:(i*373.4)%1080,y:i*79%270,
        size:1+(i%7)*.37,speed: .7+(i%9)*.085}));

    function button(group,key,label,onClick) {
        const b=document.createElement("button"), canvas=document.createElement("canvas");
        b.className="pick"; b.dataset.key=key; b.dataset.label=label; b.title=label;
        b.setAttribute("aria-label",label);
        canvas.width=canvas.height=192;
        b.append(canvas);
        b.onclick=onClick;
        $(group).append(b);
        return canvas.getContext("2d");
    }
    function makeChoices(){
        for(const [key,label] of Object.entries(animals)){
            const ctx=button("pets",key,label,()=>send("choose",{key}));
            Wardrobe.paint(ctx,{coat:key,name:"idle",ms:0,direction:-.66},
                {x:96,y:153,scale:1.19,shadow:false,outline:true,fx:false});
        }
        for(const [field,items] of [["hat",Wardrobe.hats],["neck",Wardrobe.collars]]){
            for (const [key,label] of Object.entries(items)){
                const ctx=button(field,key,label,()=>{
                    updateProfile({[field]:current()[field]===key?"":key});
                });
                ctx.translate(94,field==="hat"?128:77);
                ctx.scale(3.65,3.65);
                Wardrobe.draw(ctx,key);
            }
        }
    }
    function updateProfile(change){
        Object.assign(current(),change);
        send("profile",{key:state.coat,...change});
        renderUi();
    }
    $("clear").onclick=()=>updateProfile({hat:"",neck:""});
    $("winter").onclick=()=>updateProfile({hat:"santa",neck:"scarf"});
    $("spooky").onclick=()=>updateProfile({hat:"witch",neck:"bat"});
    $("done").onclick=()=>send("home");
    $("hide").onclick=()=>send("hide");
    $("quit").onclick=()=>send("exit");
    $("rename").onclick=()=>{
        editing=state.coat;
        $("edit").value=Locale.name(state.coat,current());
        $("rename").hidden=true;
        $("edit").hidden=false;
        $("edit").focus();
        $("edit").select();
    };
    function finish(cancel=false){
        if(!editing) return;
        const name=$("edit").value.trim(),key=editing;
        editing="";
        $("edit").hidden=true; $("rename").hidden=false;
        if(!cancel && name && name!==Locale.name(key,state.profiles[key])){
            state.profiles[key].name=name;
            state.profiles[key].renamed=true;
            send("profile",{key,name});
            $("petName").textContent=current().name;
        }
    }
    $("edit").onblur=()=>finish();
    $("edit").onkeydown=e=>{
        if(e.key==="Enter" || e.key==="Escape"){e.preventDefault(); finish(e.key==="Escape");}
    };
    for (const [id,unit] of Object.entries(ranges)){
        const el=$(id);
        el.onpointerdown=()=>activeSlider=id;
        el.onlostpointercapture=()=>activeSlider="";
        el.oninput=()=>{
            const change={[id]:Number(el.value)};
            if(id==="volume" && change.volume>0) change.sound=true;
            $(id+"Val").textContent=el.value+t(unit);
            send("settings",change);
        };
        el.onchange=()=>activeSlider="";
    }
    for (const key of ["hideFull","sound","sleepAtBar","pawSounds"])
        $(key).onchange=()=>send("settings",{[key]:$(key).checked});
    $("weather").onchange=()=>send("settings",{weather:$("weather").value});
    $("mute").onclick=()=>{
        if(!state) return;
        send("settings",state.volume===0?{sound:true,volume:65}:{sound:!state.sound});
    };
    function play(key){
        if(!state) return;
        action=key; start=performance.now();
        send("action",{key});
    }
    for(const b of document.querySelectorAll("[data-play]")) b.onclick=()=>play(b.dataset.play);
    $("scene").onpointermove=e=>{
        if(tab!==2) return;
        const bounds=$("actor").getBoundingClientRect();
        const scale=Math.min(bounds.width/1080,bounds.height/360);
        aim=540+(e.clientX-bounds.left-bounds.width/2)/scale;
    };
    $("scene").onpointerleave=()=>{ aim=null; };
    $("scene").onclick=()=>{
        if(tab!==2) return play("purr360");
        action="pawLeft"; start=performance.now();
    };
    function renderUi(){
        if(state.coat!==lastPet) { action=""; lastPet=state.coat; }
        const name=Locale.name(state.coat,current());
        $("language").value=state.language||"auto";
        $("petName").textContent=name;
        $("rename").title=t("Изменить имя")+" · "+name;
        for(const id of ["pets","hat","neck"]){
            const selected=id==="pets"?state.coat:current()[id];
            for(const b of $(id).children) b.setAttribute("aria-pressed",String(b.dataset.key===selected));
        }
        $("nature").value=current().nature;
        $("habit").textContent=t(habits[current().nature]);
        for(const id of ["hideFull","sound","sleepAtBar","pawSounds"]) $(id).checked=state[id];
        for(const el of document.querySelectorAll("input[name=mode]")) el.checked=state.mode===el.value;
        showPointers();
        for(const [id,suffix] of Object.entries(ranges)){
            if(activeSlider===id) continue;
            $(id).value=state[id]; $(id+"Val").textContent=state[id]+t(suffix);
        }
        const muted=!state.sound || !state.volume;
        $("speakerIcon").setAttribute("href",muted?"#muted":"#speaker");
        $("mute").title=t(muted?"Включить звук":"Выключить звук");
        $("weather").value=state.weather;
        const month=new Date().getMonth();
        forecast=state.weather==="auto"?(month===11 || month<2?"snow":month>=5 && month<=7?"clear":"rain"):state.weather;
        if(current().hat==="santa" && state.weather==="auto") forecast="snow";
        if(["witch","pumpkin"].includes(current().hat) && state.weather==="auto") forecast="rain";
        const hour=new Date().getHours();
        $("window").style.filter=hour<6 || hour>=22?"brightness(.73) saturate(.86)":
            hour>=8 && hour<17?"brightness(1.17) saturate(.88)":"none";
    }
    function drawWeather(time){
        sky.clearRect(0,0,1080,360);
        if(forecast==="clear") return;
        const snow=forecast==="snow";
        sky.fillStyle="rgba(250,248,238,.83)";
        sky.strokeStyle="rgba(212,228,250,.43)"; sky.lineWidth=1.7;
        for(const p of drop){
            const y=(p.y+time*p.speed*(snow ? .036 : .35))%280-17;
            const x=p.x+(snow?9*Math.sin(time*.001+p.y):-y*.26+42);
            if(x<205 && y>176 || Math.abs(x-246)<19 || Math.abs(x-860)<19 || y>252) continue;
            sky.beginPath();
            if(snow){ sky.arc(x,y,p.size,0,Math.PI*2); sky.fill(); }
            else {sky.moveTo(x,y);sky.lineTo(x-4,y+14);sky.stroke();}
        }
    }
    function toy(x,y,angle){
        actor.save(); actor.translate(x,y);
        actor.strokeStyle="#753d52"; actor.lineWidth=3;
        actor.beginPath();actor.moveTo(0,12);actor.bezierCurveTo(40,43,48,5,84,20);actor.stroke();
        actor.rotate(angle);
        actor.beginPath(); actor.arc(0,0,24,0,Math.PI*2);
        actor.fillStyle="#e8899c";actor.fill();actor.stroke();
        actor.strokeStyle="#a65070";
        for(const h of [-16,-8,0,8,16]){
            const w=Math.sqrt(24*24-h*h);
            actor.beginPath();actor.moveTo(-w,h);actor.quadraticCurveTo(0,h+10,w,h);actor.stroke();
        }
        actor.restore();
    }
    function scene(now){
        drawWeather(now);
        actor.clearRect(0,0,1080,360);
        const elapsed=now-start;
        if(action && elapsed>CatClips.clips[action].duration*1000*(action==="roll"?2:1)) action="";
        const phase=action==="roll"?Math.min(1,elapsed/1280):0;
        let x=540+Math.sin(phase*Math.PI)*97, direction=-.75, motion="idle";
        if(tab===2) {
            if(aim!=null && Math.abs(aim-ledgeX)>12) ledgeSide=Math.sign(aim-ledgeX);
            const target=aim==null ? 540 : Math.min(923,Math.max(157,aim-ledgeSide*(108+state.gap*2)));
            const delta=target-ledgeX;
            if(Math.abs(delta)>3) {
                motion=Math.abs(delta)>167 ? "run" : "walk";
                const step=state.mode==="companion" ? .12 : .21;
                ledgeX+=delta*step*({lazy:.62,playful:1,clingy:1.4}[current().nature]||1);
            }
            x=ledgeX;
            direction=aim==null ? (motion==="idle" ? -.75 : Math.sign(delta)) : ledgeSide;
        }
        actor.save();
        actor.fillStyle="rgba(49,28,35,.22)";
        actor.beginPath();actor.ellipse(x,303,149,15,0,0,2*Math.PI); actor.fill();
        actor.restore();
        Wardrobe.paint(actor,{coat:state.coat,name:action||motion,ms:action?elapsed:now,
            direction,stalk:state.mode==="hunter",hat:current().hat,neck:current().neck},
            {x,y:301,scale:current().hat?2.70:2.96,outline:false,shadow:false,view:[0,0,1080,360]});
        if(action==="roll") toy(350+phase*352,284-26*Math.abs(Math.sin(phase*2*Math.PI)),phase*11);
        const mood=action==="roll"?"Гоняет клубок":action==="purr360"?"Радуется":
            action==="meow"?"Подаёт голос":forecast==="snow"?"Считает снежинки":
            forecast==="rain"?"Следит за дождём":"Греется у окна";
        if(lastMood!==t(mood)){$("mood").textContent=t(mood);lastMood=t(mood);}
    }
    let scheduled=false;
    function loop(now){
        scheduled=false;
        if(!visible || !state) return;
        if(now-lastTime>=40) { lastTime=now; scene(now); }
        schedule();
    }
    function schedule(){
        if(visible && state && !scheduled){ scheduled=true; requestAnimationFrame(loop); }
    }
    window.chrome.webview.addEventListener("message",({data:m})=>{
        if(m.type==="cursorArt"){
            cursorImage(m);
        } else if(m.type==="art"){
            art+=m.part;
            if(m.last){ $("window").style.backgroundImage="url(data:image/png;base64,"+art+")";art=""; }
        } else if(m.type==="visibility"){
            visible=m.show;
            schedule();
        } else if(m.type==="state"){
            if(editing && (m.tab!==tab || m.state.coat!==editing)) finish();
            state=m.state;
            Locale.apply(state.language,m.systemLanguage);
            installed=m.pointerStyle;
            pointerError=m.pointerMessage;
            if(tab!==m.tab){
                if(tab===2 || m.tab===2) { action=""; aim=null; ledgeX=540; }
                tab=m.tab;
                document.body.dataset.tab=tab;
                ["home","closet","cursorTab","settings"].forEach((id,index)=>$(id).hidden=index!==tab);
                window.scrollTo(0,0);
            }
            $("status").textContent=t(m.error || "На рабочем столе");
            $("dot").style.background=m.error?"#ed947d":"#9fce88";
            renderUi();
            schedule();
        }
    });
    makeChoices();
})();
