using System;
using Pchp.Core;

namespace Peachpie.Library.Graphics
{
    /// <summary>
    /// Functions of the <c>gd</c> extension removed in PHP 8.0.
    /// They have a container of their own, so a module compiled for PHP 8 does not import them.
    /// </summary>
    [PhpExtension("gd")]
    public static class GdRemovedInPhp8
    {
        /// <summary>
        /// Output WBMP image to browser or file
        /// </summary> 
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static bool image2wbmp(Context ctx, PhpResource im, PhpValue to = default(PhpValue), int threshold = 0)
        {
            throw new NotImplementedException();
            //return imagesave(ctx, im, filename, (img, stream) => img.SaveAsWirelessBmp(stream));
        }
    }

    /// <summary>
    /// Functions of the <c>exif</c> extension removed in PHP 8.0.
    /// They have a container of their own, so a module compiled for PHP 8 does not import them.
    /// </summary>
    [PhpExtension("exif")]
    public static class ExifRemovedInPhp8
    {
        /// <summary>
        /// This is alternative alias of <see cref="Exif.exif_read_data"/>.
        /// </summary>
        [return: CastToFalse]
        [PhpLanguageVersion(null, "7.4")] // removed in PHP 8.0
        public static PhpArray read_exif_data(Context ctx, string filename, string sections_needed = null, bool sub_arrays = false, bool read_thumbnail = false)
        {
            return Exif.exif_read_data(ctx, filename, sections_needed, sub_arrays, read_thumbnail);
        }
    }
}
