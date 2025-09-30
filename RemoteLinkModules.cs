using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace RemoteLink
{
    public class Viewport
    {
        public PictureBox PictureBox { get; private set; }

        public static int width;
        public static int height;

      
        public Viewport(PictureBox pictureBox)
        {
            PictureBox = pictureBox;
            width = pictureBox.Width;
            height = pictureBox.Height;
        }

        public void ContextCurrent()
        {
            PictureBox.Enabled = true;
        }

        public void SetImage(Bitmap image)
        {
            // Scale the image to fit the viewport
            PictureBox.Invoke((MethodInvoker)delegate
            {
                int viewportWidth = PictureBox.Width;
                int viewportHeight = PictureBox.Height;

                // Calculate the scaling factor to fit the image while maintaining aspect ratio
                float scaleFactor = Math.Min((float)viewportWidth / image.Width, (float)viewportHeight / image.Height);

                int newWidth = (int)(image.Width * scaleFactor);
                int newHeight = (int)(image.Height * scaleFactor);

                // Create a new bitmap that fits the viewport
                Bitmap scaledImage = new Bitmap(image, newWidth, newHeight);

                PictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
                PictureBox.Image = scaledImage;
            });
        } 
    }
}
