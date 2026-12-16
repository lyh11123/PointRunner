using System;
using System.IO;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Forms=System.Windows.Forms;
using G=System.Drawing;

namespace PointRunner {
 public class Row : INotifyPropertyChanged {
    public ClickStep Value;
    public int Index, Label;
    public string Caption {get{return String.IsNullOrWhiteSpace(Value.Name)?"点位 "+(Index+1):Value.Name;}}
    public string Number {get{return (Index+1).ToString("00");}}
    public string Position {get{return "X "+Value.X+"   Y "+Value.Y;}}
    public string Kind {get{return new[]{"左键","右键","双击"}[Value.Button];}}
    public string Times {get{return Value.Count+" 次";}}
    public static string Sec(int ms){ return (ms/1000.0).ToString("0.###")+" 秒"; }
    static string TimeText(int ms){ return ms<1000 ? ms+" ms":Sec(ms); }
    public string Interval {get{return Value.Count==1 ? "—" : TimeText(Value.IntervalMs);}}
    public string Wait {get{return TimeText(Value.AfterMs);}}
    public string Band {get{return Label==0?"Transparent":Label%2==1 ? "#D8F1EA":"#DFE9FB";}}
    public string GroupText {get{return Value.Group==0?"—":(Label<27?((char)(64+Label)).ToString():"组"+Label)+" ×"+Value.Repeat;}}
    public string Tip {get;set;}
    public event PropertyChangedEventHandler PropertyChanged;
    public void Refresh(){if(PropertyChanged!=null)PropertyChanged(this,new PropertyChangedEventArgs(""));}
 }
 internal sealed partial class MainApp {
    const string Caption="多点连点器";
    internal Window w;
    readonly string path;
    internal Library library;
    internal Plan P {get{return library.Items[library.Selected].Data;}}
    T E<T>(string key) where T:FrameworkElement{return (T)w.FindName(key);}
    TextBox Box(string key){return E<TextBox>(key);}
    Button Btn(string key){return E<Button>(key);}
    TextBlock Txt(string key){return E<TextBlock>(key);}
    internal ListBox rows;
    Row editingRow;
    List<Row> lines=new List<Row>();
    CheckBox forever;
    volatile bool closed;
    bool quiet, dirty, modal, invalid, badRounds;
    bool recording; int recapture=-1, recorded;
    bool h6,h8,h9;
    string finishKey="F7";
    string FinishHint { get { return finishKey=="任务栏"?"从任务栏返回":"按 "+finishKey+" 返回"; } }
    Window hud; TextBlock hudText;
    DispatcherTimer saveTimer=new DispatcherTimer();
    static readonly Brush Muted=Paint("#536678"), Dark=Paint("#1B2D40"), Teal=Paint("#086E64"), Red=Paint("#AD2336");
    static readonly Brush Good=Paint("#CCD6E0");
    static Brush Paint(string s){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(s);b.Freeze();return b;}
    string hotProblem="";
    internal IntPtr hwnd;
    int[] hotcodes={0x75,0x77,0x78,0x76};
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hWnd,int id,uint mod,uint key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hWnd,int id);
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int value);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
    static string[] actionNames={"Left","Right","Double"};
    static string[] keys={"StepName","CoordX","CoordY","Amount","Gap","Delay","Rounds"};
    internal Action<ClickStep> fake=null;
    public MainApp(string settings, bool testing=false){
       path=settings;testingMode=testing;
       string warning;
       library=Plans.Load(path,out warning);
       using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
          w=(Window)XamlReader.Load(s);
       rows=E<ListBox>("Steps");
       forever=E<CheckBox>("Forever");
       var area=SystemParameters.WorkArea;
       if(area.Width<980 || area.Height<750){
          var content=(UIElement)w.Content; w.Content=null;
          ((FrameworkElement)content).Width=1050;((FrameworkElement)content).Height=778;
          w.Content=new Viewbox{Stretch=Stretch.Uniform,Child=content};
          w.MinWidth=540;w.MinHeight=380;
       }
       w.Width=Math.Min(w.Width,area.Width);w.Height=Math.Min(w.Height,area.Height);
       rows.SelectionChanged+=(o,e)=>{
          if(quiet)return;
          // Inspect replaces the text boxes. Never discard a pending invalid
          // value and silently arm a stale coordinate when the selection changes.
          if(invalid&&editingRow!=null){
             quiet=true;
             try{rows.UnselectAll();rows.SelectedItem=editingRow;}
             finally{quiet=false;}
             Note("请先修正当前步骤标红的数值，再切换步骤。",true);
             return;
          }
          Inspect();
       };
       foreach(string k in keys)Box(k).TextChanged+=(o,e)=>Changed();
       foreach(string k in actionNames)E<RadioButton>(k).Checked+=(o,e)=>Changed();
       forever.Checked+=(o,e)=>Changed();forever.Unchecked+=(o,e)=>Changed();
       Bind("Choose",ChoosePlan);Bind("More",Other);
       Bind("Order",PreviewOrder);Bind("New",()=>Create(false));Bind("Help",Help);
       Bind("Add",()=>AddPoint(true));Bind("Capture",()=>Capture(false));Bind("Retake",()=>Capture(true));
       Bind("Group",SetGroup);Bind("Ungroup",Ungroup);
       Bind("Up",()=>Move(-1));Bind("Down",()=>Move(1));Bind("Dup",Duplicate);Bind("Remove",Remove);
       SetupTargets();Bind("Go",Toggle);Bind("Stop",Stop);Bind("StopAll",StopAll);Bind("Tasks",TaskMenu);
       saveTimer.Interval=TimeSpan.FromMilliseconds(350);
       saveTimer.Tick+=(o,e)=>Save();
       w.SourceInitialized+=(o,e)=>{
          if(library.SaveBlockReason!=null)return;
          hwnd=new WindowInteropHelper(w).Handle;
          HwndSource.FromHwnd(hwnd).AddHook(Hook);
          if(testing){h6=h8=h9=true;ConfigureCaptureKey(mod=>true);}else Register();
          UpdateTarget();
       };
       w.StateChanged+=(o,e)=>{
         if(w.WindowState==WindowState.Minimized || closed)return;
         if(picking){ExitCapture();return;}
         if(recording){EndCapture();return;}
         var j=Current;
         if(j!=null&&!j.Runtime.Background&&!j.Paused)Pause(j,"切回编辑器");
         if(hud!=null)hud.Hide();
       };
       w.Closing+=(o,e)=>{
         closed=true;ShutdownJobs();EndTargets();saveTimer.Stop();
         if(hud!=null)hud.Close();
         if(!testing && hwnd!=IntPtr.Zero)for(int i=1;i<=hotcodes.Length;i++)UnregisterHotKey(hwnd,i);
         Save();
       };
       SelectPlan(library.Selected);
       if(library.SaveBlockReason!=null){
          Txt("SaveStatus").Text="只读 · 请重开";
          Txt("SaveStatus").Foreground=Red;
          Txt("SaveStatus").ToolTip=library.SaveBlockReason;
       }
       if(!String.IsNullOrEmpty(warning))Note(warning,true);
       else Note(P.Background?"就绪  ·  先绑定窗口，选好点位后可试点一次。":"原方案已保留。点「转为后台副本」或新建方案即可使用后台模式。");
    }
    void Bind(string key,Action code){Btn(key).Click+=(o,e)=>{if(!modal)code();};}
    internal void ConfigureCaptureKey(Func<uint,bool> register){
       const uint noRepeat=0x4000, shift=0x0004;
       finishKey=register(noRepeat)?"F7":register(noRepeat|shift)?"Shift+F7":"任务栏";
       Txt("FinishKey").Text=finishKey;
       Btn("Capture").ToolTip="收起窗口后，每按一次 F6 记录一个点，"+FinishHint+"。";
    }
    void Register(){
       h6=RegisterHotKey(hwnd,1,0x4000,(uint)hotcodes[0]);
       h8=RegisterHotKey(hwnd,2,0x4000,(uint)hotcodes[1]);
       h9=RegisterHotKey(hwnd,3,0x4000,(uint)hotcodes[2]);
       ConfigureCaptureKey(mods=>RegisterHotKey(hwnd,4,mods,(uint)hotcodes[3]));
       if(!h6||!h8||!h9){
          hotProblem="热键已被占用："+(!h6?" F6":"")+(!h8?" F8":"")+(!h9?" F9":"")+"。请关闭冲突软件后重新打开。";
          Note(hotProblem,true); Btn("Capture").IsEnabled=h6&&h9;
          Btn("Retake").IsEnabled=h6&&h9&&rows.SelectedItems.Count==1;
       }
    }
    IntPtr Hook(IntPtr wnd,int m,IntPtr a,IntPtr b,ref bool handled){
       if(closed)return IntPtr.Zero;
       if(m==0x312){
          handled=true;
          if(!modal||a.ToInt32()==3)OnKey(a.ToInt32());
       } else if(m==0x8000+624) {
          handled=true;
          if(!closed && !modal)ShowEditor();
       }
       return IntPtr.Zero;
    }
    internal void OnKey(int key){
       if(key==3){StopAll();return;}
       if(key==4){ExitCapture();return;}
       if(picking){if(key==1)PickNow();return;}
       if(key==2 && !recording)Toggle();
       if(key==1 && !active)AddPoint(false);
    }
    void Note(string s,bool issue=false){

       var t=Txt("Status");t.Text=issue||String.IsNullOrEmpty(hotProblem)?s:hotProblem;
       t.ToolTip=t.Text;t.Foreground=issue||hotProblem!=""?Red:Muted;
    }
    void Mark(){
       dirty=true;saveTimer.Stop();saveTimer.Start();
       Txt("SaveStatus").Text="保存中…";
    }
    internal void Save(){
       saveTimer.Stop(); if(!dirty)return;
       try{Plans.Save(path,library);dirty=false;Txt("SaveStatus").Text="已保存到本机";Txt("SaveStatus").ToolTip=path;Txt("SaveStatus").Foreground=Muted;}
       catch(Exception ex){Txt("SaveStatus").Text="未能保存";Txt("SaveStatus").ToolTip=ex.Message;Txt("SaveStatus").Foreground=Red;
          Note("无法保存方案，请检查目录写入权限。"+ex.Message,true);}
    }
    void SelectPlan(int i){
       library.Selected=i;
       Txt("ProfileTitle").Text=library.Items[i].Title;
       quiet=true;Box("Rounds").Text=P.Rounds.ToString();forever.IsChecked=P.Forever;Box("Rounds").IsEnabled=!P.Forever;
       Box("Rounds").BorderBrush=Good;badRounds=false;quiet=false;
       Refresh(0,0);SetState();ShowPlanStatus();
    }
    internal void Refresh(int first,int last){
       quiet=true;
       lines=new List<Row>();
       int grp=0;
       for(int i=0;i<P.Steps.Count;i++){
          var v=P.Steps[i];
          if(v.Group>0 && (i==0||P.Steps[i-1].Group!=v.Group))grp++;
          var r=new Row{Index=i,Value=v,Label=v.Group==0?0:grp};
          r.Tip=v.Group==0?"未设置循环":"此组按顺序共执行 "+v.Repeat+" 遍。";
          lines.Add(r);
       }
       rows.ItemsSource=lines;
       if(lines.Count>0){
          first=Math.Max(0,Math.Min(lines.Count-1,first));last=Math.Max(first,Math.Min(lines.Count-1,last));
          rows.SelectedIndex=first;
          for(int i=first+1;i<=last;i++)rows.SelectedItems.Add(lines[i]);
          rows.ScrollIntoView(lines[last]);
       }
       Txt("StepCount").Text=lines.Count.ToString();Btn("Order").IsEnabled=lines.Count!=0;
       E<Grid>("Empty").Visibility=lines.Count>0?Visibility.Collapsed:Visibility.Visible;
       quiet=false; Inspect(); Estimate();
    }
    bool Range(out int lo,out int hi){
       lo=rows.Items.Count;hi=-1;
       foreach(Row r in rows.SelectedItems){lo=Math.Min(lo,r.Index);hi=Math.Max(hi,r.Index);}
       return hi>=lo && hi-lo+1==rows.SelectedItems.Count;
    }
    void Inspect(){
       int lo,hi;bool good=Range(out lo,out hi);
       bool one=good&&lo==hi;
       quiet=true; invalid=false;
       E<StackPanel>("Inspector").IsEnabled=one;
       Btn("Retake").IsEnabled=one&&(h6&&h9||hwnd==IntPtr.Zero);
       Btn("Remove").IsEnabled=Btn("Dup").IsEnabled=Btn("Group").IsEnabled=good;
       Btn("Up").IsEnabled=good&&lo>0;Btn("Down").IsEnabled=good&&hi<lines.Count-1;
       Btn("Ungroup").IsEnabled=good&&P.Steps[lo].Group>0&&P.Steps[lo].Group==P.Steps[hi].Group;
       Txt("HeadStep").Text=one?"步骤 "+(lo+1):rows.SelectedItems.Count>1?"已选 "+rows.SelectedItems.Count+" 步":"步骤设置";
       editingRow=one?lines[lo]:null;
       var v=one?P.Steps[lo]:new ClickStep();
       Box("StepName").Text=one?v.Name:"";Box("CoordX").Text=one?v.X.ToString():"";Box("CoordY").Text=one?v.Y.ToString():"";
       Box("Amount").Text=v.Count.ToString();Box("Gap").Text=v.IntervalMs.ToString();Box("Delay").Text=v.AfterMs.ToString();
       E<RadioButton>(actionNames[v.Button]).IsChecked=true;
       foreach(string k in keys)if(k!="Rounds")Box(k).BorderBrush=Good;
       Txt("GapS").Text=Row.Sec(v.IntervalMs);Txt("DelayS").Text=Row.Sec(v.AfterMs);
       quiet=false;
       Tips();UpdateTarget();
    }
    void Tips(){
       int l,r;bool g=Range(out l,out r);
       string msg="按住 Shift 选择连续步骤，再点「局部循环」设置重复次数。";
       if(!g&&rows.SelectedItems.Count>0)msg="请选择相邻的步骤。点击第一行，再按住 Shift 点最后一行。";
       else if(g && P.Steps[l].Group>0 && P.Steps[l].Group==P.Steps[r].Group){
          int id=P.Steps[l].Group;
          while(l>0&&P.Steps[l-1].Group==id)l--;
          while(r+1<lines.Count&&P.Steps[r+1].Group==id)r++;
          msg="第 "+(l+1)+" 至 "+(r+1)+" 步为一组，共执行 "+P.Steps[l].Repeat+" 遍。选中组内一步即可修改循环。";
       } else if(g&&l!=r)msg="已选第 "+(l+1)+" 至 "+(r+1)+" 步。点击「局部循环」设置整段执行次数。";
       else if(g)msg="同一点执行多次才使用点击间隔。最后一次完成后，只等待本步设定的时长。";
       Txt("Tip").Foreground=invalid?Red:Muted;
       Txt("Tip").Text=invalid?"请修正标红的值。次数 1–999999，间隔 1–3600000，等待 0–3600000 毫秒。":msg;
    }
    bool Read(string k,int min,int max,out int value){
       var box=Box(k);bool ok=Int32.TryParse(box.Text.Trim(),out value)&&value>=min&&value<=max;
       box.BorderBrush=ok?Good:Red;return ok;
    }
    void Changed(){
       if(quiet||closed)return;
       int n;
       P.Forever=forever.IsChecked==true;Box("Rounds").IsEnabled=!P.Forever;
       badRounds=!Read("Rounds",1,999999,out n);
       if(!badRounds)P.Rounds=n;
       if(badRounds&&P.Forever){quiet=true;Box("Rounds").Text=P.Rounds.ToString();quiet=false;badRounds=false;Box("Rounds").BorderBrush=Good;}
       if(rows.SelectedItems.Count==1){
          Row rr=(Row)rows.SelectedItem;
          int x,y,ct,gap,after;
          bool ok=Read("CoordX",-99999999,99999999,out x)&Read("CoordY",-99999999,99999999,out y)&Read("Amount",1,999999,out ct)&Read("Gap",1,3600000,out gap)&Read("Delay",0,3600000,out after);
          if(invalid&&ok&&!badRounds)Note("当前步骤已更新。");
          invalid=!ok;
          if(ok){
             var st=rr.Value;
             st.X=x;st.Y=y;st.Count=ct;st.IntervalMs=gap;st.AfterMs=after;st.Name=Box("StepName").Text;
             st.Button=E<RadioButton>("Double").IsChecked==true?2:E<RadioButton>("Right").IsChecked==true?1:0;
             rr.Refresh();
          }
          Txt("GapS").Text=(gap>=1&&gap<=3600000)?Row.Sec(gap):"—";Txt("DelayS").Text=(after>=0&&after<=3600000)?Row.Sec(after):"—";
          Tips();
       }
       if(!invalid&&!badRounds) Mark();
       Estimate();
    }
    void Estimate(){
       double count=0;
       foreach(ClickStep v in P.Steps)count+=(double)v.Repeat*v.Count;
       Txt("Estimate").Text=badRounds?"请设置有效轮数":count==0?"":("每轮 "+count.ToString("N0")+" 次动作");
    }

    bool Ready(){
       if(library.SaveBlockReason!=null){Note(library.SaveBlockReason,true);return false;}
       if(invalid||badRounds){Note("请修正标红的数值，整套循环应为 1 到 999999 轮。",true);if(w.WindowState==WindowState.Minimized)ShowEditor();return false;}
       return true;
    }
    void ChangeRows(int a,int b,string info){Refresh(a,b);Mark();Note(info);}
    internal void AddPoint(bool manual){
       if(active||!Ready())return;
       G.Point pos;
       if(P.Background){
          if(!CanRecord())return;
          WindowTarget t=SelectedTarget;
          try{pos=manual?new G.Point(t.Width/2,t.Height/2):capturePosition(t);}
          catch(Exception ex){Message(ex.Message);return;}
       }else{
          pos=Forms.Cursor.Position;
          if(manual){
             var a=Forms.Screen.FromPoint(pos).Bounds;
             pos=new G.Point(a.Left+a.Width/2,a.Top+a.Height/2);
          }
       }
       int ix=recapture;
       if(ix>=0){
          ClickStep v=P.Steps[ix];v.X=pos.X;v.Y=pos.Y;
       }else{
          ix=P.Steps.Count;
          int number=ix+1;while(P.Steps.Any(v=>v.Name=="点位 "+number))number++;
          P.Steps.Add(new ClickStep{X=pos.X,Y=pos.Y,Name="点位 "+number});
       }
       string msg="第 "+(ix+1)+" 步   ·   X "+pos.X+"   Y "+pos.Y;
       ChangeRows(ix,ix,manual?"已添加中心点，请在右侧输入坐标。":msg+"   已记录");
       if(recording){
          recorded++;
          if(recapture>=0){EndCapture();Note(msg+"   已更新");}
          else Overlay("已记录 "+recorded+" 个点   ·   "+msg+"      F6 继续    "+FinishHint+"    F9 全停");
       }
       if(manual){Box("CoordX").Focus();Box("CoordX").SelectAll();}
    }
    void Move(int d){
       int a,b;if(!Ready()||!Range(out a,out b))return;
       int next=Plans.Move(P,a,b,d);
       if(next<0){Note("不能拆开已有循环。请选中整组移动，或先取消循环。",true);return;}
       ChangeRows(next,next+b-a,"已调整顺序。");
    }
    void Duplicate(){
       int a,b;if(!Ready()||!Range(out a,out b))return;
       int next=Plans.Duplicate(P,a,b);
       if(next<0){Note("请完整选中跨越的循环后再复制。",true);return;}
       ChangeRows(next,next+b-a,"已复制选中的步骤。");
    }
    void Remove(){
       int a,b;if(!Ready()||!Range(out a,out b))return;
       if(b>a && !Confirm("确定删除第 "+(a+1)+" 至第 "+(b+1)+" 步？"))return;
       Plans.Remove(P,a,b);ChangeRows(a,a,"已删除选中的步骤。");
    }
    void SetGroup(){
       int a,b;if(!Ready()|| !Range(out a,out b))return;
       int id=P.Steps[a].Group;
       if(id>0 && P.Steps[b].Group==id) {
          while(a>0 && P.Steps[a-1].Group==id)a--;
          while(b+1<lines.Count && P.Steps[b+1].Group==id)b++;
       }
       string v=Ask("局部循环","第 "+(a+1)+" 至 "+(b+1)+" 步一共执行几遍？（含第一遍）",
          (id>0?P.Steps[a].Repeat:3).ToString(),true);
       if(v==null)return;
       string error=Plans.SetGroup(P,a,b,Int32.Parse(v));
       if(error!=null){Note(error,true);return;}
       ChangeRows(a,b,"已设置局部循环，共执行 "+v+" 遍。");
    }
    void Ungroup(){
       int a,b;if(!Ready()||!Range(out a,out b))return;
       Plans.Ungroup(P,a);ChangeRows(a,b,"已取消该组循环，保留原有步骤。");
    }
    void Menu(Button src,List<KeyValuePair<string,Action>> actions){
       var m=new ContextMenu{PlacementTarget=src,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,
          MinWidth=190,FontFamily=w.FontFamily,FontSize=13,MaxHeight=420};
       foreach(var kv in actions){
          var mi=new MenuItem{Header=kv.Key,Padding=new Thickness(10,6,12,6)};
          var fn=kv.Value;
          mi.Click+=(o,e)=>{m.IsOpen=false;modal=false;fn();};m.Items.Add(mi);
       }
       m.Closed+=(o,e)=>modal=false;
       modal=true;m.IsOpen=true;
    }
    void ChoosePlan(){
       var items=new List<KeyValuePair<string,Action>>();
       for(int i=0;i<library.Items.Count;i++){
          int j=i;
          var job=FindJob(library.Items[i].Data);
          string suffix=job==null?"":"    #"+job.Id+"  "+job.State;
          int failed;
          if(job==null&&failures.TryGetValue(library.Items[i].Data,out failed))suffix="    #"+failed+"  异常中止";
          items.Add(new KeyValuePair<string,Action>((i==library.Selected?"✓   ":"     ")+library.Items[i].Title.Replace("_","__")+suffix,
             ()=>SwitchPlan(j)));
       }
       Menu(Btn("Choose"),items);
    }
    void Other(){
       var items=new List<KeyValuePair<string,Action>>();
       items.Add(new KeyValuePair<string,Action>("重命名",Rename));
       items.Add(new KeyValuePair<string,Action>("另存为副本",()=>Create(true)));
       items.Add(new KeyValuePair<string,Action>("删除当前方案",DeletePlan));
       Menu(Btn("More"),items);
    }
    void Create(bool copy){
       if(!Ready())return;
       int n=library.Items.Count+1;
       string name;
       do{name="方案 "+n++;}while(library.Items.Any(item=>item.Title==name));
       string v=Ask(copy?"另存为副本":"新建方案","方案名称",name,false);
       if(v==null)return;
       var p=copy?Plans.Copy(P):new Plan{Background=true};
       library.Items.Add(new NamedPlan{Title=v,Data=p});
       SelectPlan(library.Items.Count-1);Mark();Save();Note("已创建 "+v);
    }
    void DeletePlan(){
       if(active)return;
       if(!Confirm("确定删除「"+library.Items[library.Selected].Title+"」和其中的全部步骤？"))return;
       failures.Remove(P);outcomes.Remove(P);sessions.Remove(P);library.Items.RemoveAt(library.Selected);
       if(library.Items.Count==0)library.Items.Add(new NamedPlan{Title="默认方案",Data=new Plan{Background=true}});
       SelectPlan(Math.Min(library.Selected,library.Items.Count-1));Mark();Save();Note("已删除方案。");
    }
    void Rename(){
       string old=library.Items[library.Selected].Title;
       string result=Ask("重命名","方案名称",old,false,true);if(result==null)return;
       library.Items[library.Selected].Title=result;Txt("ProfileTitle").Text=result;Mark();Save();Note("已重命名。");
    }
    string Ask(string title,string instruction,string initial,bool numeric,bool rename=false){
       modal=true;
       try{
          var dlg=new Window{Title=title,Owner=w,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Brushes.White,Width=398,SizeToContent=SizeToContent.Height,
             ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,FontFamily=w.FontFamily,FontSize=13};
          var pan=new StackPanel{Margin=new Thickness(22,20,22,20)};
          pan.Children.Add(new TextBlock{Text=instruction,FontSize=14,Foreground=Dark});
          var input=new TextBox{Text=initial,MaxLength=numeric?6:32,Margin=new Thickness(0,12,0,6),Style=(Style)w.FindResource(typeof(TextBox))};
          pan.Children.Add(input);
          var msg=new TextBlock{Text=numeric?"可输入 2 到 999999。":"最多 32 个字符。",Foreground=Muted};
          pan.Children.Add(msg);
          var buttons=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right,Orientation=Orientation.Horizontal,Margin=new Thickness(0,18,0,0)};
          var cancel=new Button{Content="取消",Style=(Style)w.FindResource(typeof(Button)),IsCancel=true,Width=76};
          var ok=new Button{Content="确定",Style=(Style)w.FindResource("Solid"),IsDefault=true,Width=82,Margin=new Thickness(8,0,0,0)};
          buttons.Children.Add(cancel);buttons.Children.Add(ok);pan.Children.Add(buttons);
          ok.Click+=(o,e)=>{
              int k;var result=input.Text.Trim();msg.Foreground=Red;
              if(result==""){msg.Text="请先填写内容。";return;}
              if(numeric&&(!Int32.TryParse(result,out k)||k<2||k>999999)){msg.Text="请输入 2 到 999999 之间的整数。";return;}
              if(!numeric&&library.Items.Any(item=>(!rename||item!=library.Items[library.Selected])&&String.Equals(item.Title,result,StringComparison.OrdinalIgnoreCase))){msg.Text="这个名称已在使用，请换一个。";return;}
              dlg.DialogResult=true;
          };
          dlg.Content=pan;dlg.Loaded+=(o,e)=>{input.Focus();input.SelectAll();};
          return dlg.ShowDialog()==true?input.Text.Trim():null;
       }finally{modal=false;}
    }
    bool Confirm(string t){
       modal=true;try{return MessageBox.Show(w,t,Caption,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;}finally{modal=false;}
    }
    void PreviewOrder(){
       if(!Ready())return;
       var txt=new StringBuilder();
       for(int i=0;i<P.Steps.Count;i++){
          var v=P.Steps[i];var r=lines[i];
          if(v.Group>0&&(i==0||P.Steps[i-1].Group!=v.Group))
             txt.AppendLine("┌  局部循环   "+r.GroupText+"   （共 "+v.Repeat+" 遍）");
          txt.AppendLine((v.Group>0?"│    ":"")+r.Number+"   "+r.Caption+"   ("+v.X+", "+v.Y+")   "+r.Kind+" × "+v.Count+(v.Count>1?"   间隔 "+Row.Sec(v.IntervalMs):"")+"   等待 "+Row.Sec(v.AfterMs));
          if(v.Group>0&&(i==P.Steps.Count-1||P.Steps[i+1].Group!=v.Group))txt.AppendLine("└  本段结束");
       }
       modal=true;
       try{
          var dlg=new Window{Title="预览顺序",Owner=w,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Brushes.White,Width=628,Height=442,MinWidth=470,MinHeight=255,ShowInTaskbar=false,FontFamily=w.FontFamily,FontSize=13};
          var p=new DockPanel{Margin=new Thickness(24)};
          var head=new TextBlock{Text="整套执行    "+(P.Forever?"一直循环":P.Rounds+" 轮")+"      ·      仅预览，不会实际点击",FontSize=15,FontWeight=FontWeights.SemiBold,Foreground=Teal,Margin=new Thickness(0,0,0,14)};
          DockPanel.SetDock(head,Dock.Top);p.Children.Add(head);
          var ok=new Button{Style=(Style)w.FindResource("Solid"),Content="返回编辑",Width=113,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,15,0,0),IsCancel=true};
          DockPanel.SetDock(ok,Dock.Bottom);p.Children.Add(ok);
          var tb=new TextBox{IsReadOnly=true,Text=txt.ToString(),Foreground=Dark,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.Wrap,
            Padding=new Thickness(12),BorderThickness=new Thickness(0),Background=Paint("#F3F7F7"),FontSize=13};
          TextBlock.SetLineHeight(tb,26);
          p.Children.Add(tb);dlg.Content=p;dlg.ShowDialog();
       }finally{modal=false;}
    }
    void Capture(bool replace){
       if(!Ready()||active||recording||!h6||!h9)return;
       if(P.Background&&TargetStatus(SelectedTarget)!=null){captureAfterBind=true;retakeAfterBind=replace;StartPicker();return;}
       recording=true;recorded=0;recapture=replace?rows.SelectedIndex:-1;
       w.WindowState=WindowState.Minimized;
       Overlay(replace?"重取第 "+(recapture+1)+" 步   ·   移动鼠标后按 F6    "+FinishHint+"    F9 全停":"连续取点   ·   F6 记录当前位置    "+FinishHint+"    F9 全停");
    }
    void ExitCapture(){
       if(recording){EndCapture();return;}
       if(!picking)return;
       CancelPick();
       if(active)Block(Current,"已取消重新绑定，请检查目标窗口。");
    }
    void EndCapture(){
       if(!recording)return;
       recording=false;recapture=-1;
       Note(recorded>0?"本次记录 "+recorded+" 个点。":"已退出取点。");
       ShowEditor();
    }
    void Overlay(string message){
       if(closed || w.WindowState!=WindowState.Minimized)return;
       noticeTimer.Stop();
       if(hud==null){
          hudText=new TextBlock{FontFamily=w.FontFamily,FontSize=13,Foreground=Brushes.White,TextAlignment=TextAlignment.Center};
          var bd=new Border{Background=Paint("#F0193139"),Padding=new Thickness(16,10,16,10),CornerRadius=new CornerRadius(8),Child=hudText};
          hud=new Window{WindowStyle=WindowStyle.None,ShowInTaskbar=false,ShowActivated=false,Topmost=true,AllowsTransparency=true,
             IsHitTestVisible=false,ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,SizeToContent=SizeToContent.WidthAndHeight,Content=bd};
          hud.SourceInitialized+=(o,e)=>{
             IntPtr nh=new WindowInteropHelper(hud).Handle;
             int style=GetWindowLong(nh,-20);
             SetWindowLong(nh,-20,style|0x20|0x08000000|0x80);
          };
       }
       hudText.Text=message;
       var work=SystemParameters.WorkArea;
       hud.Top=work.Top+14;
       hudText.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
       hud.Left=Math.Max(work.Left,work.Left+(work.Width-hudText.DesiredSize.Width-32)/2);
       if(!hud.IsVisible)hud.Show();
    }
    void ShowEditor(){
       if(closed)return;
       if(hud!=null)hud.Hide();
       if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;
       if(!testingMode)w.Activate();
    }

    [STAThread]
    public static void Main(){
       bool created;
       using(var mutex=new Mutex(true,@"Local\PointRunner_37E648ED1",out created)){
          if(!created){var win=FindWindow(null,Caption);if(win!=IntPtr.Zero){PostMessage(win,0x8000+624,IntPtr.Zero,IntPtr.Zero);SetForegroundWindow(win);}return;}
          MainApp main=null;
          try{
             var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
             main=new MainApp(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"plans.xml"));
             app.MainWindow=main.w;
             app.DispatcherUnhandledException+=(o,e)=>{
                main.ShutdownJobs();
                if(main.hud!=null)main.hud.Hide();
                MessageBox.Show("运行异常，已停止点击。\n"+e.Exception.GetBaseException().Message,Caption);
                e.Handled=true;app.Shutdown(1);
             };
             app.Run(main.w);
          }catch(Exception ex){
             if(main!=null)main.ShutdownJobs();
             MessageBox.Show(ex.GetBaseException().Message,Caption,MessageBoxButton.OK,MessageBoxImage.Error);
          }
       }
    }
 }
}
