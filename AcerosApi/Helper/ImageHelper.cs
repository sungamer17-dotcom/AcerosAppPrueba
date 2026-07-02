using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace AcerosApi.Helper
{
    public static class ImageHelper
    {
        public static string CrearMiniaturaBase64(byte[] imagenBytes, int tamaño = 200)
        {
            using var image = Image.Load(imagenBytes);

            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(tamaño, tamaño),
                Mode = ResizeMode.Max
            }));

            using var ms = new MemoryStream();
            image.Save(ms, new JpegEncoder
            {
                Quality = 75
            });
            return Convert.ToBase64String(ms.ToArray());
        }
    }
}
