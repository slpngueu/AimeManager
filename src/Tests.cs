using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class Tests {
    static void Check(bool ok,string name){if(!ok)throw new Exception(name); Console.WriteLine("PASS "+name);}
    static bool Fails(Action x){try{x();return false;}catch{return true;}}
    static void Click(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    [STAThread] static int Main(){
        try {
            string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Aime 测试 "+Guid.NewGuid())).FullName;
            string rootDir=dir;
            dir=Directory.CreateDirectory(Path.Combine(rootDir,"AimeManager")).FullName;
            string path=Path.Combine(Directory.CreateDirectory(Path.Combine(rootDir,@"HDD\bin\DEVICE")).FullName,"aime.txt"), exp=Path.Combine(dir,"export.json");
            File.WriteAllText(Path.Combine(dir,"config.json"),new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new {aimeFilePath=@"..\HDD\bin\DEVICE\aime.txt"}));
            string a="00001234567890123456",b="11111111111111111111";
            File.WriteAllText(path,b);
            var db=new Store(dir);
            Check(db.Target==path,"relative to app directory");
            var ui=new App(db);
            var w=ui.win;
            Click((Button)w.FindName("FirstBtn"));
            ((TextBox)w.FindName("NameBox")).Text="测试玩家";
            ((TextBox)w.FindName("NoBox")).Text=a;
            Click((Button)w.FindName("OkBtn"));
            Check(db.Rows.Count==1 && db.Current()==b,"manual add");
            Check(Fails(()=>db.Save(null,"bad",a+"0")) && Fails(()=>db.Save(null,"bad",a)) && Fails(()=>db.Save(null,"测试玩家",b)),"input and duplicate checks");
            var cards=(StackPanel)w.FindName("Cards");
            var buttons=(StackPanel)((DockPanel)((Border)cards.Children[0]).Child).Children[0];
            Click((Button)buttons.Children[0]);
            Check(db.Current()==a && new FileInfo(path).Length==20,"UI switch with leading zeros");
            var id=db.Rows[0]["id"];
            db.Save(db.Rows[0],"玩家 ONE",a);
            Check(id==db.Rows[0]["id"],"stable ID");
            db.Save(null,"玩家 TWO",b);
            db.Export(exp);
            db.Delete(db.Rows[0]);Check(db.Current()==a,"delete leaves game alone");
            db.Import(exp); db.Import(exp);
            db=new Store(dir); Check(db.Rows.Count==2,"merge and reload");
            File.WriteAllText(exp,"{\"version\":1,\"accounts\":[{\"name\":\"bad\",\"aime\":\"0\"}]}");
            Check(Fails(()=>db.Import(exp)) && new Store(dir).Rows.Count==2,"reject invalid import");
            using(var f=File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None))Check(Fails(()=>db.Switch(db.Rows[0])),"locked file");
            File.WriteAllText(path,a+"\r\n",System.Text.Encoding.UTF8);
            db.Switch(db.Rows[0]);
            Check(db.Current()==b && File.ReadAllBytes(path).Length==25,"BOM and CRLF");
            Click((Button)w.FindName("RefreshBtn"));
            Check(File.ReadAllText(Path.Combine(dir,"aime.original.bak"))==b,"initial backup");
            var root=(Grid)w.Content; root.Background=w.Background;
            root.Measure(new Size(710,650));root.Arrange(new Rect(0,0,710,650));root.UpdateLayout();
            var bmp=new RenderTargetBitmap(710,650,96,96,PixelFormats.Pbgra32);
            bmp.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
            using(var output=File.Create(Path.Combine(dir,"preview.png"))) encoder.Save(output);
            Console.WriteLine(dir);
            File.WriteAllText(path,"bad");
            Check(Fails(()=>db.Switch(db.Rows[0])) && File.ReadAllText(path)=="bad","bad target untouched");
            return 0;
        } catch(Exception e){Console.WriteLine(e);return 1;}
    }
}