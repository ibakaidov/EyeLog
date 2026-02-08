using System;

namespace EyeServer.Core
{
    public sealed class Bound
    {
        public Bound(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int X { get; }
        public int Y { get; }
        public int Width { get; }
        public int Height { get; }

        public bool Contains(int x, int y)
        {
            return X < x && X + Width > x && Y < y && Y + Height > y;
        }
    }
}
