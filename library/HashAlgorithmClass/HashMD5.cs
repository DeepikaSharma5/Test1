using Library.Interface;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.HashAlgorithmClass
{
    public class HashMD5 : IHashAlgorithm
    {
        public byte[] GetHash(Stream inputStream) {
            MD5 mD5 = new MD5();
            return mD5.ComputeHash(inputStream);
        }
    }
}
