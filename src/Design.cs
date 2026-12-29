using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal static class Design
{
    internal static readonly Color Pine = Color.FromArgb(17,62,54);
    internal static readonly Color Lime = Color.FromArgb(213,247,101);
    internal static readonly Color Coral = Color.FromArgb(255,164,120);

    internal static GraphicsPath Round(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        int d = Math.Max(1, Math.Min(2*radius,Math.Min(rect.Width,rect.Height)));
        path.AddArc(rect.Left,rect.Top,d,d,180,90);
        path.AddArc(rect.Right-d,rect.Top,d,d,270,90);
        path.AddArc(rect.Right-d,rect.Bottom-d,d,d,0,90);
        path.AddArc(rect.Left,rect.Bottom-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }

    internal static void RoundControl(Control c, int radius)
    {
        Action resize = delegate {
            if(c.Width<2 || c.Height<2) return;
            using(var path=Round(c.ClientRectangle,radius)) {
                Region old=c.Region;
                c.Region=new Region(path);
                if(old!=null)old.Dispose();
            }
        };
        resize();
        c.SizeChanged += delegate { resize(); };
    }

    internal static void DrawFace(Graphics g, float x, float y, float scale, bool scene)
    {
        GraphicsState state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TranslateTransform(x,y);
        g.ScaleTransform(scale,scale);
        using(var green=new SolidBrush(Lime))
        using(var ink=new SolidBrush(Surface.Ink))
        using(var peach=new SolidBrush(Coral))
        using(var pen=new Pen(Surface.Ink,4.5f))
        {
            if(scene){
                using(var ring=new Pen(Color.FromArgb(20,Lime),1))
                    for(int i=87;i<207;i+=38)g.DrawEllipse(ring,-i,-i,2*i,2*i);
                using(var shade=new SolidBrush(Color.FromArgb(64,0,15,12)))
                    g.FillEllipse(shade,-57,55,114,12);
                using(var guide=new Pen(Color.FromArgb(170,232,252,245),2.5f))
                    foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
                        g.DrawLines(guide,new[]{new Point(a*68,b*72),new Point(a*85,b*72),new Point(a*85,b*55)});
                Star(g,green,-116,-26,12);Star(g,peach,-99,-43,5);
                Star(g,peach,122,12,12);Star(g,green,109,26,6);
                g.RotateTransform(-6);
            }
            using(var body=new GraphicsPath()){
                body.AddBezier(-64,13,-66,-24,-38,-56,-1,-56);
                body.AddBezier(-1,-56,39,-57,65,-23,64,15);
                body.AddBezier(64,15,63,47,42,55,0,55);
                body.AddBezier(0,55,-45,55,-63,44,-64,13);
                g.FillPath(green,body);
            }
            foreach(int side in new[]{1,-1}){
                g.FillEllipse(ink,side*21-4,-17,8,16);
                g.FillEllipse(peach,side*38-7,2,14,7);
            }
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawLine(pen,-21,21,21,21);
            g.DrawLine(pen,-8,15,-8,27);
            g.DrawLine(pen,8,15,8,27);
        }
        g.Restore(state);
    }
    private static void Star(Graphics g,Brush b,int x,int y,int r)
    {
        int n=r/4;
        g.FillPolygon(b,new[]{new Point(x,y-r),new Point(x+n,y-n),new Point(x+r,y),new Point(x+n,y+n),
                              new Point(x,y+r),new Point(x-n,y+n),new Point(x-r,y),new Point(x-n,y-n)});
    }
}
