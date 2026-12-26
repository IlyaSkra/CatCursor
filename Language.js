// Only translate known interface strings. Never traverse edited names or user files.
const Locale=(()=>{
    const strings=/*ENGLISH*/;
    const has=s=>Object.prototype.hasOwnProperty.call(strings,s);
    const system=locale=>/^ru(?:[-_]|$)/i.test(locale||'')?'ru':'en';
    const bindings=[];
    let current='';
    const t=s=>current==='en'&&has(s)?strings[s]:s;
    const walk=document.createTreeWalker(document.body,NodeFilter.SHOW_TEXT);
    while(walk.nextNode()){
        const node=walk.currentNode, source=node.nodeValue, label=source.trim();
        if(!has(label)||node.parentElement.closest('script,style,#petName,#mood,#status'))continue;
        bindings.push(()=>{node.nodeValue=source.replace(label,t(label))});
    }
    for(const el of document.querySelectorAll('[title],[aria-label]')){
        for(const field of ['title','aria-label']){
            const key=el.getAttribute(field);
            if(key&&has(key))bindings.push(()=>el.setAttribute(field,t(key)));
        }
    }
    function apply(mode,os){
        const next=mode==='ru'||mode==='en'?mode:system(os||navigator.language);
        if(next===current)return;
        current=next;
        document.documentElement.lang=next;
        for(const refresh of bindings)refresh();
        for(const button of document.querySelectorAll('[data-label]')){
            button.title=t(button.dataset.label);
            button.setAttribute('aria-label',button.title);
        }
    }
    // Only the original, unedited names are displayed in translation.
    const names={black:['Уголёк','Ember'],orange:['Рыжик','Ginger'],dog:['Бублик','Bagel'],
        pug:['Пончик','Donut'],dachshund:['Ириска','Toffee'],hamster:['Семечко','Pip'],rabbit:['Снежок','Snowball']};
    function name(coat,profile){
        const pair=names[coat];
        return current==='en'&&pair&&profile.name===pair[0]&&!profile.renamed?pair[1]:profile.name;
    }
    return {apply,t,name};
})();
