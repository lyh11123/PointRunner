using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using PointRunner;
class BoundSmoke {
 static MainApp u;
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 static void Key(int id){SendMessage(u.hwnd,0x312,new IntPtr(id),IntPtr.Zero);}
 static void Assert(bool pass,string name){if(!pass)throw new Exception("FAIL "+name);Console.WriteLine("OK "+name);}
 static void Spin(int ms){
   DispatcherFrame f=new DispatcherFrame();
   var t=new DispatcherTimer(){Interval=TimeSpan.FromMilliseconds(ms)};
   t.Tick+=(o,e)=>{t.Stop();f.Continue=false;};
   t.Start();Dispatcher.PushFrame(f);
 }
 static T Get<T>(string name) where T:FrameworkElement {return (T)u.w.FindName(name);}
 static void Click(string b){var c=Get<Button>(b); c.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 static void Screen(string name,Window win){
   win.UpdateLayout();Spin(100);var v=(FrameworkElement)win.Content;
   var canvas=new RenderTargetBitmap((int)v.ActualWidth,(int)v.ActualHeight,96,96,PixelFormats.Pbgra32);
   canvas.Render(v);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(canvas));
   using(var f=File.Create("test\\"+name+".png"))png.Save(f);
 }

 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
 static string OwnerTag(IntPtr h){
    if(h==IntPtr.Zero)return "none";
    int pid;GetWindowThreadProcessId(h,out pid);
    return pid==client.Id?"target":pid==Process.GetCurrentProcess().Id?"runner":"outside";
 }
 static Process client;
 static string Command(string cmd){
    client.StandardInput.WriteLine(cmd);
    string s=client.StandardOutput.ReadLine();
    if(s==null||!s.StartsWith("ok"))throw new Exception("server failed "+cmd);
    return s.Substring(2);
 }
 static Window VisibleWindow(string title){
    return Application.Current.Windows.Cast<Window>().SingleOrDefault(o=>o.IsVisible&&o.Title==title);
 }
 static Window Popup(){return VisibleWindow("多点连点器 · 已暂停");}
 static Window Prompt(){return VisibleWindow("多点连点器 · 窗口被完全遮挡");}
 static Window Status(){return VisibleWindow("多点连点器 · 运行状态");}
 static IEnumerable<T> VisibleChildren<T>(DependencyObject parent) where T:FrameworkElement {
    if(parent==null)yield break;
    for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
       var child=VisualTreeHelper.GetChild(parent,i);
       var item=child as T;
       if(item!=null&&item.IsVisible)yield return item;
       foreach(var nested in VisibleChildren<T>(child))yield return nested;
    }
 }
 static string StatusText(){
    return Regex.Replace(String.Join(" ",VisibleChildren<TextBlock>(Status()).Select(t=>t.Text)),@"\s+"," ");
 }
 static bool Shows(string state,int sent){
    string text=StatusText();
    return text.Contains(state)&&text.Contains("已发送 "+sent+" 次");
 }
 static void Await(Func<bool> ready,string label){
    var elapsed=Stopwatch.StartNew();
    while(!ready()&&elapsed.ElapsedMilliseconds<2500)Spin(35);
    Assert(ready(),label);
 }
 static bool Passive(Window win){
    return win!=null&&!win.IsActive&&new System.Windows.Interop.WindowInteropHelper(win).Handle!=GetForegroundWindow();
 }
 static Button Option(int i){
    var b=(StackPanel)((Border)Popup().Content).Child;
    return (Button)((StackPanel)b.Children[b.Children.Count-1]).Children[i];
 }
 static void OptionClick(int i){
    var button=Option(i);
    if(!button.IsEnabled)throw new Exception("disabled "+i);
    button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 }
 static void OpenEditor(){u.w.WindowState=WindowState.Normal;Spin(120);}
 static void SelectPlan(int index){
    typeof(MainApp).GetMethod("SelectPlan",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(u,new object[]{index});
 }
 static void CheckDifferentWindows(){
    const string left="child:201:1:10,15|child:202:0:10,15|";
    const string right="cover:204:2:70,38|cover:205:0:70,38|";
    Get<TextBox>("Delay").Text="75";Get<TextBox>("Rounds").Text="1000";
    Key(2);OpenEditor(); // Restore during the startup delay.
    Assert(Get<Button>("Choose").IsEnabled,"can switch plans with a background task starting");
    Await(()=>u.engine!=null&&u.engine.Snapshot.Sent>0,"restoring during startup does not cancel the first task");
    Assert(!Get<TextBox>("Delay").IsEnabled,"running plan remains read-only");
    var a=u.engine;
    u.library.Items.Add(new NamedPlan{Title="第二个窗口",Data=new Plan{Background=true}});
    SelectPlan(1);
    Assert(u.engine==null&&Get<Button>("BindTarget").IsEnabled,"idle plan can bind while the first task runs");
    Assert(!Get<Button>("Shortcuts").IsEnabled,"never change emergency key during playback");
    Click("BindTarget");Spin(70);
    Assert(u.w.WindowState==WindowState.Minimized,"picker opens while the first task runs");
    Key(4);Spin(100);
    Assert(u.w.WindowState!=WindowState.Minimized&&u.P.ClientWidth==0,"finish cancels just the picker");
    Click("BindTarget");Spin(70);
    long sent=a.Snapshot.Sent;
    OpenEditor();
    Await(()=>a.Snapshot.Sent>sent&&u.P.ClientWidth==0,"taskbar exits picker without interrupting running tasks");
    Assert(Get<TextBlock>("FinishKey").Text=="F7","F7 default");
    Click("BindTarget");Spin(70);Key(1);Key(1);Key(4);Spin(100);
    Assert(u.w.WindowState!=WindowState.Minimized&&u.P.Steps.Count==1,"F7 ends capture and keeps the new step");
    Get<TextBox>("CoordX").Text="70";Get<TextBox>("CoordY").Text="38";
    Get<RadioButton>("Right").IsChecked=true;
    Get<TextBox>("Delay").Text="80";Get<TextBox>("Rounds").Text="1000";
    Key(2);
    Await(()=>u.engine!=null&&u.engine!=a&&u.engine.Snapshot.Sent>0,"second window started its own task");
    var b=u.engine;
    Command("events");
    long a0=a.Snapshot.Sent,b0=b.Snapshot.Sent;
    Await(()=>a.Snapshot.Sent>=a0+3&&b.Snapshot.Sent>=b0+3,"both workers progress concurrently");
    string events=Command("events");
    Assert(events.Contains(left)&&events.Contains(right),"each window receives its own coordinates and button");
    OpenEditor();
    Await(()=>Get<Button>("Tasks").IsEnabled&&StatusText().Contains("#1")&&StatusText().Contains("#2"),
       "status shows both task IDs while editing");
    Assert(Get<TextBlock>("TaskState").Text.Contains("运行中"),"task badge reflects the live worker");
    Screen("parallel",u.w);Screen("parallel-status",Status());
    Key(2);
    Await(()=>b.IsPaused&&!a.IsPaused,"F8 pauses only the selected plan");
    Spin(50);Command("events");a0=a.Snapshot.Sent; // Drain any gesture already being posted.
    Await(()=>a.Snapshot.Sent>=a0+3,"first task continues while second is paused");
    events=Command("events");
    Assert(events.Contains(left)&&!events.Contains("cover:"),"no delivery to the paused window");
    b0=b.Snapshot.Sent;Key(2);
    Await(()=>b.Snapshot.Sent>b0,"F8 resumes the selected plan");
    Command("rename");
    Await(()=>a.IsPaused&&!b.IsPaused&&Popup()!=null,"changed title pauses only the affected non-selected task");
    b0=b.Snapshot.Sent;
    Await(()=>b.Snapshot.Sent>=b0+3,"second window keeps receiving gestures during a target warning");
    Assert(Command("restoreName").Contains(right),"unaffected window still receives right clicks");
    OpenEditor();SelectPlan(0);
    Assert(u.engine==a&&Get<Button>("Stop").IsEnabled,"paused task is selectable");
    Click("Stop");
    Await(()=>u.engine==null&&!a.Running,"editor Stop ends the selected task");
    b0=b.Snapshot.Sent;
    Await(()=>b.Snapshot.Sent>=b0+3&&Popup()==null,"stopping one task clears its warning and leaves the other running");
    // A terminal failure must remain identifiable while another plan keeps running.
    Key(2);
    Await(()=>u.engine!=null&&u.engine.Snapshot.Sent>0,"restart first plan for delivery fault");
    var faulty=u.engine;
    OpenEditor();SelectPlan(1);b0=b.Snapshot.Sent;
    faulty.BindWindow(new GestureQueue(),step=>{throw new InvalidOperationException("模拟发送失败");});
    Await(()=>!faulty.Running&&b.Snapshot.Sent>b0+2,"unrelated plan survives terminal error");
    Assert(StatusText().Contains("#3")&&StatusText().Contains("异常")&&!StatusText().Contains("模拟发送失败"),
        "overlay keeps failed task ID without disclosing a private reason");
    SelectPlan(0);
    Assert(Get<TextBlock>("Status").Text.Contains("模拟发送失败"),"affected plan shows the failure reason");
    SelectPlan(1);Click("Stop");
    Await(()=>u.engine==null&&!b.Running,"second task can be stopped independently");
    Command("events");
 }
 static void CheckSharedWindow(){
    // Two independent bindings to the cover HWND. Both runs end with a long
    // wait so a lock held beyond a single gesture would strand the other run.
    Get<TextBox>("Rounds").Text="1";Get<TextBox>("Amount").Text="24";
    Get<TextBox>("Gap").Text="1";Get<TextBox>("Delay").Text="0";
    u.P.Steps.Add(new ClickStep{X=82,Y=50,Count=24,IntervalMs=1,AfterMs=60000});
    var shared=new Plan{Background=true};
    shared.Steps.Add(new ClickStep{X=92,Y=60,Button=2,Count=48,IntervalMs=1,AfterMs=60000});
    u.library.Items.Add(new NamedPlan{Title="同一窗口双击",Data=shared});
    SelectPlan(2);Click("BindTarget");Spin(100);
    // The warning and editor can change Z-order. Bring our own second fixture back to the pick point.
    Command("removeCover");Command("cover");Spin(120);Key(1);Spin(100);
    Assert(Get<Button>("TryOne").IsEnabled,"same-window target is bound: "+Get<TextBlock>("Status").Text);
    Key(2);Assert(!Get<Grid>("EditZone").IsEnabled,"same-window task starts: "+Get<TextBlock>("Status").Text);
    u.w.WindowState=WindowState.Normal;SelectPlan(1);Key(2);OpenEditor();
    Await(()=>u.engine!=null,"second binding runs on the same HWND");
    var b=u.engine;
    SelectPlan(2);
    Await(()=>u.engine!=null&&u.engine!=b,"first binding still runs on that HWND");
    var c=u.engine;
    Await(()=>b.Snapshot.Sent==48&&c.Snapshot.Sent==48&&b.Snapshot.RemainingMs>0&&c.Snapshot.RemainingMs>0,
        "both same-window tasks finish their gestures before either wait expires");
    SelectPlan(0);Click("BindTarget");Spin(70);
    Assert(u.w.WindowState==WindowState.Minimized,"can pick another window during concurrent playback");
    Key(3);
    Await(()=>!b.Running&&!c.Running&&u.w.WindowState!=WindowState.Minimized,"F9 exits the picker and stops all background waits");
    const string right="cover:204:2:70,38|cover:205:0:70,38|";
    const string left="cover:201:1:82,50|cover:202:0:82,50|";
    const string dbl="cover:201:1:92,60|cover:202:0:92,60|cover:203:1:92,60|cover:202:0:92,60|";
    string events=Command("events");
    Assert(Regex.Matches(events,Regex.Escape(right)).Count==24&&Regex.Matches(events,Regex.Escape(left)).Count==24&&
        Regex.Matches(events,Regex.Escape(dbl)).Count==48&&events.Length==24*(right.Length+left.Length)+48*dbl.Length,
        "one HWND receives exactly 96 intact gestures without interleaving their mouse messages");
 }
 static void CheckForeground(System.Drawing.Point point){
    // The foreground path is always injected. No system mouse input is used.
    int calls=0;
    var previous=u.fake;
    u.fake=s=>Interlocked.Increment(ref calls);
    var legacy=new Plan();
    legacy.Steps.Add(new ClickStep{X=point.X,Y=point.Y,AfterMs=60000});
    u.library.Items.Add(new NamedPlan{Title="前台互斥测试",Data=legacy});
    Key(2);OpenEditor();
    Await(()=>u.engine!=null&&u.engine.Snapshot.Sent>0,"background task started for foreground exclusion check");
    var background=u.engine;
    SelectPlan(u.library.Items.Count-1);
    Key(2);Spin(650);
    Assert(u.engine==null&&calls==0&&background.Running&&!background.IsPaused,
        "cannot launch a foreground task alongside a background task");
    Key(3);Await(()=>!background.Running&&Get<Button>("Go").IsEnabled,
        "F9 stops the background task from an idle foreground plan");
    Command("events");
    Key(2);
    Await(()=>u.engine!=null&&u.engine.Snapshot.Sent==1&&calls==1,"foreground runs alone through the injected action");
    var foreground=u.engine;
    OpenEditor();
    Await(()=>foreground.IsPaused,"restoring the editor still pauses foreground playback");
    if(Get<Button>("Choose").IsEnabled){
       SelectPlan(0);Key(2);Spin(650);
    }
    Assert(foreground.Running&&foreground.IsPaused&&Command("events")=="",
        "a paused foreground task still excludes background delivery");
    Key(3);SelectPlan(u.library.Items.Count-1);
    Await(()=>!foreground.Running&&u.engine==null,"F9 stops the paused foreground task");
    u.fake=previous;
 }
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr w,int index);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point pos);
 static void CheckCoverage(string gesture){
    // Both forms of the isolated test harness have identical bounds at this point.
    Get<TextBox>("Amount").Text="3"; Get<TextBox>("Gap").Text="80";
    Get<TextBox>("Rounds").Text="2"; Get<TextBox>("Delay").Text="3950";
    Key(2);
    Await(()=>Shows("运行中",3)&&StatusText().Contains("等待"),"starts while fully covered");
    Assert(u.engine!=null&&!u.engine.IsPaused&&Command("events")==gesture+gesture+gesture,"covered window received three complete gestures");
    Spin(2520);
    Assert(Shows("运行中",3)&&Popup()==null&&Prompt()==null,"status persists > 2.3s, no extra prompt");
    var v=Status();
    var h=new System.Windows.Interop.WindowInteropHelper(v).Handle;
    var style=GetWindowLong(h,-20);
    Assert(Passive(v)&&v.Topmost&&!v.ShowInTaskbar&&!v.IsHitTestVisible&&(style&0x08000020)==0x08000020,"status window passive and click-through style");
    var loc=v.PointToScreen(new Point(20,20));
    Assert(WindowFromPoint(new System.Drawing.Point((int)loc.X,(int)loc.Y))!=h,"hit test goes through status");
    Assert(Math.Abs(v.Left+v.Width-SystemParameters.WorkArea.Right)<20&&v.Top>=SystemParameters.WorkArea.Top&&v.Top<SystemParameters.WorkArea.Top+80,"primary work area top-right");
    Assert(Regex.IsMatch(StatusText(),@"最近发送\s+\d{2}:\d{2}:\d{2}")&&StatusText().Contains("等待"),"real timestamp and remaining time visible");
    Screen("status",v);
    Key(2);Spin(200);string stopped=StatusText();
    Assert(Shows("已暂停",3)&&stopped.Contains("剩余")&&u.engine.IsPaused,"manual pause reflects frozen waiting");
    Screen("paused",Status());Spin(390);
    Assert(stopped==StatusText()&&Command("events")=="","countdown and count freeze while paused");
    Key(2);OpenEditor();
    Await(()=>!u.engine.IsPaused,"worker resumed during a long delay");
    Assert(Get<TextBlock>("Status").Text.Contains("运行中")&&u.engine.Snapshot.Sent==3,
        "editor shows running before the next click");
    Await(()=>Shows("运行中",6),"resuming finishes wait under cover");
    Assert(Command("events")==gesture+gesture+gesture&&Popup()==null&&Prompt()==null,"still covered, next round received");
    Key(3);Await(()=>Shows("已停止",6)&&u.engine==null,"F9 total exactly six");
    Screen("ended",Status());
    Spin(4250);Assert(Status()==null,"summary disappears after four seconds");
    OpenEditor();
 }
 static void CheckShortcutDialog(){
    Exception error=null; bool seen=false;
    var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
    timer.Tick+=(o,e)=>{
       timer.Stop();
       var dialog=VisibleWindow("快捷键设置");
       try{
          Assert(dialog!=null,"shortcut settings opened");
          Screen("hotkeys",dialog);
          Action<string> press=n=>((Button)dialog.FindName(n)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
          press("Edit4");Key(1);
          Assert(((TextBlock)dialog.FindName("ShortcutMessage")).Foreground.ToString()=="#FFAD2336",
              "duplicate is explained in the dialog");
          press("Edit1");Key(4);
          press("SaveKeys");
          Assert(!dialog.IsVisible,"swapping two active shortcuts succeeds");
          seen=true;
       }catch(Exception ex){error=ex;if(dialog!=null)dialog.Close();}
    };
    timer.Start();Click("Shortcuts");timer.Stop();
    if(error!=null)throw error;
    Assert(seen&&Get<TextBlock>("FinishKey").Text=="F6"&&Get<TextBlock>("EmptyHead").Text.Contains("F7")&&
       u.P.Steps.Count==0&&u.engine==null,"recorded keystrokes only change shortcuts and refresh the empty state");
    var custom=new[]{"","Ctrl+Shift+K","Ctrl+Alt+F11","Ctrl+Shift+S","F10"};
    Assert(u.ApplyShortcuts(custom)==null&&Get<Button>("StopAll").ToolTip.ToString().Contains("Ctrl+Shift+S")
       &&Get<TextBlock>("FinishKey").Text=="F10","custom stop replaces F9 and buttons refresh");
    Screen("custom-keys",u.w);
    Click("BindTarget");Spin(80);
    Key(3);Spin(60);
    Assert(u.w.WindowState==WindowState.Minimized,"old stop registration is ignored after replacement");
    Key(7);Spin(80);
    Assert(u.w.WindowState!=WindowState.Minimized,"replacement stop exits picker");
    Assert(u.ApplyShortcuts(Hotkeys.Defaults)==null,"restore defaults");
 }
 static void Run(string location){
    string[] data=client.StandardOutput.ReadLine().Split(' ');
    IntPtr root=new IntPtr(Int64.Parse(data[0]));
    var pt=new System.Drawing.Point(Int32.Parse(data[1]),Int32.Parse(data[2]));
    var record=pt;
    var app=new Application(){ShutdownMode=ShutdownMode.OnExplicitShutdown};
    u=new MainApp(location,true);
    u.picker=()=>WindowTarget.PickAt(pt,root);
    u.w.ShowActivated=false;u.w.ShowInTaskbar=false;u.w.Show();Spin(100);
    Assert(Get<Button>("Shortcuts")!=null,"shortcut settings visible in editor");
    CheckShortcutDialog();
    u.w.Close();
    u=new MainApp(location,true);
    u.picker=()=>WindowTarget.PickAt(pt,root);
    u.capturePosition=t=>t.CaptureAt(record);
    u.fake=s=>{throw new Exception("legacy action in background");};
    u.w.ShowActivated=false;u.w.ShowInTaskbar=false;u.w.Show();Spin(160);
    Key(1);Key(2);Spin(70);
    Assert(u.P.Background&&u.P.Steps.Count==0&&u.engine==null,"unbound refuses F6/F8");
    Click("BindTarget");Spin(100);Key(1);Spin(100);
    Assert(u.P.ClientWidth==160&&u.P.Steps.Count==0&&u.w.WindowState==WindowState.Minimized,"bind does not capture");
    Key(1);Command("cover");Key(1);Spin(90);Key(3);Spin(120);
    Assert(u.P.Steps.Count==1&&u.P.Steps[0].X==40&&u.P.Steps[0].Y==35,"reject capture from cover");
    var cover=new IntPtr(Int64.Parse(Command("coverHandle")));
    u.picker=()=>WindowTarget.PickAt(pt,cover);
    CheckDifferentWindows();
    CheckSharedWindow();
    u.picker=()=>WindowTarget.PickAt(pt,root);
    SelectPlan(0);CheckForeground(pt);
    SelectPlan(0);u.library.Items.RemoveRange(1,3);
    Get<TextBox>("Delay").Text="200";
    Get<TextBox>("Rounds").Text="100";
    Key(2);
    Await(()=>u.engine!=null && u.engine.Snapshot.Sent>0,"first task dispatched");
    OpenEditor();
    Command("events");
    Spin(620);
    Assert(u.engine!=null && !u.engine.IsPaused && Command("events").Contains("child:201:"),
        "restoring the editor keeps background clicks going");
    Key(3);Await(()=>u.engine==null,"stop after restore");
    Command("events");OpenEditor();
    CheckCoverage("child:201:1:10,15|child:202:0:10,15|");
    Get<TextBox>("Amount").Text="4";Get<TextBox>("Rounds").Text="2";Get<TextBox>("Delay").Text="1700";
    Assert(Get<Button>("TryOne").IsEnabled,"trial enabled");
    Screen("bound",u.w);
    Command("move");var cursor=System.Windows.Forms.Cursor.Position;
    const string l="child:201:1:10,15|child:202:0:10,15|";
    Click("TryOne");Spin(200);var foreground=GetForegroundWindow();
    string before=OwnerTag(foreground);int checkCount=0;
    for(int n=0;n<30;n++){Spin(21);var tag=OwnerTag(GetForegroundWindow());if(tag=="runner"||tag=="target")checkCount++;}
    Console.WriteLine("focus start "+before+" end "+OwnerTag(GetForegroundWindow())+" target or runner foreground samples = "+checkCount);
    Assert(checkCount==0,"release focus after minimize");
    Assert(Command("events")==l&&u.engine==null&&u.w.WindowState==WindowState.Minimized,"trial sends one gesture while covered and moved");
    Assert(Shows("试点已发送",1),"summary resets for a new trial");
    Assert(u.P.Steps[0].Count==4&&u.P.Rounds==2&&u.P.Steps[0].AfterMs==1700,"trial settings preserved");
    Console.WriteLine("trial cursor equal = "+(cursor==System.Windows.Forms.Cursor.Position)+" foreground equal = "+(GetForegroundWindow()==foreground)+" main active = "+u.w.IsActive+" target foreground = "+(GetForegroundWindow()==root));
    Assert(GetForegroundWindow()!=root&&!u.w.IsActive,"trial does not activate target or main");
    OpenEditor();Get<TextBox>("Amount").Text="1";Get<TextBox>("Delay").Text="60000";
    Key(2);Spin(710);Assert(Command("events")==l,"ongoing session click");
    foreground=GetForegroundWindow();Command("min");Spin(540);
    Assert(Popup()!=null&&u.engine.IsPaused&&!Option(0).IsEnabled,"minimized during delay pauses with popup");
    Console.WriteLine("popup foreground unchanged = "+(GetForegroundWindow()==foreground)+" popup active = "+Popup().IsActive+" foreground group = "+OwnerTag(GetForegroundWindow()));
    Assert(!Popup().IsActive&&new System.Windows.Interop.WindowInteropHelper(Popup()).Handle!=GetForegroundWindow(),"popup did not activate");
    Assert(Shows("已暂停",1)&&StatusText().Contains("最小化"),"safety popup retained with status reason"); Screen("pausedSafety",Status());
    Screen("blocked",Popup());Key(2);Spin(70);Assert(Popup()!=null&&u.engine.IsPaused,"reject continue minimized");
    Command("restore");Spin(340);OptionClick(0);Spin(640);Assert(Popup()==null&&!u.engine.IsPaused,"explicit continue");
    Command("rename");Spin(500);Assert(Popup()!=null&&u.engine.IsPaused,"title change pauses");Command("restoreName");Key(2);Spin(640);
    Command("resize");Spin(500);Assert(Popup()!=null&&u.engine.IsPaused,"resize pauses");Command("restoreSize");Key(2);Spin(620);
    Command("removeCover");Command("replace");Spin(450);Assert(Popup()!=null&&!Option(0).IsEnabled,"replacement refused");
    root=new IntPtr(Int64.Parse(Command("handle")));
    OptionClick(1);Spin(60);Key(1);Spin(340);
    Assert(Popup()!=null&&Option(0).IsEnabled&&u.engine.IsPaused,"rebind needs confirmation");
    OptionClick(0);Spin(510);Key(3);Spin(300);
    Assert(u.engine==null&&Popup()==null&&Command("events")=="","F9 interrupts long wait without duplicate");
    OpenEditor();Get<TextBox>("Delay").Text="0";Get<TextBox>("Rounds").Text="1";
    Key(2);Spin(750);Assert(Command("events")=="new:201:1:40,35|new:202:0:40,35|","explicitly rebound target works");
    OpenEditor();
    var original=new Plan{Rounds=3};
    original.Steps.Add(new ClickStep{X=pt.X,Y=pt.Y,Count=3,IntervalMs=87});
    original.Steps.Add(new ClickStep{X=pt.X+300,Y=pt.Y,Count=1});
    u.library.Items.Add(new NamedPlan{Title="旧测试方案",Data=original});
    SelectPlan(1);
    Click("BindTarget");
    Assert(u.w.WindowState==WindowState.Minimized,"picker opened before conversion");
    Command("hide");Command("show");
    Await(()=>WindowFromPoint(pt)==root,"replacement visible before conversion");
    Key(1);
    Assert(Get<TextBlock>("Status").Text.Contains("第 2 步无法转换"),"conversion rejects the invalid second step");
    Key(3);Spin(140);
    Assert(u.library.Items.Count==2&&u.P==original&&original.Steps[0].X==pt.X,"conversion transactional on failure");
    original.Steps[1].X=pt.X+12;
    Click("BindTarget");
    Assert(u.w.WindowState==WindowState.Minimized,"picker opened before retry");
    Command("hide");Command("show");
    Await(()=>WindowFromPoint(pt)==root,"replacement visible before retry");
    Key(1);Spin(140);
    if(!u.P.Background)Console.WriteLine("Conversion retry: "+Get<TextBlock>("Status").Text);
    Assert(u.library.Items.Count==3&&u.P.Background&&u.P.Steps[1].X==52&&!original.Background&&original.Steps[1].X==pt.X+12&&u.P.Steps[0].IntervalMs==87&&u.P.Rounds==3,"conversion preserves old scheme and timing");
    u.Save();u.w.Close();Spin(80);
    Assert(!File.ReadAllText(location).Contains("PointRunnerTest"),"title not persisted");
    u=new MainApp(location,true);
    u.w.ShowActivated=false;u.w.ShowInTaskbar=false;u.w.Show();Spin(90);
    Key(2);Spin(570);
    Assert(!Get<Button>("TryOne").IsEnabled&&u.P.Background&&u.P.Steps.Count==2&&u.engine==null&&Command("events")=="","restart needs explicit rebind");
 }
 [STAThread]static int Main(){
    string location=Path.GetFullPath(@"test\bound-"+Guid.NewGuid().ToString("N")+".xml");
    var info=new ProcessStartInfo(Path.GetFullPath(@"test\WindowTests.exe"),"serve"){WindowStyle=ProcessWindowStyle.Hidden,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true};
    using(client=Process.Start(info)){
      try{Run(location);Console.WriteLine("BOUND PASS");return 0;}
      catch(Exception ex){Console.WriteLine(ex);return 1;}
      finally{
        if(u!=null)u.w.Close();
        if(!client.HasExited)client.StandardInput.Close();
        client.WaitForExit(2500);
        if(File.Exists(location+".hotkeys.ini"))File.Delete(location+".hotkeys.ini");
        if(File.Exists(location))File.Delete(location);
        if(File.Exists(location+".bak"))File.Delete(location+".bak");
      }
    }
 }
}
