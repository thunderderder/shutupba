package top.thunderder.bizuiba;

import android.annotation.SuppressLint;
import android.content.Context;
import android.graphics.*;
import android.hardware.camera2.*;
import android.hardware.camera2.params.StreamConfigurationMap;
import android.media.Image;
import android.media.ImageReader;
import android.os.*;
import android.util.Range;
import android.util.Size;

import com.google.mediapipe.framework.image.*;
import com.google.mediapipe.tasks.core.BaseOptions;
import com.google.mediapipe.tasks.vision.facelandmarker.*;

import java.nio.ByteBuffer;
import java.util.*;

final class FrontCamera {
    private final Monitor owner;
    private final Handler worker;
    private CameraDevice camera;
    private CameraCaptureSession session;
    private ImageReader reader;
    private FaceLandmarker model;
    private int orientation;
    private int[] rgb;
    private long next;
    volatile boolean closed;
    FrontCamera(Monitor service,Handler handler){owner=service;worker=handler;}

    @SuppressLint("MissingPermission")
    void open(){
        if(closed)return;
        try {
            CameraManager manager=owner.getSystemService(CameraManager.class);
            String id=null;
            for(String key:manager.getCameraIdList()){
                if(Objects.equals(manager.getCameraCharacteristics(key).get(CameraCharacteristics.LENS_FACING),CameraCharacteristics.LENS_FACING_FRONT)){
                    id=key;break;
                }
            }
            if(id==null){owner.fail("没有找到前置摄像头",null);return;}
            CameraCharacteristics c=manager.getCameraCharacteristics(id);
            StreamConfigurationMap map=c.get(CameraCharacteristics.SCALER_STREAM_CONFIGURATION_MAP);
            Size size=Arrays.stream(map.getOutputSizes(ImageFormat.YUV_420_888))
                    .min(Comparator.comparingLong(s->Math.abs((long)s.getWidth()*s.getHeight()-640*480))).get();
            orientation=c.get(CameraCharacteristics.SENSOR_ORIENTATION);
            Range<Integer>[] rates=c.get(CameraCharacteristics.CONTROL_AE_AVAILABLE_TARGET_FPS_RANGES);
            Range<Integer> rate=rates==null?null:Arrays.stream(rates).filter(r->r.getUpper()>=10)
                    .min(Comparator.comparingInt(r->r.getUpper()*100+r.getLower())).orElse(null);
            model=createModel(owner);
            reader=ImageReader.newInstance(size.getWidth(),size.getHeight(),ImageFormat.YUV_420_888,3);
            reader.setOnImageAvailableListener(this::analyze,worker);
            if(closed) return;
            manager.openCamera(id,new CameraDevice.StateCallback(){
                @Override public void onOpened(CameraDevice device){
                    if(closed){device.close();return;}
                    camera=device;
                    try{
                        CaptureRequest.Builder b=camera.createCaptureRequest(CameraDevice.TEMPLATE_PREVIEW);
                        b.addTarget(reader.getSurface());
                        if(rate!=null)b.set(CaptureRequest.CONTROL_AE_TARGET_FPS_RANGE,rate);
                        camera.createCaptureSession(Collections.singletonList(reader.getSurface()),new CameraCaptureSession.StateCallback(){
                            @Override public void onConfigured(CameraCaptureSession s){
                                if(closed){s.close();return;}
                                session=s;
                                try {s.setRepeatingRequest(b.build(),null,worker);}
                                catch(Exception e){owner.fail("相机启动失败，请重试",e);}
                            }
                            @Override public void onConfigureFailed(CameraCaptureSession s){owner.fail("相机不支持当前画面格式",null);}
                        },worker);
                    }catch(Exception e){owner.fail("无法启动前置摄像头",e);}
                }
                @Override public void onDisconnected(CameraDevice d){d.close();owner.fail("摄像头已断开，请重新开始",null);}
                @Override public void onError(CameraDevice d,int error){d.close();owner.fail("相机不可用，可能被其他应用占用",null);}
            },worker);
        }catch(Exception|LinkageError e){owner.fail("无法启动相机或加载人脸模型",e);}
    }

