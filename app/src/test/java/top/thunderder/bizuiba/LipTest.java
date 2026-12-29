package top.thunderder.bizuiba;

import org.junit.Test;
import static org.junit.Assert.*;

public class LipTest {
    @Test public void weightedProjectionMatchesWindows(){
        float[] p={0,100,100,100,25,98,25,100,50,97,50,103,75,98,75,102,50,50,0,0,100,0};
        assertEquals(4.5,Lip.gap(p),.00001);
        for(int i=0;i<p.length;i+=2){
            float x=p[i];p[i]=-p[i+1]*2;p[i+1]=x*2;
        }
        assertEquals(4.5,Lip.gap(p),.00001);
        p[17]=200;
        assertTrue(Double.isNaN(Lip.gap(p)));
    }
    @Test public void trackStableAndInterrupt(){
        Lip lip=new Lip();lip.accept(100,4,2);
        for(long t=300;t<=8100;t+=200)lip.accept(t,4,2);
        assertEquals(8000,lip.openMs(8100));
        lip.accept(10000,4,2);
        assertEquals(0,lip.span);assertEquals(0,lip.openMs(10000));
        lip.accept(10200,Double.NaN,2);assertEquals(Lip.NONE,lip.state);
        lip.accept(10300,0,2);assertEquals(0,lip.span);
    }
    @Test public void repeatedChangesExcluded(){
        Lip l=new Lip();for(int i=0;i<7;i++)l.accept(1000+i*170,i%2*5,2);
        assertEquals(Lip.MOVING,l.state);
        for(int i=7;i<40;i++)l.accept(1000+i*170,0,2);
        assertEquals(Lip.CLOSED,l.state);
    }
    @Test public void calibrationRejectsOverlap(){
        assertTrue(Double.isNaN(Lip.calibrate(new double[10],new double[10])));
        double[] parted={4,4,4,4,4,4,4,4,20};
        assertEquals(2,Lip.calibrate(new double[10],parted),.01);
    }
}
