using System;

namespace Service
{
    public static class Images
    {
        static byte Clip(int value) => (byte)Math.Min(255, Math.Max(0, value >> 8));

        // Nearest-neighbour downsampling into the RGB vector of the reusable wire packet.
        public static void Nv12(byte[] y, byte[] uv, int sw, int sh, byte[] dst, int pos, int w, int h)
        {
            for (int j = 0; j < h; j++)
            {
                int row = j * sh / h;
                for (int i = 0; i < w; i++)
                {
                    int x = i * sw / w, chroma = (row / 2) * sw + (x & ~1);
                    int l = 298 * (y[row * sw + x] - 16) + 128;
                    int u = uv[chroma] - 128, v = uv[chroma+1] - 128;
                    dst[pos++] = Clip(l + 409*v);
                    dst[pos++] = Clip(l - 100*u - 208*v);
                    dst[pos++] = Clip(l + 516*u);
                }
            }
        }

        // Fill each pixel from its nearest edge in normalised coordinates.
        public static void Edges(byte[] ring, int hc, int vc, byte[] dst, int pos, int w, int h)
        {
            for (int y=0; y<h; y++)
                for (int x=0; x<w; x++)
                {
                    int dx = Math.Min(x,w-1-x)*h, dy = Math.Min(y,h-1-y)*w;
                    int i = dy <= dx ? (2*y<h ? x*hc/w : hc+vc+hc-1-x*hc/w)
                                     : (2*x>=w ? hc+y*vc/h : hc*2+vc+vc-1-y*vc/h);
                    dst[pos++]=ring[i*3]; dst[pos++]=ring[i*3+1]; dst[pos++]=ring[i*3+2];
                }
        }
    }
}
