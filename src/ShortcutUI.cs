using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PointRunner {
 internal sealed partial class MainApp {
    Hotkeys shortcuts;
    Action<string> shortcutInput;
    string LabelFor(int action) {
       if(shortcuts==null)return Hotkeys.Defaults[action];
       if(shortcuts.Active(action))return shortcuts[action];
       return action==4?"任务栏":"未启用";
    }
    string CaptureLabel {get{return LabelFor(1);}}
    string RunLabel {get{return LabelFor(2);}}
    string StopLabel {get{return LabelFor(3);}}
    string FinishLabel {get{return LabelFor(4);}}
    static string ButtonKey(string title,string key){
       return key.Length<=5?title+"   "+key:title;
    }

    void SyncShortcuts(){
       hotProblem=shortcuts.Problem;
       Txt("CaptureKey").Text=CaptureLabel;
       Txt("FinishKey").Text=FinishLabel;
       Txt("RunKey").Text=RunLabel;
       Txt("StopKey").Text=StopLabel;
       Btn("StopAll").Content=ButtonKey("全部停止",StopLabel);
       Btn("StopAll").ToolTip=StopLabel+"  停止所有任务并退出取点";
       Btn("Shortcuts").Foreground=hotProblem==""?Dark:Red;
       Btn("Shortcuts").Content=hotProblem==""?"快捷键":"快捷键 !";
       UpdateTarget();SetState();
       if(hotProblem!="")Note(hotProblem,true);
    }
    internal string ApplyShortcuts(string[] draft){
       if(jobs.Count!=0||recording||picking||closed||shortcuts==null)return "请先结束取点并停止所有任务。";
       string error=shortcuts.Apply(draft);
       if(error==null){SyncShortcuts();Note("快捷键已保存并生效。全部停止请按 "+StopLabel+"。");}
       return error;
    }
    static string ToChord(Key k,ModifierKeys mods){
       if((mods&ModifierKeys.Windows)!=0)return null;
       int code=KeyInterop.VirtualKeyFromKey(k);
       string stem;
       if(code>=112&&code<=122)stem="F"+(code-111);
       else if((code>=65&&code<=90)||(code>=48&&code<=57))stem=((char)code).ToString();
       else return null;
       return ((mods&ModifierKeys.Control)==0?"":"Ctrl+")+((mods&ModifierKeys.Alt)==0?"":"Alt+")+
          ((mods&ModifierKeys.Shift)==0?"":"Shift+")+stem;
    }

    void EditShortcuts(){
       if(jobs.Count!=0||recording||picking||shortcuts==null||closed)return;
       string[] draft=shortcuts.Values;
       var area=SystemParameters.WorkArea;
       var dialog=new Window{Title="快捷键设置",Owner=w,WindowStartupLocation=WindowStartupLocation.CenterOwner,
          Width=Math.Min(540,area.Width-12),MaxHeight=area.Height-12,SizeToContent=SizeToContent.Height,
          Background=Paint("#F5F7FA"),Foreground=Dark,FontFamily=w.FontFamily,FontSize=14,
          ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,UseLayoutRounding=true};
       NameScope.SetNameScope(dialog,new NameScope());
       var body=new StackPanel{Margin=new Thickness(24,20,24,22)};
       dialog.Content=new ScrollViewer{Background=dialog.Background,Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
       body.Children.Add(new TextBlock{Text="全局快捷键",FontWeight=FontWeights.SemiBold,FontSize=21});
       body.Children.Add(new TextBlock{Text="点击右侧键位，再按新键。切换到其他应用后也能使用。",Foreground=Muted,
          TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,16)});
       var rowsPanel=new StackPanel();
       body.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(12),Child=rowsPanel,
          BorderBrush=Paint("#DEE5EB"),BorderThickness=new Thickness(1),Padding=new Thickness(16,2,16,2)});
       var message=new TextBlock{TextWrapping=TextWrapping.Wrap,MinHeight=44,Margin=new Thickness(0,14,0,10),FontSize=13,LineHeight=20};
       dialog.RegisterName("ShortcutMessage",message);
       var inputs=new Button[5];
       string[] titles={"","绑定窗口和取点","开始、暂停或继续","全部停止","结束取点"};
       string[] details={"","每按一次记录一个点","只控制当前选中的方案","停止所有任务并退出取点","其他后台任务继续运行"};
       var plain=(Style)w.FindResource(typeof(Button));
       var solid=(Style)w.FindResource("Solid");
       int listening=0;
       var apply=new Button{Content="保存并应用",Style=solid,Height=38,MinWidth=110};
       dialog.RegisterName("SaveKeys",apply);
       Action<string,bool> feedback=(text,bad)=>{message.Text=text;message.Foreground=bad?Red:Muted;};
       Action refresh=()=>{
          string error=Hotkeys.Validate(draft);
          for(int i=1;i<=4;i++){
             bool duplicate=draft.Skip(1).Count(v=>v==draft[i])>1;
             bool conflict=draft[i]==shortcuts[i]&&!shortcuts.Active(i);
             inputs[i].Content=i==listening?"请按新键…":draft[i];
             inputs[i].BorderBrush=i==listening?Teal:duplicate||conflict?Red:Good;
             inputs[i].Foreground=duplicate||conflict?Red:Dark;
             inputs[i].Background=i==listening?Paint("#E2F6F1"):Brushes.White;
             AutomationProperties.SetName(inputs[i],titles[i]+"，"+inputs[i].Content);
          }
          apply.IsEnabled=error==null&&listening==0;
          if(listening!=0)feedback("正在录入「"+titles[listening]+"」。按 Esc 取消这次录入。",false);
          else if(error!=null)feedback(error,true);
          else if(shortcuts.Problem!=""&&draft.SequenceEqual(shortcuts.Values))feedback(shortcuts.Problem,true);
          else feedback("可用 F1–F11 或组合键。字母和数字需加 Ctrl 或 Alt。\n避免占用复制、粘贴等常用键。改键后，旧键会释放。",false);
       };
       foreach(int item in new[]{1,4,2,3}){
          int index=item;
          var row=new DockPanel{Margin=new Thickness(0,12,0,12)};
          var key=new Button{Style=plain,MinWidth=166,Height=38,FontSize=14,FontWeight=FontWeights.SemiBold,
              ToolTip="点击录入，按 Esc 取消。"};
          inputs[index]=key;
          dialog.RegisterName("Edit"+index,key);
          key.Click+=(o,e)=>{listening=listening==index?0:index;key.Focus();refresh();};
          key.LostKeyboardFocus+=(o,e)=>{if(listening==index){listening=0;refresh();}};
          DockPanel.SetDock(key,Dock.Right);row.Children.Add(key);
          var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
          labels.Children.Add(new TextBlock{Text=titles[index],Foreground=index==3?Red:Dark,FontWeight=FontWeights.SemiBold});
          labels.Children.Add(new TextBlock{Text=details[index],FontSize=12.5,Foreground=Muted,Margin=new Thickness(0,3,0,0)});
          row.Children.Add(labels);rowsPanel.Children.Add(row);
          if(index!=3)rowsPanel.Children.Add(new Border{Height=1,Background=Paint("#E9EDF2")});
       }
       body.Children.Add(message);
       var actions=new DockPanel{LastChildFill=false};
       var restore=new Button{Style=plain,Content="恢复默认",Height=38};
       dialog.RegisterName("RestoreKeys",restore);
       restore.Click+=(o,e)=>{draft=Hotkeys.Defaults;listening=0;refresh();};
       actions.Children.Add(restore);
       DockPanel.SetDock(apply,Dock.Right);actions.Children.Add(apply);
       var cancel=new Button{Content="取消",Style=plain,IsCancel=true,Height=38,Width=78,Margin=new Thickness(0,0,10,0)};
       DockPanel.SetDock(cancel,Dock.Right);actions.Children.Add(cancel);body.Children.Add(actions);
       apply.Click+=(o,e)=>{
          string why=ApplyShortcuts(draft);
          if(why!=null){feedback(why,true);return;}
          dialog.DialogResult=true;
       };
       shortcutInput=key=>{
          if(listening==0||!dialog.IsActive&&!testingMode)return;
          int index=listening;
          var probe=Hotkeys.Defaults;
          probe[index]=key;
          // A key already held by another action can be entered to swap the pair.
          if(key==null||(!Hotkeys.Defaults.Contains(key)&&Hotkeys.Validate(probe)!=null)){
             feedback("请按 F1–F11，或用 Ctrl、Alt 搭配字母或数字。按 Esc 取消。",true);
             return;
          }
          draft[index]=key;listening=0;refresh();
       };
       dialog.PreviewKeyDown+=(o,e)=>{
          if(listening==0)return;
          var key=e.Key==Key.System?e.SystemKey:e.Key;
          if(key==Key.Tab){listening=0;refresh();return;}
          e.Handled=true;
          if(e.IsRepeat||key==Key.LeftCtrl||key==Key.RightCtrl||key==Key.LeftAlt||key==Key.RightAlt||
             key==Key.LeftShift||key==Key.RightShift)return;
          if(key==Key.Escape){listening=0;refresh();return;}
          shortcutInput(ToChord(key,Keyboard.Modifiers));
       };
       dialog.Deactivated+=(o,e)=>{listening=0;refresh();};
       refresh();modal=true;
       try{dialog.ShowDialog();}finally{shortcutInput=null;modal=false;}
    }
 }
}
