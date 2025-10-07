using System;
using System.Configuration;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Numerics;

namespace Library
{
    public static class CertHelper
    {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private static X509KeyUsageFlags _geCert = X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.DataEncipherment;
        private static X509KeyUsageFlags _nrCert = X509KeyUsageFlags.NonRepudiation;

        public static Tuple<bool, byte[], string> DecryptGe(byte[] encryptedKey)
        {
            Log.Debug("DecryptGe");
            X509Store store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
            var issuerName = ConfigurationManager.AppSettings["ASCert"];

            X509Certificate2Collection collection = store.Certificates;
            X509Certificate2Collection scollection;
            string GeCertTimecheck = ConfigurationManager.AppSettings["DoCertExpiryCheck"];
            if (GeCertTimecheck == "false")
            {
                scollection = collection.Find(X509FindType.FindByIssuerName, issuerName, false);

            }
            else
            {
                X509Certificate2Collection fcollection = collection.Find(X509FindType.FindByTimeValid, DateTime.Now, false);
                scollection = fcollection.Find(X509FindType.FindByIssuerName, issuerName, false);
            }

            bool success = false;
            byte[] decryptedKey = null;
            string errorMsg = "";
            foreach (X509Certificate2 x509 in scollection)
            {
                try
                {
                    foreach (X509Extension x509Ext in x509.Extensions)
                    {
                        if (x509Ext.Oid.FriendlyName == "Key Usage")
                        {
                            X509KeyUsageExtension usageExt = (X509KeyUsageExtension)x509Ext;
                            if (usageExt.KeyUsages == (_geCert))
                            {
                                Log.Debug("Decrypt method");
                                decryptedKey = Decrypt(x509, encryptedKey);
                            }
                        }
                    }

                    success = true;
                }
                catch (Exception e)
                {
                    Log.Error(string.Format(" Method: {0} - Error: {1}", new StackTrace().GetFrame(0).GetMethod().Name, e));
                    break;
                }

                x509.Reset();
            }
            store.Close();

            return new Tuple<bool, byte[], string>(success, decryptedKey, errorMsg);
        }

        public static byte[] SignNr(byte[] sourceData)
        {
            X509Store store = new X509Store("MY", StoreLocation.LocalMachine);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
            var subjectName = ConfigurationManager.AppSettings["WSCert"];

            X509Certificate2Collection collection = store.Certificates;
            //X509Certificate2Collection fcollection = collection.Find(X509FindType.FindByTimeValid, DateTime.Now, false);
            //X509Certificate2Collection scollection = fcollection.Find(X509FindType.FindBySubjectName, subjectName, false);
            //todo remove this line
            X509Certificate2Collection scollection = collection.Find(X509FindType.FindBySubjectName, subjectName, false);

            byte[] signature2 = null;
            foreach (X509Certificate2 x509 in scollection)
            {
                try
                {
                    foreach (X509Extension x509Ext in x509.Extensions)
                    {
                        if (x509Ext.Oid.FriendlyName == "Key Usage")
                        {
                            X509KeyUsageExtension usageExt = (X509KeyUsageExtension)x509Ext;
                            if (usageExt.KeyUsages == (_nrCert))
                            {
                                signature2 = Sign(x509, sourceData);
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    Log.Error(string.Format(" Method: {0} - Error: {1}", new StackTrace().GetFrame(0).GetMethod().Name, e));
                    break;
                }

                x509.Reset();
            }
            store.Close();

            return signature2;
        }

        private static byte[] Decrypt(X509Certificate2 cert, byte[] sourceData)
        {
            Log.Debug("Decrypt");
            RSA privateKey = null;
            //var privateKey = (RSACryptoServiceProvider)cert.GetRSAPrivateKey();
            //var privateKey = (RSACryptoServiceProvider)cert.PrivateKey;
            try
            {
                privateKey = (RSACryptoServiceProvider)cert.PrivateKey;
            }
            catch (Exception e)
            {
                Log.Debug("Orginal get private key failed");
                privateKey = cert.GetRSAPrivateKey();
            }
            //Log.Debug(privateKey);
            byte[] decryptedKey;

            //string OAEPEnabled = ConfigurationManager.AppSettings["OAEPEnabled"];
            //Log.Debug("Decrypting key");
            //if (OAEPEnabled == "true") 
            //{
            //    Log.Debug("OAEP");
            //    decryptedKey = privateKey.Decrypt(sourceData, RSAEncryptionPadding.OaepSHA1);
            //}
            //else 
            //{
            //    Log.Debug("Pkcs1");
            //    decryptedKey = privateKey.Decrypt(sourceData, RSAEncryptionPadding.Pkcs1);
            //}
            //Log.Debug(decryptedKey);
            Log.Debug("Decrypting key");
            try
            {
                Log.Debug("OAEP");
                decryptedKey = privateKey.Decrypt(sourceData, RSAEncryptionPadding.OaepSHA1);
            }
            catch
            {
                Log.Debug("Pkcs1");
                decryptedKey = privateKey.Decrypt(sourceData, RSAEncryptionPadding.Pkcs1);
            }

            return decryptedKey;
        }

        private static byte[] Sign(X509Certificate2 cert, byte[] sourceData)
        {
            //var privateKey = (RSACryptoServiceProvider)cert.PrivateKey;

            //byte[] signature = privateKey.SignData(sourceData, new SHA256CryptoServiceProvider());


            RSA privateKey = null;
            try
            {
                privateKey = (RSACryptoServiceProvider)cert.PrivateKey;
            }
            catch (Exception e)
            {
                Log.Debug("Orginal get private key failed");
                privateKey = cert.GetRSAPrivateKey();
            }
            byte[] signature = privateKey.SignData(sourceData, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

            return signature;
        }

        public static bool ValidateCert(string key)
        {
            bool isPublicKeyValidate = false;
            X509Certificate2 publicCert = CryptoHelper.GetGePublicCert(key);
            PublicKey publicKey = publicCert.PublicKey;
            var rsa = (RSACryptoServiceProvider)publicKey.Key;
            try
            {
                
                if (rsa.PublicOnly)
                {
                    isPublicKeyValidate = true;
                }
                else
                {
                    // Explicit check of the consistency of the parameters for private keys, for example N = p*q
                    var rsaParams = rsa.ExportParameters(true);
                    BigInteger m = new BigInteger(rsaParams.Modulus);
                    BigInteger p = new BigInteger(rsaParams.P);
                    BigInteger q = new BigInteger(rsaParams.Q);
                    isPublicKeyValidate = (p * q == m);
                }
            }
            catch
            {
                Log.Error(string.Format("Invalid or inconsistent RSA key"));
            }
            return isPublicKeyValidate;
        }
    }
}