using Library.HashAlgorithmClass;
using Library.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Factory
{
    public class HashAlgorithmFactory
    {
        public IHashAlgorithm GetHashAlgorithm(HashAlgoEnum hashAlgoEnum) {
            if (hashAlgoEnum == HashAlgoEnum.SHA256) {
                return new HashSHA256();
            }
            else {
                return new HashMD5();
            }
        }
    }
}
