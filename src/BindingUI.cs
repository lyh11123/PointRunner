using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Interop;
using G=System.Drawing;

namespace PointRunner {
 internal sealed partial class MainApp {
    readonly Dictionary<Plan,WindowTarget> sessions=new Dictionary<Plan,WindowTarget>();
    WindowTarget SelectedTarget {get{WindowTarget t;return sessions.TryGetValue(P,out t)?t:null;}}
    Playback warningJob;
    readonly DispatcherTimer watcher=new DispatcherTimer(), noticeTimer=new DispatcherTimer();
    bool picking,testingMode;
    Window warningBox;
    TextBlock issueText;
    Button resumeButton;
    string lastCheck=null;
    internal Func<WindowTarget> picker=WindowTarget.Pick;
    internal Func<WindowTarget,G.Point> capturePosition=t=>t.CapturePoint();

    void SetupTargets(){
       SetupFeedback();
       Bind("BindTarget",StartPicker);
       Bind("TryOne",()=>StartRun(true));
       watcher.Interval=TimeSpan.FromMilliseconds(230);
       watcher.Tick+=(o,e)=>MonitorTarget();
       noticeTimer.Interval=TimeSpan.FromMilliseconds(2300);
       noticeTimer.Tick+=(o,e)=>{noticeTimer.Stop();if(hud!=null)hud.Hide();};
       watcher.Start();
    }
    void EndTargets(){
       watcher.Stop();noticeTimer.Stop();CloseIssue(warningJob);DisposeFeedback();
       sessions.Clear();
    }
    void Flash(string text){
       if(w.WindowState!=WindowState.Minimized)return;
       Overlay(text);noticeTimer.Start();
    }
    void Message(string info,bool error=true){
       Note(info,error);
       if(recording||picking)Overlay(info+"     "+CaptureLabel+" 重试    "+FinishHint+"    "+StopLabel+" 全停");
       else Flash(info);
    }
    static string Shape(int width,int height){return width+" × "+height;}
    static string SizeInfo(Plan p){return Shape(p.ClientWidth,p.ClientHeight);}
    string TargetStatus(WindowTarget t){
       if(t==null)return "请先绑定目标窗口。";
       try{return t.Check();}
       catch(Exception){return "暂时无法核对目标窗口。";}
    }
    void UpdateTarget(){
       bool bg=P.Background;
       var t=SelectedTarget;
       string reason=t==null?null:TargetStatus(t);
       lastCheck=reason;
       bool usable=t!=null&&reason==null;
       bool ready=(hwnd==IntPtr.Zero||h6&&h9);
       Txt("ModeText").Text=bg?"后台模式":"前台模式";
       Txt("ModeText").Foreground=bg?Teal:Paint("#90480A");
       E<Border>("ModeBadge").Background=bg?Paint("#DFF4ED"):Paint("#FFF0D6");
       Txt("CoordHead").Text=bg?"名称 / 窗口坐标":"名称 / 屏幕坐标";
       string meta=String.IsNullOrEmpty(P.TargetApp)?"":P.TargetApp+"   ·   "+SizeInfo(P);
       string label=!bg?"旧方案会移动真实鼠标":usable?"已绑定   "+meta:t!=null?"已暂停绑定   "+meta:meta==""?"尚未绑定窗口":"等待重新绑定   "+meta;
       string tip=!bg?"要同时操作其他窗口，请把目标放回取点时的位置，再转为后台副本。":
          usable?"窗口可以移动或被遮挡。请保持页面和布局不变，运行前先试点一次。":
          reason!=null?reason:"点「绑定窗口」，鼠标移到目标内容区后按 "+CaptureLabel+"。每次打开软件都需重新绑定。";
       if(usable&&String.Equals(t.AppName,"Weixin",StringComparison.OrdinalIgnoreCase))
          tip="微信切换聊天或滚动后可能误点。先选安全位置试点，避开发送、支付等按钮。";
       Txt("TargetName").Text=label;Txt("TargetName").ToolTip=label;
       if(!String.IsNullOrEmpty(hotProblem))tip=hotProblem+"  点击上方「快捷键」修改。";
       Txt("TargetTip").Text=tip;Txt("TargetTip").ToolTip=tip;
       Txt("TargetTip").Foreground=reason!=null||hotProblem!=""?Red:Muted;
       Btn("BindTarget").Content=!bg?"转为后台副本":t!=null?"重新绑定":"绑定窗口";
       Btn("BindTarget").ToolTip=!bg?"用当前目标窗口换算全部旧点，旧方案会保留。":"移到目标内容区按 "+CaptureLabel+" 绑定。"+FinishHint+"，"+StopLabel+" 全停。";
       Btn("BindTarget").IsEnabled=ready;
       Btn("TryOne").Visibility=bg?Visibility.Visible:Visibility.Collapsed;
       Btn("TryOne").IsEnabled=bg&&usable&&rows.SelectedItems.Count==1&&h8&&h9;
       Btn("Add").IsEnabled=!bg||usable;
       Btn("Retake").IsEnabled=ready&&rows.SelectedItems.Count==1&&(!bg||usable);
       Btn("Capture").IsEnabled=ready;
       Btn("Capture").Content=bg&&!usable?"绑定并取点":ButtonKey("连续取点",CaptureLabel);
       Btn("Capture").ToolTip="按 "+CaptureLabel+" 记录位置，"+FinishHint+"。";
       Txt("EmptyHead").Text=hwnd!=IntPtr.Zero&&(!h6||!h9)?"请先解决快捷键冲突":bg&&!usable?"绑定窗口后，按 "+CaptureLabel+" 取点":"鼠标移到目标位置，按 "+CaptureLabel+" 取点";
       Txt("EmptyLine").Text=hwnd!=IntPtr.Zero&&(!h6||!h9)?"点顶部「快捷键」，换一个可用的键再保存。":bg&&!usable?"点右上方「绑定并取点」，将鼠标移到目标窗口。":"每按一次添加一步，取点时不会点击目标。";
       Txt("EmptyLast").Text=hwnd!=IntPtr.Zero&&(!h6||!h9)?"":bg&&!usable?"首次按键绑定，之后每按一次记录一个点。"+FinishHint+"。":"需要让出屏幕时，点击上方「连续取点」。";
    }
    void MonitorTarget(){
       if(closed)return;
       foreach(var j in jobs.Values.ToArray()){
          if(!j.Runtime.Background||j.Canceling)continue;
          if(!j.Paused){
             string why=TargetStatus(j.Target);
             if(why!=null)Block(j,why);
          }
          if(j.Issue!=null&&warningBox==null&&!picking&&!recording&&!modal)ShowIssue(j);
       }
       if(warningBox!=null)resumeButton.IsEnabled=!modal&&!recording&&!picking&&TargetStatus(warningJob.Target)==null;
       if(!active&&P.Background&&SelectedTarget!=null&&TargetStatus(SelectedTarget)!=lastCheck)UpdateTarget();
    }
    bool CanRecord(){
       if(!P.Background)return true;
       string why=TargetStatus(SelectedTarget);
       if(why==null)return true;
       Message(why);return false;
    }
    void StartPicker(){
       if(closed||!Ready()||recording||picking||!h6||!h9||HasForeground)return;
       if(active&&(!Current.Paused||Current.Canceling))return;
       CloseIssue(warningJob);picking=true;
       w.WindowState=WindowState.Minimized;
       Overlay((active?"重新绑定":P.Background?"绑定窗口":"转换为后台副本")+"   ·   鼠标移到目标内容区，按 "+CaptureLabel+" 确认    "+FinishHint+"    "+StopLabel+" 全停");
    }
    static void VerifyLayout(Plan p,WindowTarget t){
       if(!p.Background||p.Steps.Count==0)return;
       if(!String.Equals(p.TargetApp,t.AppName,StringComparison.OrdinalIgnoreCase)&&!String.IsNullOrEmpty(p.TargetApp))
          throw new InvalidOperationException("此方案只用于 "+p.TargetApp+"。其他程序请新建方案。");
       if(p.ClientWidth>0&&(p.ClientWidth!=t.Width||p.ClientHeight!=t.Height))
          throw new InvalidOperationException("请恢复原内容区尺寸 "+SizeInfo(p)+"，当前为 "+Shape(t.Width,t.Height)+"。");
    }
    static void CheckSteps(Plan p,WindowTarget t){
       for(int i=0;i<p.Steps.Count;i++)if(!t.Contains(p.Steps[i].X,p.Steps[i].Y))
          throw new InvalidOperationException("第 "+(i+1)+" 步超出窗口内容区，请修正坐标或重新取点。");
    }
    string UniqueTitle(string suffix){
       var title=library.Items[library.Selected].Title;
       string extra=suffix;
       for(int i=2;;i++){
          string candidate=title.Substring(0,Math.Min(32-extra.Length,title.Length)).TrimEnd()+extra;
          if(!library.Items.Any(item=>String.Equals(item.Title,candidate,StringComparison.OrdinalIgnoreCase)))return candidate;
          extra=suffix+" "+i;
       }
    }
    static void SetTargetInfo(Plan p,WindowTarget t){
       p.Background=true;p.TargetApp=t.AppName;p.ClientWidth=t.Width;p.ClientHeight=t.Height;
    }
    bool captureAfterBind,retakeAfterBind;
    void PickNow(){
       bool convert=!P.Background;
       WindowTarget selected;
       Plan bound;
       try{
          selected=picker();
          bound=convert?Plans.Copy(P):P;
          if(convert){
             for(int i=0;i<bound.Steps.Count;i++){
                var step=bound.Steps[i];
                G.Point pt;
                try{pt=selected.ToClient(step.X,step.Y);}
                catch(InvalidOperationException){throw new InvalidOperationException("第 "+(i+1)+" 步无法转换。请把窗口放回原位，或先返回再新建方案。");}
                step.X=pt.X;step.Y=pt.Y;
             }
          }else VerifyLayout(bound,selected);
          if(active)CheckSteps(Current.Runtime,selected);
          else if(convert)CheckSteps(bound,selected);
          string why=TargetStatus(selected);if(why!=null)throw new InvalidOperationException(why);
       }catch(Exception ex){Message(ex.Message);return;}
       bool record=captureAfterBind||bound.Steps.Count==0, replace=retakeAfterBind;
       captureAfterBind=retakeAfterBind=false;picking=false;
       if(hud!=null)hud.Hide();
       SetTargetInfo(bound,selected);
       sessions[bound]=selected;
       if(convert){
          var name=UniqueTitle(" · 后台");
          library.Items.Add(new NamedPlan{Title=name,Data=bound});
          SelectPlan(library.Items.Count-1);
       }
       UpdateTarget();Mark();Save();
       if(active){
          RouteTo(Current,selected);
          Block(Current,"已重新绑定 "+selected.AppName+"。请核对窗口中的页面和点位，确认后继续。");
          return;
       }
       if(record){
          Capture(replace);
          if(!replace)Overlay("已绑定 "+selected.AppName+"    ·    "+CaptureLabel+" 记录点位    "+FinishHint+"    "+StopLabel+" 全停");
       }else{
          ShowEditor();Note(convert?"已创建后台副本，原方案已保留。请检查点位后再试点。":"已绑定 "+selected.AppName+"。请核对点位，选中一步试点。");
       }
    }
    void CancelPick(){
       picking=false;captureAfterBind=retakeAfterBind=false;
       if(hud!=null)hud.Hide();
       if(!active){Note("已取消选择窗口。");ShowEditor();}
    }

