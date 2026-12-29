using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

internal sealed class Detector : IDisposable
{
	private struct BaseOptions
	{
		public IntPtr buffer;

		public uint size;

		public IntPtr path;

		public int device;
	}

	private struct Options
	{
		public BaseOptions model;

		public int mode;

		public int faces;

		public float detection;

		public float presence;

		public float tracking;

		public byte blend;

		public byte matrix;

		public IntPtr callback;
	}

	private struct ListRef
	{
		public IntPtr data;

		public uint count;
	}

	private struct Result
	{
		public ListRef faces;

		public ListRef blends;

		public ListRef matrices;
	}

	[StructLayout(LayoutKind.Explicit, Size = 40)]
	private struct Point3
	{
		[FieldOffset(0)]
		public float x;

		[FieldOffset(4)]
		public float y;

		[FieldOffset(8)]
		public float z;
	}

	private const string Lib = "libmediapipe.dll";

	private IntPtr handle;

	private GCHandle model;

	private byte[] rgb;

	private static readonly int[] inner = new int[20]
	{
		78, 191, 80, 81, 82, 13, 312, 311, 310, 415,
		308, 324, 318, 402, 317, 14, 87, 178, 88, 95
	};

	public double MouthWidth { get; private set; }

	public PointF[] Lip { get; private set; }

	[DllImport("libmediapipe.dll")]
	private static extern int MpFaceLandmarkerCreate(ref Options options, out IntPtr handle, out IntPtr error);

	[DllImport("libmediapipe.dll")]
	private static extern int MpFaceLandmarkerDetectImage(IntPtr handle, IntPtr image, IntPtr processing, out Result result, out IntPtr error);

	[DllImport("libmediapipe.dll")]
	private static extern void MpFaceLandmarkerCloseResult(ref Result result);

	[DllImport("libmediapipe.dll")]
	private static extern int MpFaceLandmarkerClose(IntPtr handle, out IntPtr error);

	[DllImport("libmediapipe.dll")]
	private static extern int MpImageCreateFromUint8Data(int format, int w, int h, byte[] pixels, int length, out IntPtr image, out IntPtr error);

	[DllImport("libmediapipe.dll")]
	private static extern void MpImageFree(IntPtr image);

	[DllImport("libmediapipe.dll")]
	private static extern void MpErrorFree(IntPtr error);

	private static void Check(int code, IntPtr error)
	{
		if (error != IntPtr.Zero)
		{
			MpErrorFree(error);
		}
		if (code != 0)
		{
			throw new InvalidOperationException("模型调用失败 (" + code + ")");
		}
	}

