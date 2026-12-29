using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal static class Check
{
    [STAThread]
    public static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using(var icon=Surface.Symbol())
        using(var file=File.Create(args[0])) icon.Save(file);
        using(var ui=new App(true)){
            ui.ShowInTaskbar=false;
            ui.Opacity=0;
            ui.FormBorderStyle=FormBorderStyle.None;
            ui.Show();
            Application.DoEvents();
            using(var bmp=new Bitmap(ui.Width,ui.Height)){
                ui.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));
                bmp.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);
            }
            ui.Close();
        }
        using(var detector=new Detector())
        using(var img=new Bitmap(args[2])){
            string issue;
            double gap=detector.Measure(img,out issue);
            if(double.IsNaN(gap)||gap<=0||detector.Lip==null)throw new Exception(issue??"Measurement failed");
            Console.WriteLine("Mouth gap: "+gap.ToString("F3")+"%");
        }
        Daily d=new Daily(null);
        DateTime t=DateTime.Today;
        d.Record(t,0,true,true,true,false,false);
        d.Record(t.AddSeconds(1),1,true,true,true,false,false);
        d.Record(t.AddSeconds(4),4,true,true,true,false,false);
        if(d.Sum(t,t).QuietOpen!=1000)throw new Exception("Timing check failed");
        Console.WriteLine("Timing OK");
    }
}
