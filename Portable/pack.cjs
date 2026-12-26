// Node 24. Packaging only: source files are read as data and never imported.
'use strict';
const fs=require('node:fs'),path=require('node:path'),z=require('node:zlib');
const bytes=s=>Buffer.isBuffer(s)?s:Buffer.from(s,'utf8');
const root=path.resolve(__dirname,'..');
const src=f=>fs.readFileSync(path.join(root,fs.existsSync(path.join(root,'CatCursor.csproj'))?'':'CatCursor',f));
const local=f=>fs.readFileSync(path.join(__dirname,f),'utf8').replace(/\r\n/g,'\n');
const write=(file,data)=>fs.writeFileSync(path.join(__dirname,file),data);
const replace=(text,key,value)=>{
  if(!text.includes(key))throw Error('Missing template marker '+key);
  return text.replace(key,()=>value);
};
const fill=(name,map)=>{
  let html=src(name).toString('utf8');
  for(const [marker,file] of Object.entries(map))html=replace(html,'/*'+marker+'*/',src(file).toString('utf8'));
  return html;
};
const shared={ORIGINAL:'Original.js',ANIMALS:'Animals.js',WARDROBE:'Wardrobe.js'};
let canvas=fill('Canvas.html',{...shared,SOUNDS:'Voices.js',AUDIO:'Audio.js'});
canvas=replace(canvas,"script-src 'unsafe-inline'","script-src 'unsafe-inline'; style-src 'unsafe-inline'");
canvas=replace(canvas,'<canvas ','<style>html,body,canvas{display:block;background:transparent;width:100%;height:100%;margin:0;overflow:hidden;user-select:none;pointer-events:none}</style><canvas ');
canvas=replace(canvas,'return data.hidden ? "hidden" : canvas.toDataURL("image/png");','return;');
canvas+='\n<script>'+local('motion.js')+'</script>\n';
let room=fill('Room.html',{...shared,STYLE:'Room.css'});
room=replace(room,'/*LANGUAGE*/',replace(src('Language.js').toString('utf8'),'/*ENGLISH*/',src('English.json').toString('utf8')));
const nav='<nav><button>Питомец</button><button>Гардероб</button><button>Поведение</button><button>Настройки</button></nav>';
const skin='<style>body{font-family:system-ui,sans-serif}nav{display:flex;gap:18px;padding:0 3vw;background:#201f21}nav button{font-size:14px;color:var(--quiet);border:none;background:none;border-radius:0;padding:14px 3px;border-bottom:3px solid transparent}nav button[aria-pressed=true]{border-color:var(--lilac);color:var(--paper)}.pointerBox{display:none}#how{padding-right:5%;line-height:1.6}#how p{font-size:14px;color:var(--quiet)}#window{background-image:url(data:image/png;base64,'+src('Window.png').toString('base64')+')} #scene{max-height:240px}html{overflow-y:auto}.settingsGrid{gap:3%}#home{padding-bottom:8px}</style>';
room=replace(room,'<body>',skin+'<body>'+nav);
room=replace(room,'<div class="pointerBox">','<div id="how"><h2>На рабочем столе</h2><p>Проведи мышью по спинке с зажатым Shift, чтобы погладить питомца. Добавь левую кнопку, чтобы его перенести.</p><p>Левый и правый клик отвечают за лапы. Средняя кнопка — за обе сразу.</p><small>Сверни окно, чтобы оставить питомца на экране. Закрой окно для выхода.</small></div><div class="pointerBox" hidden>');
room=replace(room,'<label class="check"><input type="checkbox" id="hideFull">','<label hidden><input type="checkbox" id="hideFull">');
room=replace(room,'Спать у панели задач','Спать у нижнего края');
room=replace(room,'Скрыть окно','Свернуть');
room=replace(room,'/*PANEL*/',local('panel.js')+'\n'+src('Room.js').toString('utf8')+
  '\nwindow.webkit.messageHandlers.cat.postMessage(JSON.stringify({type:"room"}));');
