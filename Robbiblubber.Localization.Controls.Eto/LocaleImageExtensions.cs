namespace Robbiblubber.Localization.Controls;

using Eto.Drawing;
using Eto.Forms;



/// <summary>This class provides extension methods that create images from the icons of a locale.</summary>
/// <remarks>Each call creates a new bitmap that does not depend on the locale or a stream. The caller owns the bitmap and disposes
///          it when it is no longer needed.</remarks>
public static class LocaleImageExtensions
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a bitmap from image data.</summary>
	/// <param name="stream">Stream with image data, may be NULL.</param>
	/// <returns>Returns the bitmap, NULL if there is no data or the data is not a valid image.</returns>
	private static Bitmap? _CreateImage(Stream? stream)
	{
		if(stream is null) { return null; }

		try
		{
			using MemoryStream data = new();
			using(stream) { stream.CopyTo(data); }

			data.Position = 0;
			return new Bitmap(data);
		}
		catch(Exception) { return null; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a scaled copy of an image.</summary>
	/// <param name="image">Image.</param>
	/// <param name="size">Width and height of the new image in pixels.</param>
	/// <returns>Returns a new square bitmap; the image is centered and keeps its aspect ratio. An image that already has the size is
	///          copied unchanged.</returns>
	internal static Bitmap _CreateScaledImage(Bitmap image, int size)
	{
		size = Math.Max(1, size);
		if((image.Width == size) && (image.Height == size)) { return image.Clone(); }

		Bitmap rval = new(size, size, PixelFormat.Format32bppRgba);
		float scale = Math.Min((float) size / image.Width, (float) size / image.Height);
		float width = (image.Width * scale), height = (image.Height * scale);

		using(Graphics g = new(rval))
		{
			g.ImageInterpolation = ImageInterpolation.High;
			g.AntiAlias = true;
			g.DrawImage(image, (size - width) / 2f, (size - height) / 2f, width, height);
		}

		return rval;
	}


	/// <summary>Creates an icon with a frame for each display scale.</summary>
	/// <param name="size">Width and height of the icon in logical pixels.</param>
	/// <param name="images">Source images, may contain NULL.</param>
	/// <returns>Returns a new icon, NULL if there is no image.</returns>
	internal static Icon? _CreateIcon(int size, params Bitmap?[] images)
	{
		if(!images.Any(m => m is not null)) { return null; }

		SortedSet<float> scales = new() { 1f, 2f };
		try
		{
			foreach(Screen i in Screen.Screens) { scales.Add(i.LogicalPixelSize); }
		}
		catch(Exception) {}

		List<IconFrame> frames = new();
		foreach(float i in scales)
		{
			int pixels = (int) Math.Round(size * i);
			if(_SelectImage(pixels, images) is Bitmap source) { frames.Add(new IconFrame(i, _CreateScaledImage(source, pixels))); }
		}

		return new Icon(frames);
	}


	/// <summary>Selects the image that fits a size best.</summary>
	/// <param name="size">Width and height in pixels.</param>
	/// <param name="images">Images, may contain NULL.</param>
	/// <returns>Returns the smallest image whose larger side is at least the size, otherwise the largest image; NULL if there is no
	///          image.</returns>
	internal static Bitmap? _SelectImage(int size, params Bitmap?[] images)
	{
		Bitmap[] valid = images.OfType<Bitmap>().OrderBy(m => Math.Max(m.Width, m.Height)).ToArray();
		return (valid.FirstOrDefault(m => (Math.Max(m.Width, m.Height) >= size)) ?? valid.LastOrDefault());
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a bitmap of a given size from the icon of a locale that fits the size best.</summary>
	/// <param name="locale">Locale.</param>
	/// <param name="size">Width and height of the bitmap in pixels.</param>
	/// <returns>Returns a new square bitmap, NULL if the locale has no valid icon.</returns>
	/// <remarks>Of the valid icons, the smallest one that is at least as large as the size is used, otherwise the largest one. It is
	///          scaled to the size, centered and with its aspect ratio kept; an icon that already has the size is used unchanged.
	///          For an image that is sharp on screens with any scale, use <see cref="CreateIcon(Locale, int)"/>.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the locale is NULL.</exception>
	public static Bitmap? CreateImage(this Locale locale, int size)
	{
		ArgumentNullException.ThrowIfNull(locale);

		using Bitmap? small = locale.CreateSmallImage();
		using Bitmap? large = locale.CreateLargeImage();

		Bitmap? source = _SelectImage(size, small, large);
		return ((source is null) ? null : _CreateScaledImage(source, size));
	}


	/// <summary>Creates an icon of a given logical size from the icons of a locale, with a frame for each display scale.</summary>
	/// <param name="locale">Locale.</param>
	/// <param name="size">Width and height of the icon in logical pixels.</param>
	/// <returns>Returns a new icon, NULL if the locale has no valid icon.</returns>
	/// <remarks>The icon has frames for the scales 1 and 2 and for the scales of the screens; each frame is created like
	///          <see cref="CreateImage(Locale, int)"/>. Controls draw the frame that fits the scale of their screen, so the icon
	///          looks sharp at any display scaling.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when the locale is NULL.</exception>
	public static Icon? CreateIcon(this Locale locale, int size)
	{
		ArgumentNullException.ThrowIfNull(locale);

		using Bitmap? small = locale.CreateSmallImage();
		using Bitmap? large = locale.CreateLargeImage();
		return _CreateIcon(size, small, large);
	}


	/// <summary>Creates a bitmap from the small icon of a locale.</summary>
	/// <param name="locale">Locale.</param>
	/// <returns>Returns a new bitmap, NULL if the locale has no small icon or the icon is not a valid image.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the locale is NULL.</exception>
	public static Bitmap? CreateSmallImage(this Locale locale)
	{
		ArgumentNullException.ThrowIfNull(locale);
		return _CreateImage(locale.OpenSmallIcon());
	}


	/// <summary>Creates a bitmap from the large icon of a locale.</summary>
	/// <param name="locale">Locale.</param>
	/// <returns>Returns a new bitmap, NULL if the locale has no large icon or the icon is not a valid image.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the locale is NULL.</exception>
	public static Bitmap? CreateLargeImage(this Locale locale)
	{
		ArgumentNullException.ThrowIfNull(locale);
		return _CreateImage(locale.OpenLargeIcon());
	}
}
