using WebResourcesAsCode.AppCode;
using SharpVectors.Dom.Svg;
using SharpVectors.Renderers;
using SharpVectors.Renderers.Gdi;
using System.Xml;
using System.Xml.Linq;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WebResourcesAsCode.Forms.Contents
{
    public partial class ImageContentForm : BaseContentForm
    {
        private PictureBox pb;

        internal static Bitmap PreviewSvg(byte[] data)
        {
            var options = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XElement root;
            using (var input = new MemoryStream(data))
            using (var reader = XmlReader.Create(input, options))
                root = XElement.Load(reader);
            if (root.Name.LocalName != "svg") throw new InvalidDataException("Expected SVG content.");

            // Preview standalone artwork only. Never fetch linked documents, scripts or stylesheets.
            foreach (var element in root.DescendantsAndSelf())
            {
                if (element.Name.LocalName == "script" || element.Name.LocalName == "foreignObject"
                    || element.Attributes().Any(a => (a.Name.LocalName == "href" && !a.Value.StartsWith("#", StringComparison.Ordinal))
                        || a.Name == XNamespace.Xml + "base"))
                    throw new InvalidDataException("This SVG uses external or active content and cannot be previewed.");
            }
            var xml = root.ToString(SaveOptions.DisableFormatting);
            if (xml.IndexOf("@import", StringComparison.OrdinalIgnoreCase) >= 0
                || System.Text.RegularExpressions.Regex.IsMatch(xml, @"url\s*\((?!#)", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                throw new InvalidDataException("External CSS references are not supported in SVG previews.");

            using (var renderer = new GdiGraphicsRenderer(true, true))
            {
                var window = new GdiSvgWindow(300, 150, renderer);
                var document = new SvgDocument(window) { XmlResolver = null };
                using (var text = new StringReader(xml)) document.Load(text);
                var svg = document.RootElement;
                int width = (int)Math.Min(4096, Math.Max(1, Math.Ceiling(svg.Width.BaseVal.Value)));
                int height = (int)Math.Min(4096, Math.Max(1, Math.Ceiling(svg.Height.BaseVal.Value)));
                window.Resize(width, height);
                renderer.Render(document);
                return new Bitmap(renderer.RasterImage);
            }
        }

        public ImageContentForm(MyPluginControl control, Webresource resource) : base(control, resource, isImage: true)
        {
            InitializeComponent();

            pb = new PictureBox();

            resource.ContentReplaced += Resource_ContentReplaced;

            Text = resource.Name;
        }

        protected override void ClearEvents()
        {
            Resource.ContentReplaced -= Resource_ContentReplaced;
        }

        private void ImageContentForm_Load(object sender, EventArgs e)
        {
            ShowImage();
        }

        private void ImageContentForm_Resize(object sender, EventArgs e)
        {
            ShowImage();
        }

        private void Resource_ContentReplaced(object sender, AppCode.Args.ResourceEventArgs e)
        {
            ShowImage(true);
        }

        private void ShowImage(bool force = false)
        {
            if (Resource == null)
            {
                return;
            }

            if (SavedSize.Equals(Size) && force == false)
            {
                return;
            }

            SavedSize = Size;

            var ctrls = Controls.OfType<PictureBox>().ToList();
            foreach (var ctrl in ctrls)
            {
                Controls.Remove(ctrl);
            }

            if (pb == null)
            {
                pb = new PictureBox();
                pb.SizeMode = PictureBoxSizeMode.StretchImage;
            }

            try
            {
                byte[] imageBytes = Convert.FromBase64String(Resource.Content);

                if (Resource.Type == (int)WebresourceType.Vector)
                {
                    pb.Image = PreviewSvg(imageBytes);
                    pb.Size = pb.Image.Size;
                    pb.Location = new Point((Width - pb.Width) / 2, (Height - pb.Height) / 2);
                    pnlError.Visible = false;
                }
                else
                {
                    using (MemoryStream ms = new MemoryStream(imageBytes))
                    {
                        var image = Image.FromStream(ms, true, true);

                        FrameDimension frameDimensions = new FrameDimension(image.FrameDimensionsList[0]);
                        int frames = image.GetFrameCount(frameDimensions);
                        if (frames > 1)
                        {
                            lblError.Text = @"This image is an animated GIF and cannot be rendered";
                            pnlError.Visible = true;
                        }
                        else
                        {
                            if (image.Height == 32 && image.Width == 32)
                            {
                                pb.Image = image;
                                pb.Height = pb.Image.Size.Height;
                                pb.Width = pb.Image.Size.Width;
                                pb.BackColor = Color.Blue;
                                lblError.Text = @"Entity Large icon detected (size: 32x32): A blue background has been added to provide a better display of the icon";
                                pnlError.Visible = true;
                            }
                            else if (image.Height == 71 && image.Width == 85)
                            {
                                Bitmap bm = new Bitmap(205, 83);
                                using (Graphics gr = Graphics.FromImage(bm))
                                {
                                    gr.SmoothingMode = SmoothingMode.AntiAlias;

                                    Rectangle rect = new Rectangle(0, 0, 205, 83);
                                    gr.FillRectangle(new SolidBrush(Color.FromArgb(45, 116, 234)), rect);
                                    gr.DrawImage(image, new Point(110, 6));
                                }

                                pb.Image = bm;
                                pb.Height = 83;
                                pb.Width = 205;
                                lblError.Text = @"SiteMap Area icon detected (size: 85x71): A blue background has been added to provide a better display of the icon";
                                pnlError.Visible = true;
                            }
                            else
                            {
                                pb.Image = image;
                                pb.Height = pb.Image.Size.Height;
                                pb.Width = pb.Image.Size.Width;

                                pnlError.Visible = false;
                            }

                            if (pb.Width > Width)
                                pb.Width = Width;

                            pb.Location = new Point(
                                Width / 2 - pb.Width / 2,
                                Height / 2 - pb.Height / 2);
                        }
                    }
                }

                Controls.Add(pb);
            }
            catch (Exception error)
            {
                lblError.Text = $@"An error occured while loading this web resource: {error.Message}";
                pnlError.Visible = true;
            }
        }
    }
}