	public Detector()
	{
		byte[] array = File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "face_landmarker.task"));
		model = GCHandle.Alloc(array, GCHandleType.Pinned);
		try
		{
			Options options = new Options
			{
				model = new BaseOptions
				{
					buffer = model.AddrOfPinnedObject(),
					size = (uint)array.Length
				},
				mode = 1,
				faces = 2,
				detection = 0.55f,
				presence = 0.55f,
				tracking = 0.5f
			};
			IntPtr error;
			Check(MpFaceLandmarkerCreate(ref options, out handle, out error), error);
		}
		catch
		{
			model.Free();
			throw;
		}
	}

	public void Dispose()
	{
		if (!(handle == IntPtr.Zero))
		{
			IntPtr error;
			int code = MpFaceLandmarkerClose(handle, out error);
			handle = IntPtr.Zero;
			model.Free();
			Check(code, error);
		}
	}

	public double Measure(Bitmap frame, out string issue)
	{
		Lip = null;
		MouthWidth = 0.0;
		int w = frame.Width;
		int h = frame.Height;
		if (w > 720 || h > 720)
		{
			double num = 720.0 / (double)Math.Max(w, h);
			using (Bitmap frame2 = new Bitmap(frame, (int)((double)w * num), (int)((double)h * num)))
			{
				return Measure(frame2, out issue);
			}
		}
		if (rgb == null || rgb.Length != w * h * 3)
		{
			rgb = new byte[w * h * 3];
		}
		BitmapData bitmapData = frame.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
		try
		{
			for (int i = 0; i < h; i++)
			{
				Marshal.Copy(IntPtr.Add(bitmapData.Scan0, i * bitmapData.Stride), rgb, i * w * 3, w * 3);
			}
		}
		finally
		{
			frame.UnlockBits(bitmapData);
		}
		for (int j = 0; j < rgb.Length; j += 3)
		{
			byte b = rgb[j];
			rgb[j] = rgb[j + 2];
			rgb[j + 2] = b;
		}
		try
		{
			IntPtr image;
			IntPtr error;
			Check(MpImageCreateFromUint8Data(1, w, h, rgb, rgb.Length, out image, out error), error);
			try
			{
				Result result;
				Check(MpFaceLandmarkerDetectImage(handle, image, IntPtr.Zero, out result, out error), error);
				try
				{
					issue = ((result.faces.count > 1) ? "画面里有多人" : "未找到人脸");
					if (result.faces.count != 1 || result.faces.data == IntPtr.Zero)
					{
						return double.NaN;
					}
					ListRef points = (ListRef)Marshal.PtrToStructure(result.faces.data, typeof(ListRef));
					if (points.data == IntPtr.Zero || points.count <= 415)
					{
						return double.NaN;
					}
					Func<int, PointF> p = delegate(int num3)
					{
						Point3 point = (Point3)Marshal.PtrToStructure(IntPtr.Add(points.data, 40 * num3), typeof(Point3));
						return new PointF(point.x * (float)w, point.y * (float)h);
					};
					PointF pointF = p(61);
					PointF pointF2 = p(291);
					PointF pointF3 = p(1);
					double dx = pointF2.X - pointF.X;
					double dy = pointF2.Y - pointF.Y;
					double width2 = dx * dx + dy * dy;
					issue = "请靠近一点，正对镜头";
					if (width2 < 484.0 || Math.Abs((double)(pointF3.X - pointF.X) * dx + (double)(pointF3.Y - pointF.Y) * dy - width2 * 0.5) > width2 * 0.42)
					{
						return double.NaN;
					}
					PointF pointF4 = p(33);
					PointF pointF5 = p(263);
					double num2 = Math.Pow(pointF4.X - pointF5.X, 2.0) + Math.Pow(pointF4.Y - pointF5.Y, 2.0);
					if (num2 < 1600.0)
					{
						return double.NaN;
					}
					MouthWidth = 100.0 * Math.Sqrt(width2 / num2);
					PointF[] array = Array.ConvertAll(inner, delegate(int arg)
					{
						PointF pointF6 = p(arg);
						return new PointF(pointF6.X / (float)w, pointF6.Y / (float)h);
					});
					issue = "请让嘴唇完整入镜";
					if (!LipInFrame(array))
					{
						return double.NaN;
					}
					Lip = array;
					Func<int, int, double> func = delegate(int a, int arg)
					{
						PointF pointF6 = p(a);
						PointF pointF7 = p(arg);
						return Math.Abs(dx * (double)(pointF7.Y - pointF6.Y) - dy * (double)(pointF7.X - pointF6.X)) / width2;
					};
					issue = null;
					return 100.0 * (func(82, 87) + 2.0 * func(13, 14) + func(312, 317)) / 4.0;
				}
				finally
				{
					MpFaceLandmarkerCloseResult(ref result);
				}
			}
			finally
			{
				MpImageFree(image);
			}
		}
		finally
		{
			Array.Clear(rgb, 0, rgb.Length);
		}
	}

	internal static bool LipInFrame(PointF[] points)
	{
		return Array.TrueForAll(points, (PointF p) => p.X > 0.01f && p.X < 0.99f && p.Y > 0.01f && p.Y < 0.99f);
	}
}
