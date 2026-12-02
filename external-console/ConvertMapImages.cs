// Offline DDS conversion utility. No game resources are included in the repository.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace HmwConsole
{
    public static class ConvertMapImages
    {
        static byte[] Rgb(ushort value) { return new byte[] { (byte)((value & 31) * 255 / 31), (byte)(((value >> 5) & 63) * 255 / 63), (byte)(((value >> 11) & 31) * 255 / 31), 255 }; }
        public static Bitmap Decode(byte[] data)
        {
            if (data.Length < 128 || Encoding.ASCII.GetString(data, 0, 4) != "DDS ") throw new Exception("DDS no válido.");
            int w = BitConverter.ToInt32(data, 16), h = BitConverter.ToInt32(data, 12);
            if (w < 1 || h < 1 || w > 8192 || h > 8192) throw new Exception("Dimensiones DDS fuera de rango.");
            string format = Encoding.ASCII.GetString(data, 84, 4); int block = format == "DXT1" ? 8 : 16;
            if (format != "DXT1" && format != "DXT3" && format != "DXT5") throw new Exception("DDS no compatible: " + format);
            int needed = checked(((w + 3) / 4) * ((h + 3) / 4) * block); if (data.Length < 128 + needed) throw new Exception("DDS truncado.");
            byte[] pixels = new byte[checked(w * h * 4)]; int offset = 128;
            for (int by = 0; by < h; by += 4) for (int bx = 0; bx < w; bx += 4)
            {
                int colors = offset + (block == 8 ? 0 : 8); ushort c0 = BitConverter.ToUInt16(data, colors), c1 = BitConverter.ToUInt16(data, colors + 2);
                byte[][] palette = new byte[4][]; palette[0] = Rgb(c0); palette[1] = Rgb(c1); palette[2] = new byte[4]; palette[3] = new byte[4];
                for (int channel = 0; channel < 3; channel++)
                {
                    if (c0 > c1 || block == 16) { palette[2][channel] = (byte)((2 * palette[0][channel] + palette[1][channel]) / 3); palette[3][channel] = (byte)((palette[0][channel] + 2 * palette[1][channel]) / 3); }
                    else palette[2][channel] = (byte)((palette[0][channel] + palette[1][channel]) / 2);
                }
                palette[2][3] = 255; palette[3][3] = c0 > c1 || block == 16 ? (byte)255 : (byte)0;
                uint indices = BitConverter.ToUInt32(data, colors + 4); byte[] alpha = new byte[8]; ulong alphaIndices = 0;
                if (format == "DXT5")
                {
                    alpha[0] = data[offset]; alpha[1] = data[offset + 1];
                    if (alpha[0] > alpha[1]) for (int i = 2; i < 8; i++) alpha[i] = (byte)(((8 - i) * alpha[0] + (i - 1) * alpha[1]) / 7);
                    else { for (int i = 2; i < 6; i++) alpha[i] = (byte)(((6 - i) * alpha[0] + (i - 1) * alpha[1]) / 5); alpha[6] = 0; alpha[7] = 255; }
                    for (int i = 0; i < 6; i++) alphaIndices |= (ulong)data[offset + 2 + i] << (8 * i);
                }
                for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++)
                {
                    int i = y * 4 + x; if (bx + x >= w || by + y >= h) continue;
                    byte[] color = palette[(indices >> (2 * i)) & 3]; int p = ((by + y) * w + bx + x) * 4;
                    pixels[p] = color[0]; pixels[p + 1] = color[1]; pixels[p + 2] = color[2];
                    pixels[p + 3] = format == "DXT5" ? alpha[(alphaIndices >> (3 * i)) & 7] : format == "DXT3" ? (byte)(((data[offset + i / 2] >> (4 * (i % 2))) & 15) * 17) : color[3];
                }
                offset += block;
            }
            Bitmap bitmap = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            BitmapData locked = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try { Marshal.Copy(pixels, 0, locked.Scan0, pixels.Length); } finally { bitmap.UnlockBits(locked); }
            return bitmap;
        }
        public static int Main(string[] args)
        {
            try
            {
                if (args.Length != 2) throw new Exception("Uso: ConvertMapImages.exe archivo.dds salida.jpg");
                using (Bitmap input = Decode(File.ReadAllBytes(args[0])))
                {
                    int width = Math.Min(960, input.Width), height = (int)Math.Round((double)input.Height * width / input.Width);
                    using (Bitmap output = new Bitmap(width, height))
                    {
                        using (Graphics g = Graphics.FromImage(output)) { g.Clear(Color.Black); g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(input, 0, 0, width, height); }
                        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[1]))); output.Save(args[1], ImageFormat.Jpeg);
                    }
                }
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
        }
    }
}
