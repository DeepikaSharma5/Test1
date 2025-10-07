using Library.Interface;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.HashAlgorithmClass
{
    class HashSHA256 : IHashAlgorithm
    {
        public byte[] GetHash(Stream inputStream)
        {
            return CryptoHelper.GetHash(inputStream);
        }
    }
}
