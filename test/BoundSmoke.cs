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
    Key(2);Await(()=>Shows("运行中",6),"resuming finishes wait under cover");
    Assert(Command("events")==gesture+gesture+gesture&&Popup()==null&&Prompt()==null,"still covered, next round received");
    Key(3);Await(()=>Shows("已停止",6)&&u.engine==null,"F9 total exactly six");
    Screen("ended",Status());
    Spin(4250);Assert(Status()==null,"summary disappears after four seconds");
    OpenEditor();
 }
 static void Run(string location){
    string[] data=client.StandardOutput.ReadLine().Split(' ');
    IntPtr root=new IntPtr(Int64.Parse(data[0]));
    var pt=new System.Drawing.Point(Int32.Parse(data[1]),Int32.Parse(data[2]));
    var record=pt;
    var app=new Application(){ShutdownMode=ShutdownMode.OnExplicitShutdown};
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
    typeof(MainApp).GetMethod("SelectPlan",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(u,new object[]{1});
    Click("BindTarget");Spin(80);Key(1);Key(3);Spin(140);
    Assert(u.library.Items.Count==2&&u.P==original&&original.Steps[0].X==pt.X,"conversion transactional on failure");
    original.Steps[1].X=pt.X+12;
    Click("BindTarget");Spin(80);Key(1);Spin(140);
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
        if(File.Exists(location))File.Delete(location);
        if(File.Exists(location+".bak"))File.Delete(location+".bak");
      }
    }
 }
}
