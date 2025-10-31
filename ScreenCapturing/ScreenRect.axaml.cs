using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Path = System.IO.Path;

namespace ScreenCapturing
{
    public partial class ScreenRect : Window
    {
        Point startPoint;
        Point endPoint;
        Rectangle selectedRect;
        bool isMouseDown = false;
        public ScreenRect()
        {
            InitializeComponent();
            btnWrap.IsVisible = false;
            this.Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Cross);
            CaptureScreen();
        }

        private void CaptureScreen()
        {
            int width = Screens.Primary.Bounds.Width;
            int height = Screens.Primary.Bounds.Height;
            using (System.Drawing.Bitmap bitmap = new System.Drawing.Bitmap(width, height))
            {
                try
                {
                    using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bitmap))
                    {
                        g.CopyFromScreen(new System.Drawing.Point(0, 0), System.Drawing.Point.Empty, new System.Drawing.Size(width, height));
                        bitmap.Save("temp.jpg", ImageFormat.Jpeg);
                    }
                }
                catch
                {
                    var bitmapX = OsXCapture(false);
                    bitmapX.Save("temp.jpg", ImageFormat.Jpeg);
                }
                backImg.Source = new Bitmap(Path.Combine(Environment.CurrentDirectory, @"temp.jpg"));
                backImg.Width = width;
                backImg.Height = height;
                Canvas.SetTop(backImg, 0);
                Canvas.SetLeft(backImg, 0);
                File.Delete("temp.jpg");
            }
        }
        private void Canvas_MouseDown(object sender, Avalonia.Input.PointerPressedEventArgs e)
        {
            startPoint = e.GetPosition(this);
            selectedRect = new Rectangle();
            selectedRect.Stroke = Brushes.Blue;
            selectedRect.StrokeThickness = 2;
            selectedRect.StrokeDashArray = new Avalonia.Collections.AvaloniaList<double>() { 7, 3 };
            selectedRect.Width = 0;
            selectedRect.Height = 0;
            paintSurface.Children.Add(selectedRect);
            Canvas.SetTop(selectedRect, startPoint.Y);
            Canvas.SetLeft(selectedRect, startPoint.X);
            isMouseDown = true;
        }

        private void Canvas_MouseMoved(object sender, Avalonia.Input.PointerEventArgs e)
        {
            if (isMouseDown)
            {
                endPoint = e.GetPosition(this);
                selectedRect.Width = endPoint.X - startPoint.X;
                selectedRect.Height = endPoint.Y - startPoint.Y;
            }

        }

        private void Canvas_MouseUp(object sender, Avalonia.Input.PointerReleasedEventArgs e)
        {
            endPoint = e.GetPosition(this);
            selectedRect.Width = endPoint.X - startPoint.X;
            selectedRect.Height = endPoint.Y - startPoint.Y;
            isMouseDown = false;

            btnWrap.IsVisible = true;
            if (Screens.Primary.Bounds.Height < endPoint.Y + 10)
            {
                Canvas.SetTop(btnWrap, endPoint.Y - 40);
            }
            else
            {
                Canvas.SetTop(btnWrap, endPoint.Y + 10);
            }

            Canvas.SetLeft(btnWrap, startPoint.X);

            this.Cursor = Avalonia.Input.Cursor.Default;
        }

        private async void OnSaveClick(object sender, RoutedEventArgs e)
        {
            btnWrap.IsVisible = false;
            Canvas.SetTop(btnWrap, endPoint.Y + 10);
            
            await CaptureScreenAsync();
            CancelCapturing();
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            CancelCapturing();
        }

        private void CancelCapturing()
        {
            this.Close();
            WindowManager.AllWindows.Remove(this);
            var selectedWindows = WindowManager.AllWindows.FirstOrDefault(x => x.Name == "ScreenCapturingWindow");
            if (selectedWindows != null)
            {
                selectedWindows.Show();
            }
        }


        private async Task CaptureScreenAsync()
        {
            int width = (int)(endPoint.X - startPoint.X) - 4;
            int height = (int)(endPoint.Y - startPoint.Y) - 4;

            using (System.Drawing.Bitmap bitmap = new System.Drawing.Bitmap(width, height))
            {
                try
                {
                    using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bitmap))
                    {
                        g.CopyFromScreen(new System.Drawing.Point((int)startPoint.X + 2, (int)startPoint.Y + 2), System.Drawing.Point.Empty, new System.Drawing.Size(width, height));
                    }
                }
                catch
                {
                    var bitmapX = OsXCapture(false);
                    if (bitmapX != null)
                    {
                        var cropRect = new System.Drawing.Rectangle(new System.Drawing.Point((int)startPoint.X + 2, (int)startPoint.Y + 2), new System.Drawing.Size(width, height));

                        var targetRect = new System.Drawing.Rectangle(0, 0, width, height);

                        using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
                        {
                            graphics.DrawImage(bitmapX, targetRect, cropRect, System.Drawing.GraphicsUnit.Pixel);
                        }
                    }

                }

                string fileName = await GetSaveFilePath();
                if (fileName != null)
                {
                    FileInfo fi = new FileInfo(fileName);
                    if (fi.Extension == "png")
                    {
                        bitmap.Save(fileName, ImageFormat.Png);
                    }
                    else
                    {
                        bitmap.Save(fileName, ImageFormat.Jpeg);
                    }
                }
                else
                {
                    CancelCapturing();
                }
            }
        }
        private System.Drawing.Image OsXCapture(bool onlyPrimaryScreen)
        {
            var data = ExecuteCaptureProcess(
                "screencapture",
                string.Format("{0} -T0 -tpng -S -x", onlyPrimaryScreen ? "-m" : ""));

            return data;
        }


        /// <summary>
        ///     Start execute process with parameters
        /// </summary>
        /// <param name="execModule">Application name</param>
        /// <param name="parameters">Command line parameters</param>
        /// <returns>Bytes for destination image</returns>
        private System.Drawing.Image ExecuteCaptureProcess(string execModule, string parameters)
        {
            var imageFileName = Path.Combine(Path.GetTempPath(), string.Format("screenshot_{0}.jpg", Guid.NewGuid()));

            var process = Process.Start(execModule, string.Format("{0} {1}", parameters, imageFileName));
            if (process == null)
            {
                throw new InvalidOperationException(string.Format("Executable of '{0}' was not found", execModule));
            }
            process.WaitForExit();

            if (!File.Exists(imageFileName))
            {
                throw new InvalidOperationException(string.Format("Failed to capture screenshot using {0}", execModule));
            }

            try
            {
                return System.Drawing.Image.FromFile(imageFileName);
            }
            finally
            {
                File.Delete(imageFileName);
            }
        }

        private async Task<string> GetSaveFilePath()
        {
            SaveFileDialog SaveFileBox = new SaveFileDialog();
            SaveFileBox.Title = "Save ScreenShot As...";
            List<FileDialogFilter> Filters = new List<FileDialogFilter>();
            FileDialogFilter filter = new FileDialogFilter();
            List<string> extension = new List<string>();
            extension.Add("jpg");
            extension.Add("png");
            filter.Extensions = extension;
            filter.Name = "Image Files";
            Filters.Add(filter);
            SaveFileBox.Filters = Filters;

            SaveFileBox.DefaultExtension = "jpg";

            return await SaveFileBox.ShowAsync(this);
        }
    }
}
