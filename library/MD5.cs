using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library
{
    class MD5
    {
        public MD5()
        {
        }

        public byte[] ComputeHash(Stream stream)
        {
            byte[] readBuf = new byte[4096];
            int readBytes = stream.Read(readBuf, 0, readBuf.Length);
            do
            {
                Array.Resize<byte>(ref readBuf, readBytes);
                AddHash(readBuf);
                Array.Clear(readBuf, 0, readBuf.Length);
                readBytes = stream.Read(readBuf, 0, readBuf.Length);
            } while (readBytes != 0);
            return Finalize();
        }

        public void AddHash(byte[] buf)
        {
            total_size += (uint)buf.Length;

            byte[] buffer = new byte[buf.Length + remainder_size];

            for (int x = 0; x < remainder_size; x++)
            {
                buffer[x] = input[x];
                input[x] = 0;
            }

            for(int x = 0; x < buf.Length; x++)
            {
                buffer[x + remainder_size] = buf[x];
            }

            remainder_size = 0;

            int bits = buffer.Length * 8;
            int blocks = bits / 512;
            if ((bits % 512) > 0)
            {
                blocks += 1;
            }

            //for each block of 512 bits / 64 bytes
            for (uint i = 0; i < blocks; i++)
            {
                uint offset = i * 64;

                if (offset + 64 > buffer.Length)
                {
                    remainder_size = (uint)(buffer.Length - offset);
                    total_size -= remainder_size;
                    for (uint j = offset; j < buffer.Length; j++)
                    {
                        input[j - offset] = buffer[j];
                    }
                    return;
                }

                byte[][] M = new byte[16][];

                //split each block into 16 of 4 bytes / 32 bits
                for (int j = 0; j < 16; j++)
                {
                    M[j] = new byte[4];
                    M[j][0] = buffer[offset + j * 4];
                    M[j][1] = buffer[offset + j * 4 + 1];
                    M[j][2] = buffer[offset + j * 4 + 2];
                    M[j][3] = buffer[offset + j * 4 + 3];
                }

                Transform(M);
            }
        }

        public byte[] Finalize()
        {
            total_size += remainder_size;

            input[remainder_size] = 0x80;

            if (remainder_size > 55)//leave one byte for 0b10000000 padding
            {
                byte[] buf = new byte[64];
                Array.ConstrainedCopy(input, 0, buf, 0, input.Length);

                total_size -= 64; //cos AddHash will add extraneous 64 bytes

                remainder_size = 0;
                Array.Clear(input, 0, input.Length);

                AddHash(buf);
            }

            //length in 64 bits
            //we only use 4 bytes as the max size of uint is 4 bytes
            total_size *= 8;
            byte[] sizeArr = BitConverter.GetBytes(total_size);
            input[56] = sizeArr[0];
            input[57] = sizeArr[1];
            input[58] = sizeArr[2];
            input[59] = sizeArr[3];
            input[60] = sizeArr[4];
            input[61] = sizeArr[5];
            input[62] = sizeArr[6];
            input[63] = sizeArr[7];

            byte[][] M = new byte[16][];

            for (int i = 0; i < 16; i++)
            {
                M[i] = new byte[4];
                M[i][0] = input[i * 4];
                M[i][1] = input[i * 4 + 1];
                M[i][2] = input[i * 4 + 2];
                M[i][3] = input[i * 4 + 3];
            }

            Transform(M);

            return new byte[] {
                (byte)aa, (byte)(aa >> 8), (byte)(aa >> 16), (byte)(aa >> 24),
                (byte)bb, (byte)(bb >> 8), (byte)(bb >> 16), (byte)(bb >> 24),
                (byte)cc, (byte)(cc >> 8), (byte)(cc >> 16), (byte)(cc >> 24),
                (byte)dd, (byte)(dd >> 8), (byte)(dd >> 16), (byte)(dd >> 24) };
        }

        void Transform(byte[][] M)
        {
            uint a = aa;
            uint b = bb;
            uint c = cc;
            uint d = dd;

            uint f;
            uint g;

            for (uint i = 0; i < 64; i++)
            {
                if (i < 16)
                {
                    f = b & c | ~b & d;
                    g = i;
                }
                else if (i < 32)
                {
                    f = b & d | c & ~d;
                    g = ((5 * i) + 1) % 16;
                }
                else if (i < 48)
                {
                    f = b ^ c ^ d;
                    g = ((3 * i) + 5) % 16;
                }
                else
                {
                    f = c ^ (b | ~d);
                    g = (7 * i) % 16;
                }

                uint hold = d;
                d = c;
                c = b;

                b = a + f + sines[i] + (uint)BitConverter.ToInt32(M[g], 0);
                b = (b << shifts[i]) | (b >> (32 - shifts[i]));
                b += c;

                a = hold;
            }

            aa += a;
            bb += b;
            cc += c;
            dd += d;
        }


        ulong total_size = 0;
        uint remainder_size = 0;
        byte[] input = {0,0,0,0,0,0,0,0,
                        0,0,0,0,0,0,0,0,
                        0,0,0,0,0,0,0,0,
                        0,0,0,0,0,0,0,0,
                        0,0,0,0,0,0,0,0,
                        0,0,0,0,0,0,0,0,
                        0,0,0,0,0,0,0,0,
                        0,0,0,0,0,0,0,0};
        uint aa = 0x67452301;
        uint bb = 0xefcdab89;
        uint cc = 0x98badcfe;
        uint dd = 0x10325476;
        int[] shifts = { 7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22,
                         5, 9, 14, 20, 5, 9, 14, 20, 5, 9, 14, 20, 5, 9, 14, 20,
                         4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23,
                         6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21};
        uint[] sines = {
                0xd76aa478, 0xe8c7b756, 0x242070db, 0xc1bdceee, 0xf57c0faf, 0x4787c62a, 0xa8304613, 0xfd469501,
                0x698098d8, 0x8b44f7af, 0xffff5bb1, 0x895cd7be, 0x6b901122, 0xfd987193, 0xa679438e, 0x49b40821,

                0xf61e2562, 0xc040b340, 0x265e5a51, 0xe9b6c7aa, 0xd62f105d, 0x02441453, 0xd8a1e681, 0xe7d3fbc8,
                0x21e1cde6, 0xc33707d6, 0xf4d50d87, 0x455a14ed, 0xa9e3e905, 0xfcefa3f8, 0x676f02d9, 0x8d2a4c8a,

                0xfffa3942, 0x8771f681, 0x6d9d6122, 0xfde5380c, 0xa4beea44, 0x4bdecfa9, 0xf6bb4b60, 0xbebfbc70,
                0x289b7ec6, 0xeaa127fa, 0xd4ef3085, 0x04881d05, 0xd9d4d039, 0xe6db99e5, 0x1fa27cf8, 0xc4ac5665,

                0xf4292244, 0x432aff97, 0xab9423a7, 0xfc93a039, 0x655b59c3, 0x8f0ccc92, 0xffeff47d, 0x85845dd1,
                0x6fa87e4f, 0xfe2ce6e0, 0xa3014314, 0x4e0811a1, 0xf7537e82, 0xbd3af235, 0x2ad7d2bb, 0xeb86d391 };
    }
}
