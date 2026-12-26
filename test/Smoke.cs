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
using PointRunner;
class Smoke {
 static MainApp u;
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 static void Key(int id){SendMessage(u.hwnd,0x312,new IntPtr(id),IntPtr.Zero);}
 static void Assert(bool pass,string name){if(!pass)throw new Exception("FAIL "+name);Console.WriteLine("OK "+name);}
 static void RunFailingStep(){
   Key(2);
   var limit=Stopwatch.StartNew();
   while(u.w.WindowState==WindowState.Minimized && limit.ElapsedMilliseconds<4000)Spin(35);
 }
 static void Spin(int ms){
   DispatcherFrame f=new DispatcherFrame();
   var t=new DispatcherTimer(){Interval=TimeSpan.FromMilliseconds(ms)};
   t.Tick+=(o,e)=>{t.Stop();f.Continue=false;};
   t.Start();Dispatcher.PushFrame(f);
 }
 static T Get<T>(string name) where T:FrameworkElement {return (T)u.w.FindName(name);}
 static void Click(string b){var c=Get<Button>(b); c.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 static void Screen(string name,Window dialog=null){
   var window=dialog??u.w;
   window.UpdateLayout();Spin(100);var v=(FrameworkElement)window.Content;
   var canvas=new RenderTargetBitmap((int)v.ActualWidth,(int)v.ActualHeight,96,96,PixelFormats.Pbgra32);
   canvas.Render(v);
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(canvas));
   using(var f=File.Create("test\\"+name+".png"))png.Save(f);
 }
 static void Modal(string key,string content,Action<Window> interact=null){
   var d=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
   Exception fail=null;bool seen=false;
   d.Tick+=(s,e)=>{
    d.Stop();
    var dialog=Application.Current.Windows.Cast<Window>().FirstOrDefault(x=>x.IsVisible&&x!=u.w&&x.Owner==u.w);
    if(dialog==null){fail=new Exception("No dialog");return;}
    try{
      if(interact!=null){
        interact(dialog);
        if(dialog.IsVisible)throw new Exception("dialog stayed open");
      }else if(key=="Order"){
        var panel=(DockPanel)dialog.Content;
        var text=((TextBox)panel.Children[panel.Children.Count-1]).Text;
        if(!text.Contains("A ×3") || !text.Contains("点位 D"))throw new Exception("preview did not include group/range");
        dialog.Close();
      }else{
        var panel=(StackPanel)dialog.Content;
        ((TextBox)panel.Children[1]).Text=content;
        var ok=(Button)((StackPanel)panel.Children[3]).Children[1];
        ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(dialog.IsVisible)throw new Exception("dialog validation failed");
      }
      seen=true;
    }catch(Exception ex){fail=ex;if(dialog.IsVisible)dialog.Close();}
   };
   d.Start();Click(key);d.Stop();if(fail!=null)throw fail;
   Assert(seen,"dialog "+key);
 }
 static void CheckLoopDialog(){
   u.Refresh(0,0);
   Modal("Group","",dialog=>{
     var first=dialog.FindName("LoopFirst") as ListBox;
     var last=dialog.FindName("LoopLast") as ListBox;
     var count=dialog.FindName("LoopCount") as TextBox;
     var save=dialog.FindName("LoopApply") as Button;
     Assert(first!=null&&last!=null&&count!=null&&save!=null,"choose loop endpoints from one selected step");
     Assert(first.SelectedIndex==0&&last.SelectedIndex==0,"single-step default range");
     first.SelectedIndex=1;
     Assert(!save.IsEnabled,"reversed range blocked");
     last.SelectedIndex=2;
     count.Text="1";
     Assert(!save.IsEnabled,"invalid repeat blocked");
     ((Button)dialog.FindName("LoopPlus")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     Assert(save.IsEnabled&&count.Text=="2","adjust repeats with mouse");
     save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   });
   Assert(u.P.Steps[0].Group==0&&u.P.Steps[1].Group>0&&u.P.Steps[2].Repeat==2&&u.P.Steps[3].Group==0,
          "only B-C grouped without Shift");
   u.Refresh(2,2);
   Modal("Group","",dialog=>{
     Assert(((ListBox)dialog.FindName("LoopFirst")).SelectedIndex==1&&
            ((ListBox)dialog.FindName("LoopLast")).SelectedIndex==2,"one member opens the entire group");
     ((TextBox)dialog.FindName("LoopCount")).Text="4";
     ((ListBox)dialog.FindName("LoopLast")).SelectedIndex=3;
     Assert(!((Button)dialog.FindName("LoopApply")).IsEnabled,"overlap blocked");
     ((Button)dialog.FindName("LoopCancel")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   });
   Assert(u.P.Steps[2].Repeat==2&&u.P.Steps[3].Group==0,"cancel preserves loop");
   u.Refresh(1,2);
   Modal("Group","",dialog=>{
     ((TextBox)dialog.FindName("LoopCount")).Text="3";
     Screen("loop",dialog);
     ((Button)dialog.FindName("LoopApply")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   });
   Assert(u.P.Steps[1].Group>0&&u.P.Steps[2].Repeat==3,"B-C loop");
 }
 [STAThread]public static int Main(){
   string location=Path.Combine(Path.GetFullPath("test"),"smoke-"+Guid.NewGuid().ToString("N")+".xml");
   try{
    var app=new Application(){ShutdownMode=ShutdownMode.OnExplicitShutdown};
    using(var locked=new FileStream(location,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
       u=new MainApp(location,true);
       u.w.ShowActivated=false;u.w.ShowInTaskbar=false;u.w.Show();Spin(80);
       Assert(Get<TextBlock>("SaveStatus").Text.Contains("只读")&&!Get<Button>("New").IsEnabled&&
          !Get<Button>("Go").IsEnabled&&!Get<Grid>("EditZone").IsEnabled,"locked file opens read-only and cannot play a stale plan");
       u.w.Close();
    }
    File.Delete(location);
    u=new MainApp(location,true);
    var history=new List<int>();
    u.fake=s=>{lock(history)history.Add(s.X);};
    u.w.ShowActivated=false;u.w.ShowInTaskbar=false;u.w.Show();Spin(140);
    Screen("blank");
    Assert(u.P.Steps.Count==0,"empty startup");
    Assert(u.P.Background,"default background");
    u.P.Background=false;u.Refresh(0,0);
    Click("Capture");Spin(100);Key(1);Key(1);Key(1);Key(1);Key(3);Spin(100);
    Assert(u.P.Steps.Count==4&&history.Count==0&&u.w.WindowState!=WindowState.Minimized,"F6 capture x4, F9 return");
    for(int i=0;i<4;i++){
      u.rows.SelectedIndex=i;
      Get<TextBox>("CoordX").Text=(100+i).ToString();
      Get<TextBox>("CoordY").Text=(300+30*i).ToString();
      Get<TextBox>("StepName").Text="点位 "+(char)(65+i);
      Get<TextBox>("Delay").Text="55";
    }
    u.rows.SelectedIndex=0;
    Get<TextBox>("CoordX").Clear();
    u.rows.SelectedIndex=1;Key(2);Spin(60);
    Assert(u.engine==null&&u.w.WindowState!=WindowState.Minimized&&u.rows.SelectedIndex==0&&Get<TextBox>("CoordX").Text==""&&history.Count==0,
        "invalid coordinates block row switches and prevent stale clicks");
    Get<TextBox>("CoordX").Text="100";
    u.rows.SelectedItems.Add(u.rows.Items[1]);
    Assert(u.rows.SelectedItems.Count==2,"multi-selection works after correction");
    u.Refresh(0,0);
    Get<RadioButton>("Right").IsChecked=true;
    Get<TextBox>("Amount").Text="2";
    Get<TextBox>("Gap").Text="90";
    Get<TextBox>("Rounds").Text="2";
    u.rows.SelectedIndex=2;Get<RadioButton>("Double").IsChecked=true;
    Assert(u.P.Steps[0].Button==1&&u.P.Steps[2].Button==2&&u.P.Steps[0].Count==2&&u.P.Rounds==2,"step controls and rounds");
    CheckLoopDialog();Modal("Order","");
    u.Refresh(1,1);Spin(140);Screen("loaded");
    u.Save();
    string warning;
    var lib=Plans.Load(location,out warning);
    Assert(warning==null&&lib.Items[0].Data.Steps[1].Repeat==3,"saved and restored");
    Click("Dup");Assert(u.P.Steps.Count==5,"duplicate");
    Click("Remove");Assert(u.P.Steps.Count==4,"remove");
    u.rows.SelectedIndex=0;Click("Down");Click("Up");Assert(u.P.Steps[0].X==100,"reorder");
    u.rows.SelectedIndex=0;Get<TextBox>("CoordX").Text="-9999999";Key(2);Spin(50);
    Assert(Get<TextBlock>("Status").Text.Contains("屏幕") && history.Count==0,"off-screen abort");
    Get<TextBox>("CoordX").Text="100";
    Key(2);Spin(80);Key(3);Spin(100);Assert(history.Count==0,"F9 cancels before start");
    Key(2);Spin(530);Key(2);Spin(50);int paused=history.Count;
    Assert(u.engine!=null&&u.engine.IsPaused&&paused>0,"F8 pause");
    Spin(200);Assert(history.Count==paused,"frozen during pause");
    Key(2);Spin(2200);
    string seq=String.Join(",",history.Select(z=>z-100));
    Assert(seq=="0,0,1,2,1,2,1,2,3,0,0,1,2,1,2,1,2,3"&&u.w.WindowState!=WindowState.Minimized,"F8 resume, exact order x2 and return: "+seq);
    Get<CheckBox>("Forever").IsChecked=true;Get<TextBox>("Delay").Text="60000";
    Key(2);Spin(650);Key(3);Spin(180);Assert(u.engine==null && u.w.WindowState!=WindowState.Minimized,"F9 cancels 60s delay");
    Modal("New","第二个测试方案");Assert(u.P.Steps.Count==0&&u.library.Items.Count==2&&u.P.Background,"new plan");
    u.Save();var back=Plans.Load(location,out warning);
    Assert(back.Items.Count==2 && back.Selected==1 && back.Items[0].Data.Steps.Count==4,"restore two profiles");
    typeof(MainApp).GetMethod("SelectPlan",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(u,new object[]{0});
    Assert(u.rows.Items.Count==4 && u.P.Forever,"switch back to saved plan");
    u.fake=s=>{
       u.w.Dispatcher.Invoke(new Action(()=>Key(3)));
       throw new InvalidOperationException("鼠标按键释放失败");
    };
    RunFailingStep();
    Assert(u.engine==null && Get<TextBlock>("Status").Text.Contains("鼠标按键释放失败"),
        "F9 during delivery preserves the error in the editor");
    // Simulate a pre-existing shortcut conflict without reserving global hotkeys.
    typeof(MainApp).GetField("hotProblem",BindingFlags.Instance|BindingFlags.NonPublic)
        .SetValue(u,"热键已被占用： F6");
    u.fake=s=>{throw new InvalidOperationException("系统未接受模拟点击");};
    RunFailingStep();
    Assert(u.engine==null && Get<TextBlock>("Status").Text.Contains("系统未接受模拟点击"),
        "a shortcut warning does not hide an action failure");
    Console.WriteLine("UI PASS");return 0;
   }catch(Exception ex){Console.WriteLine(ex.ToString());return 1;}
   finally{if(u!=null)u.w.Close();if(File.Exists(location))File.Delete(location);if(File.Exists(location+".bak"))File.Delete(location+".bak");}
 }
}