package top.thunderder.bizuiba;

import android.app.*;
import android.os.Bundle;
import android.graphics.*;
import com.google.mediapipe.framework.image.BitmapImageBuilder;
import java.util.Arrays;

/** Invoke with adb shell am instrument -w. The optional portrait lives in the test APK only. */
public final class PortraitCheck extends Instrumentation {
    @Override public void onCreate(Bundle args){super.onCreate(args);start();}
    @Override public void onStart(){
        Bundle result=new Bundle();
        try {
            try(Diary diary=new Diary(getTargetContext(),null)){
                long t=2_000_000L;
                for(int i=1800;i>=1;i--){
                    int type=i<=300?Lip.OPEN:i<=900?Lip.MOVING:Lip.CLOSED;
                    diary.add(t-i*1000L,t-i*1000L+1000,type);
                }
                for(int n:Diary.WINDOWS){
                    Diary.Stats s=diary.stats(t-n*60000L,t);
                    if(s.open!=300000 || s.quiet!=(n==30?1200000:300000))throw new AssertionError("window "+n+" open "+s.open+" quiet "+s.quiet);
                }
                diary.flush();
                if(diary.stats(t-8200,t-200).open!=8000)throw new AssertionError("clip");
                result.putString("windows","5, 15, 30 min OK");
            }
            if(Arrays.asList(getContext().getAssets().list("")).contains("portrait.jpg")){
                try(var stream=getContext().getAssets().open("portrait.jpg");
                    var model=FrontCamera.createModel(getTargetContext())){
                    Bitmap bitmap=BitmapFactory.decodeStream(stream);
                    var image=new BitmapImageBuilder(bitmap).build();
                    try {
                        var faces=model.detect(image);
                        if(faces.faceLandmarks().size()!=1)throw new AssertionError("expected 1 face");
                        float[] p=FrontCamera.coordinates(faces,bitmap);
                        double gap=Lip.gap(p);
                        if(!Double.isFinite(gap)||gap<=0)throw new AssertionError("gap "+gap);
                        result.putString("portrait","landmarks "+faces.faceLandmarks().get(0).size()+", gap "+gap+"%");
                    }finally{image.close();}
                }
            }
            finish(Activity.RESULT_OK,result);
        }catch(Throwable e){result.putString("error",android.util.Log.getStackTraceString(e));finish(Activity.RESULT_CANCELED,result);}
    }
}
