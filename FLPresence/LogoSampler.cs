using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.UI;

namespace FLPresence;

internal static class LogoSampler
{
    private const byte AlphaThreshold = 128;
    private const int MinBrightness = 30;
    private const double MinSaturation = 0.15;
    private const double TintSaturation = 0.75;
    private const double TintBrightness = 0.55;

    public static async Task<Color> GetTintAsync()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Logo.png");

        StorageFile file = await StorageFile.GetFileFromPathAsync(path);

        using IRandomAccessStream stream = await file.OpenReadAsync();

        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(stream);

        PixelDataProvider data = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Straight,
            new BitmapTransform(),
            ExifOrientationMode.IgnoreExifOrientation,
            ColorManagementMode.DoNotColorManage);

        byte[] pixels = data.DetachPixelData();

        double blue = 0;
        double green = 0;
        double red = 0;
        double total = 0;

        for (int i = 0; i < pixels.Length; i += 4)
        {
            if (pixels[i + 3] < AlphaThreshold)
                continue;

            byte b = pixels[i];
            byte g = pixels[i + 1];
            byte r = pixels[i + 2];

            int max = Math.Max(r, Math.Max(g, b));
            int min = Math.Min(r, Math.Min(g, b));

            if (max < MinBrightness)
                continue;

            double saturation = (max - min) / (double)max;

            if (saturation < MinSaturation)
                continue;

            double weight = saturation * saturation;

            blue += b * weight;
            green += g * weight;
            red += r * weight;
            total += weight;
        }

        if (total == 0)
            return Color.FromArgb(255, 25, 25, 25);

        return Vivid(red / total, green / total, blue / total);
    }

    private static Color Vivid(double red, double green, double blue)
    {
        double max = Math.Max(red, Math.Max(green, blue)) / 255;
        double min = Math.Min(red, Math.Min(green, blue)) / 255;
        double delta = max - min;

        double hue = 0;

        if (delta > 0)
        {
            if (max == red / 255)
                hue = 60 * (((green - blue) / 255 / delta + 6) % 6);
            else if (max == green / 255)
                hue = 60 * ((blue - red) / 255 / delta + 2);
            else
                hue = 60 * ((red - green) / 255 / delta + 4);
        }

        return FromHsv(hue, TintSaturation, TintBrightness);
    }

    private static Color FromHsv(double hue, double saturation, double value)
    {
        double chroma = value * saturation;
        double x = chroma * (1 - Math.Abs(hue / 60 % 2 - 1));
        double m = value - chroma;

        (double r, double g, double b) = (int)(hue / 60) switch
        {
            0 => (chroma, x, 0.0),
            1 => (x, chroma, 0.0),
            2 => (0.0, chroma, x),
            3 => (0.0, x, chroma),
            4 => (x, 0.0, chroma),
            _ => (chroma, 0.0, x)
        };

        return Color.FromArgb(
            255,
            (byte)Math.Round((r + m) * 255),
            (byte)Math.Round((g + m) * 255),
            (byte)Math.Round((b + m) * 255));
    }
}