const macRoot='CatCursor.app/Contents/';
const linuxRoot='usr/share/catcursor/';
const files=[
  ['usr/bin/catcursor','#!/bin/sh\nexec /usr/bin/python3 -I -B /usr/share/catcursor/linux.py\n',0o755],
  ['usr/share/applications/catcursor.desktop',local('catcursor.desktop')],
  ['usr/share/icons/hicolor/scalable/apps/catcursor.svg',local('catcursor.svg')],
  [linuxRoot+'linux.py',local('linux.py')],
  [linuxRoot+'pet.html',canvas],[linuxRoot+'room.html',room],
  ['usr/share/doc/catcursor/README.txt',local('Linux.txt')]
];
const mac=[
  [macRoot+'Info.plist',local('Info.plist')],
  [macRoot+'MacOS/CatCursor',local('start-mac'),0o755],
  [macRoot+'Resources/mac.js',local('mac.js')],
  [macRoot+'Resources/pet.html',canvas],
  [macRoot+'Resources/room.html',room],
  ['README.txt',local('Mac.txt')]
];
const now=Math.floor(Date.now()/1000);
const oct=(v,n)=>v.toString(8).padStart(n-1,'0')+'\0';
function tarGz(list){
  const blocks=[],created=new Set();
  function entry(name,body,mode,folder=false){
    const h=Buffer.alloc(512),data=bytes(body);
    if(Buffer.byteLength(name)>99)throw Error('Tar path too long');
    h.write(name,0);
    h.write(oct(mode,8)+oct(0,8)+oct(0,8)+oct(data.length,12)+oct(now,12)+'        '+(folder?'5':'0'),100);
    h.write('ustar\0'+'00',257);h.write('root',265);h.write('root',297);
    h.write(oct(h.reduce((a,b)=>a+b,0),7)+' ',148);
    blocks.push(h,data,Buffer.alloc((512-data.length%512)%512));
  }
  entry('./','',0o755,true);
  for(const [filename,contents,mode=0o644] of list){
    const parts=filename.split('/');parts.pop();
    let d='./';
    for(const part of parts){
      d+=part+'/';
      if(!created.has(d)){entry(d,'',0o755,true);created.add(d)}
    }
    entry('./'+filename,contents,mode);
  }
  blocks.push(Buffer.alloc(1024));
  return z.gzipSync(Buffer.concat(blocks),{level:9});
}
function deb(){
  const size=files.reduce((n,[k,v])=>n+Math.ceil(bytes(v).length/1024),16);
  const control=['Package: catcursor','Version: 5.4.0~preview1','Architecture: all','Section: utils','Priority: optional',
    'Maintainer: IlyaSkra <IlyaSkra@users.noreply.github.com>','Installed-Size: '+size,
    'Depends: python3 (>= 3.8), python3-gi, python3-gi-cairo, python3-cairo, gir1.2-gtk-3.0, gir1.2-webkit2-4.1 (>= 2.40)',
    'Homepage: https://github.com/IlyaSkra/CatCursor','Description: Animated desktop companion for X11',
    ' A transparent desktop pet with a wardrobe and mouse reactions.',' Requires a composited X11 desktop.',''].join('\n');
  const blocks=[Buffer.from('!<arch>\n')];
  for(const [name,data] of [['debian-binary',bytes('2.0\n')],['control.tar.gz',tarGz([['control',control]])],['data.tar.gz',tarGz(files)]]){
    const header=name.padEnd(16)+String(now).padEnd(12)+'0     0     '+'100644  '+String(data.length).padEnd(10)+'\x60\n';
    blocks.push(bytes(header),data);
    if(data.length%2)blocks.push(bytes('\n'));
  }
  return Buffer.concat(blocks);
}
// Unix ZIP file attributes preserve the executable flag on the app launcher.
function macZip(){
  const records=[],central=[];
  let offset=0;
  for(const [name,contents,mode=0o644] of mac){
    const file=bytes(name),data=bytes(contents),payload=z.deflateRawSync(data,{level:9});
    const h=Buffer.alloc(30),dir=Buffer.alloc(46);
    h.writeUInt32LE(0x04034b50);h.writeUInt16LE(20,4);h.writeUInt16LE(0x800,6);h.writeUInt16LE(8,8);
    const d=new Date();
    h.writeUInt16LE((d.getHours()<<11)|(d.getMinutes()<<5)|(d.getSeconds()>>1),10);
    h.writeUInt16LE(((d.getFullYear()-1980)<<9)|((d.getMonth()+1)<<5)|d.getDate(),12);
    h.writeUInt32LE(z.crc32(data),14);h.writeUInt32LE(payload.length,18);h.writeUInt32LE(data.length,22);h.writeUInt16LE(file.length,26);
    dir.writeUInt32LE(0x02014b50);dir.writeUInt16LE(0x0314,4);h.copy(dir,6,4,30);
    dir.writeUInt32LE((0o100000+mode)*65536,38);dir.writeUInt32LE(offset,42);
    records.push(h,file,payload);central.push(dir,file);
    offset+=h.length+file.length+payload.length;
  }
  const index=Buffer.concat(central),end=Buffer.alloc(22);
  end.writeUInt32LE(0x06054b50);end.writeUInt16LE(mac.length,8);end.writeUInt16LE(mac.length,10);
  end.writeUInt32LE(index.length,12);end.writeUInt32LE(offset,16);
  return Buffer.concat([...records,index,end]);
}
write('CatCursor-5.4-Linux.deb',deb());
write('CatCursor-5.4-macOS.zip',macZip());
