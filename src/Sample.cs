using System;
using System.Drawing;

internal sealed class Sample : IDisposable
{
	public double Time;

	public double Gap;

	public string Issue;

	public PointF[] Lip;

	public Bitmap Image;

	public void Dispose()
	{
		if (Image != null)
		{
			Image.Dispose();
		}
		Image = null;
	}
}
