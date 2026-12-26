using System;
using System.Windows.Input;
using Forms = System.Windows.Forms;
using Pixel = System.Drawing.Point;

sealed partial class Cat
{
    bool canGrab, carrying, placed;
    double gripX, gripY;
    Pixel droppedAt;
    long nextHunt, lastMotion;
    double trail, crouch, wiggle, gazeX, gazeY;
    bool jumping;
    int turns, sweep, extreme;
    long shakeStart, hopEnd, nextHop;
    double hopX, hopY;

    static double Distance(Pixel a, Pixel b)
    {
        double dx=(double)a.X-b.X, dy=(double)a.Y-b.Y;
        return Math.Sqrt(dx*dx+dy*dy);
    }

    // Only visible pixels of the layered window can receive the initial grab.
    void EnableGrab(bool enable)
    {
        if(canGrab==enable || hwnd==IntPtr.Zero) return;
        int style=GetWindowLong(hwnd,-20);
        SetWindowLong(hwnd,-20,enable ? (style & ~0x20) : (style | 0x20));
        canGrab=enable;
        Cursor=enable ? Cursors.Hand : null;
    }

    void Grab(object sender,MouseButtonEventArgs e)
    {
        if(!canGrab || paused || closed || GetAsyncKeyState(0x10)>=0) return;
        var pos=Forms.Cursor.Position;
        if(PointerInsidePanel(pos) || !CaptureMouse()) return;
        double width=Math.Max(1,ActualWidth*System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX);
        gripX=(pos.X-x)/width;
        gripY=(pos.Y-y)/width;
        carrying=true;
        placed=false;
        stroke=settle=trail=crouch=wiggle=0;
        Play("idle",0);
        e.Handled=true;
    }

    void ReleasePet(bool keep)
    {
        if(!carrying) return;
        carrying=false;
        if(IsMouseCaptured) ReleaseMouseCapture();
        EnableGrab(false);
        placed=keep;
        droppedAt=Forms.Cursor.Position;
        lastAction=clock.ElapsedMilliseconds;
        buttons|=1;
    }

    void MovePet(Pixel pos,int w,long now,int down,bool inPanel)
    {
        if(carrying && (down & 1)==0) ReleasePet(true);
        EnableGrab(carrying || (!inPanel && down==0 && GetAsyncKeyState(0x10)<0));
        if(!carrying)
        {
            if(inPanel || down!=0 || Distance(pos,droppedAt)>w*.76) placed=false;
            return;
        }
        var area=Forms.Screen.FromPoint(pos).WorkingArea;
        x=Math.Clamp(pos.X-gripX*w,area.Left,Math.Max(area.Left,area.Right-w));
        y=Math.Clamp(pos.Y-gripY*w,area.Top,Math.Max(area.Top,area.Bottom-w));
        lastAction=now;
    }

    // Count broad reversals, ignoring tiny back-and-forth movement.
    bool Shaken(Pixel pos,int w,long now)
    {
        if(now<nextHop || pos==pointer) return false;
        if(turns==0 || now-shakeStart>680)
        {
            shakeStart=now;
            extreme=pointer.X;
            sweep=0;
            turns=1;
        }
        int delta=pos.X-extreme;
        if(sweep!=0 && Math.Sign(delta)==sweep) extreme=pos.X;
        else if(Math.Abs(delta)>w*.48)
        {
            sweep=Math.Sign(delta);
            extreme=pos.X;
            if(++turns>=5)
            {
                turns=0;
                hopX=x; hopY=y;
                hopEnd=now+370;
                nextHop=now+5000;
                nextHunt=now+1600;
                Play("idle",370);
                return true;
            }
        }
        return false;
    }

    // Require a real chase and a pause. A click, a held button or a change
    // of focus cancels the wind-up. The next chase needs fresh movement.
    void Hunt(Pixel pos,int w,long now,bool blocked)
    {
        crouch=wiggle=0;
        if(blocked || mode!="hunter" || now<until || now<nextHunt ||
            pose is "lieDown" or "sleep" || now-previous>200)
        {
            turns=0;
            if(blocked || mode!="hunter" || pose!="idle") hopEnd=0;
            trail=0;
            return;
        }
        if(Shaken(pos,w,now)) { trail=0; return; }
        if(pos!=pointer)
        {
            if(now-lastMotion>350) trail=0;
            trail+=Math.Min(w,Distance(pos,pointer));
            lastMotion=now;
            return;
        }
        long pause=now-lastMotion;
        double need=Nature switch { "lazy"=>2.2, "clingy"=>1.3, _=>.85 };
        if(trail<w*need || pause<260) return;
        if(pause>1250) { trail=0; return; }
        double phase=(pause-260)/(Nature=="lazy" ? 740.0 : 500.0);
        if(phase<1)
        {
            crouch=Ease(phase*2.1);
            wiggle=crouch*Math.Sin(phase*4*Math.PI);
            return;
        }
        trail=0;
        strikeAt=pos;
        long inputTime=lastAction;
        Play("pawBoth",520);
        lastAction=inputTime;
        jumping=true;
        nextHunt=now+(Nature switch { "lazy"=>22000, "clingy"=>10500, _=>5800 });
    }

    void LookAt(Pixel pos,int w,long now)
    {
        bool watch=!carrying && (pose is "idle" or "sit" or "walk" or "run");
        var nose=Anchor(pose=="sit"?1:0);
        double dx=watch ? Math.Clamp((pos.X-x-w*nose.X)/(.48*w),-1,1) : 0;
        double dy=watch ? Math.Clamp((pos.Y-y-w*nose.Y)/(.42*w),-1,1) : 0;
        double k=1-Math.Exp(-Math.Max(1,now-previous)/85.0);
        gazeX+=(dx-gazeX)*k;
        gazeY+=(dy-gazeY)*k;
    }
}
