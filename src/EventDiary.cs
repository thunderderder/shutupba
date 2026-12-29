using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

internal sealed class EventDiary
{
    private struct Span { internal DateTime Start, End; internal bool Open; }
    internal sealed class Entry
    {
        internal DateTime At;
        internal long[] Durations;
        internal string Summary(int i)
        {
            long quiet=Durations[i*2], open=Durations[i*2+1];
            return quiet==0 ? "无静默数据" :
                (100.0*open/quiet).ToString("F1")+"%  ·  "+Totals.Duration(quiet);
        }
        public override string ToString()
        {
            return At.ToString("o",CultureInfo.InvariantCulture)+","+string.Join(",",Durations);
        }
    }
    private const string Header="local_time,quiet_5_ms,open_5_ms,quiet_15_ms,open_15_ms,quiet_30_ms,open_30_ms";
    private readonly Queue<Span> spans=new Queue<Span>();
    private readonly List<Entry> entries=new List<Entry>();
    private readonly string file;
    private bool failed;
    public int Today {get{return entries.Count(e=>e.At.Date==DateTime.Today);}}
    public EventDiary(string path)
    {
        file=path;
        if(file==null||!File.Exists(file))return;
        try{
            string[] lines=File.ReadAllLines(file);
            if(lines.Length==0||lines[0]!=Header)throw new FormatException();
            foreach(string row in lines.Skip(1)){
                string[] fields=row.Split(',');
                if(fields.Length!=7)throw new FormatException();
                long[] durations=fields.Skip(1).Select(x=>long.Parse(x,CultureInfo.InvariantCulture)).ToArray();
                for(int i=0;i<6;i+=2)
                    if(durations[i]<durations[i+1]||durations[i+1]<0)throw new FormatException();
                entries.Add(new Entry{
                    At=DateTime.ParseExact(fields[0],"o",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind),
                    Durations=durations});
            }
        }catch(Exception){ failed=true; }
    }
    public void Observe(DateTime start,long ms,bool open,bool still)
    {
        if(!still||ms<=0)return;
        while(spans.Count>0 && spans.Peek().End<=start.AddMinutes(-30)) spans.Dequeue();
        spans.Enqueue(new Span{Start=start,End=start.AddMilliseconds(ms),Open=open});
    }
    private void Save()
    {
        if(file==null)return;
        if(failed)throw new IOException("历史读取异常，已保留原文件。");
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string tmp=file+".tmp";
        File.WriteAllLines(tmp,new[]{Header}.Concat(entries.Select(e=>e.ToString())));
        if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
    }
    public Entry Record(DateTime now)
    {
        var entry=new Entry{At=now,Durations=new long[6]};
        int[] windows={5,15,30};
        for(int i=0;i<windows.Length;i++){
            long cutoff=now.AddMinutes(-windows[i]).Ticks;
            foreach(Span span in spans){
                long ticks=Math.Min(now.Ticks,span.End.Ticks)-Math.Max(cutoff,span.Start.Ticks);
                if(ticks<=0)continue;
                long ms=ticks/TimeSpan.TicksPerMillisecond;
                entry.Durations[i*2]+=ms;
                if(span.Open)entry.Durations[i*2+1]+=ms;
            }
        }
        entries.Add(entry);
        try{Save();}catch{entries.Remove(entry);throw;}
        return entry;
    }
    public void Remove(Entry entry)
    {
        int i=entries.IndexOf(entry);
        if(i<0)return;
        entries.RemoveAt(i);
        try{Save();}catch{entries.Insert(i,entry);throw;}
    }
    internal IEnumerable<Entry> Latest { get { return Enumerable.Reverse(entries); } }
}

internal sealed class EventHistory : Surface
{
    private readonly ListView rows;
    private readonly EventDiary diary;
    public EventHistory(EventDiary data){
        diary=data;
        Text="闭嘴吧  ·  嗳气记录";
        Icon=Symbol();
        StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        ClientSize=new Size(D(784),D(443));
        Caption(this,"嗳气记录",22,11,220,44,22,Ink,true);
        Btn(this,"删除选中",644,15,117,34,false,Delete);
        Caption(this,"各列显示嗳气前的静默张嘴占比和实测静默时长。未检测到的时间不计入分母。",22,55,740,29,14,Muted);
        rows=Put(this,new ListView{View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,
             BorderStyle=BorderStyle.None,Font=Face(14),ForeColor=Ink},22,95,740,324);
        rows.Columns.Add("记录时间",D(196));
        foreach(int minutes in new[]{5,15,30})rows.Columns.Add("前 "+minutes+" 分钟",D(171));
        Reload();
    }
    public void Reload(){
        rows.BeginUpdate();
        rows.Items.Clear();
        foreach(EventDiary.Entry entry in diary.Latest)
            rows.Items.Add(new ListViewItem(new[]{entry.At.ToString("yyyy-MM-dd  HH:mm:ss"),entry.Summary(0),
                entry.Summary(1),entry.Summary(2)}){Tag=entry});
        rows.EndUpdate();
    }
    private void Delete(){
        if(rows.SelectedItems.Count!=1)return;
        var entry=(EventDiary.Entry)rows.SelectedItems[0].Tag;
        if(MessageBox.Show(this,"删除 "+entry.At.ToString("MM-dd HH:mm:ss")+" 的嗳气记录？","闭嘴吧",
            MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        try{diary.Remove(entry);Reload();}
        catch(Exception){MessageBox.Show(this,"无法保存更改，原记录已保留。");}
    }
}
