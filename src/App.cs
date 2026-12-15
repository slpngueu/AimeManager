using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using Microsoft.Win32;
using Row=System.Collections.Generic.Dictionary<string,object>;

class App {
    internal Window win;
    Store db;
    Row editing;
    string current;
    T Find<T>(string name) where T:FrameworkElement {return (T)win.FindName(name);}
    TextBlock Label(string id) { return Find<TextBlock>(id); }
    TextBox Box(string id) {return Find<TextBox>(id);}
    static Brush Ink(string hex) {return (Brush)new BrushConverter().ConvertFromString("#"+hex);}
    void On(string id,Action task) {Find<Button>(id).Click+=(s,e)=>Run(task);}
    void Run(Action action) {
        try { action(); }
        catch(Exception ex) { MessageBox.Show(win,ex.Message,"操作未完成",MessageBoxButton.OK,MessageBoxImage.Warning); }
    }
    public App(Store store) {
        db=store;
        using(var src=typeof(App).Assembly.GetManifestResourceStream("Main.xaml"))
            win=(Window)XamlReader.Load(src);
        On("AddBtn",()=>Edit(null)); On("FirstBtn",()=>Edit(null));
        On("RefreshBtn",()=>Refresh("已刷新当前 Aime 号"));
        On("CancelBtn",CloseForm);
        On("OkBtn",Submit);
        Box("NoBox").TextChanged+=(s,e)=>Label("LengthLabel").Text=Box("NoBox").Text.Length+" / 20";
        win.PreviewKeyDown+=(s,e)=>{
            if(Find<Grid>("Overlay").Visibility!=Visibility.Visible)return;
            if(e.Key==System.Windows.Input.Key.Escape){CloseForm(); e.Handled=true;}
            else if(e.Key==System.Windows.Input.Key.Enter && e.OriginalSource is TextBox){Submit(); e.Handled=true;}
        };
        On("LoadBtn",()=>{
            var dlg=new OpenFileDialog {Title="导入账号 · 自动跳过同名、同号或同 ID 的记录",Filter="账号文件|*.json"};
            if(dlg.ShowDialog(win)==true) Refresh(db.Import(dlg.FileName));
        });
        On("SaveBtn",()=>{
            var dlg=new SaveFileDialog {Title="导出全部账号",FileName="Aime-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".json",Filter="账号文件|*.json"};
            if(dlg.ShowDialog(win)==true){ db.Export(dlg.FileName); Label("Status").Text="已导出 "+db.Rows.Count+" 个账号"; }
        });
        Refresh("首次切换前自动备份原号。新建和编辑账号不会切换。");
    }
    void Edit(Row row) {
        editing=row;
        Label("FormTitle").Text=row==null?"新建账号":"编辑账号";
        Box("NameBox").Text=Store.Text(row,"name")??"";
        Box("NoBox").Text=Store.Text(row,"aime")??"";
        Label("LengthLabel").Text=Box("NoBox").Text.Length+" / 20";
        Label("Alert").Text="";
        Find<Grid>("Body").IsEnabled=false;
        Find<Grid>("Overlay").Visibility=Visibility.Visible;
        Box("NameBox").Focus();
    }
    void CloseForm() {
        Find<Grid>("Overlay").Visibility=Visibility.Collapsed;
        Find<Grid>("Body").IsEnabled=true;
    }
    void Submit(){
        try { db.Save(editing,Box("NameBox").Text,Box("NoBox").Text); }
        catch(Exception ex){Label("Alert").Text=ex.Message;return;}
        CloseForm(); Refresh("账号已保存，游戏文件未变更。");
    }
    void ActionButton(StackPanel panel,string title,string color,string bg,Action task) {
        var button=new Button {Content=title,Background=Ink(bg),Foreground=Ink(color),Margin=new Thickness(4,0,0,0),IsEnabled=task!=null};
        if(task!=null)button.Click+=(s,e)=>Run(task);
        panel.Children.Add(button);
    }
    void Card(Row row) {
        string name=Store.Text(row,"name"), number=Store.Text(row,"aime");
        bool active=current==number;
        var box=new Border{Background=Ink(active?"EDFCFE":"FFFFFF"),BorderBrush=Ink(active?"02B6C4":"E1EAF4"),
            BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(16,13,12,13),Margin=new Thickness(0,0,4,9)};
        var grid=new DockPanel();box.Child=grid;
        var menu=new StackPanel {Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        DockPanel.SetDock(menu,Dock.Right);grid.Children.Add(menu);
        Action switchTo=()=>{ db.Switch(row); Refresh("已写入 "+name+" 的 Aime 号"); };
        ActionButton(menu,active?"使用中":"切换","FFFFFF","00798C",active||current==null?null:switchTo);
        ActionButton(menu,"编辑","324969","EDF2F9",()=>Edit(row));
        ActionButton(menu,"删除","BD1954","FFF0F4",()=>{
            if(MessageBox.Show(win,"删除本地账号「"+name+"」？\n不会修改游戏里的 aime.txt。","删除账号",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes){
                db.Delete(row);Refresh("已删除本地记录，游戏文件未变更。");
            }
        });
        var info=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
        info.Children.Add(new TextBlock {Text=name,ToolTip=name,FontWeight=FontWeights.Bold,FontSize=16,TextTrimming=TextTrimming.CharacterEllipsis});
        info.Children.Add(new TextBlock {Text=number,FontFamily=new FontFamily("Consolas"),FontSize=16,Foreground=Ink("49637F"),Margin=new Thickness(0,4,0,0)});
        grid.Children.Add(info);
        Find<StackPanel>("Cards").Children.Add(box);
    }
    void Refresh(string note) {
        string error=null;
        try {current=db.Current();} catch(Exception ex){current=null;error=ex.Message;}
        var match=db.Rows.FirstOrDefault(x=>Store.Text(x,"aime")==current);
        Label("ActiveName").Text=current==null?"无法读取游戏文件":Store.Text(match,"name")??"未登记账号";
        Label("ActiveNo").Text=current??"—";
        Label("CountLabel").Text="我的账号   /   "+db.Rows.Count;
        Label("Status").Text=error==null?note:note+"\n"+error;
        Label("Status").Foreground=Ink(error==null?"236577":"AF134D");
        Find<StackPanel>("Cards").Children.Clear();
        Find<StackPanel>("Empty").Visibility=db.Rows.Count==0?Visibility.Visible:Visibility.Collapsed;
        Find<Button>("SaveBtn").IsEnabled=db.Rows.Count>0;
        foreach(var row in db.Rows)Card(row);
    }
    [STAThread] public static void Main() {
        try {
            bool owner;
            using(var mutex=new System.Threading.Mutex(true,@"Local\ChunithmMateAimeManager",out owner)) {
                if(!owner){MessageBox.Show("管理器已打开，请从任务栏切换到已有窗口。");return;}
                var app=new Application();
                app.Run(new App(new Store(AppDomain.CurrentDomain.BaseDirectory)).win);
            }
        } catch(Exception ex){MessageBox.Show("无法启动，请检查配置或账号文件。\n"+ex.Message,"Aime Manager");}
    }
}