package top.thunderder.bizuiba;

import java.util.ArrayDeque;
import java.util.Arrays;

/** All distances are in image pixels. Gap and threshold are percentages of mouth width. */
final class Lip {
    static final int[] INDICES={61,291,82,87,13,14,312,317,1,33,263};
    static double gap(float[] p){
        for (float v:p) if(!Float.isFinite(v)) return Double.NaN;
        double dx=p[2]-p[0],dy=p[3]-p[1],w2=dx*dx+dy*dy;
        double offset=(p[16]-p[0])*dx+(p[17]-p[1])*dy;
        double eye2=Math.pow(p[18]-p[20],2)+Math.pow(p[19]-p[21],2);
        if(w2<484 || eye2<1600 || Math.abs(offset-w2*.5)>.42*w2) return Double.NaN;
        double sum=0;
        for(int i=4;i<=12;i+=4) {
            double cross=dx*(p[i+3]-p[i+1])-dy*(p[i+2]-p[i]);
            sum+=Math.abs(cross)*(i==8?2:1);
        }
        return 25*sum/w2;
    }

    static final int NONE=0, CLOSED=1, OPEN=2, MOVING=3;
    private record Sample(long at,double value) {}
    private final ArrayDeque<Sample> recent=new ArrayDeque<>();
    private long last=-1, movingUntil, openSince=-1, fastUntil;
    int state;
    double smooth;
    long span;
    boolean fast(long now){return now<fastUntil || state==OPEN;}
    long openMs(long now){return openSince<0 ? 0:now-openSince;}
    void reset(){
        recent.clear(); last=openSince=-1; state=NONE;
        movingUntil=fastUntil=span=0;
    }
    void accept(long t,double gap,double threshold) {
        if(!Double.isFinite(gap)){ reset(); return; }
        if(last>=0 && (t-last>1800 || t<=last)) reset();
        span=last<0 ? 0:t-last;
        if(last<0 || Math.abs(smooth-gap)>.6 || gap>=threshold*.8) fastUntil=t+1450;
        smooth=last<0 ? gap:gap*.65+smooth*.35;
        last=t;
        recent.add(new Sample(t,gap));
        while(recent.getFirst().at<t-2000) recent.removeFirst();
        int direction=0, turns=0;
        double pivot=recent.getFirst().value;
        for(Sample s:recent) {
            double change=s.value-pivot;
            if(Math.abs(change)>=Math.max(.8,threshold*.48)){
                int sign=change>0?1:-1;
                if(direction!=0 && sign!=direction) turns++;
                direction=sign; pivot=s.value;
            } else if(change*direction>0) pivot=s.value;
        }
        if(turns>=3) movingUntil=t+1100;
        boolean open=smooth>=threshold*(state==OPEN?.85:1);
        state=t<movingUntil ? MOVING : (open?OPEN:CLOSED);
        if(state!=OPEN) openSince=-1;
        else if(openSince<0) openSince=t;
    }
    static double calibrate(double[] closed,double[] parted) {
        if(closed.length<8 || parted.length<8) return Double.NaN;
        Arrays.sort(closed); Arrays.sort(parted);
        double a=closed[closed.length*3/4],b=parted[parted.length/4];
        if(b-a<.55 || b>35) return Double.NaN;
        return Math.max(.4,(a+b)/2);
    }
}
