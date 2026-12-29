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
        using(var output=File.Create(args[0])) icon.Save(output);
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
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString(),"events.csv");
        var log=new EventDiary(file);
        log.Observe(t.AddMinutes(-6),120000,true,true);
        log.Observe(t.AddMinutes(-17),60000,false,true);
        log.Observe(t.AddMinutes(-2),50000,true,false);
        var entry=log.Record(t);
        if(string.Join(",",entry.Durations)!="60000,60000,120000,120000,180000,120000")throw new Exception("Windows");
        var copy=new EventDiary(file);
        if(System.Linq.Enumerable.Count(copy.Latest)!=1)throw new Exception("File");
        copy.Remove(System.Linq.Enumerable.First(copy.Latest));
        if(System.Linq.Enumerable.Any(new EventDiary(file).Latest))throw new Exception("Remove");
        Console.WriteLine("Event windows and persistence OK");
    }
}
