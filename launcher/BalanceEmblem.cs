using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class BalanceEmblem : Control
{
	public BalanceEmblem()
	{
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		base.AccessibleName = "CmdPause Yin-Yang emblem";
		base.TabStop = false;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		float num = Math.Min(base.Width - 32, base.Height - 8);
		float num2 = ((float)base.Width - num) / 2f;
		float num3 = ((float)base.Height - num) / 2f;
		RectangleF rect = new RectangleF(num2, num3, num, num);
		Color color = Color.FromArgb(192, 157, 85);
		Color color2 = Color.FromArgb(24, 32, 30);
		using (SolidBrush brush2 = new SolidBrush(color))
		{
			using (SolidBrush brush = new SolidBrush(color2))
			{
				using (Pen pen = new Pen(color, 1.4f))
				{
					using (Pen pen2 = new Pen(Color.FromArgb(93, 111, 98), 1f))
					{
						graphics.FillEllipse(brush, rect);
						graphics.FillPie(brush2, num2, num3, num, num, 90f, 180f);
						graphics.FillEllipse(brush2, num2 + num / 4f, num3, num / 2f, num / 2f);
						graphics.FillEllipse(brush, num2 + num / 4f, num3 + num / 2f, num / 2f, num / 2f);
						float num4 = num / 8f;
						graphics.FillEllipse(brush, num2 + num / 2f - num4 / 2f, num3 + num / 4f - num4 / 2f, num4, num4);
						graphics.FillEllipse(brush2, num2 + num / 2f - num4 / 2f, num3 + 3f * num / 4f - num4 / 2f, num4, num4);
						graphics.DrawEllipse(pen, rect);
						float num5 = num2 - 8f;
						float num6 = num2 + num + 8f;
						float num7 = num3 + 5f;
						float num8 = num3 + num - 5f;
						graphics.DrawLines(pen2, new PointF[3]
						{
							new PointF(num5 + 5f, num7),
							new PointF(num5, num7),
							new PointF(num5, num7 + 10f)
						});
						graphics.DrawLines(pen2, new PointF[3]
						{
							new PointF(num6 - 5f, num7),
							new PointF(num6, num7),
							new PointF(num6, num7 + 10f)
						});
						graphics.DrawLines(pen2, new PointF[3]
						{
							new PointF(num5 + 5f, num8),
							new PointF(num5, num8),
							new PointF(num5, num8 - 10f)
						});
						graphics.DrawLines(pen2, new PointF[3]
						{
							new PointF(num6 - 5f, num8),
							new PointF(num6, num8),
							new PointF(num6, num8 - 10f)
						});
					}
				}
			}
		}
	}
}
