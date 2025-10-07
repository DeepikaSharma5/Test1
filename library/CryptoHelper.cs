using Library.Models;
using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Configuration;

namespace Library
{
    public static class CryptoHelper
    {
        public static byte[] GenerateSymmetricKey()
        {
            var fileKey = new byte[32];
            var rngCsp = new RNGCryptoServiceProvider();
            rngCsp.GetBytes(fileKey);

            return fileKey;
        }

        public static byte[] GenerateIv()
        {
            var initVec = new byte[16];
            var rngCsp = new RNGCryptoServiceProvider();
            rngCsp.GetBytes(initVec);

            return initVec;
        }

        public static byte[] EncryptSymmetricKey(X509Certificate2 publicCert, byte[] symmetricKey)
        {
            var rsaCsp = (RSACryptoServiceProvider)publicCert.PublicKey.Key;
            byte[] encFileKey = rsaCsp.Encrypt(symmetricKey, RSAEncryptionPadding.Pkcs1);
            return encFileKey;
        }
        public static byte[] EncryptSymmetricKeyOAEP(X509Certificate2 publicCert, byte[] symmetricKey)
        {
            var rsaCsp = (RSACryptoServiceProvider)publicCert.PublicKey.Key;
            byte[] encFileKey = rsaCsp.Encrypt(symmetricKey, RSAEncryptionPadding.OaepSHA1);
            return encFileKey;
        }
        public static byte[] EncryptSymmetricKey(RSACryptoServiceProvider rsaCsp, byte[] symmetricKey)
        {
            byte[] encFileKey = rsaCsp.Encrypt(symmetricKey, RSAEncryptionPadding.Pkcs1);
            return encFileKey;
        }
        public static byte[] EncryptSymmetricKeyOAEP(RSACryptoServiceProvider rsaCsp, byte[] symmetricKey)
        {
            byte[] encFileKey = rsaCsp.Encrypt(symmetricKey, RSAEncryptionPadding.OaepSHA1);
            return encFileKey;
        }

        public static PkiResult DecryptSymmetricKey(byte[] symmetricKey, string userPin, bool manualPinInput)
        {
            PkiResult decryptedKey ;
            decryptedKey = PkiHelper.DecryptOAEP(symmetricKey, userPin, manualPinInput);
            if (decryptedKey.HasError) {
                decryptedKey = PkiHelper.Decrypt(symmetricKey, userPin, manualPinInput);
            }
            return decryptedKey;
        }

        public static byte[] DecryptSymmetricKey(RSACryptoServiceProvider rsaCsp, byte[] symmetricKey)
        {
            byte[] decryptedKey;
            try {
                decryptedKey = rsaCsp.Decrypt(symmetricKey, RSAEncryptionPadding.OaepSHA1);
            }
            catch {
                decryptedKey = rsaCsp.Decrypt(symmetricKey, RSAEncryptionPadding.Pkcs1);
            }

            return decryptedKey;
        }

        public static byte[] EncryptFileContent(byte[] data, byte[] key, byte[] iv)
        {
            byte[] encryptedContend = null;
            using (var aes = Aes.Create())
            {
                if (aes != null)
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    aes.Key = key;
                    aes.IV = iv;

                    using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                    {
                        encryptedContend = PerformCryptography(data, encryptor);
                    }
                }

                return encryptedContend;
            }
        }

