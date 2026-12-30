package top.thunderder.bizuiba;

import android.Manifest;
import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.content.res.ColorStateList;
import android.graphics.*;
import android.graphics.drawable.*;
import android.os.*;
import android.view.*;
import android.widget.*;
import java.time.*;
import java.time.format.DateTimeFormatter;
import java.util.*;

public final class MainActivity extends Activity {
    static final int INK=0xff142f2b, PINE=0xff113e36, LIME=0xffd5f765, ORANGE=0xffffa478,
            PAPER=0xfff6f6ef, GRAY=0xff62746c, WHITE=Color.WHITE, GREEN=0xff236853;
    private static final DateTimeFormatter TIME=DateTimeFormatter.ofPattern("HH:mm:ss");
    private final Handler main=new Handler(Looper.getMainLooper());
    private final TextView[] values=new TextView[3];
    private Diary diary;
    private LinearLayout feed;
    private TextView toggle,preview,calibrate,headline,hint,countLabel,date;
    private Finder finder;
    private boolean show,calibrating,visible;
    private Monitor previous;
    private long lastRefresh,undoId,undoUntil;
    private int lastCount=-1;
    private LocalDate today;
    private final Runnable tick=new Runnable(){
        public void run(){
            if(!visible)return;
            refresh();
            main.postDelayed(this,Monitor.live!=null?170:750);
        }
    };
    private int dp(float n){return Math.round(n*getResources().getDisplayMetrics().density);}
    private GradientDrawable box(int color,int radius){
        GradientDrawable g=new GradientDrawable();g.setColor(color);g.setCornerRadius(dp(radius));return g;
    }
    private LinearLayout stack(boolean horizontal){
        LinearLayout v=new LinearLayout(this);
        v.setOrientation(horizontal?LinearLayout.HORIZONTAL:LinearLayout.VERTICAL);
        v.setGravity(Gravity.CENTER_VERTICAL);
        return v;
    }
    private void pad(View v,int x,int y){v.setPadding(dp(x),dp(y),dp(x),dp(y));}
    private <T extends View>T add(LinearLayout to,T v,int width,int height,int top){
        LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(width==0?0:width<0?width:dp(width),height<0?height:dp(height),width==0?1:0);
        lp.topMargin=dp(top);to.addView(v,lp);return v;
    }
    private void gap(LinearLayout v,int width){add(v,new Space(this),width,1,0);}
    private TextView label(String text,int size,int color,boolean bold){
        TextView t=new TextView(this);
        t.setIncludeFontPadding(false);t.setText(text);t.setTextSize(size);t.setTextColor(color);
        t.setGravity(Gravity.CENTER_VERTICAL);
        if(bold)t.setTypeface(Typeface.DEFAULT_BOLD);
        return t;
    }
    private TextView button(String s,int size,int fg,int bg,int radius,Runnable run){
        TextView t=label(s,size,fg,true);
        t.setGravity(Gravity.CENTER);t.setSingleLine();t.setFocusable(true);
        t.setBackground(new RippleDrawable(ColorStateList.valueOf(0x26000000),box(bg,radius),box(WHITE,radius)));
        t.setOnClickListener(v->run.run());return t;
    }
    private TextView centered(String s,int size,int color,boolean bold){
        TextView t=label(s,size,color,bold);t.setGravity(Gravity.CENTER);return t;
    }
    private void toast(String s){Toast.makeText(this,s,Toast.LENGTH_SHORT).show();}
    private void hero(LinearLayout body){
        LinearLayout card=add(body,stack(false),-1,-2,12);
        card.setBackground(box(PINE,28));pad(card,16,15);
        LinearLayout row=add(card,stack(true),-1,36,0);
        headline=add(row,label("●  待机",14,LIME,true),0,-1,0);
        headline.setPadding(dp(4),0,0,0);
        preview=add(row,button("显示预览",13,WHITE,0x22ffffff,20,()->{
            show=!show;Monitor m=Monitor.live;
            if(m!=null)m.setPreview(show);
            refresh();
        }),87,35,0);
        calibrate=add(row,button("校准",13,WHITE,0x22ffffff,20,this::calibration),69,35,0);
        ((LinearLayout.LayoutParams)calibrate.getLayoutParams()).leftMargin=dp(6);
        int height=getResources().getConfiguration().screenHeightDp<730?130:154;
        finder=add(card,new Finder(this),-1,height,1);
        hint=add(card,centered("",14,0xffd7e8df,false),-1,30,0);
        toggle=add(card,button("开始检测",17,INK,LIME,17,this::toggle),-1,52,10);
    }
    @Override protected void onCreate(Bundle b){
        super.onCreate(b);diary=Diary.get(this);
        if(Build.VERSION.SDK_INT>=27)getWindow().getDecorView().setSystemUiVisibility(
                View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR|View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR);
        else getWindow().setNavigationBarColor(INK);
        ScrollView scroll=new ScrollView(this);scroll.setBackgroundColor(PAPER);
        scroll.setVerticalScrollBarEnabled(false);
        if(Build.VERSION.SDK_INT>=30){
            getWindow().setDecorFitsSystemWindows(false);
            scroll.setOnApplyWindowInsetsListener((v,i)->{
                Insets in=i.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout());
                v.setPadding(in.left,in.top,in.right,in.bottom);return i;});
        }
        LinearLayout body=stack(false);body.setPadding(dp(19),dp(10),dp(19),dp(30));
        scroll.addView(body);
        LinearLayout title=add(body,stack(true),-1,56,0);
        add(title,label("闭嘴吧",29,INK,true),-2,-1,0);gap(title,11);
        date=add(title,label("",13,GRAY,false),0,-1,0);
        TextView settings=add(title,button("",14,INK,WHITE,22,this::settings),44,44,0);
        settings.setContentDescription("设置");
        settings.setCompoundDrawablesWithIntrinsicBounds(R.drawable.tune,0,0,0);
        pad(settings,10,0);
        hero(body);
        TextView log=add(body,button("＋   记录嗳气",18,INK,ORANGE,20,this::recordEvent),-1,60,12);
        log.setContentDescription("记录嗳气");
        LinearLayout sub=add(body,stack(true),-1,47,11);
        add(sub,label("今日概览",18,INK,true),0,-1,0);
        add(sub,button("历史记录   ›",14,GREEN,0,15,()->history(LocalDate.now())),96,44,0);
        LinearLayout metrics=add(body,stack(true),-1,93,1);
        metrics.setBackground(box(WHITE,20));
        String[] names={"静默张嘴占比","静默时长","嗳气次数"};
        for(int i=0;i<3;i++){
            if(i>0){View v=add(metrics,new View(this),1,36,0);v.setBackgroundColor(0xffedf0eb);}
            LinearLayout part=add(metrics,stack(false),0,-1,0);
            values[i]=add(part,centered("—",22,INK,true),-1,33,0);
            values[i].setAutoSizeTextTypeUniformWithConfiguration(13,22,1,android.util.TypedValue.COMPLEX_UNIT_SP);
            add(part,centered(names[i],12,GRAY,false),-1,21,3);
        }
        countLabel=add(body,label("嗳气时间线",18,INK,true),-1,40,13);
        feed=add(body,stack(false),-1,-2,3);
        add(body,centered("仅检测唇缝，无法判断气流。鼻塞时请勿勉强闭嘴。",12,GRAY,false),-1,-2,12);
        setContentView(scroll);
    }
    private void recordEvent(){
        undoId=diary.record();undoUntil=SystemClock.elapsedRealtime()+10000;
        lastCount=-1;lastRefresh=0;refresh();
        toast("已记录嗳气  "+TIME.format(LocalTime.now()));
    }
    private void toggle(){
        Monitor m=Monitor.live;
        if(m!=null){
            if(m.phase!=0){m.calibrate(0);calibrating=false;refresh();return;}
            stopService(new Intent(this,Monitor.class));return;
        }
        ArrayList<String> need=new ArrayList<>();
        if(checkSelfPermission(Manifest.permission.CAMERA)!=PackageManager.PERMISSION_GRANTED)need.add(Manifest.permission.CAMERA);
        if(Build.VERSION.SDK_INT>=33 && checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS)!=PackageManager.PERMISSION_GRANTED)
            need.add(Manifest.permission.POST_NOTIFICATIONS);
        if(!need.isEmpty())requestPermissions(need.toArray(new String[0]),1);
        else start();
    }
    private void start(){
        Monitor.error="";show=true;
        try{startForegroundService(new Intent(this,Monitor.class));}
        catch(RuntimeException e){toast("请在应用前台启动检测");}
    }
    @Override public void onRequestPermissionsResult(int code,String[] permissions,int[] results){
        super.onRequestPermissionsResult(code,permissions,results);
        if(code!=1)return;
        if(checkSelfPermission(Manifest.permission.CAMERA)==PackageManager.PERMISSION_GRANTED)start();
        else new AlertDialog.Builder(this).setTitle("摄像头未授权")
                .setMessage("检测需要前置摄像头。你仍可以记录嗳气。")
                .setNegativeButton("知道了",null).setPositiveButton("应用设置",(d,w)->startActivity(new Intent(
                        android.provider.Settings.ACTION_APPLICATION_DETAILS_SETTINGS,android.net.Uri.parse("package:"+getPackageName())))).show();
    }
    private void calibration(){
        Monitor m=Monitor.live;
        if(m==null){toast("请先开始检测");return;}
        if(m.phase==3){m.calibrate(2);return;}
        if(m.phase!=0)return;
        new AlertDialog.Builder(this).setTitle("校准微张")
            .setMessage("保持平常坐姿，先自然合唇 4 秒。等提示后，微微张嘴到你想被提醒的程度，点「采微张」再保持 4 秒。校准期间不计入统计。")
            .setPositiveButton("采集合唇",(d,w)->{
                if(m==Monitor.live){show=true;m.setPreview(true);calibrating=true;m.calibrate(1);refresh();}
            }).setNegativeButton("取消",null).show();
    }
    @Override protected void onResume(){
        super.onResume();visible=true;lastRefresh=0;lastCount=-1;
        if(Monitor.live!=null)Monitor.live.setPreview(show);tick.run();
    }
    @Override protected void onPause(){
        visible=false;main.removeCallbacks(tick);Monitor m=Monitor.live;
        if(m!=null){m.setPreview(false);if(m.phase!=0)m.calibrate(0);}
        calibrating=false;finder.set(null);super.onPause();
    }
    private void refresh(){
        Monitor m=Monitor.live;long now=SystemClock.elapsedRealtime();
        if(m!=previous){previous=m;if(m!=null)m.setPreview(show);else {show=false;calibrating=false;}}
        preview.setVisibility(m==null?View.GONE:View.VISIBLE);
        calibrate.setVisibility(m==null?View.GONE:View.VISIBLE);
        if(m==null){
            headline.setText("●  镜头已关闭");
            hint.setText(Monitor.error.isEmpty()?"将手机立在面前，保持嘴唇入镜":Monitor.error);
            toggle.setText("▶   开始检测");finder.set(null);
        } else {
            Monitor.Frame f=m.frame;
            boolean stale=f.time()>0 && now-f.time()>2500;
            finder.set(stale?null:f);
            String state=switch(f.state()){
                case Lip.OPEN -> "静默张嘴";
                case Lip.CLOSED -> "自然合唇";
                case Lip.MOVING -> "反复开合，疑似说话";
                default -> "检测中";
            };
            if(stale)state="等待画面";
            if(m.phase!=0)state="校准中";
            headline.setText("●  "+state);
            preview.setText(show?"隐藏预览":"显示预览");
            calibrate.setText(m.phase==3?"采微张":"校准");
            toggle.setText(m.phase==0?"■   停止检测":"取消校准");
            if(calibrating && m.phase==0){calibrating=false;if(!m.calibration.isEmpty())toast(m.calibration);}
            String detail=f.message();
            if(detail.isEmpty())detail=String.format(Locale.CHINA,"唇缝 %.2f%%     /     阈值 %.2f%%",f.gap(),Monitor.threshold(this));
            hint.setText(stale?"没有收到新画面，暂停统计":m.phase==0?detail:m.calibration);
        }
        if(now-lastRefresh<900 && lastRefresh>0)return;
        lastRefresh=now;
        LocalDate d=LocalDate.now();
        if(!d.equals(today)){
            today=d;lastCount=-1;
            date.setText(DateTimeFormatter.ofPattern("M月d日  E",Locale.CHINA).format(d));
        }
        Diary.Stats s=diary.day(d);
        values[0].setText(s.ratio());values[1].setText(Diary.Stats.duration(s.quiet));values[2].setText(""+s.count);
        if(undoId>0 && now>=undoUntil){undoId=0;lastCount=-1;}
        if(lastCount!=s.count){
            lastCount=s.count;feed.removeAllViews();
            ArrayList<Diary.Event> list=diary.events(d);
            if(list.isEmpty()){
                TextView empty=add(feed,centered("今天还没有记录，嗳气时点一下橙色按钮",14,GRAY,false),-1,66,0);
                empty.setBackground(box(WHITE,18));
            }
            for(int i=0;i<Math.min(6,list.size());i++)eventRow(feed,list.get(i),null);
            if(list.size()>6)add(feed,button("查看全部 "+list.size()+" 条",14,GREEN,WHITE,15,()->history(today)),-1,45,8);
        }
    }
    private String time(Diary.Event e){
        return TIME.format(Instant.ofEpochMilli(e.time()).atZone(ZoneId.systemDefault()));
    }
    private void eventRow(LinearLayout list,Diary.Event e,Dialog parent){
        LinearLayout row=add(list,stack(true),-1,63,5);row.setBackground(box(WHITE,17));pad(row,14,0);
        TextView dot=add(row,centered("●",16,0xffe37a49,true),20,-1,0);gap(row,9);
        LinearLayout words=add(row,stack(false),0,-1,0);
        add(words,label(time(e)+"   嗳气",15,INK,true),-1,23,0);
        Diary.Stats s=diary.stats(e.time()-300000,e.time());
        add(words,label("前 5 分钟   "+s.summary(),12,GRAY,false),-1,21,0);
        row.setOnClickListener(v->detail(e,parent));
        if(parent==null && e.id()==undoId){
            add(row,button("撤销",14,GREEN,0xffeef4ee,14,()->{
                diary.remove(e.id());undoId=0;lastRefresh=0;refresh();toast("已撤销");
            }),53,38,0);
        }else add(row,centered("›",23,GRAY,false),20,-1,0);
    }
    private void detail(Diary.Event e,Dialog parent){
        StringBuilder sb=new StringBuilder("嗳气前的静默张嘴占比 · 实测静默时长\n");
        for(int min:Diary.WINDOWS){
            Diary.Stats s=diary.stats(e.time()-min*60000L,e.time());
            sb.append("\n前 ").append(min).append(" 分钟     ").append(s.summary());
        }
        sb.append("\n\n未检测、未识别到单人和疑似说话的时间不计入分母。只反映嘴唇状态。");
        new AlertDialog.Builder(this).setTitle(time(e)+"  ·  嗳气").setMessage(sb.toString())
                .setPositiveButton("完成",null).setNegativeButton("删除记录",(dialog,w)->
                new AlertDialog.Builder(this).setTitle("删除 "+time(e)+" 的记录？").setNegativeButton("取消",null)
                        .setPositiveButton("删除",(d,which)->{
                            diary.remove(e.id());lastRefresh=0;refresh();
                            if(parent!=null){parent.dismiss();history(Instant.ofEpochMilli(e.time()).atZone(ZoneId.systemDefault()).toLocalDate());}
                        }).show()).show();
    }
    private void history(LocalDate d){
        ScrollView scroll=new ScrollView(this);scroll.setBackgroundColor(PAPER);
        LinearLayout v=stack(false);pad(v,16,14);scroll.addView(v);
        AlertDialog dlg=new AlertDialog.Builder(this).setView(scroll).setPositiveButton("完成",null).create();
        LinearLayout row=add(v,stack(true),-1,48,0);
        add(row,button("‹",26,INK,WHITE,24,()->{dlg.dismiss();history(d.minusDays(1));}),46,-1,0);
        add(row,button(d.toString()+"  ▾",17,INK,0,20,()->{
            DatePickerDialog picker=new DatePickerDialog(this,(view,year,month,day)->{
                dlg.dismiss();history(LocalDate.of(year,month+1,day));},d.getYear(),d.getMonthValue()-1,d.getDayOfMonth());
            picker.getDatePicker().setMaxDate(System.currentTimeMillis());picker.show();
        }),0,-1,0);
        boolean past=d.isBefore(LocalDate.now());
        add(row,button("›",26,past?INK:0xffcfd2cb,WHITE,24,()->{if(past){dlg.dismiss();history(d.plusDays(1));}}),46,-1,0);
        Diary.Stats s=diary.day(d);
        String summary="静默张嘴占比     "+s.ratio()+"\n静默张嘴时长     "+Diary.Stats.duration(s.open)
                +"\n实测静默时长     "+Diary.Stats.duration(s.quiet)+"\n疑似说话时长     "+Diary.Stats.duration(s.moving);
        TextView totals=add(v,label(summary,15,WHITE,false),-1,-2,16);
        totals.setLineSpacing(dp(6),1);pad(totals,16,16);totals.setBackground(box(PINE,19));
        add(v,label("嗳气记录   "+s.count+" 次",17,INK,true),-1,40,12);
        for(Diary.Event e:diary.events(d))eventRow(v,e,dlg);
        dlg.show();
    }
    private void settings(){
        LinearLayout v=stack(false);pad(v,23,12);
        SharedPreferences prefs=Monitor.prefs(this);
        Switch alert=new Switch(this);alert.setText("振动提醒");alert.setChecked(prefs.getBoolean("alert",false));
        alert.setOnCheckedChangeListener((b,on)->prefs.edit().putBoolean("alert",on).apply());
        add(v,alert,-1,47,0);
        add(v,label("持续张嘴 8 秒后振动，两次至少间隔 2 分钟。",14,GRAY,false),-1,-2,2);
        TextView value=add(v,label("",16,INK,true),-1,40,12);
        Runnable update=()->value.setText(String.format(Locale.CHINA,"唇缝阈值   %.2f%%",Monitor.threshold(this)));
        update.run();
        LinearLayout adjust=add(v,stack(true),-1,44,2);
        for(int sign:new int[]{-1,1}){
            if(sign==1)gap(adjust,10);
            add(adjust,button(sign<0?"− 0.2%":"+ 0.2%",16,INK,0xffedf2e7,12,()->{
                prefs.edit().putFloat("gap",Math.min(35f,Math.max(.4f,Monitor.threshold(this)+sign*.2f))).apply();
                update.run();
            }),0,-1,0);
        }
        TextView info=add(v,label("阈值越低越敏感。开始检测后，可在画面右上角校准。\n\n切换应用后继续检测，后台不显示预览。请在首页或通知栏停止检测。\n\n画面仅在本机内存处理，不保存照片或关键点。时长和嗳气时间只保存在本机。",14,GRAY,false),-1,-2,18);
        info.setLineSpacing(dp(3),1);
        ScrollView scroll=new ScrollView(this);scroll.addView(v);
        new AlertDialog.Builder(this).setTitle("检测设置").setView(scroll).setPositiveButton("完成",null).show();
    }
}
