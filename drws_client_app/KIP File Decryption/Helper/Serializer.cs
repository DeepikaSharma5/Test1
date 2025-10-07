using DRWS.Windows.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Bson;
using System;
using System.Diagnostics;
using System.IO;
using File = System.IO.File;

namespace DRWS.Windows.Helper
{
    public class Serializer
    {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        /// <summary>
        /// Creates a BSON file containing an object to a designated path.
        /// </summary>
        /// <param name="obj">The object that is to be serialized</param>
        /// <param name="path">Path that the serialized object will be saved in.</param>
        public static bool WriteBson(object obj, string path)
        {
            Log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            try
            {
                if (!File.Exists(path.Substring(0, path.LastIndexOf(@"\"))))
                    Directory.CreateDirectory(path.Substring(0, path.LastIndexOf(@"\")));
                using (var fs = File.Open(path, FileMode.Create))
                using (var bsonDataWriter = new BsonDataWriter(fs))
                    new JsonSerializer().Serialize(bsonDataWriter, obj);

                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex.Message);
                return false;
            }
            finally
            {
                Log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "-");
            }
        }

        /// <summary>
        /// Reads and deserializes a BSON file to an EncryptedFilesModel.
        /// </summary>
        /// <param name="path">File path of the the BSON file.</param>
        /// <returns>Returns the deserialized BSON file.</returns>
        public static FileModel ReadBson(string path)
        {
            Log.Info(new StackTrace().GetFrame(0).GetMethod().Name);
            using (var fs = File.Open(path, FileMode.Open))
            using (var bsonDataReader = new BsonDataReader(fs))
                return new JsonSerializer().Deserialize<FileModel>(bsonDataReader);
        }

        public string Json(object obj)
        {
            Log.Info(new StackTrace().GetFrame(0).GetMethod().Name);
            return JsonConvert.SerializeObject(obj);
        }

        public static byte[] BsonSerialize(object obj)
        {
            Log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            var ms = new MemoryStream();
            using (var writer = new BsonDataWriter(ms))
            {
                var serializer = new JsonSerializer();
                serializer.Serialize(writer, obj);
            }
            var data = ms.ToArray();

            Log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            return data;
        }

        public static object BsonDeserialize(byte[] data)
        {
            Log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "+");

            object obj;
            var ms = new MemoryStream(data);
            using (var reader = new BsonDataReader(ms))
            {
                var serializer = new JsonSerializer();
                obj = serializer.Deserialize<object>(reader);
            }

            Log.Info(new StackTrace().GetFrame(0).GetMethod().Name + "-");

            return obj;
        }
    }
}