    void CloseIssue(Playback j){
       if(warningBox==null||warningJob!=j)return;
       var prior=warningBox;warningBox=null;warningJob=null;prior.Close();
    }
    void Block(Playback j,string why){
       if(!IsLive(j)||j.Canceling||!j.Runtime.Background)return;
       j.Issue=why;
       if(!j.Paused)Pause(j,PauseMessage(why));
       else j.PauseCause=PauseMessage(why);
       if(j==Current&&!picking)ShowPlanStatus();
       if(!picking&&!recording&&!modal&&(warningBox==null||warningJob==j))ShowIssue(j);
       PaintFeedback();
    }
    void ShowIssue(Playback j){
       if(warningBox==null){
          warningJob=j;
          var work=SystemParameters.WorkArea;
          var win=new Window{Title="多点连点器 · 已暂停",Width=410,SizeToContent=SizeToContent.Height,
             Topmost=true,ShowActivated=false,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,
             WindowStyle=WindowStyle.None,FontFamily=w.FontFamily,FontSize=13,
             WindowStartupLocation=WindowStartupLocation.Manual,
             Left=Math.Max(work.Left,work.Right-428),Top=Math.Max(work.Top,work.Bottom-214)};
          var body=new StackPanel();
          body.Children.Add(new TextBlock{Text="后台连点已暂停    #"+j.Id,Foreground=Dark,FontSize=17,FontWeight=FontWeights.Bold});
          issueText=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Dark,Margin=new Thickness(0,8,0,5)};
          body.Children.Add(issueText);
          body.Children.Add(new TextBlock{Text="请核对目标。关闭此提示只停止本任务，"+StopLabel+" 全停。",Foreground=Muted,FontSize=12});
          var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,15,0,0),HorizontalAlignment=HorizontalAlignment.Right};
          resumeButton=new Button{Content="继续此项",Style=(Style)w.FindResource("Solid"),Width=98};
          var change=new Button{Content="重新绑定",Style=(Style)w.FindResource(typeof(Button)),Width=98,Margin=new Thickness(8,0,8,0),IsEnabled=h6};
          var stop=new Button{Content="停止此项",Style=(Style)w.FindResource(typeof(Button)),Foreground=Red,Width=98};
          actions.Children.Add(resumeButton);actions.Children.Add(change);actions.Children.Add(stop);body.Children.Add(actions);
          resumeButton.Click+=(o,e)=>Resume(j);
          change.Click+=(o,e)=>{
             if(!IsLive(j)||modal||recording||picking||j.Canceling)return;
             if(Current!=j)SwitchPlan(library.Items.FindIndex(x=>x.Data==j.Source));
             if(Current==j)StartPicker();
          };
          stop.Click+=(o,e)=>StopJob(j);
          win.Content=new Border{Background=Brushes.White,BorderBrush=Teal,BorderThickness=new Thickness(1,4,1,1),Padding=new Thickness(18,15,18,17),Child=body};
          win.Closed+=(o,e)=>{if(win==warningBox){warningBox=null;warningJob=null;if(!closed)StopJob(j);}};
          win.SizeChanged+=(o,e)=>win.Top=Math.Max(work.Top,work.Bottom-win.ActualHeight-18);
          warningBox=win;
       }
       issueText.Text=j.Issue;
       resumeButton.IsEnabled=TargetStatus(j.Target)==null;
       if(!warningBox.IsVisible)warningBox.Show();
       PaintFeedback();
    }
    void StartRun(bool testOne){
       if(active||recording||picking||closed||!Ready())return;
       if(HasForeground||(!P.Background&&jobs.Count>0)){Note("前台模式独占鼠标，请先停止其他任务。",true);return;}
       if(!h8||!h9){Note(hotProblem,true);return;}
       var p=Plans.Copy(P);
       if(testOne){
          if(!p.Background||rows.SelectedItems.Count!=1){Message("请先选中一个后台步骤。");return;}
          var s=p.Steps[rows.SelectedIndex];s.Count=1;s.Group=0;s.Repeat=1;s.AfterMs=0;
          p.Steps.Clear();p.Steps.Add(s);p.Rounds=1;p.Forever=false;
       }
       string error=Engine.Validate(p,!p.Background);
       if(error!=null){Message(error);return;}
       WindowTarget selected=null;
       if(p.Background){
          selected=SelectedTarget;
          string why=TargetStatus(selected);
          if(why!=null){Message(why);UpdateTarget();return;}
          try{VerifyLayout(p,selected);CheckSteps(p,selected);}
          catch(Exception ex){Message(ex.Message);return;}
       }else if(!testingMode){
          if(w.WindowState==WindowState.Minimized||!w.IsActive){
             Message("旧方案会移动真实鼠标。请先打开连点器，转为后台副本或确认前台运行。");
             return;
          }
          if(!Confirm("当前是前台方案，运行时会移动真实鼠标，切换窗口可能误点。\n\n仍要以前台模式开始吗？要同时操作其他程序，请选「否」后点「转为后台副本」。"))return;
       }
       Save();Launch(p,selected,testOne);
    }
    void Help(){
       modal=true;try{
          MessageBox.Show(w,
            "1. 新建方案，点「绑定窗口」。鼠标移到目标内容区，按 "+CaptureLabel+" 确认。再按 "+CaptureLabel+" 逐个取点，"+FinishHint+"。旧方案请先把窗口放回原位，点「转为后台副本」后按 "+CaptureLabel+"。原方案会保留。\n\n"+
            "2. 选中一步可设左键、右键、双击、次数、间隔和等待。点「局部循环」选起止步骤和总遍数。试点一次会实际发送所选的一次动作，请选择无风险的按钮观察效果。\n\n"+
            "3. "+RunLabel+" 开始、暂停或继续当前方案，"+StopLabel+" 停止所有任务。后台运行时，右上角常驻小浮窗显示已发出的动作数、最近发送时间和剩余等待，不拦截鼠标。打开编辑器不暂停后台任务。可切换方案并启动其他任务，点「任务」查看和管理。同一窗口每次只发送一个完整动作，等待期间其他方案可能插入。前台模式独占，切回会暂停。窗口被遮住或移动可以继续，最小化、标题或尺寸变化会提示。关闭后需重新绑定。\n\n"+
            "4. 目标程序可能忽略消息、弹出菜单或自行切换焦点。窗口不变时无法识别内部页面变化，请勿切换同一窗口的标签页或滚动内容。不要用于付款、删除等操作。蓝绿色的后台方案不会自动改用真实鼠标。\n\n"+
            "点顶部「快捷键」可以改键。方案和键位保存在本机。重新启动后要重新选择窗口。更多示例见程序旁的「使用说明.txt」。",
            "多点连点器 · 使用说明",MessageBoxButton.OK,MessageBoxImage.Information);
       }finally{modal=false;}
    }
 }
}
