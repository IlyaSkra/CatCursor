#!/usr/bin/python3
"""CatCursor — GTK 3 + WebKitGTK 4.1 host. The desktop overlay uses X11 root coordinates."""
import os
import sys
import json
from pathlib import Path
import time
import gi
gi.require_version('Gtk','3.0')
gi.require_version('Gdk','3.0')
gi.require_version('WebKit2','4.1')
from gi.repository import Gtk, Gdk, GLib, WebKit2
import cairo

BASE=Path(__file__).resolve().parent
CONFIG=Path(os.environ.get('XDG_CONFIG_HOME') or Path.home()/'.config')/'catcursor'/'settings.json'
GLib.set_application_name('CatCursor')
GLib.set_prgname('catcursor')
system_language='ru' if GLib.get_language_names()[0].lower().startswith('ru') else 'en'
def tr(ru,en):
    return ru if system_language=='ru' else en

def warn(message):
    box=Gtk.MessageDialog(message_type=Gtk.MessageType.WARNING,buttons=Gtk.ButtonsType.CLOSE,text='CatCursor')
    box.format_secondary_text(str(message))
    box.run()
    box.destroy()

def send(view,func,data):
    script='window.'+func+'('+json.dumps(data,ensure_ascii=True,allow_nan=False)+');void 0'
    if hasattr(view,'evaluate_javascript'):
        view.evaluate_javascript(script,-1,None,None,None,None,None)
    else:
        view.run_javascript(script,None,None,None)

