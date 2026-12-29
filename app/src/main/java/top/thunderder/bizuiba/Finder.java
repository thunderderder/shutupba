package top.thunderder.bizuiba;

import android.content.Context;
import android.graphics.*;
import android.view.View;
import static top.thunderder.bizuiba.MainActivity.*;

final class Finder extends View {
    private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG|Paint.FILTER_BITMAP_FLAG);
    private final Path path=new Path();
    private final RectF lens=new RectF(2,-54,148,34);
    private Monitor.Frame frame;
    Finder(Context c){super(c);}
    void set(Monitor.Frame next){if(frame!=next){frame=next;invalidate();}}
    private void fill(int color){p.setStyle(Paint.Style.FILL);p.setColor(color);}
    private void stroke(int color,float width){
        p.setColor(color);p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(width);
        p.setStrokeJoin(Paint.Join.ROUND);p.setStrokeCap(Paint.Cap.ROUND);
    }
    private void sparkle(Canvas c,float x,float y,float size){
        c.save();c.translate(x,y);c.scale(size,size);
        path.reset();path.moveTo(0,-1);
        for(int i=0;i<4;i++){
            path.quadTo(.08f,-.08f,1,0);path.lineTo(0,0);path.close();
            c.drawPath(path,p);c.rotate(90);
        }
        c.restore();
    }
    private void mascot(Canvas c,int state){
        boolean open=state==Lip.OPEN;
        for(int i=0;i<3;i++){
            stroke(0x16d4f494,1);c.drawCircle(0,0,82+i*33,p);
        }
        fill(0x44051513);c.drawOval(-57,58,57,69,p);
        fill(LIME);sparkle(c,-109,-26,10);sparkle(c,106,22,6);
        fill(ORANGE);sparkle(c,117,9,11);sparkle(c,-96,-39,4);
        c.save();c.rotate(-6);
        fill(open?ORANGE:LIME);
        path.reset();path.moveTo(-64,13);
        path.cubicTo(-66,-24,-38,-56,-1,-56);
        path.cubicTo(39,-57,65,-23,64,15);
        path.cubicTo(63,47,42,55,0,55);
        path.cubicTo(-45,55,-63,44,-64,13);c.drawPath(path,p);
        fill(0x4affffff);c.drawOval(-38,-43,-19,-36,p);
        fill(INK);
        for(int s:new int[]{-1,1}){
            float x=s*21;
            if(state==Lip.CLOSED){stroke(INK,4);c.drawArc(x-6,-13,x+6,-4,0,180,false,p);fill(INK);}
            else c.drawRoundRect(x-3.6f,-16,x+3.6f,-1,4,4,p);
            fill(open?0xffffd0a8:0xffffa576);c.drawOval(s*38-7,2,s*38+7,9,p);fill(INK);
        }
        if(open||state==Lip.MOVING){
            c.drawOval(-12,10,12,open?34:23,p);
            if(open){fill(0xffffa39b);c.drawOval(-7,24,7,32,p);}
        }else {
            stroke(INK,4.6f);c.drawLine(-21,21,21,21,p);
            c.drawLine(-8,15,-8,27,p);c.drawLine(8,15,8,27,p);
        }
        c.restore();
    }
    @Override protected void onDraw(Canvas c){
        float w=getWidth(),h=getHeight(),scale=Math.min(h/165f,w/310f);
        c.translate(w/2,h/2);c.scale(scale,scale);
        Bitmap b=frame==null?null:frame.image();
        float[] points=frame==null?null:frame.points();
        boolean zoom=b!=null && !b.isRecycled() && points!=null && Double.isFinite(frame.gap());
        if(zoom)c.translate(-74,0);
        if(b==null||b.isRecycled())mascot(c,frame==null?0:frame.state());
        else {
            float k=Math.min(260f/b.getWidth(),159f/b.getHeight());
            c.save();c.scale(-k,k);c.translate(-b.getWidth()/2f,-b.getHeight()/2f);
            fill(Color.WHITE);c.drawBitmap(b,0,0,p);
            c.restore();
        }
        stroke(0x99edfff1,2.1f);
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2){
            c.save();c.scale(x,y);if(zoom)c.translate(-16,0);
            path.reset();path.moveTo(65,69);path.lineTo(74,69);
            path.quadTo(82,69,82,61);path.lineTo(82,52);c.drawPath(path,p);c.restore();
        }
        if(zoom){
            c.translate(74,0);
            float[] q=points;
            int tint=frame.state()==Lip.OPEN?ORANGE:LIME;
            float k=112f/(float)Math.hypot(q[2]-q[0],q[3]-q[1]);
            c.save();
            path.reset();path.addRoundRect(lens,14,14,Path.Direction.CW);c.clipPath(path);
            c.translate(lens.centerX(),lens.centerY());c.scale(-k,k);
            c.translate(-(q[0]+q[2])/2,-(q[9]+q[11])/2);
            fill(Color.WHITE);c.drawBitmap(b,0,0,p);
            for(int i=4;i<=12;i+=4){
                stroke(tint,1.7f/k);c.drawLine(q[i],q[i+1],q[i+2],q[i+3],p);
                for(int j=i;j<i+4;j+=2){
                    fill(INK);c.drawCircle(q[j],q[j+1],3f/k,p);
                    fill(tint);c.drawCircle(q[j],q[j+1],2.1f/k,p);
                }
            }
            c.restore();
            fill(0xffdeeee4);p.setTextSize(12);p.setTextAlign(Paint.Align.CENTER);
            c.drawText("唇部放大",75,55,p);
        }
    }
}
