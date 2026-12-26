using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace PointRunner {
 internal sealed partial class MainApp {
    // Only the UI dispatcher owns the registry. Workers receive a fixed plan and a bound route.
    sealed class Playback {
       internal readonly DispatcherTimer Starter = new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(390) };
       internal readonly Plan Source, Runtime;
       internal readonly int Id;
       internal readonly bool Trial;
       internal WindowTarget Target;
       internal GestureQueue Lane;
       internal Engine Worker;
       internal bool Paused, Canceling;
       internal string Progress="准备开始", PauseCause, Issue;
       internal Playback(int id, Plan source, Plan runtime, bool trial) {
          Id=id; Source=source; Runtime=runtime; Trial=trial;
       }
       internal RunSnapshot Snapshot {get{return Worker==null ? new RunSnapshot() : Worker.Snapshot;}}
       internal string State {
          get{return Canceling?"正在停止":Issue!=null?"待核对":Paused?"已暂停":
              Starter.IsEnabled||Worker==null?"准备中":"运行中";}
       }
    }

    int nextId, batchStart;
    readonly Dictionary<Plan,int> failures=new Dictionary<Plan,int>();
    readonly Dictionary<Plan,Playback> jobs=new Dictionary<Plan,Playback>();
    readonly Dictionary<Plan,string> outcomes=new Dictionary<Plan,string>();
    Playback FindJob(Plan p){Playback j;return jobs.TryGetValue(p,out j)?j:null;}
    Playback Current {get{return FindJob(P);}}
    bool active {get{return Current!=null;}}
    internal Engine engine {get{var j=Current;return j==null?null:j.Worker;}}
    bool IsLive(Playback j){return !closed&&j!=null&&FindJob(j.Source)==j;}
    bool HasForeground {get{return jobs.Values.Any(j=>!j.Runtime.Background);}}
    void RouteTo(Playback j,WindowTarget target){
       // Different bindings can refer to the same top-level HWND.
       var peer=jobs.Values.FirstOrDefault(x=>x!=j&&x.Target!=null&&x.Target.SameWindow(target));
       var lane=peer!=null?peer.Lane:new GestureQueue();
       j.Target=target;j.Lane=lane;
       if(j.Worker!=null)j.Worker.BindWindow(lane,target.Post);
    }
    void Launch(Plan runtime,WindowTarget target,bool trial){
       var j=new Playback(++nextId,P,runtime,trial);
       if(runtime.Background)RouteTo(j,target);
       j.Starter.Tick+=(o,e)=>BeginRun(j);
       if(jobs.Count==0)batchStart=j.Id;
       jobs.Add(P,j);outcomes.Remove(P);failures.Remove(P);
       j.Starter.Start();
       SetState();
       w.WindowState=WindowState.Minimized;
       NewFeedback(j);
       if(!runtime.Background)Overlay("准备开始    ·    "+RunLabel+" 暂停    "+StopLabel+" 全停");
    }
    void SetState(){
       var j=Current;
       bool busy=j!=null, exclusive=HasForeground;
       if(library.SaveBlockReason!=null){
          E<Border>("TargetBar").IsEnabled=E<Grid>("EditZone").IsEnabled=false;
          E<StackPanel>("ProfileBar").IsEnabled=E<StackPanel>("Options").IsEnabled=false;
          Btn("Shortcuts").IsEnabled=Btn("Tasks").IsEnabled=Btn("Go").IsEnabled=Btn("Stop").IsEnabled=Btn("StopAll").IsEnabled=false;
          return;
       }
       E<Border>("TargetBar").IsEnabled=!busy&&!exclusive;
       E<Grid>("EditZone").IsEnabled=!busy;
       E<StackPanel>("ProfileBar").IsEnabled=!exclusive;
       E<StackPanel>("Options").IsEnabled=!busy;
       Btn("Stop").IsEnabled=busy&&!j.Canceling;
       Btn("Help").IsEnabled=!exclusive;
       Btn("Go").Content=ButtonKey(busy?(j.Paused?"继续":"暂停"):"开始",RunLabel);
       Btn("Go").ToolTip=RunLabel+"  开始、暂停或继续选中方案";
       Btn("Shortcuts").IsEnabled=jobs.Count==0;
       Btn("Shortcuts").ToolTip=jobs.Count==0?"设置全局快捷键":"停止所有任务后可改键";
       Txt("TaskState").Text=busy?"#"+j.Id+"  "+j.State:jobs.Count>0?"当前空闲":"未运行";
       Txt("TaskState").Foreground=busy?(j.Paused?Paint("#935008"):Teal):Muted;
       Btn("Go").IsEnabled=busy?!j.Canceling:(jobs.Count==0||P.Background)&&(hwnd==IntPtr.Zero||h8&&h9);
       Btn("Tasks").Content="任务  "+jobs.Count;
       Btn("Tasks").IsEnabled=jobs.Count>0;
       Btn("StopAll").IsEnabled=jobs.Count>0;
       Btn("More").IsEnabled=!busy;
    }
    void ShowPlanStatus(){
       var j=Current;string previous;
       if(j!=null)Note("#"+j.Id+"  "+j.State+"    "+(j.Issue??j.Progress),j.Issue!=null);
       else if(outcomes.TryGetValue(P,out previous))Note(previous,failures.ContainsKey(P));
       else if(!P.Background&&jobs.Count>0)Note("前台模式会移动鼠标，请先停止其他任务。",true);
       else Note("已切换至 "+library.Items[library.Selected].Title);
    }
    void SwitchPlan(int index){
       if(recording||picking||HasForeground||!Ready())return;
       Save();SelectPlan(index);Mark();ShowPlanStatus();
    }
    void TaskMenu(){
       var menu=new List<KeyValuePair<string,Action>>();
       foreach(var j in jobs.Values.OrderBy(x=>x.Id)){
          int index=library.Items.FindIndex(x=>x.Data==j.Source);
          string text="#"+j.Id+"   "+library.Items[index].Title.Replace("_","__")+"   ·   "+j.State+"   ·   "+SentTotal(j.Snapshot);
          menu.Add(new KeyValuePair<string,Action>(text,()=>SwitchPlan(index)));
       }
       if(menu.Count>0)Menu(Btn("Tasks"),menu);
    }
    internal void Toggle(){
       if(recording||picking||closed)return;
       var j=Current;
       if(j==null){StartRun(false);return;}
       if(j.Canceling)return;
       if(!j.Paused)Pause(j,"手动暂停");
       else Resume(j);
    }
    void Resume(Playback j){
       if(!IsLive(j)||j.Canceling||!j.Paused||recording||picking||modal)return;
       if(j.Runtime.Background){
          string why=TargetStatus(j.Target);
          if(why!=null){Block(j,why);return;}
       }
       CloseIssue(j);j.Paused=false;j.Issue=j.PauseCause=null;
       j.Starter.Start();
       SetState();
       if(j==Current){ShowPlanStatus();w.WindowState=WindowState.Minimized;}
       if(j.Runtime.Background)PaintFeedback();
       else Overlay("准备继续    ·    "+RunLabel+" 暂停    "+StopLabel+" 全停");
    }
    void Pause(Playback j,string cause){
       if(!IsLive(j)||j.Canceling)return;
       j.Starter.Stop();
       if(j.Worker!=null)j.Worker.Pause();
       j.Paused=true;j.PauseCause=cause;SetState();
       if(j==Current)ShowPlanStatus();
       if(j.Runtime.Background)PaintFeedback();
       else Overlay("已暂停   ·   "+j.Progress+"      "+RunLabel+" 继续    "+StopLabel+" 停止");
    }
    void BeginRun(Playback j){
       j.Starter.Stop();
       if(!IsLive(j)||j.Paused||j.Canceling)return;
       var runtime=j.Runtime;
       if(!runtime.Background&&w.WindowState!=WindowState.Minimized){Pause(j,"切回编辑器");return;}
       if(runtime.Background){
          string why=TargetStatus(j.Target);
          if(why!=null){Block(j,why);return;}
       }
       if(j.Worker!=null){
          j.Worker.Resume();SetState();
          if(j==Current)ShowPlanStatus();
          if(!runtime.Background)Overlay("正在运行    ·    "+RunLabel+" 暂停    "+StopLabel+" 停止");
          return;
       }
       j.Worker=new Engine((round,i,pass,action)=>{
          if(closed)return;
          w.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
             if(!IsLive(j)||j.Paused||j.Canceling)return;
             ClickStep step=runtime.Steps[i];
             j.Progress="第 "+round+(runtime.Forever?"":"/"+runtime.Rounds)+" 轮    第 "+(i+1)+"/"+runtime.Steps.Count+" 步"+
                (step.Group==0?"":"    组内 "+pass+"/"+step.Repeat)+(step.Count>1?"    动作 "+action+"/"+step.Count:"");
             if(Current==j)ShowPlanStatus();
             if(!runtime.Background)Overlay(j.Progress+"      "+RunLabel+" 暂停    "+StopLabel+" 停止");
          }));
       },result=>{
          if(!closed)w.Dispatcher.BeginInvoke(new Action(()=>Finish(j,result)));
       },runtime.Background?new Action<ClickStep>(j.Target.Post):fake);
       if(runtime.Background){
          j.Worker.BindWindow(j.Lane,j.Target.Post);
          j.Worker.Blocked=why=>{
             if(!closed)w.Dispatcher.BeginInvoke(new Action(()=>{
                if(IsLive(j)&&j.Worker.IsPaused)Block(j,why);
             }));
          };
       }
       try{j.Worker.Start(runtime);SetState();}catch(Exception ex){Finish(j,ex.Message);}
    }
    internal void Stop(){StopJob(Current);}
    void StopJob(Playback j){
       if(!IsLive(j)||j.Canceling)return;
       j.Starter.Stop();j.Canceling=true;CloseIssue(j);
       if(j.Worker==null){Finish(j,"已停止");return;}
       j.Worker.Stop();SetState();
    }
    void StopAll(){
       // Signal every worker before closing a popup or refreshing a slow target.
       var all=jobs.Values.ToArray();
       foreach(var j in all){
          j.Canceling=true;j.Starter.Stop();
          if(j.Worker!=null)j.Worker.Stop();
       }
       CloseIssue(warningJob);
       ExitCapture();
       foreach(var j in all)if(j.Worker==null)Finish(j,"已停止");
       SetState();
    }
    void ShutdownJobs(){
       foreach(var j in jobs.Values){
          j.Starter.Stop();
          if(j.Worker!=null)j.Worker.Stop();
       }
       jobs.Clear();
    }
    void Finish(Playback j,string result){
       if(!IsLive(j))return;
       if(j.Canceling&&result==null)result="已停止";
       bool selected=j==Current;
       var ending=j.Snapshot;
       j.Starter.Stop();jobs.Remove(j.Source);CloseIssue(j);
       bool bg=j.Runtime.Background;
       string text=result??(j.Trial?"已发送一次动作，请查看目标窗口是否响应。":"执行完成，共 "+j.Runtime.Rounds+" 轮。");
       if(bg)text+="   "+SentTotal(ending)+"   ·   "+When(ending);
       if(result!=null&&result!="已停止"){
          failures[j.Source]=j.Id;
          text="#"+j.Id+"  "+text;
       }
       outcomes[j.Source]=text;
       SetState();
       if(selected){
          if(picking)CancelPick();
          UpdateTarget();Note(text,result!=null&&result!="已停止");
       }
       if(!bg)ShowEditor();
       else if(jobs.Count==0)EndFeedback(ending,result,j.Trial,j.Id);
       else PaintFeedback();
    }
 }
}
