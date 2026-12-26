using System;
using System.Collections.Generic;
using System.Windows.Media;
using Forms = System.Windows.Forms;
using Pixel = System.Drawing.Point;

sealed partial class Cat
{
    // Normalised (x,y) pairs for idle, sitting and each paw strike, for both facings.
    readonly Dictionary<string,double[]> landmarks = new();
    Pixel strikeAt;
    int facing = -1;
    bool wasInPanel;
    double settle;
    long waitForPass;
    static double Ease(double n)
    {
        n = Math.Clamp(n,0,1);
        return n*n*(3-2*n);
    }

    (double X,double Y) Anchor(int index)
    {
        int i=(facing==1 ? 10 : 0)+2*index;
        if (landmarks.TryGetValue(coat+"/"+profiles[coat].hat,out var a))
            return (a[i],a[i+1]);
        // Only while waiting for the first Canvas measurement of this outfit.
        return index switch {
            0 => (.5+facing*.24,.49),
            1 => (.5+facing*.17,.46),
            _ => (.5+facing*.27,.76)
        };
    }

    void FollowPointer(Pixel pos,int w,long now,bool hold,bool inPanel,bool press)
    {
        var screen=Forms.Screen.FromPoint(pos);
        var area=screen.WorkingArea;
        var dpi=VisualTreeHelper.GetDpi(this).DpiScaleX;
        double maxX=Math.Max(area.Left,area.Right-w), maxY=Math.Max(area.Top,area.Bottom-w);
        double dt=Math.Max(1,now-previous);
        bool reset=previous==0 || wasInPanel && !inPanel;
        wasInPanel=inPanel;
        bool hunter=mode=="hunter", companion=mode=="companion";
        double clearance=gap*dpi;
        long idle=now-lastAction;
        bool paw=now<until && (pose is "pawLeft" or "pawRight" or "pawBoth");
        double drift=paw ? Distance(pos,strikeAt) : 0;
        if(hunter && paw && drift>w*.6) { until=now; paw=false; }
        bool acting=now<until;
        if(!acting) jumping=false;
        bool bedtime=sleepAtBar && !hold && !acting && idle>=SleepAfter-1450;
        // Finish the lying part of the wake clip before leaving the bed.
        if(acting && pose=="wake" && now-started<780 && !inPanel && !reset) return;
        // The pet stays on its side until the pointer passes its centre. Leave
        // extra room after changing sides at an edge to prevent oscillation.
        if (!hold && !bedtime && (!paw || press))
        {
            double relative=pos.X-(x+w*.5);
            if (!reset && Math.Abs(relative)>Math.Max(3*dpi,w*.045))
                facing=Math.Sign(relative);
            double need=clearance+w*.78;
            if (pos.X-area.Left<need && area.Right-pos.X>need+w*.10) facing=-1;
            else if (area.Right-pos.X<need && pos.X-area.Left>need+w*.10) facing=1;
        }
        direction=facing;
        if(now<hopEnd)
        {
            double t=1-(hopEnd-now)/370.0;
            x=Math.Clamp(hopX-sweep*w*.49*Ease(t),area.Left,maxX);
            y=Math.Clamp(hopY-w*.40*4*t*(1-t),area.Top,maxY);
            direction=sweep;
            settle=0;
            return;
        }

        bool stroll=mode=="free" && !placed && !bedtime && !acting && idle>=2500 && idle<5500;
        int sitTime=mode=="free" ? 5500 : hunter ? 1350 : 2100;
        if(placed) sitTime=120;
        else if(mode!="free") sitTime+=Nature switch { "lazy"=>-250, "clingy"=>950, _=>0 };
        bool sitting=!bedtime && !acting && !stroll && idle>=sitTime && idle<SleepAfter;
        settle=!bedtime && !acting && idle>=sitTime ? Ease((idle-sitTime)/300.0)*
            (1-Ease((idle-SleepAfter)/750.0)) : 0;
        var standing=Anchor(0);
        var seated=Anchor(1);
        double noseX=standing.X+(seated.X-standing.X)*settle;
        double noseY=standing.Y+(seated.Y-standing.Y)*settle;
        double tx=pos.X-facing*clearance-w*noseX;
        double ty=pos.Y-w*noseY;
        // Do not run backwards ahead of a slowly approaching mouse.
        if(reset || press || hold || (pos.X-pointer.X)*facing>0) waitForPass=0;
        else if((pos.X-pointer.X)*facing<0) waitForPass=now+140;
        if (!acting && now<waitForPass && (tx-x)*facing<0) tx=x;
        if(stroll)
        {
            // A short walk and a return before even the shortest sleep timer.
            double phase=(idle-2500)/3000.0;
            double room=facing<0 ? maxX-tx : tx-area.Left;
            double radius=Math.Clamp(room,0,w*1.12);
            tx-=facing*radius*Ease(1-Math.Abs(phase*2-1));
            if (phase<.48 && radius>5) direction=-facing;
        }
        double reach=0;
        if(crouch>0) tx-=facing*w*.17*crouch;
        if (paw && hunter && !hold)
        {
            double phase=(now-started)/(pose=="pawBoth" ? 520.0 : 420.0);
            // The source clip lands at t=.40. Aim at the original click, even
            // if the mouse moves a little, and let go when dragging away.
            reach=Ease(phase/.4)*(1-Ease((phase-.54)/.46))*(1-Ease(drift/(w*.45)));
            var toe=Anchor(pose=="pawLeft" ? 2 : pose=="pawRight" ? 3 : 4);
            tx+=(strikeAt.X-toe.X*w-tx)*reach;
            ty+=(strikeAt.Y-toe.Y*w-ty)*reach;
            if(jumping && phase<.4)
            {
                tx-=facing*w*.17*(1-reach);
                ty-=w*.16*Math.Sin(Math.PI*phase/.4);
            }
        }
        if(placed || hold) { tx=x; ty=y; }
        double minX=area.Left, minY=area.Top;
        if(bedtime)
        {
            // The feet sit at y=201 on the 256px canvas. Let the transparent
            // margin overlap the taskbar. With auto-hide use the lower edge.
            var bounds=screen.Bounds;
            tx=x;
            ty=y;
            if(area.Bottom<bounds.Bottom || area==bounds)
                ty=maxY=Math.Max(minY,area.Bottom-w*.79);
            else if(area.Left>bounds.Left) tx=minX=area.Left-w*.12;
            else if(area.Right<bounds.Right) tx=maxX=area.Right-w*.88;
            else ty=minY=area.Top-w*.32;
        }
        if(!hold)
        {
            tx=Math.Clamp(tx,minX,maxX);
            ty=Math.Clamp(ty,minY,maxY);
        }
        double dx=tx-x, dy=ty-y;
        double error=Math.Sqrt(dx*dx+dy*dy);
        double distance=error/dpi;
        double boost=Ease((distance-18)/145);
        double lag=companion ? 105-48*boost : hunter ? 58-39*boost : 78-44*boost;
        double pace=Nature switch { "lazy"=>.62, "clingy"=>1.4, _=>1.0 };
        double blend=1-Math.Exp(-dt*followSpeed*pace/(lag*100));
        if(bedtime)
        {
            double remaining=Math.Max(1,SleepAfter-idle);
            blend=Math.Min(1,dt/remaining);
            if(Math.Abs(dy)>w*.15) direction=dy>0 ? 0 : 2;
            else if(Math.Abs(dx)>w*.15) direction=Math.Sign(dx);
        }
        if(crouch>0 || jumping) blend=Math.Max(blend,1-Math.Exp(-dt/20));
        if(reset || distance<1.25) blend=1;
        else blend=Math.Max(blend,reach);
        x+=dx*blend;
        y+=dy*blend;
        if(acting && !(pose=="wake" && distance>60)) return;
        if(acting) until=now;

        bool running=distance>(pose=="run" ? 26 : 49);
        bool walking=distance>(pose=="walk" ? 1.7 : 3.5);
        if(bedtime && !walking) settle=Ease((idle-SleepAfter+300)/300.0);
        string next=idle>=SleepAfter+2100 ? "sleep" : idle>=SleepAfter ? "lieDown" :
            carrying || crouch>0 ? "idle" : bedtime && !walking ? "sit" :
            sitting ? "sit" : running ? "run" : walking ? "walk" : "idle";
        if(pose!=next) { pose=next; started=now; serial++; }
    }
}
