using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;

namespace PointRunner {
 internal sealed partial class MainApp {
    Window statusBar;
    TextBlock runLabel,runCounter,runClock,runDetail,runWait;
    Border runDot,runCard;
    string pauseCause;
    readonly DispatcherTimer statusTick=new DispatcherTimer(DispatcherPriority.Background);
    readonly DispatcherTimer summaryTimeout=new DispatcherTimer();
    static readonly Brush Live=Paint("#70EDC2"), OnHold=Paint("#FFD16F"),
       Failed=Paint("#FFA194"), Faded=Paint("#CBD9E7"), PanelInk=Paint("#F5162433");

    void SetupFeedback(){
       statusTick.Interval=TimeSpan.FromMilliseconds(140);
       statusTick.Tick+=(o,e)=>PaintFeedback();
       summaryTimeout.Interval=TimeSpan.FromSeconds(4);
       summaryTimeout.Tick+=(o,e)=>HideFeedback();
    }
    void HideFeedback(){
       summaryTimeout.Stop();statusTick.Stop();
       if(statusBar!=null)statusBar.Hide();
    }
    void DisposeFeedback(){
       HideFeedback();
       if(statusBar!=null){statusBar.Close();statusBar=null;}
    }
    static TextBlock FeedbackLabel(double size,Brush ink,bool bold){
       return new TextBlock{FontSize=size,Foreground=ink,
          VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,
          FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal};
    }
    static DockPanel FeedbackLine(TextBlock left,TextBlock right,double gap){
       var row=new DockPanel{LastChildFill=true,Margin=new Thickness(0,gap,0,0)};
       right.Margin=new Thickness(8,0,0,0);DockPanel.SetDock(right,Dock.Right);
       row.Children.Add(right);row.Children.Add(left);return row;
    }
    void BuildStatusBar(){
       if(statusBar!=null)return;
       var panel=new StackPanel();
       runDot=new Border{Width=8,Height=8,CornerRadius=new CornerRadius(4),Background=Live,
          Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center};
       runLabel=FeedbackLabel(14,Live,true);
       runCounter=FeedbackLabel(14,Brushes.White,true);
       var top=FeedbackLine(runLabel,runCounter,0);
       top.Children.Insert(0,runDot);
       panel.Children.Add(top);
       runDetail=FeedbackLabel(12.5,Faded,false);
       runWait=FeedbackLabel(12.5,Faded,false);
       panel.Children.Add(FeedbackLine(runDetail,runWait,6));
       panel.Children.Add(new Border{Height=1,Background=Paint("#34495D"),Margin=new Thickness(0,8,0,0)});
       runClock=FeedbackLabel(12,Faded,false);
       var name=FeedbackLabel(12,Faded,false);name.Text="多点连点器";
       panel.Children.Add(FeedbackLine(name,runClock,6));
       runCard=new Border{Background=PanelInk,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),
          BorderBrush=Paint("#38536B"),Padding=new Thickness(14,10,14,10),Child=panel};
       statusBar=new Window{Title="多点连点器 · 运行状态",Content=runCard,WindowStyle=WindowStyle.None,
          WindowStartupLocation=WindowStartupLocation.Manual,ShowInTaskbar=false,ShowActivated=false,
          Topmost=true,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
          Background=Brushes.Transparent,IsHitTestVisible=false,Focusable=false,FontFamily=w.FontFamily,
          Width=296,SizeToContent=SizeToContent.Height,UseLayoutRounding=true,SnapsToDevicePixels=true};
       TextOptions.SetTextFormattingMode(statusBar,TextFormattingMode.Display);
       statusBar.SourceInitialized+=(o,e)=>{
          var h=new WindowInteropHelper(statusBar).Handle;
          // Tool window, click through, never activate. The question is a separate window.
          SetWindowLong(h,-20,GetWindowLong(h,-20)|0x80|0x20|0x08000000);
       };
    }
    static string When(RunSnapshot info){
       return info.Sent==0?"最近发送  —":"最近发送  "+info.LastSentLocal.ToString("HH:mm:ss",CultureInfo.InvariantCulture);
    }
    static string SentTotal(RunSnapshot info){return "已发送 "+info.Sent.ToString(CultureInfo.InvariantCulture)+" 次";}
    static string DelayLabel(int ms){
       if(ms<=0)return "";
       int tenth=(int)Math.Ceiling(ms/100.0);
       return ((double)tenth/10).ToString("0.0",CultureInfo.InvariantCulture)+" 秒";
    }
    void Present(string heading,Brush tone,string detail,string tail,RunSnapshot data){
       if(closed)return;
       BuildStatusBar();
       runLabel.Text=heading;runLabel.Foreground=runDot.Background=tone;
       runCounter.Text=SentTotal(data);runClock.Text=When(data);
       runDetail.Text=detail;runWait.Text=tail;
       var area=SystemParameters.WorkArea;
       statusBar.Left=Math.Max(area.Left,area.Right-statusBar.Width-16);
       statusBar.Top=area.Top+48;
       if(!statusBar.IsVisible)statusBar.Show();
    }
    void NewFeedback(){
       HideFeedback();
       pauseCause=null;
       if(!runtime.Background)return;
       noticeTimer.Stop();if(hud!=null)hud.Hide();
       PaintFeedback();statusTick.Start();
    }
    void PaintFeedback(){
       if(closed||!active||runtime==null||!runtime.Background)return;
       var data=engine==null?new RunSnapshot():engine.Snapshot;
       string count=data.Round<=0?"准备发送第一步":trial?"单步试点":
          "第 "+data.Round+(runtime.Forever?"":"/"+runtime.Rounds)+" 轮   ·   步骤 "+data.Step+"/"+runtime.Steps.Count;
       string wait=DelayLabel(data.RemainingMs);
       if(canceling){Present("正在停止",Faded,count,"",data);return;}
       if(paused){
          string reason=picking?"等待重新绑定":pauseCause??"手动暂停";
          string hint=warningBox!=null?"请检查目标":picking?"F6 确认":
             wait.Length>0?"剩余 "+wait:"F8 继续";
          Present("已暂停",OnHold,reason,hint,data);
       }else if(starting||starter.IsEnabled){
          Present(data.Sent==0?"准备开始":"准备继续",Live,count,"F9 停止",data);
       }else {
          Present("运行中",Live,count,wait.Length>0?"等待 "+wait:"F8 暂停",data);
       }
    }
    void EndFeedback(RunSnapshot info,string result,bool once){
       statusTick.Stop();
       bool error=result!=null&&result!="已停止";
       string label=error?"异常中止":result=="已停止"?"已停止":once?"试点已发送":"执行完成";
       string desc=error?"打开连点器查看原因":once?"请检查目标是否响应":
           info.Sent==0?"本次未发出动作":"最后进度   第 "+info.Round+" 轮   ·   步骤 "+info.Step;
       Present(label,error?Failed:Faded,desc,"",info);
       summaryTimeout.Stop();summaryTimeout.Start();
    }
    static string PauseMessage(string why){
       if(why.Contains("最小化"))return "目标已最小化";
       if(why.Contains("已关闭")||why.Contains("被替换"))return "目标窗口已失效";
       if(why.Contains("标题"))return "窗口标题改变";
       if(why.Contains("大小")||why.Contains("尺寸"))return "窗口大小改变";
       if(why.Contains("未响应"))return "目标窗口未响应";
       if(why.Contains("已重新绑定"))return "已重新绑定";
       if(why.Contains("控件"))return "控件不可用";
       if(why.Contains("隐藏"))return "目标已隐藏";
       return "待核对目标";
    }
 }
}
