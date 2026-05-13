using System;
using System.Drawing;
using System.Windows.Forms;

namespace QRCode
{
    public enum ImageBoxSizeMode
    {
        Normal,
        CenterImage,
        Zoom,
        Stretch
    }

    public class ImageBox : Control
    {
        private Image _image;
        private ImageBoxSizeMode _sizeMode = ImageBoxSizeMode.Zoom;
        private bool _drawBorder = true;

        public ImageBox()
        {
            this.BackColor = Color.White;
        }

        public Image Image
        {
            get { return _image; }
            set { _image = value; Invalidate(); }
        }

        public ImageBoxSizeMode SizeMode
        {
            get { return _sizeMode; }
            set { _sizeMode = value; Invalidate(); }
        }

        public bool DrawBorder
        {
            get { return _drawBorder; }
            set { _drawBorder = value; Invalidate(); }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int cw = ClientSize.Width;
            int ch = ClientSize.Height;
            g.Clear(BackColor);

            int pad = _drawBorder ? 1 : 0;
            int innerX = pad, innerY = pad;
            int innerW = cw - 2 * pad, innerH = ch - 2 * pad;

            if (_image != null && innerW > 0 && innerH > 0)
            {
                int iw = _image.Width;
                int ih = _image.Height;
                Rectangle dest;

                switch (_sizeMode)
                {
                    case ImageBoxSizeMode.Stretch:
                        dest = new Rectangle(innerX, innerY, innerW, innerH);
                        break;
                    case ImageBoxSizeMode.CenterImage:
                        dest = new Rectangle(innerX + (innerW - iw) / 2, innerY + (innerH - ih) / 2, iw, ih);
                        break;
                    case ImageBoxSizeMode.Zoom:
                        {
                            double s = Math.Min((double)innerW / iw, (double)innerH / ih);
                            int nw = (int)(iw * s); if (nw < 1) nw = 1;
                            int nh = (int)(ih * s); if (nh < 1) nh = 1;
                            dest = new Rectangle(innerX + (innerW - nw) / 2, innerY + (innerH - nh) / 2, nw, nh);
                        }
                        break;
                    default:
                        dest = new Rectangle(innerX, innerY, iw, ih);
                        break;
                }

                g.DrawImage(_image, dest, new Rectangle(0, 0, iw, ih), GraphicsUnit.Pixel);
            }

            if (_drawBorder)
            {
                Pen p = new Pen(Color.Gray);
                try
                {
                    g.DrawRectangle(p, 0, 0, cw - 1, ch - 1);
                }
                finally
                {
                    p.Dispose();
                }
            }
        }

        public Size GetInnerSize()
        {
            int pad = _drawBorder ? 1 : 0;
            return new Size(Math.Max(1, ClientSize.Width - 2 * pad), Math.Max(1, ClientSize.Height - 2 * pad));
        }
    }
}
