using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace PointRunner {
 internal sealed partial class MainApp {
    void SetGroup(){
       int a,b;
       if(!Ready()||active||!Range(out a,out b))return;
       int group=P.Steps[a].Group;
       if(group!=0&&P.Steps[b].Group==group){
          while(a>0&&P.Steps[a-1].Group==group)a--;
          while(b+1<lines.Count&&P.Steps[b+1].Group==group)b++;
       }

       var area=SystemParameters.WorkArea;
       var dialog=new Window{Title="局部循环",Owner=w,WindowStartupLocation=WindowStartupLocation.CenterOwner,
          Background=Paint("#F5F7FA"),Width=Math.Min(484,area.Width-12),MaxHeight=area.Height-12,
          SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,
          FontFamily=w.FontFamily,FontSize=14,Foreground=Dark,UseLayoutRounding=true};
       NameScope.SetNameScope(dialog,new NameScope());
       var body=new StackPanel{Margin=new Thickness(22,18,22,20)};
       dialog.Content=new ScrollViewer{Content=body,Background=dialog.Background,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
          HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
       body.Children.Add(new TextBlock{Text="选择要重复的步骤",FontSize=19,FontWeight=FontWeights.SemiBold});
       body.Children.Add(new TextBlock{Text="从左边选起点，右边选终点。选同一步可以只重复这一步。",
          TextWrapping=TextWrapping.Wrap,Foreground=Muted,FontSize=13,Margin=new Thickness(0,5,0,16)});

       var range=new Grid();
       range.ColumnDefinitions.Add(new ColumnDefinition());
       range.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(12)});
       range.ColumnDefinitions.Add(new ColumnDefinition());
       body.Children.Add(range);
       var labels=lines.Select(row=>row.Number+"   "+row.Caption).ToArray();
       var itemStyle=(Style)XamlReader.Parse(@"
         <Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ListBoxItem'>
           <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'>
             <Border Name='Row' Background='Transparent' BorderBrush='Transparent' BorderThickness='1'
                     CornerRadius='6' Padding='9,0' Height='35'>
               <TextBlock Text='{TemplateBinding Content}' VerticalAlignment='Center' TextTrimming='CharacterEllipsis'/>
             </Border>
             <ControlTemplate.Triggers>
               <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Row' Property='Background' Value='#EFF4F7'/></Trigger>
               <Trigger Property='IsSelected' Value='True'>
                 <Setter TargetName='Row' Property='Background' Value='#DCF3ED'/>
                 <Setter Property='Foreground' Value='#085F56'/>
                 <Setter Property='FontWeight' Value='SemiBold'/>
               </Trigger>
               <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Row' Property='BorderBrush' Value='#086E64'/></Trigger>
             </ControlTemplate.Triggers>
           </ControlTemplate></Setter.Value></Setter>
           <Setter Property='ToolTip' Value='{Binding}'/>
         </Style>");
       Func<string,string,int,int,ListBox> picker=(name,title,initial,column)=>{
          var panel=new StackPanel();
          Grid.SetColumn(panel,column);range.Children.Add(panel);
          panel.Children.Add(new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,Margin=new Thickness(1,0,0,7)});
          var list=new ListBox{ItemsSource=labels,SelectedIndex=initial,ItemContainerStyle=itemStyle,
             BorderThickness=new Thickness(0),Height=Math.Min(5,labels.Length)*35+4,Cursor=System.Windows.Input.Cursors.Hand};
          ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
          ScrollViewer.SetVerticalScrollBarVisibility(list,ScrollBarVisibility.Auto);
          AutomationProperties.SetName(list,title);
          dialog.RegisterName(name,list);
          panel.Children.Add(new Border{Background=Brushes.White,BorderBrush=Good,BorderThickness=new Thickness(1),
             CornerRadius=new CornerRadius(10),Padding=new Thickness(5),Child=list});
          return list;
       };
       var first=picker("LoopFirst","起始步骤",a,0);
       var last=picker("LoopLast","结束步骤",b,2);

       var buttons=(Style)w.FindResource(typeof(Button));
       var total=new DockPanel{Margin=new Thickness(0,16,0,12)};
       var stepper=new StackPanel{Orientation=Orientation.Horizontal};
       DockPanel.SetDock(stepper,Dock.Right);total.Children.Add(stepper);
       var caption=new StackPanel();
       caption.Children.Add(new TextBlock{Text="执行遍数",FontWeight=FontWeights.SemiBold});
       caption.Children.Add(new TextBlock{Text="含第一遍",Foreground=Muted,FontSize=12});
       total.Children.Add(caption);body.Children.Add(total);
       var minus=new Button{Content="−",FontSize=18,Style=buttons,Width=36,Padding=new Thickness(0)};
       var repeat=new TextBox{Style=(Style)w.FindResource(typeof(TextBox)),Width=88,MaxLength=6,
          TextAlignment=TextAlignment.Center,Margin=new Thickness(6,0,6,0),Text=(group>0?P.Steps[a].Repeat:3).ToString()};
       var plus=new Button{Content="＋",FontSize=18,Style=buttons,Width=36,Padding=new Thickness(0)};
       stepper.Children.Add(minus);stepper.Children.Add(repeat);stepper.Children.Add(plus);
       AutomationProperties.SetName(minus,"减少一遍");AutomationProperties.SetName(plus,"增加一遍");
       AutomationProperties.SetName(repeat,"总遍数，包含第一遍");
       dialog.RegisterName("LoopCount",repeat);dialog.RegisterName("LoopPlus",plus);
       var summary=new TextBlock{TextWrapping=TextWrapping.Wrap,MinHeight=40,FontSize=13,LineHeight=20};
       body.Children.Add(summary);
       var footer=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right,Orientation=Orientation.Horizontal,
          Margin=new Thickness(0,8,0,0)};
       var cancel=new Button{Content="取消",Style=buttons,IsCancel=true,MinWidth=80};
       var apply=new Button{Content="保存循环",Style=(Style)w.FindResource("Solid"),IsDefault=true,
          MinWidth=104,Margin=new Thickness(10,0,0,0)};
       footer.Children.Add(cancel);footer.Children.Add(apply);body.Children.Add(footer);
       dialog.RegisterName("LoopApply",apply);dialog.RegisterName("LoopCancel",cancel);

       // Check group boundaries on a copy only when the range changes. Cancel leaves P untouched.
       string rangeError=null;
       Action preview=()=>{
          int n,lo=first.SelectedIndex,hi=last.SelectedIndex;
          bool valid=Int32.TryParse(repeat.Text,out n)&&n>=2&&n<=999999;
          minus.IsEnabled=n>2;plus.IsEnabled=n<999999;
          string error=rangeError??(valid?null:"请输入 2 到 999999 之间的整数。");
          repeat.BorderBrush=valid?Good:Red;
          apply.IsEnabled=error==null;
          summary.Foreground=error!=null?Red:Teal;
          summary.Text=error??("每轮中，第 "+(lo+1)+(lo==hi?"":" 至 "+(hi+1))+" 步"+(lo==hi?"":"按顺序")+"执行 "+n+" 遍。");
       };
       Action checkRange=()=>{
          int lo=first.SelectedIndex,hi=last.SelectedIndex;
          rangeError=lo>hi?"结束步骤不能早于起始步骤。":Plans.SetGroup(Plans.Copy(P),lo,hi,2);
          preview();
       };
       first.SelectionChanged+=(o,e)=>checkRange();
       last.SelectionChanged+=(o,e)=>checkRange();
       repeat.TextChanged+=(o,e)=>preview();
       Action<int> adjust=delta=>{
          int n;
          if(!Int32.TryParse(repeat.Text,out n))n=1;
          repeat.Text=Math.Max(2,Math.Min(999999,n+delta)).ToString();
       };
       minus.Click+=(o,e)=>adjust(-1);plus.Click+=(o,e)=>adjust(1);
       cancel.Click+=(o,e)=>dialog.DialogResult=false;
       apply.Click+=(o,e)=>{
          int n;
          if(!apply.IsEnabled||!Int32.TryParse(repeat.Text,out n))return;
          a=first.SelectedIndex;b=last.SelectedIndex;
          string error=Plans.SetGroup(P,a,b,n);
          if(error!=null){rangeError=error;preview();return;}
          dialog.DialogResult=true;
       };
       dialog.Loaded+=(o,e)=>{
          first.ScrollIntoView(first.SelectedItem);last.ScrollIntoView(last.SelectedItem);
          first.Focus();
       };
       checkRange();
       modal=true;
       try{
          if(dialog.ShowDialog()==true)ChangeRows(a,b,"已设置局部循环，共执行 "+P.Steps[a].Repeat+" 遍。");
       }finally{modal=false;}
    }
 }
}