    static FaceLandmarker createModel(Context context){
        BaseOptions base=BaseOptions.builder().setModelAssetPath("face_landmarker.task").build();
        return FaceLandmarker.createFromOptions(context,FaceLandmarker.FaceLandmarkerOptions.builder()
                .setBaseOptions(base).setNumFaces(2).build());
    }
    static float[] coordinates(FaceLandmarkerResult result,Bitmap bmp){
        var face=result.faceLandmarks().get(0);
        float[] points=new float[Lip.INDICES.length*2];
        for(int i=0;i<Lip.INDICES.length;i++){
            var point=face.get(Lip.INDICES[i]);
            if(point.x()<.01||point.x()>.99||point.y()<.01||point.y()>.99)return null;
            points[2*i]=point.x()*bmp.getWidth();
            points[2*i+1]=point.y()*bmp.getHeight();
        }
        return points;
    }
    private void analyze(ImageReader from){
        if(closed)return;
        try(Image image=from.acquireLatestImage()){
            long t=SystemClock.elapsedRealtime();
            if(image==null || t<next)return;
            Bitmap bmp=convert(image);
            boolean preview=owner.preview;
            float[] points=null;
            double gap=Double.NaN;
            String issue="请将脸对准镜头";
            MPImage input=new BitmapImageBuilder(bmp).build();
            try{
                var result=model.detect(input);
                var results=result.faceLandmarks();
                if(results.size()>1)issue="多人入镜，暂停统计";
                if(results.size()==1){
                    points=coordinates(result,bmp);
                    if(points!=null)gap=Lip.gap(points);
                    issue=Double.isFinite(gap)?"":"请靠近镜头并正对屏幕";
                }
                // MPImage owns its backing bitmap. The UI can draw after input.close().
                Bitmap display=preview?bmp.copy(Bitmap.Config.ARGB_8888,false):null;
                if(!closed) next=t+owner.sample(t,gap,issue,display,points);
            } finally {input.close();}
        }catch(Exception|LinkageError e){owner.fail("检测中断，请重新开始",e);}
    }
    private static int clamp(int c){return c<0?0:Math.min(255,c);}
    private Bitmap convert(Image image){
        int w=image.getWidth(),h=image.getHeight();
        if(rgb==null || rgb.length!=w*h)rgb=new int[w*h];
        Image.Plane[] planes=image.getPlanes();
        ByteBuffer y=planes[0].getBuffer(),u=planes[1].getBuffer(),v=planes[2].getBuffer();
        int ys=planes[0].getRowStride(),cs=planes[1].getRowStride(),step=planes[1].getPixelStride();
        for(int j=0;j<h;j++){
            for(int i=0;i<w;i++){
                int k=(j/2)*cs+(i/2)*step;
                int a=((y.get(j*ys+i)&255)-16)*298;
                int b=(u.get(k)&255)-128,r=(v.get(k)&255)-128;
                int index=switch(orientation){
                    case 90 -> i*h+h-1-j;
                    case 180 -> w*h-1-(j*w+i);
                    case 270 -> (w-1-i)*h+j;
                    default -> j*w+i;
                };
                rgb[index]=0xff000000|clamp((a+409*r+128)>>8)<<16|clamp((a-100*b-208*r+128)>>8)<<8|clamp((a+516*b+128)>>8);
            }
        }
        return Bitmap.createBitmap(rgb,orientation%180==0?w:h,orientation%180==0?h:w,Bitmap.Config.ARGB_8888);
    }
    void release(){
        if(session!=null)session.close();
        if(camera!=null)camera.close();
        if(reader!=null)reader.close();
        if(model!=null)model.close();
    }
}
