using System;
using MingChuan.CampusCore;
using MingChuan.Level06_Library;
using UnityEngine.InputSystem;

/// 06 的練習：大廳門口的地毯。踮腳、聚光、撿紙團、丟紙團；館長聽見了也不會醒。
public sealed partial class SilentLibrary : IDrill
{
    float crept, shone; int thrown, picked, had;      // 踮腳走了幾公尺、聚光開了幾秒、丟出與撿起幾次
    void Watch()
    {
        if(sim.sneaking && sim.walking) crept+=1.55f*sim.brisk*LibrarySim.Dt; if(sim.Focused) shone+=LibrarySim.Dt;
        if(sim.papers>had) picked++; else if(sim.papers<had) thrown++; had=sim.papers;
    }
    /// 在玩家前面兩公尺多放一團紙，不用滿大廳找。
    void Drop()
    {
        if(sim.papers>0) return; float a=sim.yaw*(MathF.PI/180); foreach(var w in sim.wads) if(!w.held && w.room==Hall.Main) { var p=sim.pos+new System.Numerics.Vector3(MathF.Sin(a),0,MathF.Cos(a))*2.2f; if(MathF.Abs(p.X)>1.8f || p.Z<.8f || p.Z>9) p=new(0,0,Math.Clamp(sim.pos.Z+2,1.5f,8)); w.pos=p; w.rest=0; return; }
    }
    bool IDrill.DrillReady => sim!=null;
    DrillStep[] IDrill.Lessons() => new DrillStep[]
    {
        new(){ title="小步走不吵醒館長", say=Thumbs.Say("按住左邊的 Shift，再按 W 往前走","左手輕輕推一點點，就是小步走"), hint="走得很慢就對了，這樣沒有聲音", keys="Shift_ + W", touch=new[]{Key.W}, times=2, count=() => (int)(crept/2.2f) },
        new(){ title="把燈打亮照暗處", say=Thumbs.Say("按住滑鼠左鍵，移動滑鼠照照地板","按住「聚光」，手指拖著照照地板"), hint=Thumbs.Say("左鍵別放開，燈會一直亮著","按著別放開，燈會一直亮著"), keys="MouseL_", touch=new[]{Key.Space}, touchWord="聚光", times=2, count=() => (int)(shone/1.2f) },
        new(){ title="走近東西撿起來", say=Thumbs.Say("走到地上的紙團前面，低頭看它，按 E","走到地上的紙團前面，低頭按「撿紙團」"), hint=Thumbs.Say("紙團在前面的地毯上，滑鼠往下移就看到","紙團在前面的地毯上，往下滑就看到"), keys="W + E", touch=new[]{Key.W,Key.E}, touchWord="撿", count=() => picked, begin=Drop },
        new(){ title="丟紙團引開牠們", say=Thumbs.Say("按 F 丟出去，牠們會去看哪裡有聲音","按「丟紙團」，牠們會去看哪裡有聲音"), hint="手上有紙團才能丟，先撿一顆", keys="F", touch=new[]{Key.F}, touchWord="丟", count=() => thrown },
    };
}
