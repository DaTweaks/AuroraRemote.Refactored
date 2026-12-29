using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Drawing;

namespace AuroraRemote
{
	public static class Display
	{
		public static int Width;
		public static int Height;
		public static int Dot;

		public static void SetDisplay(int _Width, int _Height, int _Dot)
		{
			Width = _Width * (_Dot + 1) + 1;
			Height = (_Height) * (_Dot + 1) + 1 + 65;
			Dot = _Dot;
		}
		public static Point GetPixelPosition(int column, int bit)
		{
			if (bit == 7) bit++;
			if (column >= 84)
			{
				column -= 84;
				bit += 10;
			}

			return new Point(column * (Dot + 1) + 1, bit * (Dot + 1) + 66);
		}


		//20220928 new function pixel - begin
	//	public static byte[] pixelArray = new byte[512];
	//	public static void SetPixel(int _index, byte _value)
	//	{
	//		pixelArray[_index] = _value;
	//	}
	//	public static void SetPixel(int _index, byte[] _value)
	//	{
	//		Array.Copy(_value, 0, pixelArray, _index, _value.Length);
	//	}
	//	public static byte GetPixel(int _index)
	//	{
	//		return pixelArray[_index];
	//	}
	//	public static byte[] GetPixel(int _index, int _length)
	//	{
	//		byte[] result = new byte[_length];
	//		Array.Copy(pixelArray, _index, result, 0, _length);
	//		return result;
	//	}

	}
}
