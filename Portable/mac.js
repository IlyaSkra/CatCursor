// JavaScript for Automation, executed by the macOS system interpreter.
ObjC.import('Cocoa');
ObjC.import('WebKit');
var app, panel, pet, room, canvasView, controller, timer, configPath, configDir;
var ready=false, state=null, lastFrame=null, busy=0, startedAt=0, stopped=false, visible=true;
var systemLanguage=/^ru([-_]|$)/i.test(ObjC.unwrap($.NSLocale.preferredLanguages.objectAtIndex(0)))?'ru':'en';
var quitItem;
function tr(ru,en){return (state&&state.language&&state.language!=='auto'?state.language:systemLanguage)==='ru'?ru:en}

function fatal(error) {
    if(stopped)return;
    stopped=true;
    if(pet)pet.orderOut(null);
    var box=$.NSAlert.alloc.init;
    box.messageText='CatCursor';
    box.informativeText=String(error);
    box.runModal;
    app.terminate(null);
}
function send(view,name,data) {
    var s='window.'+name+'('+JSON.stringify(data)+');void 0';
    view.evaluateJavaScriptCompletionHandler($(s),null);
}
function saved() {
    try {
        var s=$.NSString.stringWithContentsOfFileEncodingError($(configPath),4,null);
        return JSON.parse(ObjC.unwrap(s))||{};
    } catch(e){return {}}
}
function save(value) {
    var fm=$.NSFileManager.defaultManager;
    if(!fm.createDirectoryAtPathWithIntermediateDirectoriesAttributesError($(configDir),true,null,null) ||
       !$(JSON.stringify(value)).writeToFileAtomicallyEncodingError($(configPath),true,4,null))
        send(room,'reportError','Не удалось сохранить настройки');
}
function contains(rect,p) {
    return p.x>=rect.origin.x && p.x<rect.origin.x+rect.size.width &&
        p.y>=rect.origin.y && p.y<rect.origin.y+rect.size.height;
}
function receive(m) {
    var v=m.value;
    switch(m.type){
    case 'room':
        var initial=saved();
        initial.systemLanguage=systemLanguage;
        send(room,'openRoom',initial);
        break;
    case 'pet':ready=true;if(state)send(canvasView,'configure',state);break;
    case 'configure':case 'save':
        state=v;
        quitItem.title=tr('Выйти из CatCursor','Quit CatCursor');
        if(ready)send(canvasView,'configure',state);
        if(m.type==='save')save(v);
        break;
    case 'action':if(ready)send(canvasView,'action',v);break;
    case 'hide':panel.miniaturize(null);break;
    case 'exit':app.terminate(null);break;
    case 'error':fatal(v);break;
    case 'frame':
        busy=0;
        if(!Array.isArray(v)||v.length!==4||!(v[2]>=80&&v[2]<=208))return;
        if(!lastFrame||v[0]!==lastFrame[0]||v[1]!==lastFrame[1]||v[2]!==lastFrame[2])
            pet.setFrameDisplay($.NSMakeRect(v[0],-v[1]-v[2],v[2],v[2]),true);
        if(!lastFrame||v[3]!==lastFrame[3])pet.ignoresMouseEvents=!v[3];
        lastFrame=v;
        break;
    }
}
function pump() {
    if(stopped)return;
    if(!panel.isVisible&&!panel.isMiniaturized){app.terminate(null);return}
    if(!ready||!state){
        if(Date.now()-startedAt>20000)fatal(tr('Не удалось загрузить окно WebKit.','Could not open the WebKit window.'));
        return;
    }
    if(busy){
        if(Date.now()-busy>15000)fatal(tr('WebKit перестал отвечать.','WebKit stopped responding.'));
        return;
    }
    var show=panel.isVisible&&!panel.isMiniaturized;
    if(visible!==show){visible=show;send(room,'showRoom',show)}
    var p=$.NSEvent.mouseLocation,screens=$.NSScreen.screens,screen=screens.objectAtIndex(0);
    for(var i=0;i<screens.count;i++){
        var s=screens.objectAtIndex(i);
        if(contains(s.frame,p)){screen=s;break}
    }
    var r=screen.visibleFrame;
    busy=Date.now();
    send(canvasView,'tick',{x:p.x,y:-p.y,left:r.origin.x,right:r.origin.x+r.size.width,
        top:-r.origin.y-r.size.height,bottom:-r.origin.y,
        down:$.NSEvent.pressedMouseButtons&7,shift:!!($.NSEvent.modifierFlags&131072),
        panel:show&&app.isActive&&contains(panel.frame,p)});
}
ObjC.registerSubclass({
    name:'CatCursorDelegate',
    superclass:'NSObject',
    protocols:['WKScriptMessageHandler'],
    methods:{
        'userContentController:didReceiveScriptMessage:':{
            types:['void',['id','id']],
            implementation:function(sender,msg){
                try{ receive(JSON.parse(ObjC.unwrap(msg.body))) }catch(e){fatal(e)}
            }
        },
        'pump:':{types:['void',['id']],implementation:function(t){try{pump()}catch(e){fatal(e)}}}
    }
});
function web(win,transparent){
    var config=$.WKWebViewConfiguration.alloc.init;
    config.mediaTypesRequiringUserActionForPlayback=0;
    config.userContentController.addScriptMessageHandlerName(controller,$('cat'));
    var view=$.WKWebView.alloc.initWithFrameConfiguration(win.contentView.bounds,config);
    if(transparent)view.setValueForKey($.NSNumber.numberWithBool(false),$('drawsBackground'));
    view.autoresizingMask=18;
    win.contentView=view;
    return view;
}
function start(dir){
    $.NSProcessInfo.processInfo.processName='CatCursor';
    app.setActivationPolicy(0);
    configDir=ObjC.unwrap($.NSHomeDirectory())+'/Library/Application Support/CatCursor';
    configPath=configDir+'/settings.json';
    controller=$.CatCursorDelegate.alloc.init;
    panel=$.NSWindow.alloc.initWithContentRectStyleMaskBackingDefer($.NSMakeRect(0,0,866,630),15,2,false);
    panel.title='CatCursor';
    panel.releasedWhenClosed=false;
    panel.minSize=$.NSMakeSize(630,425);
    panel.center;
    pet=$.NSWindow.alloc.initWithContentRectStyleMaskBackingDefer($.NSMakeRect(0,0,128,128),0,2,false);
    pet.releasedWhenClosed=false;
    pet.opaque=false;
    pet.backgroundColor=$.NSColor.clearColor;
    pet.hasShadow=false;
    pet.level=3;
    pet.ignoresMouseEvents=true;
    pet.collectionBehavior=1|16|64;
    room=web(panel,false);
    canvasView=web(pet,true);
    var bar=$.NSMenu.alloc.initWithTitle($('CatCursor'));
    var root=$.NSMenuItem.alloc.initWithTitleActionKeyEquivalent($('CatCursor'),null,$(''));
    bar.addItem(root);
    var menu=$.NSMenu.alloc.initWithTitle($('CatCursor'));
    root.submenu=menu;
    quitItem=menu.addItemWithTitleActionKeyEquivalent($(tr('Выйти из CatCursor','Quit CatCursor')),'terminate:',$('q'));
    app.mainMenu=bar;
    var url=$.NSURL.fileURLWithPathIsDirectory($(dir),true);
    room.loadFileURLAllowingReadAccessToURL(url.URLByAppendingPathComponent($('room.html')),url);
    canvasView.loadFileURLAllowingReadAccessToURL(url.URLByAppendingPathComponent($('pet.html')),url);
    panel.makeKeyAndOrderFront(null);
    pet.orderFrontRegardless;
    app.activateIgnoringOtherApps(true);
    startedAt=Date.now();
    timer=$.NSTimer.scheduledTimerWithTimeIntervalTargetSelectorUserInfoRepeats(.032,controller,'pump:',null,true);
    app.run;
}
function run(args){
    app=$.NSApplication.sharedApplication;
    try{start(args[0])}catch(e){fatal(e)}
}
