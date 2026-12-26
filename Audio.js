// Original Playground audio functions, without DOM controls and storage.
const mV=(()=>{const i={},h={},g={};let E=true,S=null,G=null,m=-1e9;
function W(){if(!(!E||false)){if(!S){const O=window.AudioContext||window.webkitAudioContext;if(!O)return;S=new O,G=S.createGain(),G.connect(S.destination);for(const oA in JV)if(typeof JV[oA]=="string"){const tA=atob(JV[oA]),qA=new Uint8Array(tA.length);for(let AA=0;AA<tA.length;AA++)qA[AA]=tA.charCodeAt(AA);S.decodeAudioData(qA.buffer,AA=>{i[oA]=AA},()=>{})}}if(S.state!=="running"){const O=S.resume();O&&O.catch(()=>{})}}}const T=O=>E&&S&&S.state==="running"&&!false&&i[O],MA=()=>CatRig.coat==="orange"?.88:CatRig.coat==="black"?1.06:1,X=()=>JV.voices[CatRig.animal]||JV.voices.cat;function b(O,oA,tA){const qA=S.createBufferSource(),AA=S.createGain();return qA.buffer=i[O],qA.playbackRate.value=oA,AA.gain.value=tA,qA.connect(AA),AA.connect(G),{s:qA,g:AA}}function _(O,oA){if(oA=oA||{},!T(O))return null;const tA=S.currentTime,qA=oA.group||O;if(tA-(g[qA]==null?-9:g[qA])<(oA.gap||.04))return null;g[qA]=tA;const AA=b(O,(oA.rate||1)*(1+(Math.random()-.5)*(oA.vary==null?.1:oA.vary)),oA.gain||1);return AA.s.start(),AA}function t(O,oA,tA){tA=tA||{};const qA=h[O];if(oA&&!qA){if(!T(O))return;const AA=b(O,tA.rate||1,0),[sA,RA]=JV.loops[O],cA=S.currentTime;AA.s.loop=!0,AA.s.loopStart=sA,AA.s.loopEnd=sA+RA,AA.g.gain.setValueAtTime(1e-4,cA),AA.g.gain.linearRampToValueAtTime(tA.gain||1,cA+(tA.fade||.2)),AA.s.start(cA,sA),h[O]=AA}else if(!oA&&qA){const AA=S.currentTime;qA.g.gain.cancelScheduledValues(AA),qA.g.gain.setTargetAtTime(0,AA,(tA.out||.2)/3),qA.s.stop(AA+(tA.out||.2)*2),delete h[O]}}function Q(){for(const O in h)t(O,!1,{out:.05});if(M){try{M.s.stop()}catch{}M=null}}let M=null,p=0;function J(O){const oA=X().wait;oA?setTimeout(()=>u(O),oA*1e3):u(O)}function u(O){const oA=X(),tA=oA.loud,qA=O>.5?tA[p=(p+1+Math.floor(Math.random()*2))%tA.length]:oA.soft[Math.floor(Math.random()*oA.soft.length)];if(!_(qA,{rate:MA(),gap:O>.5?.7:.35,group:"meow"})||!oA.again)return;const AA=tA[(p+1)%tA.length],sA=CatRig.animal;O>.5&&setTimeout(()=>{CatRig.animal===sA&&_(AA,{gain:.8})},oA.again*1e3)}function D(O){_(O==="both"?"pats":"pat",{vary:.16})}function U(O,oA){O==="stretch"?_("rub"):oA==="stretch"&&O!=="spinFall"&&_("drop"),O==="spinFall"?M=_("fall",{vary:0}):oA==="spinFall"&&(M=null),O==="sleep"&&(m=performance.now())}function k(O){if(!S)return;const oA=X();t(oA.happy,O==="purr360",{rate:MA(),fade:.35,out:.6}),t("roll",O==="roll",{fade:.08,out:.12}),t(oA.sleep,O==="sleep"&&performance.now()-m<14e3,{rate:MA(),fade:1.2,out:1.6})}function N(){for(const O in JV.voices)for(const oA of["happy","sleep"]){const tA=JV.voices[O][oA];tA!==X()[oA]&&t(tA,!1,{out:.15})}}
return {meow:J, paw:D, change:U, frame:k, start:W, swap:N,
    volume(value) {
        if(G) G.gain.value=E ? Math.max(0,Math.min(100,value))/100 : 0;
    },
    enable(on) {
        E=on;
        if (on) W(); else Q();
        if (G) G.gain.value=on ? 1 : 0;
    }
};
})();
let lastId=-1, lastName="", hit=false, enabled=true;
function react({id,name,sound,soft,pawSounds=true},clip,t) {
    if(enabled!==sound) { enabled=sound; mV.enable(sound); }
    if(id!==lastId) {
        lastId=id;
        hit=false;
        mV.change(name,lastName);
        if(name==="meow") mV.meow(soft ? 0 : 1);
        lastName=name;
    }
    if(!hit && clip.hit!=null && t>=clip.hit) {
        hit=true;
        if(pawSounds) mV.paw(name==="pawBoth" ? "both" : "single");
    }
    mV.frame(name);
}