class Host:
    def __init__(self):
        self.display=Gdk.Display.get_default()
        self.root=Gdk.get_default_root_window()
        self.mouse=self.display.get_default_seat().get_pointer()
        self.ready=self.running=False
        self.state=None
        self.busy=0
        self.last=None
        self.panel=Gtk.Window(title='CatCursor')
        self.panel.set_default_size(870,630)
        self.panel.set_size_request(615,385)
        self.panel.set_position(Gtk.WindowPosition.CENTER)
        self.panel.set_icon_name('catcursor')
        self.panel.connect('destroy',lambda *_: Gtk.main_quit())
        self.panel.connect('window-state-event',self.visibility)
        self.pet=Gtk.Window(type=Gtk.WindowType.POPUP)
        self.pet.set_title('CatCursor Pet')
        self.pet.set_decorated(False)
        self.pet.set_keep_above(True)
        self.pet.set_skip_taskbar_hint(True)
        self.pet.set_skip_pager_hint(True)
        self.pet.set_accept_focus(False)
        self.pet.set_focus_on_map(False)
        self.pet.set_app_paintable(True)
        self.pet.set_default_size(128,128)
        self.pet.set_visual(self.pet.get_screen().get_rgba_visual())
        self.pet.connect('draw',self.clear)
        self.room=self.web('room')
        self.canvas=self.web('pet')
        self.canvas.set_background_color(Gdk.RGBA(0,0,0,0))
        self.panel.add(self.room)
        self.pet.add(self.canvas)
        self.panel.show_all()
        self.pet.realize()
        self.inputs(False)
        self.pet.show_all()
        self.room.load_uri((BASE/'room.html').as_uri())
        self.canvas.load_uri((BASE/'pet.html').as_uri())
        self.timer=GLib.timeout_add(32,self.update)

    def inputs(self,accept):
        self.pet.get_window().set_pass_through(not accept)
        active=cairo.Region(cairo.RectangleInt(0,0,208,208)) if accept else cairo.Region()
        self.pet.input_shape_combine_region(active)

    def clear(self,widget,ctx):
        ctx.save()
        ctx.set_operator(cairo.OPERATOR_SOURCE)
        ctx.set_source_rgba(0,0,0,0)
        ctx.paint()
        ctx.restore()
        return False

    def visibility(self,widget,event):
        if self.running:
            send(self.room,'showRoom',not bool(event.new_window_state & Gdk.WindowState.ICONIFIED))
        return False

    def web(self,kind):
        manager=WebKit2.UserContentManager()
        manager.connect('script-message-received::cat',self.receive,kind)
        manager.register_script_message_handler('cat')
        view=WebKit2.WebView.new_with_user_content_manager(manager)
        view.get_settings().set_media_playback_requires_user_gesture(False)
        view.get_settings().set_enable_developer_extras(False)
        view.connect('context-menu',lambda *_:True)
        view.connect('web-process-terminated',lambda *_: self.stop(tr('WebKit остановился. Откройте CatCursor заново.','WebKit stopped. Open CatCursor again.')))
        return view

    def stop(self,why):
        self.ready=False
        self.inputs(False)
        self.pet.hide()
        warn(why)
        Gtk.main_quit()

    def receive(self,manager,result,kind):
        msg=json.loads(result.get_js_value().to_string())
        op=msg.get('type')
        value=msg.get('value')
        if op=='error':
            self.stop(value)
        elif kind=='pet':
            if op=='pet':
                self.ready=True
                if self.state: send(self.canvas,'configure',self.state)
            elif op=='frame':
                self.busy=0
                x,y,w,accept=value
                if not 80<=w<=208: return
                if not self.last or self.last[2]!=w:self.pet.resize(w,w)
                if not self.last or self.last[:2]!=value[:2]:self.pet.move(x,y)
                if not self.last or self.last[3]!=accept:self.inputs(accept)
                self.last=value
        elif op=='room':
            self.running=True
            try:
                obj=json.loads(CONFIG.read_text(encoding='utf-8'))
                if not isinstance(obj,dict):obj={}
            except (OSError,ValueError):
                obj={}
            obj['systemLanguage']=system_language
            send(self.room,'openRoom',obj)
        elif op in ('configure','save') and isinstance(value,dict):
            self.state=value
            if self.ready:send(self.canvas,'configure',value)
            if op=='save':
                try:
                    CONFIG.parent.mkdir(mode=0o700,parents=True,exist_ok=True)
                    temp=CONFIG.with_suffix('.'+str(os.getpid())+'.tmp')
                    temp.write_text(json.dumps(value,ensure_ascii=False),encoding='utf-8')
                    temp.replace(CONFIG)
                except OSError:
                    send(self.room,'reportError','Не удалось сохранить настройки')
        elif op=='action' and self.ready:send(self.canvas,'action',value)
        elif op=='hide':self.panel.iconify()
        elif op=='exit':Gtk.main_quit()

    def update(self):
        if not self.ready or not self.state:return True
        if self.busy:
            if time.monotonic()-self.busy>8:
                self.stop(tr('Окно питомца перестало отвечать.','The pet window stopped responding.'))
                return False
            return True
        _,x,y,mask=self.root.get_device_position(self.mouse)
        area=self.display.get_monitor_at_point(x,y).get_workarea()
        left,top=self.panel.get_position()
        width,height=self.panel.get_size()
        inside=self.panel.is_active() and left<=x<left+width and top<=y<top+height
        m=Gdk.ModifierType
        keys=(1 if mask&m.BUTTON1_MASK else 0)|(2 if mask&m.BUTTON3_MASK else 0)|(4 if mask&m.BUTTON2_MASK else 0)
        self.busy=time.monotonic()
        send(self.canvas,'tick',dict(x=x,y=y,down=keys,shift=bool(mask&m.SHIFT_MASK),panel=inside,
            left=area.x,top=area.y,right=area.x+area.width,bottom=area.y+area.height))
        return True

if __name__=='__main__':
    if not Gdk.Display.get_default():sys.exit(tr('Графический сеанс X11 не найден.','No X11 display found.'))
    if os.environ.get('XDG_SESSION_TYPE')=='wayland' or 'X11' not in type(Gdk.Display.get_default()).__name__:
        warn(tr('Для этой версии нужен сеанс X11.','This version requires an X11 session.'))
        sys.exit(1)
    screen=Gdk.Screen.get_default()
    if not screen.get_rgba_visual() or not screen.is_composited():
        warn(tr('Для прозрачного фона нужен композитный менеджер X11.','The transparent pet window requires X11 compositing.'))
        sys.exit(1)
    app=Host()
    Gtk.main()
