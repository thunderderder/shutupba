using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

// Runs in preview mode with a new, isolated settings file and no webcam.
internal static class CloseCheck
{
    private static string path;
    private static void Assert(bool ok, string title)
    {
        if (!ok) throw new Exception(title);
        Console.WriteLine("OK: "+title);
    }
    private static App Open()
    {
        App app = new App(true, path);
        app.ShowInTaskbar = false;
        app.Opacity = 0;
        app.Show();
        Application.DoEvents();
        return app;
    }
    private static ContextMenuStrip Menu(App app)
    {
        var field = typeof(App).GetField("tray",BindingFlags.NonPublic|BindingFlags.Instance);
        return ((NotifyIcon)field.GetValue(app)).ContextMenuStrip;
    }
    private static void Answer(App app, string option, bool remember, string button)
    {
        bool seen = false;
        Exception failure = null;
        using (var timer = new Timer { Interval=60 })
        {
            timer.Tick += delegate {
                timer.Stop();
                var dialog = Application.OpenForms.OfType<CloseChoice>().FirstOrDefault();
                if (dialog==null) return;
                seen=true;
                try {
                    var check = dialog.Controls.OfType<CheckBox>().Single();
                    if (check.Checked || check.Text!="下次不再询问") throw new Exception("checkbox default");
                    var panel = dialog.Controls.OfType<Panel>().Single();
                    panel.Controls.OfType<RadioButton>().Single(x=>x.Text==option).Checked=true;
                    check.Checked=remember;
                    if (button=="X") dialog.Close();
                    else dialog.Controls.OfType<Button>().Single(x=>x.Text==button).PerformClick();
                } catch (Exception e) { failure=e;dialog.Close(); }
            };
            timer.Start();
            app.Close();
        }
        if (failure!=null) throw failure;
        Assert(seen,"prompt on close / "+option+" / "+button);
    }
    private static void NoPrompt(App app, Action action)
    {
        bool seen=false;
        using(var timer=new Timer{Interval=60}){
            timer.Tick += delegate {
                var d=Application.OpenForms.OfType<CloseChoice>().FirstOrDefault();
                if(d!=null){seen=true;d.Close();}
            };
            timer.Start();
            action();
        }
        Assert(!seen,"no second prompt");
    }

    [STAThread]
    public static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        path = Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString(),"close-action.txt");
        using(var prompt=new CloseChoice(true)){
            prompt.Opacity=0;
            prompt.Show();
            Application.DoEvents();
            using(var bmp=new Bitmap(prompt.Width,prompt.Height)){
                prompt.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));
                bmp.Save(args[0],System.Drawing.Imaging.ImageFormat.Png);
            }
            prompt.Close();
        }
        using(var a=Open()){
            Answer(a,"退出程序",true,"取消");
            Assert(a.Visible && !File.Exists(path),"cancel does not remember");
            Answer(a,"最小化到托盘",true,"X");
            Assert(a.Visible && !File.Exists(path),"dialog X cancels");
            Answer(a,"最小化到托盘",false,"确定");
            Assert(!a.IsDisposed && !a.Visible && !File.Exists(path),"tray once");
            a.Show();
            Answer(a,"最小化到托盘",true,"确定");
            Assert(!a.IsDisposed && !a.Visible && File.ReadAllText(path)=="Tray","remember tray");
            NoPrompt(a,delegate { Menu(a).Items.Cast<ToolStripItem>().Single(x=>x.Text=="退出").PerformClick(); });
            Assert(a.IsDisposed,"explicit exit from tray");
        }
        using(var a=Open()){
            NoPrompt(a,a.Close);
            Assert(!a.IsDisposed && !a.Visible,"saved tray after restart");
            var choices=Menu(a).Items.OfType<ToolStripMenuItem>().Single(x=>x.Text=="关闭主窗口时");
            choices.DropDownItems[0].PerformClick();
            Assert(File.ReadAllText(path)=="Ask","reset persisted");
            a.Show();
            Answer(a,"退出程序",true,"确定");
            Assert(a.IsDisposed && File.ReadAllText(path)=="Exit","remember exit");
        }
        using(var a=Open()){
            NoPrompt(a,a.Close);
            Assert(a.IsDisposed,"saved exit after restart");
        }
        File.WriteAllText(path,"invalid value");
        using(var a=Open()){
            Answer(a,"退出程序",false,"确定");
            Assert(a.IsDisposed && File.ReadAllText(path)=="invalid value","unknown preference asks, unchecked leaves it alone");
        }
    }
}
