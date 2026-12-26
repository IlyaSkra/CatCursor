// Shared Canvas drawings. A hat's origin is its brim, a collar's is the neck.
const Wardrobe = (() => {
    const hats = {santa:"Новогодняя шапка", knit:"Вязаная шапка", crown:"Корона",
        witch:"Шляпа волшебника", frog:"Лягушка", pumpkin:"Тыква"};
    const collars = {bow:"Бабочка", bell:"Ошейник с бубенчиком", scarf:"Шарф",
        bandana:"Косынка", sailor:"Матроска", bat:"Крылья летучей мыши"};
    const ink="#442f39", cream="#fff0d6", gold="#ffc44e";
    function draw(c, key, flutter=0) {
        c.save();
        c.lineCap="round"; c.lineJoin="round";
        function path(d,fill,stroke=ink,width=1.15) {
            const p = new Path2D(d);
            if (fill) { c.fillStyle=fill; c.fill(p); }
            if (stroke) { c.lineWidth=width; c.strokeStyle=stroke; c.stroke(p); }
        }
        function oval(x,y,w,h,color,edge=ink) {
            c.beginPath(); c.ellipse(x,y,w,h,0,0,2*Math.PI);
            c.fillStyle=color; c.fill();
            if (edge) { c.lineWidth=1; c.strokeStyle=edge; c.stroke(); }
        }
        function line(d,color=ink,w=.95) { path(d,null,color,w); }
        function band(color) {
            path("M-16 -5 Q-4 -1 15 -5 Q18 -1 15 3 Q2 8 -16 3 Q-18 -1 -16 -5Z",color);
        }
        switch(key) {
            case "santa":
                path("M-16 -3 Q-6 -28 6 -21 Q16 -19 21 -10 L17 -8 L7 -13 L15 -2 Z","#bc4146");
                line("M7 -13 L3 -9 M-10 -10 Q-7 -15 -3 -16","#852e3e");
                oval(20,-8,5,4.8,cream);
                path("M-18 1 Q-20 -6 -12 -6 Q-9 -8 -4 -6 Q2 -8 6 -6 Q18 -8 18 -1 Q19 4 14 3 Q7 5 3 3 Q-3 5 -8 3 Q-16 5 -18 1Z",cream);
                line("M-13 1 L-12 -2 M-7 1 L-6 -3 M2 1 L3 -2 M11 1 L12 -2","#d9bda2");
                break;
            case "knit":
                oval(0,-19,5,5,"#ead7f1");
                path("M-16 -2 Q-16 -16 -3 -17 Q13 -19 16 -3 Z","#a28bbc");
                for(let i=-2;i<=2;i++) {
                    c.save(); c.translate(i*5,0);
                    line("M0 -6 Q-2 -10 0 -14","#77608e"); c.restore();
                }
                band("#c5a4d2");
                for(let i=-13;i<=14;i+=4) { c.save(); c.translate(i,0); line("M0 2 L1 -2","#896a99"); c.restore(); }
                break;
            case "crown":
                path("M-15 2 L-19 -14 L-7 -7 L0 -18 L7 -7 L18 -14 L15 2 Q1 5 -15 2Z",gold);
                line("M-14 -1 Q0 2 14 -1","#cf812b",1.6);
                for (const [x,y] of [[-19,-14],[0,-18],[18,-14]]) oval(x,y,1.8,1.8,cream);
                oval(0,-6,2.5,3,"#df5d54"); break;
            case "witch":
                oval(0,0,22,5,"#605586");
                path("M-15 0 Q-7 -29 6 -23 L16 -17 L7 -18 L14 0 Q0 4 -15 0Z","#49406f");
                path("M-13 -5 Q0 -2 12 -5 L14 -1 Q0 3 -14 -1Z","#b8653b");
                path("M-2 -15 Q-6 -9 4 -10 Q-5 -4 -5 -12Z",gold,null);
                oval(4,-14,1,1,cream,null); break;
            case "frog":
                path("M-17 2 Q-18 -17 0 -16 Q18 -17 17 2 Q1 -3 -17 2Z","#96ad68");
                for (const x of [-10,10]) {
                    oval(x,-14,6,6,"#b5c584"); oval(x,-14,4,4,cream,null);
                    oval(x,-14,1.8,2,ink,null);
                }
                line("M-4 -7 Q0 -4 4 -7"); break;
            case "pumpkin":
                path("M-2 -14 Q-5 -22 4 -22 L2 -14Z","#809354");
                for(const x of [-9,9,0]) oval(x,-7,8,10,"#ef8d34");
                path("M-10 -7 L-6 -12 L-4 -7Z M4 -7 L7 -12 L10 -7Z",ink,null);
                line("M-7 -4 L-2 -1 L1 -4 L4 -1 L7 -4",ink,1.5); break;
            case "bow":
                path("M0 0 Q-18 -17 -16 -3 Q-19 14 0 3 Q18 15 16 0 Q17 -16 0 0Z","#c54449");
                line("M-8 -3 L-2 1 L-9 4 M8 -3 L2 1 L9 4","#862d39");
                oval(0,1,4,4.5,"#e15c55"); break;
            case "bell":
                band("#54547d"); oval(-2,8,5.6,5.6,gold);
                oval(-3,6,1.6,1.2,cream,null); line("M-2 13 L-2 10 M-6 9 L2 9"); break;
            case "scarf":
                c.save(); c.translate(6,2); c.rotate(-.25-flutter);
                path("M-6 0 Q-4 8 -7 18 L3 20 Q8 8 4 0Z","#798753");
                line("M-5 18 L-6 22 M-2 19 L-3 23 M1 20 L0 23 M3 20 L3 23","#4a5035",1.3);
                line("M-3 6 L0 10 L3 7 M-4 11 L-1 15 L2 12","#abb070",1.4);
                c.restore();
                band("#889658");
                for(let i=-13;i<14;i+=5) { c.save(); c.translate(i,0); line("M-1 -2 L0 1 L2 -1 M-1 1 L0 3","#4c5937",.9); c.restore(); }
                break;
            case "bandana":
                path("M-16 -4 Q0 -1 16 -4 L-2 16Z","#d9793c");
                for (const [x,y] of [[-8,0],[2,1],[8,-1],[-3,5],[-2,10]]) oval(x,y,1.3,1.3,cream,null);
                break;
            case "sailor":
                path("M-16 -6 L-9 -7 L0 1 L10 -7 L17 -5 L3 7 L7 16 L0 12 L-6 16 L-3 7Z","#90abd3");
                line("M-12 -4 L0 6 L13 -4",cream,1.5); oval(0,6,3,3,"#657da2"); break;
            case "bat":
                path("M0 0 Q10 -10 20 -8 L14 1 Q5 -2 7 8 L0 5 L-7 8 Q-5 -2 -14 1 L-20 -8 Q-10 -10 0 0Z","#463553","#ad8bbb");
                oval(0,2,4,4,"#331e43","#b6a0c6"); oval(-1.6,1,.9,.9,gold,null); oval(1.6,1,.9,.9,gold,null); break;
        }
        c.restore();
    }

    function wear(c, rig, view, data) {
        if (!rig || (!data.hat && !data.neck)) return;
        const project=CatRig.project, head=project(rig.head), chest=project(rig.chest);
        const up=project(rig.headAxes.y), facing=project(rig.headAxes.z);
        const turn=Math.atan2(up.x,-up.y);
        const h=CatRig.DIM.skull[1]*Math.hypot(up.x,up.y);
        const unit=Math.max(.72,Math.min(1.12,h/16));
        const side=facing.x>0?-1:1;
        c.save(); c.translate(view.x,view.y); c.scale(view.scale,view.scale);
        if (data.neck) {
            const dx=chest.x-head.x,dy=chest.y-head.y,len=Math.hypot(dx,dy);
            const k=Math.min(.88,(h+1)/Math.max(1,len));
            c.save(); c.translate(head.x+dx*k,head.y+dy*k);
            c.rotate(Math.atan2(-dx,dy)*.54); c.scale(side*unit,unit);
            const speed=data.name==="run" ? 1 : data.name==="walk" ? .54 : .08;
            draw(c,data.neck,speed*(.78+.31*Math.sin(data.ms*.023)));
            c.restore();
        }
        if (data.hat) {
            c.save(); c.translate(head.x,head.y); c.rotate(turn);
            c.translate(0,-h*.86); c.scale(side*unit,unit);
            draw(c,data.hat); c.restore();
        }
        c.restore();
    }
    function paint(c, data, view) {
        const {coat,name,ms,direction}=data;
        CatRig.coat=coat;
        CatClips.animal=CatRig.animal;
        const clip=CatClips.clips[name], phase=ms/(clip.duration*1000);
        // The desktop pet is already seated when the lie-down clip starts.
        const t=clip.loop?phase%1:name==="lieDown" && data.settle!=null ?
            .26+.74*Math.min(1,phase) : Math.min(1,phase);
        const yaw=direction*Math.PI/2;
        const pose=clip.pose(t,yaw);
        if (name==="walk" && data.stalk) {
            pose.chest.y-=3;
            pose.head.y-=4;
            pose.head.z+=2;
            pose.tail.lift-=.20;
        }
        if (name==="sit" && data.settle!=null && data.settle<1) {
            const from=CatClips.clips.idle.pose(0,yaw);
            Object.assign(pose,CatPose.lerp(from,pose,data.settle));
        }
        if (data.carrying) {
            const sway=Math.sin(ms*.009);
            pose.pelvis.y-=5;
            pose.head.pitch+=.12;
            pose.tail.lift-=.55;
            pose.legFL.y=pose.legFR.y=-5;
            pose.legBL.y=pose.legBR.y=-8;
            pose.legFL.z+=sway*3;
            pose.legBR.z-=sway*3;
        } else if (data.gazeX!=null && (name==="idle" || name==="sit" || name==="walk" || name==="run")) {
            const dx=data.gazeX||0, dy=data.gazeY||0;
            pose.eyes.lookX=dx;
            pose.eyes.lookY=-dy;
            pose.head.pitch+=dy*.23;
            pose.head.yaw-=direction*.23*Math.max(0,-direction*dx);
            if(data.crouch>0) {
                const k=data.crouch;
                pose.chest.y-=9*k;
                pose.head.y-=11*k;
                pose.head.z+=3*k;
                pose.pelvis.y+=3*k+2*data.wiggle;
                pose.pelvis.z+=3*data.wiggle;
                pose.tail.side+=.48*data.wiggle;
                pose.tail.lift-=.35*k;
            }
        }
        pose.root.yaw+=yaw;
        const opts={...view,coat,scale:view.scale*(CatRig.ANIMALS[CatRig.animal].scale||1)};
        const rig=CatRig.draw(c,pose,opts);
        wear(c,rig,opts,data);
        return {clip,t};
    }
    return {hats,collars,draw,paint};
})();
