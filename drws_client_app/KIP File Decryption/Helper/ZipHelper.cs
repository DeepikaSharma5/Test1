using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace DRWS.Windows.Helper
{
    internal static class ZipHelper
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        /// <summary>
        /// Zips(compresses) a string value.
        /// </summary>
        /// <param name="buffer">String value of text that is to be compressed.</param>
        /// <returns>Returns compressed string of the input value</returns>
        public static byte[] Zip(byte[] buffer)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name);
            var memoryStream = new MemoryStream();
            using (var gZipStream = new GZipStream(memoryStream, CompressionMode.Compress, true))
            {
                gZipStream.Write(buffer, 0, buffer.Length);
            }

            memoryStream.Position = 0;

            var compressedData = new byte[memoryStream.Length];
            memoryStream.Read(compressedData, 0, compressedData.Length);

            var gZipBuffer = new byte[compressedData.Length + 4];
            Buffer.BlockCopy(compressedData, 0, gZipBuffer, 4, compressedData.Length);
            Buffer.BlockCopy(BitConverter.GetBytes(buffer.Length), 0, gZipBuffer, 0, 4);
            return gZipBuffer;
        }

        /// <summary>
        /// Unzips(decompresses) a zipped(compressed) string.
        /// </summary>
        /// <param name="compressedText">String value of the compressed text that is to be decompressed.</param>
        /// <returns>Returns decompressed string of the input value</returns>
        public static string UnZip(string compressedText)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name);
            var gZipBuffer = Convert.FromBase64String(compressedText);
            using (var memoryStream = new System.IO.MemoryStream())
            {
                var dataLength = BitConverter.ToInt32(gZipBuffer, 0);
                memoryStream.Write(gZipBuffer, 4, gZipBuffer.Length - 4);

                var buffer = new byte[dataLength];

                memoryStream.Position = 0;
                using (var gZipStream = new System.IO.Compression.GZipStream(memoryStream, System.IO.Compression.CompressionMode.Decompress))
                {
                    gZipStream.Read(buffer, 0, buffer.Length);
                }

                return Encoding.UTF8.GetString(buffer);
            }
        }

        private static void CopyTo(Stream src, Stream dest)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name);
            var bytes = new byte[4096];

            int cnt;

            while ((cnt = src.Read(bytes, 0, bytes.Length)) != 0)
            {
                dest.Write(bytes, 0, cnt);
            }
        }

        public static byte[] Zip1(string str)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name);
            var bytes = Encoding.UTF8.GetBytes(str);

            using (var msi = new MemoryStream(bytes))
            using (var mso = new MemoryStream())
            {
                using (var gs = new GZipStream(mso, CompressionMode.Compress))
                {
                    CopyTo(msi, gs);
                }

                return mso.ToArray();
            }
        }

        public static string Unzip1(byte[] bytes)
        {
            log.Info(new StackTrace().GetFrame(0).GetMethod().Name);
            using (var msi = new MemoryStream(bytes))
            using (var mso = new MemoryStream())
            {
                using (var gs = new GZipStream(msi, CompressionMode.Decompress))
                {
                    CopyTo(gs, mso);
                }

                return Encoding.UTF8.GetString(mso.ToArray());
            }
        }
    }
}