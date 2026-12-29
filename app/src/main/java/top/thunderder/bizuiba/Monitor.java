package top.thunderder.bizuiba;

import android.app.*;
import android.content.*;
import android.graphics.Bitmap;
import android.os.*;
import android.util.Log;
import java.util.ArrayList;
import java.util.Locale;

public final class Monitor extends Service {
    static volatile Monitor live;
    static volatile String error="";
    private final Lip lip=new Lip();
    private FrontCamera front;
    private HandlerThread thread;
    private Handler worker;
    private Diary diary;
    private long lastAlert,lastWall,lastLog;
    volatile boolean preview;
    record Frame(int state,double gap,String message,Bitmap image,float[] points,long time) {}
    volatile Frame frame=new Frame(0,0,"正在启动摄像头",null,null,0);
    volatile int phase;
    volatile String calibration="";
    private long since;
    private double[] closed;
    private final ArrayList<Double> samples=new ArrayList<>();

    static SharedPreferences prefs(Context c){return c.getSharedPreferences("options",MODE_PRIVATE);}
    static float threshold(Context c){return prefs(c).getFloat("gap",2f);}
    @Override public IBinder onBind(Intent i){return null;}
    @Override public void onCreate(){
        super.onCreate();
        diary=Diary.get(this);
        NotificationChannel channel=new NotificationChannel("watch","摄像头检测",NotificationManager.IMPORTANCE_LOW);
        channel.setShowBadge(false);
        getSystemService(NotificationManager.class).createNotificationChannel(channel);
    }
    private PendingIntent action(String key){
        return PendingIntent.getService(this,0,new Intent(this,Monitor.class).setAction(key),PendingIntent.FLAG_IMMUTABLE);
    }
    private Notification notification(){
        String label=lastLog==0?"正在使用前置摄像头":"已记录嗳气  "+android.text.format.DateFormat.format("HH:mm:ss",lastLog);
        return new Notification.Builder(this,"watch").setSmallIcon(R.drawable.note)
                .setContentTitle("闭嘴吧 · 检测中").setContentText(label).setOnlyAlertOnce(true)
                .setOngoing(true).setVisibility(Notification.VISIBILITY_PRIVATE)
                .setContentIntent(PendingIntent.getActivity(this,0,new Intent(this,MainActivity.class)
                .addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP),PendingIntent.FLAG_IMMUTABLE))
                .addAction(new Notification.Action.Builder(null,"记录嗳气",action("log")).build())
                .addAction(new Notification.Action.Builder(null,"停止检测",action("stop")).build()).build();
    }
    @Override public int onStartCommand(Intent intent,int flags,int id){
        String action=intent==null?null:intent.getAction();
        if("stop".equals(action)){stopSelf();return START_NOT_STICKY;}
        if("log".equals(action)){
            diary.record();
            if(live==this){
                lastLog=System.currentTimeMillis();
                getSystemService(NotificationManager.class).notify(7,notification());
            } else stopSelf();
            return START_NOT_STICKY;
        }
        if(live==this)return START_NOT_STICKY;
        try {startForeground(7,notification());}
        catch(RuntimeException e){error="相机权限不可用，请返回应用重试";stopSelf();return START_NOT_STICKY;}
        error="";live=this;
        thread=new HandlerThread("face");
        thread.start();worker=new Handler(thread.getLooper());
        front=new FrontCamera(this,worker);
        worker.post(front::open);
        return START_NOT_STICKY;
    }
    void fail(String message,Throwable cause){
        if(live!=this)return;
        if(cause!=null)Log.e("Bizui",message,cause);
        error=message;stopSelf();
    }
    synchronized void setPreview(boolean value){
        preview=value;
        if(!value){
            Frame f=frame;
            frame=new Frame(f.state,f.gap,f.message,null,null,f.time);
        }
    }
    synchronized void calibrate(int step){
        if(step==2 && (phase!=3 || closed==null))return;
        phase=step;since=0;samples.clear();calibration="";
        lip.reset();lastWall=0;diary.flush();
    }
    private void collect(long t,double gap){
        if(phase==3)return;
        if(!Double.isFinite(gap)){samples.clear();since=0;calibration="请正对镜头，保持单人入镜";return;}
        if(since==0)since=t;
        long remaining=4000-(t-since);
        calibration=(phase==1?"自然合唇":"保持微张")+"  ·  "+Math.max(1,(remaining+999)/1000)+" 秒";
        if(t-since>500)samples.add(gap);
        if(remaining>0)return;
        double[] values=samples.stream().mapToDouble(d->d).toArray();
        if(phase==1){closed=values;phase=3;calibration="合唇已采集，请准备微张";}
        else {
            double value=Lip.calibrate(closed,values);
            if(Double.isFinite(value)){
                prefs(this).edit().putFloat("gap",(float)value).apply();
                calibration=String.format(Locale.CHINA,"校准完成，阈值 %.2f%%",value);
            }else calibration="差异太小或画面不稳，已保留原阈值";
            phase=0;
        }
    }
    synchronized int sample(long t,double gap,String message,Bitmap image,float[] points){
        if(live!=this)return 1000;
        long wall=System.currentTimeMillis();
        if(phase!=0)collect(t,gap);
        else {
            int previous=lip.state;
            lip.accept(t,gap,threshold(this));
            if(lip.span>0 && lastWall>0 && Math.abs(wall-lastWall-lip.span)<200){
                int type=lip.state==Lip.MOVING || previous==Lip.MOVING?Lip.MOVING:previous;
                diary.add(lastWall,wall,type);
            } else diary.flush();
            lastWall=wall;
            if(lip.openMs(t)>=8000 && (lastAlert==0||t-lastAlert>=120000) && prefs(this).getBoolean("alert",false)){
                lastAlert=t;
                Vibrator motor=getSystemService(Vibrator.class);
                if(motor!=null && motor.hasVibrator()) motor.vibrate(VibrationEffect.createOneShot(200,VibrationEffect.DEFAULT_AMPLITUDE));
            }
        }
        frame=new Frame(lip.state,gap,message,preview?image:null,preview?points:null,t);
        return phase!=0||preview||lip.fast(t)?150:900;
    }
    @Override public void onDestroy(){
        if(live==this)live=null;
        if(front!=null){
            front.closed=true;
            worker.post(()->{try{front.release();}finally{thread.quitSafely();}});
        }
        synchronized(this){diary.flush();setPreview(false);}
        stopForeground(STOP_FOREGROUND_REMOVE);
        super.onDestroy();
    }
}
