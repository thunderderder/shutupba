package top.thunderder.bizuiba;

import android.content.Context;
import android.database.Cursor;
import android.database.sqlite.SQLiteDatabase;
import android.database.sqlite.SQLiteOpenHelper;

import java.time.*;
import java.util.ArrayList;
import java.util.Locale;

final class Diary extends SQLiteOpenHelper {
    static final int[] WINDOWS={5,15,30};
    static final class Stats {
        long quiet,open,moving;
        int count;
        String ratio(){return quiet==0?"—":String.format(Locale.CHINA,"%.1f%%",100d*open/quiet);}
        static String duration(long ms) {
            long sec=ms/1000;
            if(sec<60) return sec+"秒";
            if(sec<3600) return sec/60+"分"+sec%60+"秒";
            return sec/3600+"时"+sec%3600/60+"分";
        }
        String summary(){return quiet==0?"无静默数据":ratio()+"  ·  "+duration(quiet);}
    }
    record Event(long id,long time) {}
    private static Diary instance;
    static synchronized Diary get(Context c){
        if(instance==null) instance=new Diary(c.getApplicationContext(),"local.db");
        return instance;
    }
    Diary(Context c,String name){super(c,name,null,1);}
    @Override public void onCreate(SQLiteDatabase db){
        db.execSQL("CREATE TABLE spans(a INTEGER,b INTEGER,state INTEGER)");
        db.execSQL("CREATE INDEX endpoint ON spans(b)");
        db.execSQL("CREATE TABLE events(id INTEGER PRIMARY KEY AUTOINCREMENT,at INTEGER)");
        db.execSQL("CREATE INDEX date ON events(at)");
    }
    @Override public void onUpgrade(SQLiteDatabase db,int from,int to){}
    static long midnight(LocalDate d){return d.atStartOfDay(ZoneId.systemDefault()).toInstant().toEpochMilli();}
    synchronized long record(){
        android.content.ContentValues v=new android.content.ContentValues();
        v.put("at",System.currentTimeMillis());
        return getWritableDatabase().insertOrThrow("events",null,v);
    }
    synchronized void remove(long id){
        getWritableDatabase().delete("events","id=?",new String[]{""+id});
    }
    synchronized ArrayList<Event> events(LocalDate date) {
        ArrayList<Event> list=new ArrayList<>();
        try(Cursor c=getReadableDatabase().rawQuery("SELECT id,at FROM events WHERE at>=? AND at<? ORDER BY at DESC,id DESC",
                new String[]{""+midnight(date),""+midnight(date.plusDays(1))})){
            while(c.moveToNext()) list.add(new Event(c.getLong(0),c.getLong(1)));
        }
        return list;
    }
    // Keep the current run in memory for at most 15 s. Reads include it.
    private long start,end;
    private int state;
    synchronized void add(long a,long b,int s){
        if(b<=a || b-a>1800 || s==Lip.NONE){ flush(); return; }
        if(state!=s || end!=a || b-start>15000) flush();
        if(state==Lip.NONE) {start=a;state=s;}
        end=b;
    }
    synchronized void flush(){
        if(state!=Lip.NONE) getWritableDatabase().execSQL("INSERT INTO spans VALUES(?,?,?)",new Object[]{start,end,state});
        state=Lip.NONE;
    }
    private static void include(Stats s,int type,long ms){
        if(ms<=0) return;
        if(type==Lip.MOVING) s.moving+=ms;
        else {s.quiet+=ms;if(type==Lip.OPEN)s.open+=ms;}
    }
    synchronized Stats stats(long a,long b){
        Stats s=new Stats();
        SQLiteDatabase db=getReadableDatabase();
        // rawQuery binds text. Scalar MIN/MAX require explicit numeric operands.
        try(Cursor c=db.rawQuery("SELECT state,SUM(MIN(b,CAST(? AS INTEGER))-MAX(a,CAST(? AS INTEGER))) FROM spans WHERE b>? AND a<? AND b<=? GROUP BY state",
                new String[]{""+b,""+a,""+a,""+b,""+(b+15000)})){
            while(c.moveToNext()) include(s,c.getInt(0),c.getLong(1));
        }
        if(state!=Lip.NONE) include(s,state,Math.min(b,end)-Math.max(a,start));
        try(Cursor c=db.rawQuery("SELECT COUNT(*) FROM events WHERE at>=? AND at<?",new String[]{""+a,""+b})){
            c.moveToFirst(); s.count=c.getInt(0);
        }
        return s;
    }
    Stats day(LocalDate date){return stats(midnight(date),midnight(date.plusDays(1)));}
}