        public static byte[] DecryptFileContent(byte[] data, byte[] key, byte[] iv)
        {
            byte[] encryptedContend = null;
            using (var aes = Aes.Create())
            {
                if (aes != null)
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    aes.Key = key;
                    aes.IV = iv;

                    using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                    {
                        encryptedContend = PerformCryptography(data, decryptor);
                    }
                }

                return encryptedContend;
            }
        }

        private static byte[] PerformCryptography(byte[] data, ICryptoTransform cryptoTransform)
        {
            using (var ms = new MemoryStream())
            {
                using (var cryptoStream = new CryptoStream(ms, cryptoTransform, CryptoStreamMode.Write))
                {
                    cryptoStream.Write(data, 0, data.Length);
                    cryptoStream.FlushFinalBlock();

                    return ms.ToArray();
                }
            }
        }

        public static void EncryptFileContentByChunks(string sourceFilePath, string encFilePath, byte[] key, byte[] iv)
        {
            FileStream fsIn = new FileStream(sourceFilePath, FileMode.Open);
            using (var aes = Aes.Create())
            {
                if (aes != null)
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    aes.Key = key;
                    aes.IV = iv;

                    byte[] readBuffer = new byte[16384];
                    FileStream fsOut = new FileStream(encFilePath, FileMode.Create);
                    using (CryptoStream csEncrypt = new CryptoStream(fsIn, aes.CreateEncryptor(), CryptoStreamMode.Read))
                    {
                        int read;
                        while ((read = csEncrypt.Read(readBuffer, 0, readBuffer.Length)) > 0)
                        {
                            fsOut.Write(readBuffer, 0, read);
                        }
                    }
                    fsIn.Close();
                    fsOut.Close();
                }
            }
        }

        public static void DecryptFileContentByChunks(string encFilePath, string decFilePath, byte[] key, byte[] iv)
        {
            FileStream fsIn = new FileStream(encFilePath, FileMode.Open);
            using (var aes = Aes.Create())
            {
                if (aes != null)
                {
                    aes.KeySize = 256;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;

                    aes.Key = key;
                    aes.IV = iv;

                    byte[] readBuffer = new byte[16384];
                    FileStream fsOut = new FileStream(decFilePath, FileMode.Create);
                    using (CryptoStream csEncrypt = new CryptoStream(fsIn, aes.CreateDecryptor(), CryptoStreamMode.Read))
                    {
                        int read;
                        while ((read = csEncrypt.Read(readBuffer, 0, readBuffer.Length)) > 0)
                        {
                            fsOut.Write(readBuffer, 0, read);
                        }
                    }
                    fsIn.Close();
                    fsOut.Close();
                }
            }
        }

        public static X509Certificate2 GetGePublicCert(string cert)
        {
            var certByte = Convert.FromBase64String(cert);
            X509Certificate2 publicCert = new X509Certificate2(certByte);

            return publicCert;
        }

        public static PkiResult SignWithAoCert(byte[] sourceData, string userPin, bool manualPinInput)
        {
            PkiResult signature = PkiHelper.Sign(sourceData, userPin, manualPinInput);

            return signature;
        }

        public static Tuple<PkiResult,PublicKey> SignWithAoCertStream(Stream sourceData, string userPin, bool manualPinInput)
        {
            Tuple<PkiResult, PublicKey> signature = PkiHelper.SignStream(sourceData, userPin, manualPinInput);

            return signature;
        }


        public static bool VerifySignature(Stream sourceData, PublicKey publicKey, byte[] signature)
        {
            var rsaCsp = (RSACryptoServiceProvider)publicKey.Key;
            byte[] hashVal = GetHash(sourceData);

            return rsaCsp.VerifyHash(hashVal, CryptoConfig.MapNameToOID("SHA256"), signature);
        }

        public static byte[] GetHash(Stream inputStream)
        {
            byte[] buffer;
            int bytesRead;
            long size;
            long totalBytesRead = 0;
            size = inputStream.Length;

            if (size < 4096)
            {
                using (HashAlgorithm algorithm = SHA256.Create())
                    return algorithm.ComputeHash(inputStream);
            }
            else
            {
                using (HashAlgorithm sha256 = SHA256.Create())
                {
                    do
                    {
                        buffer = new byte[4096];
                        bytesRead = inputStream.Read(buffer, 0, buffer.Length);
                        totalBytesRead += bytesRead;
                        sha256.TransformBlock(buffer, 0, bytesRead, null, 0);
                    } while (bytesRead != 0);

                    sha256.TransformFinalBlock(buffer, 0, 0);
                    return sha256.Hash;
                }
            }
        }

        public static byte[] GetHash(byte[] bytes)
        {
            using (HashAlgorithm algorithm = SHA256.Create())
                return algorithm.ComputeHash(bytes);
        }

        private const int SaltSize = 32; // size in bytes
        private const int HashSize = 32; // size in bytes
        private const int Iterations = 100000; // number of pbkdf2 iterations

        public static byte[] GenerateSalt()
        {
            RNGCryptoServiceProvider provider = new RNGCryptoServiceProvider();
            byte[] salt = new byte[SaltSize];
            provider.GetBytes(salt);

            return salt;
        }

        public static byte[] CreateHash(string input, byte[] salt)
        {
            // Generate the hash
            Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(input, salt, Iterations);
            return pbkdf2.GetBytes(HashSize);
        }

        public static bool CompareHash(byte[] hashOne, byte[] hashTwo)
        {
            var bEqual = false;
            if (hashOne.Length == hashTwo.Length)
            {
                int i = 0;
                while ((i < hashOne.Length) && (hashOne[i] == hashTwo[i]))
                {
                    i += 1;
                }
                if (i == hashOne.Length)
                {
                    bEqual = true;
                }
            }

            return bEqual;
        }

        public static Tuple<byte[], byte[]> SplitSymmetricKey(byte[] key)
        {
            var firstKey = new byte[16];
            var secondKey = new byte[16];
            Array.Copy(key, 0, firstKey, 0, 16);
            Array.Copy(key, 16, secondKey, 0, 16);

            return new Tuple<byte[], byte[]>(firstKey, secondKey);
        }

        public static byte[] CombineEncryptedKey(byte[] firstKey, byte[] secondKey)
        {
            var combinedKey = new byte[512];
            Array.Copy(firstKey, 0, combinedKey, 0, 256);
            Array.Copy(secondKey, 0, combinedKey, 256, 256);

            return combinedKey;
        }

        public static Tuple<byte[], byte[]> SplitEncryptedSymmetricKey(byte[] key)
        {
            var firstKey = new byte[256];
            var secondKey = new byte[256];
            Array.Copy(key, 0, firstKey, 0, 256);
            Array.Copy(key, 256, secondKey, 0, 256);

            return new Tuple<byte[], byte[]>(firstKey, secondKey);
        }

        public static byte[] CombineDecryptedKey(byte[] firstKey, byte[] secondKey)
        {
            var combinedKey = new byte[32];
            Array.Copy(firstKey, 0, combinedKey, 0, 16);
            Array.Copy(secondKey, 0, combinedKey, 16, 16);

            return combinedKey;
        }
    }
}