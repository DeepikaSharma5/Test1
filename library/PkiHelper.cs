using Library.Models;
using Net.Pkcs11Interop.Common;
using Net.Pkcs11Interop.HighLevelAPI;
using Net.Pkcs11Interop.HighLevelAPI41;
using Net.Pkcs11Interop.HighLevelAPI41.MechanismParams;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Library
{
    public static class PkiHelper
    {
        private static readonly log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private static readonly Pkcs11InteropFactories Factories = new Pkcs11InteropFactories();
        private static readonly string _pkcs11LibraryPath = ConfigHelper.GetString("PkcsLibraryPath");
        private const AppType AppType = Net.Pkcs11Interop.Common.AppType.MultiThreaded;
        private const X509KeyUsageFlags GeCert = X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.DataEncipherment;
        private const X509KeyUsageFlags NrCert = X509KeyUsageFlags.NonRepudiation;

        public static bool CheckPassword(string userPin)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            bool result;
            try
            {
                using (IPkcs11Library pkcs11Library =
                    Factories.Pkcs11LibraryFactory.LoadPkcs11Library(Factories,
                        _pkcs11LibraryPath, AppType))
                {
                    // Find first slot with token present
                    ISlot slot = pkcs11Library.GetSlotList(SlotsType.WithTokenPresent)[0];

                    // Open RW session
                    using (ISession session = slot.OpenSession(SessionType.ReadWrite))
                    {
                        // Login as normal user
                        session.Login(CKU.CKU_USER, userPin);
                    }
                }
                result = true;
            }
            catch (Exception e)
            {
                result = false;
                Log.Error(string.Format(" Method: {0} - Error: {1}", new StackTrace().GetFrame(0).GetMethod().Name, e));
            }

            return result;
        }

        public static PkiResult Decrypt(byte[] encryptedData, string userPin, bool manualPinInput)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            var hasError = false;
            var errorMessage = "";
            var decryptedData = new byte[0];

            try
            {
                using (IPkcs11Library pkcs11Library =
                Factories.Pkcs11LibraryFactory.LoadPkcs11Library(Factories,
                    _pkcs11LibraryPath, AppType))
                {
                    // Find first slot with token present
                    ISlot slot = pkcs11Library.GetSlotList(SlotsType.WithTokenPresent)[0];

                    // Open RW session
                    using (ISession session = slot.OpenSession(SessionType.ReadWrite))
                    {
                        if (manualPinInput)
                        {
                            // Login as normal user
                            session.Login(CKU.CKU_USER, userPin);
                        }
                        else
                        {
                            var emptyBytes = new byte[] { };
                            session.Login(CKU.CKU_USER, emptyBytes);
                        }

                        // List certificates in smart card
                        List<IObjectAttribute> certificateTemplate = new List<IObjectAttribute>();
                        certificateTemplate.Add(session.Factories.ObjectAttributeFactory.Create(CKA.CKA_CLASS, CKO.CKO_CERTIFICATE));
                        List<IObjectHandle> foundCertificatesResult = session.FindAllObjects(certificateTemplate);

                        // Attribute template of certificate
                        List<CKA> attributeTemplate = new List<CKA>();
                        attributeTemplate.Add(CKA.CKA_VALUE);

                        // Find the certificate to use (GE or NR)
                        int certIndex = -1; // Index of certificate to use

                        var decryptSuccess = false;
                        for (int i = 0; i < foundCertificatesResult.Count; i++)
                        {
                            // Get key usage of certificate
                            List<IObjectAttribute> certAttributes = session.GetAttributeValue(foundCertificatesResult[i], attributeTemplate);
                            X509Certificate2 x509Cert2 = new X509Certificate2(certAttributes[0].GetValueAsByteArray());

                            foreach (X509Extension x509Ext in x509Cert2.Extensions)
                            {
                                if (x509Ext.Oid.FriendlyName == "Key Usage")
                                {
                                    X509KeyUsageExtension usageExt = (X509KeyUsageExtension)x509Ext;
                                    if (usageExt.KeyUsages == (GeCert) && certIndex == -1)
                                    {
                                        // Update index
                                        certIndex = i;
                                    }
                                }
                            }

                            if (certIndex != -1)
                            {
                                List<ObjectHandle> foundCerts = foundCertificatesResult.ConvertAll(x => (ObjectHandle)x);
                                ObjectHandle geCert = foundCerts[certIndex];

                                //Get CKA_ID
                                List<CKA> idTemplate = new List<CKA>();
                                idTemplate.Add(CKA.CKA_ID);
                                List<IObjectAttribute> idAttributes = session.GetAttributeValue(geCert, idTemplate);
                                var ckaId = idAttributes[0].GetValueAsByteArray();

                                // Prepare attribute template that defines search criteria for private key
                                List<IObjectAttribute> privateKeyAttributes = new List<IObjectAttribute>();
                                privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_CLASS, CKO.CKO_PRIVATE_KEY));
                                privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_KEY_TYPE, CKK.CKK_RSA));
                                privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_ID, ckaId));

                                // Find all objects that match provided attributes
                                List<IObjectHandle> foundPrivateKeysResult = session.FindAllObjects(privateKeyAttributes);
                                if (foundPrivateKeysResult == null || foundPrivateKeysResult.Count == 0)
                                {
                                    Log.Info(string.Format(" Method: {0} - Msg: Unable to find/identify private key", methodName));
                                    return new PkiResult
                                    {
                                        HasError = true,
                                        ErrorMessage = errorMessage,
                                        Data = new byte[0]
                                    };
                                }
                                List<ObjectHandle> foundPrivateKeys = foundPrivateKeysResult.ConvertAll(x => (ObjectHandle)x);

                                // Keep private key handle
                                ObjectHandle privateKeyHandle = foundPrivateKeys[0];

                                // Specify encryption mechanism
                                IMechanism mechanism = session.Factories.MechanismFactory.Create(CKM.CKM_RSA_PKCS);

                                // Decrypt data
                                try
                                {
                                    decryptedData = session.Decrypt(mechanism, privateKeyHandle, encryptedData);
                                }
                                catch (Exception e)
                                {
                                    Log.Error(string.Format(" Method: {0} - Error: {1}", new StackTrace().GetFrame(0).GetMethod().Name, e));
                                    errorMessage = e.Message;
                                    continue;
                                }

                                decryptSuccess = true;
                                break;
                            }
                        }

                        if (!decryptSuccess)
                        {
                            Log.Info(string.Format(" Method: {0} - Msg: No GE cert is found in the card", methodName));
                            hasError = true;
                            decryptedData = new byte[0];
                        }

                        if (manualPinInput)
                        {
                            session.Logout();
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(string.Format(" Method: {0} - Error: {1}", new StackTrace().GetFrame(0).GetMethod().Name, e));
                hasError = true;
                errorMessage = e.Message;
                decryptedData = new byte[0];
            }
            return new PkiResult
            {
                HasError = hasError,
                ErrorMessage = errorMessage,
                Data = decryptedData
            };
        }
        public static PkiResult DecryptOAEP(byte[] encryptedData, string userPin, bool manualPinInput)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            var hasError = false;
            var errorMessage = "";
            var decryptedData = new byte[0];

            try
            {
                using (IPkcs11Library pkcs11Library =
                Factories.Pkcs11LibraryFactory.LoadPkcs11Library(Factories,
                    _pkcs11LibraryPath, AppType))
                {
                    // Find first slot with token present
                    ISlot slot = pkcs11Library.GetSlotList(SlotsType.WithTokenPresent)[0];

                    // Open RW session
                    using (ISession session = slot.OpenSession(SessionType.ReadWrite))
                    {
                        if (manualPinInput)
                        {
                            // Login as normal user
                            session.Login(CKU.CKU_USER, userPin);
                        }
                        else
                        {
                            var emptyBytes = new byte[] { };
                            session.Login(CKU.CKU_USER, emptyBytes);
                        }

                        // List certificates in smart card
                        List<IObjectAttribute> certificateTemplate = new List<IObjectAttribute>();
                        certificateTemplate.Add(session.Factories.ObjectAttributeFactory.Create(CKA.CKA_CLASS, CKO.CKO_CERTIFICATE));
                        List<IObjectHandle> foundCertificatesResult = session.FindAllObjects(certificateTemplate);

                        // Attribute template of certificate
                        List<CKA> attributeTemplate = new List<CKA>();
                        attributeTemplate.Add(CKA.CKA_VALUE);

                        // Find the certificate to use (GE or NR)
                        int certIndex = -1; // Index of certificate to use

                        var decryptSuccess = false;
                        for (int i = 0; i < foundCertificatesResult.Count; i++)
                        {
                            // Get key usage of certificate
                            List<IObjectAttribute> certAttributes = session.GetAttributeValue(foundCertificatesResult[i], attributeTemplate);
                            X509Certificate2 x509Cert2 = new X509Certificate2(certAttributes[0].GetValueAsByteArray());

                            foreach (X509Extension x509Ext in x509Cert2.Extensions)
                            {
                                if (x509Ext.Oid.FriendlyName == "Key Usage")
                                {
                                    X509KeyUsageExtension usageExt = (X509KeyUsageExtension)x509Ext;
                                    if (usageExt.KeyUsages == (GeCert) && certIndex == -1)
                                    {
                                        // Update index
                                        certIndex = i;
                                    }
                                }
                            }

                            if (certIndex != -1)
                            {
                                List<ObjectHandle> foundCerts = foundCertificatesResult.ConvertAll(x => (ObjectHandle)x);
                                ObjectHandle geCert = foundCerts[certIndex];

                                //Get CKA_ID
                                List<CKA> idTemplate = new List<CKA>();
                                idTemplate.Add(CKA.CKA_ID);
                                List<IObjectAttribute> idAttributes = session.GetAttributeValue(geCert, idTemplate);
                                var ckaId = idAttributes[0].GetValueAsByteArray();

                                // Prepare attribute template that defines search criteria for private key
                                List<IObjectAttribute> privateKeyAttributes = new List<IObjectAttribute>();
                                privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_CLASS, CKO.CKO_PRIVATE_KEY));
                                privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_KEY_TYPE, CKK.CKK_RSA));
                                privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_ID, ckaId));

                                // Find all objects that match provided attributes
                                List<IObjectHandle> foundPrivateKeysResult = session.FindAllObjects(privateKeyAttributes);
                                if (foundPrivateKeysResult == null || foundPrivateKeysResult.Count == 0)
                                {
                                    Log.Info(string.Format(" Method: {0} - Msg: Unable to find/identify private key", methodName));
                                    return new PkiResult
                                    {
                                        HasError = true,
                                        ErrorMessage = errorMessage,
                                        Data = new byte[0]
                                    };
                                }
                                List<ObjectHandle> foundPrivateKeys = foundPrivateKeysResult.ConvertAll(x => (ObjectHandle)x);

                                // Keep private key handle
                                ObjectHandle privateKeyHandle = foundPrivateKeys[0];

                                // Specify encryption mechanism

                                CkRsaPkcsOaepParams mechanismParams = new CkRsaPkcsOaepParams((uint)CKM.CKM_SHA_1, (uint)CKG.CKG_MGF1_SHA1, (uint)CKZ.CKZ_DATA_SPECIFIED, null);

                                IMechanism mechanism = session.Factories.MechanismFactory.Create(CKM.CKM_RSA_PKCS_OAEP, mechanismParams);

                                // Decrypt data
                                try
                                {
                                    decryptedData = session.Decrypt(mechanism, privateKeyHandle, encryptedData);
                                }
                                catch (Exception e)
                                {
                                    Log.Error(string.Format(" Method: {0} - Error: {1}", new StackTrace().GetFrame(0).GetMethod().Name, e));
                                    errorMessage = e.Message;
                                    continue;
                                }

                                decryptSuccess = true;
                                break;
                            }
                        }

                        if (!decryptSuccess)
                        {
                            Log.Info(string.Format(" Method: {0} - Msg: No GE cert is found in the card", methodName));
                            hasError = true;
                            decryptedData = new byte[0];
                        }

                        if (manualPinInput)
                        {
                            session.Logout();
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(string.Format(" Method: {0} - Error: {1}", new StackTrace().GetFrame(0).GetMethod().Name, e));
                hasError = true;
                errorMessage = e.Message;
                decryptedData = new byte[0];
            }
            return new PkiResult
            {
                HasError = hasError,
                ErrorMessage = errorMessage,
                Data = decryptedData
            };
        }

        public static PkiResult Sign(byte[] sourceData, string userPin, bool manualPinInput)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            var hasError = false;
            var errorMessage = "";
            byte[] signature;

            try
            {
                using (IPkcs11Library pkcs11Library =
                Factories.Pkcs11LibraryFactory.LoadPkcs11Library(Factories,
                    _pkcs11LibraryPath, AppType))
                {
                    // Find first slot with token present
                    ISlot slot = pkcs11Library.GetSlotList(SlotsType.WithTokenPresent)[0];

                    // Open RW session
                    using (ISession session = slot.OpenSession(SessionType.ReadWrite))
                    {
                        if (manualPinInput)
                        {
                            // Login as normal user
                            session.Login(CKU.CKU_USER, userPin);
                        }
                        else
                        {
                            var emptyBytes = new byte[] { };
                            session.Login(CKU.CKU_USER, emptyBytes);
                        }

                        // List certificates in smart card
                        List<IObjectAttribute> certificateTemplate = new List<IObjectAttribute>();
                        certificateTemplate.Add(session.Factories.ObjectAttributeFactory.Create(CKA.CKA_CLASS, CKO.CKO_CERTIFICATE));
                        List<IObjectHandle> foundCertificatesResult = session.FindAllObjects(certificateTemplate);

                        // Attribute template of certificate
                        List<CKA> attributeTemplate = new List<CKA>();
                        attributeTemplate.Add(CKA.CKA_VALUE);

                        // Find the certificate to use (GE or NR)
                        int certIndex = -1; // Index of certificate to use

                        for (int i = 0; i < foundCertificatesResult.Count; i++)
                        {
                            try
                            {
                                // Get key usage of certificate
                                List<IObjectAttribute> certAttributes = session.GetAttributeValue(foundCertificatesResult[i], attributeTemplate);
                                X509Certificate2 x509Cert2 = new X509Certificate2(certAttributes[0].GetValueAsByteArray());

                                foreach (X509Extension x509Ext in x509Cert2.Extensions)
                                {
                                    if (x509Ext.Oid.FriendlyName == "Key Usage")
                                    {
                                        X509KeyUsageExtension usageExt = (X509KeyUsageExtension)x509Ext;
                                        if (usageExt.KeyUsages == (NrCert) && certIndex == -1)
                                        {
                                            // Update index
                                            certIndex = i;
                                        }
                                    }
                                }
                            }
                            catch (Exception e)
                            {
                                Log.Error(string.Format(" Method: {0} - Error: {1}", methodName, e));
                            }
                        }

                        // Check if a cert was found
                        if (-1 != certIndex)
                        {
                            List<ObjectHandle> foundCerts = foundCertificatesResult.ConvertAll(x => (ObjectHandle)x);
                            ObjectHandle geCert = foundCerts[certIndex];

                            //Get CKA_ID
                            List<CKA> idTemplate = new List<CKA>();
                            idTemplate.Add(CKA.CKA_ID);
                            List<IObjectAttribute> idAttributes = session.GetAttributeValue(geCert, idTemplate);
                            var ckaId = idAttributes[0].GetValueAsByteArray();

                            // Prepare attribute template that defines search criteria for private key
                            List<IObjectAttribute> privateKeyAttributes = new List<IObjectAttribute>();
                            privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_CLASS, CKO.CKO_PRIVATE_KEY));
                            privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_KEY_TYPE, CKK.CKK_RSA));
                            privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_ID, ckaId));

                            // Find all objects that match provided attributes
                            List<IObjectHandle> foundPrivateKeysResult = session.FindAllObjects(privateKeyAttributes);
                            if (foundPrivateKeysResult == null || foundPrivateKeysResult.Count == 0)
                            {
                                Log.Info(string.Format(" Method: {0} - Msg: Unable to find/identify private key", methodName));
                                errorMessage = "Unable to find/identify private key";
                                return new PkiResult
                                {
                                    HasError = true,
                                    ErrorMessage = errorMessage,
                                    Data = new byte[0]
                                };
                            }
                            List<ObjectHandle> foundPrivateKeys = foundPrivateKeysResult.ConvertAll(x => (ObjectHandle)x);

                            // Keep private key handle
                            ObjectHandle privateKeyHandle = foundPrivateKeys[0];

                           //check 32bit or 64bit
                            var is64Bit = Environment.Is64BitOperatingSystem;
                            if (is64Bit)
                            {
                                // 1. Multi-part SHA256 digest file content
                                IMechanism digestMechanism = session.Factories.MechanismFactory.Create(CKM.CKM_SHA256);
                                var digest = session.Digest(digestMechanism, sourceData);

                                // 2. RSA Sign digest with NR private cert (from Smart Card)
                                IMechanism signMechanism = session.Factories.MechanismFactory.Create(CKM.CKM_RSA_PKCS);
                                signature = session.Sign(signMechanism, privateKeyHandle, digest);
                            }
                            else
                            {
                                // 1. Multi-part SHA256 digest file content
                                byte[] digest;
                                using (SHA256 sha256 = SHA256.Create())
                                {
                                    digest = sha256.ComputeHash(sourceData);
                                }

                                // 2. RSA Sign digest with NR private cert (from Smart Card)
                                IMechanism signMechanism = session.Factories.MechanismFactory.Create(CKM.CKM_RSA_PKCS);
                                signature = session.Sign(signMechanism, privateKeyHandle, digest);
                            }
                        }
                        else
                        {
                            Log.Info(string.Format(" Method: {0} - Msg: No NR cert is found in the card", methodName));
                            hasError = true;
                            errorMessage = "No NR cert is found in the card";
                            signature = new byte[0];
                        }

                        if (manualPinInput)
                        {
                            session.Logout();
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(string.Format(" Method: {0} - Error: {1}", methodName, e));
                hasError = true;
                errorMessage = e.Message;
                signature = new byte[0];
            }

            return new PkiResult
            {
                HasError = hasError,
                ErrorMessage = errorMessage,
                Data = signature
            };
        }

        public static Tuple<PkiResult,PublicKey> SignStream(Stream sourceData, string userPin, bool manualPinInput)
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;

            var hasError = false;
            var errorMessage = "";
            byte[] signature;
            PublicKey publicKey = null;

            try
            {
                using (IPkcs11Library pkcs11Library =
                Factories.Pkcs11LibraryFactory.LoadPkcs11Library(Factories,
                    _pkcs11LibraryPath, AppType))
                {
                    // Find first slot with token present
                    ISlot slot = pkcs11Library.GetSlotList(SlotsType.WithTokenPresent)[0];

                    // Open RW session
                    using (ISession session = slot.OpenSession(SessionType.ReadWrite))
                    {
                        if (manualPinInput)
                        {
                            // Login as normal user
                            session.Login(CKU.CKU_USER, userPin);
                        }
                        else
                        {
                            var emptyBytes = new byte[] { };
                            session.Login(CKU.CKU_USER, emptyBytes);
                        }

                        // List certificates in smart card
                        List<IObjectAttribute> certificateTemplate = new List<IObjectAttribute>();
                        certificateTemplate.Add(session.Factories.ObjectAttributeFactory.Create(CKA.CKA_CLASS, CKO.CKO_CERTIFICATE));
                        List<IObjectHandle> foundCertificatesResult = session.FindAllObjects(certificateTemplate);

                        // Attribute template of certificate
                        List<CKA> attributeTemplate = new List<CKA>();
                        attributeTemplate.Add(CKA.CKA_VALUE);

                        // Find the certificate to use (GE or NR)
                        int certIndex = -1; // Index of certificate to use

                        for (int i = 0; i < foundCertificatesResult.Count; i++)
                        {
                            try
                            {
                                // Get key usage of certificate
                                List<IObjectAttribute> certAttributes = session.GetAttributeValue(foundCertificatesResult[i], attributeTemplate);
                                X509Certificate2 x509Cert2 = new X509Certificate2(certAttributes[0].GetValueAsByteArray());

                                foreach (X509Extension x509Ext in x509Cert2.Extensions)
                                {
                                    if (x509Ext.Oid.FriendlyName == "Key Usage")
                                    {
                                        X509KeyUsageExtension usageExt = (X509KeyUsageExtension)x509Ext;
                                        if (usageExt.KeyUsages == (NrCert) && certIndex == -1)
                                        {
                                            // Update index
                                            certIndex = i;
                                            publicKey = x509Cert2.PublicKey;
                                        }
                                    }
                                }
                            }
                            catch (Exception e)
                            {
                                Log.Error(string.Format(" Method: {0} - Error: {1}", methodName, e));
                            }
                        }

                        // Check if a cert was found
                        if (-1 != certIndex)
                        {
                            List<ObjectHandle> foundCerts = foundCertificatesResult.ConvertAll(x => (ObjectHandle)x);
                            ObjectHandle geCert = foundCerts[certIndex];

                            //Get CKA_ID
                            List<CKA> idTemplate = new List<CKA>();
                            idTemplate.Add(CKA.CKA_ID);
                            List<IObjectAttribute> idAttributes = session.GetAttributeValue(geCert, idTemplate);
                            var ckaId = idAttributes[0].GetValueAsByteArray();

                            // Prepare attribute template that defines search criteria for private key
                            List<IObjectAttribute> privateKeyAttributes = new List<IObjectAttribute>();
                            privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_CLASS, CKO.CKO_PRIVATE_KEY));
                            privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_KEY_TYPE, CKK.CKK_RSA));
                            privateKeyAttributes.Add(new ObjectAttribute(CKA.CKA_ID, ckaId));

                            // Find all objects that match provided attributes
                            List<IObjectHandle> foundPrivateKeysResult = session.FindAllObjects(privateKeyAttributes);
                            if (foundPrivateKeysResult == null || foundPrivateKeysResult.Count == 0)
                            {
                                Log.Info(string.Format(" Method: {0} - Msg: Unable to find/identify private key", methodName));
                                errorMessage = "Unable to find/identify private key";
                                return new Tuple<PkiResult, PublicKey>
                                    (new PkiResult
                                        {
                                            HasError = true,
                                            ErrorMessage = errorMessage,
                                            Data = new byte[0]
                                        }, publicKey);

                            }
                            List<ObjectHandle> foundPrivateKeys = foundPrivateKeysResult.ConvertAll(x => (ObjectHandle)x);

                            // Keep private key handle
                            ObjectHandle privateKeyHandle = foundPrivateKeys[0];

                            //check 32bit or 64bit
                            var is64Bit = Environment.Is64BitOperatingSystem;
                            if (is64Bit)
                            {
                                byte[] digest = null;
                                IMechanism digestMechanism = session.Factories.MechanismFactory.Create(CKM.CKM_SHA256);
                                // 1. Multi-part SHA256 digest file content
                                sourceData.Seek(0, SeekOrigin.Begin);
                                digest = CryptoHelper.GetHash(sourceData);

                                // 2. RSA Sign digest with NR private cert (from Smart Card)
                                IMechanism signMechanism = session.Factories.MechanismFactory.Create(CKM.CKM_RSA_PKCS);
                                signature = session.Sign(signMechanism, privateKeyHandle, digest);
                            }
                            else
                            {
                                // 1. Multi-part SHA256 digest file content
                                byte[] digest;
                                using (SHA256 sha256 = SHA256.Create())
                                {
                                    digest = sha256.ComputeHash(sourceData);
                                }

                                // 2. RSA Sign digest with NR private cert (from Smart Card)
                                IMechanism signMechanism = session.Factories.MechanismFactory.Create(CKM.CKM_RSA_PKCS);
                                signature = session.Sign(signMechanism, privateKeyHandle, digest);
                            }
                        }
                        else
                        {
                            Log.Info(string.Format(" Method: {0} - Msg: No NR cert is found in the card", methodName));
                            hasError = true;
                            errorMessage = "No NR cert is found in the card";
                            signature = new byte[0];
                        }

                        if (manualPinInput)
                        {
                            session.Logout();
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(string.Format(" Method: {0} - Error: {1}", methodName, e));
                hasError = true;
                errorMessage = e.Message;
                signature = new byte[0];
            }

            return new Tuple<PkiResult, PublicKey>
                (new PkiResult
                {
                    HasError = hasError,
                    ErrorMessage = errorMessage,
                    Data = signature
                }, publicKey);
        }

        public static Tuple<bool, string> DetectSmartCard()
        {
            var methodName = new StackTrace().GetFrame(0).GetMethod().Name;
            var success = false;
            var errorMsg = "";
            try
            {
                using (IPkcs11Library pkcs11Library =
                    Factories.Pkcs11LibraryFactory.LoadPkcs11Library(Factories,
                        _pkcs11LibraryPath, AppType))
                {
                    var slotList = pkcs11Library.GetSlotList(SlotsType.WithTokenPresent);
                    if (slotList.Count > 1)
                    {
                        return new Tuple<bool, string>(false, "More than one smart card detected. Please insert only one smart card.");
                    }

                    if (slotList.Count == 0)
                    {
                        return new Tuple<bool, string>(false, "Error detecting smart card. Please ensure your smart card is firmly inserted.");
                    }

                    var slot = slotList[0];
                    using (ISession session = slot.OpenSession(SessionType.ReadOnly))
                    {
                        ISlotInfo slotInfo = slot.GetSlotInfo();
                        if (slotInfo.SlotFlags.TokenPresent)
                        {
                            ITokenInfo tokenInfo = slot.GetTokenInfo();
                            var tokenSerialNumber = tokenInfo.SerialNumber;
                            if (!string.IsNullOrEmpty(tokenSerialNumber))
                            {
                                success = true;
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Error(string.Format(" Method: {0} - Error: {1}", methodName, e));
                success = false;
                errorMsg = e.Message;
            }

            return new Tuple<bool, string>(success, errorMsg);
        }

        public static string GetToken()
        {
            string tokenSerialNumber = "";

            using (IPkcs11Library pkcs11Library =
                Factories.Pkcs11LibraryFactory.LoadPkcs11Library(Factories,
                    _pkcs11LibraryPath, AppType))
            {
                ISlot slot = pkcs11Library.GetSlotList(SlotsType.WithTokenPresent)[0];
                ISlotInfo slotInfo = slot.GetSlotInfo();
                if (slotInfo.SlotFlags.TokenPresent)
                {
                    ITokenInfo tokenInfo = slot.GetTokenInfo();
                    tokenSerialNumber = tokenInfo.SerialNumber;
                }
            }

            return tokenSerialNumber;
        }

        public static byte[] EncryptRsa(byte[] sourceData, string userPin)
        {
            byte[] encryptedData;

            using (IPkcs11Library pkcs11Library =
                Factories.Pkcs11LibraryFactory.LoadPkcs11Library(Factories,
                    _pkcs11LibraryPath, AppType))
            {
                // Find first slot with token present
                ISlot slot = pkcs11Library.GetSlotList(SlotsType.WithTokenPresent)[0];

                // Open RW session
                using (ISession session = slot.OpenSession(SessionType.ReadWrite))
                {
                    // Login as normal user
                    session.Login(CKU.CKU_USER, userPin);

                    // List certificates in smart card
                    List<IObjectAttribute> certificateTemplate = new List<IObjectAttribute>();
                    certificateTemplate.Add(session.Factories.ObjectAttributeFactory.Create(CKA.CKA_CLASS, CKO.CKO_CERTIFICATE));
                    certificateTemplate.Add(session.Factories.ObjectAttributeFactory.Create(CKA.CKA_TOKEN, true));
                    certificateTemplate.Add(session.Factories.ObjectAttributeFactory.Create(CKA.CKA_CERTIFICATE_CATEGORY, CKO.CKO_CERTIFICATE));
                    List<IObjectHandle> foundCertificatesResult = session.FindAllObjects(certificateTemplate);

                    // Attribute template of certificate
                    List<CKA> attributeTemplate = new List<CKA>();
                    attributeTemplate.Add(CKA.CKA_VALUE);

                    // Find the certificate to use (GE or NR)
                    int certIndex = -1; // Index of certificate to use

                    for (int i = 0; i < foundCertificatesResult.Count; i++)
                    {
                        // Get key usage of certificate
                        List<IObjectAttribute> certAttributes = session.GetAttributeValue(foundCertificatesResult[i], attributeTemplate);
                        X509Certificate2 x509Cert2 = new X509Certificate2(certAttributes[0].GetValueAsByteArray());

                        foreach (X509Extension x509Ext in x509Cert2.Extensions)
                        {
                            if (x509Ext.Oid.FriendlyName == "Key Usage")
                            {
                                X509KeyUsageExtension usageExt = (X509KeyUsageExtension)x509Ext;

                                if (usageExt.KeyUsages == (GeCert) && certIndex == -1)
                                {
                                    // Update index
                                    certIndex = i;
                                }
                            }
                        }
                    }

                    // Check if a cert was found
                    if (-1 != certIndex)
                    {
                        List<ObjectHandle> foundCerts = foundCertificatesResult.ConvertAll(x => (ObjectHandle)x);
                        ObjectHandle geCert = foundCerts[certIndex];

                        //Get CKA_ID
                        List<CKA> idTemplate = new List<CKA>();
                        idTemplate.Add(CKA.CKA_ID);
                        List<IObjectAttribute> idAttributes = session.GetAttributeValue(geCert, idTemplate);
                        var ckaId = idAttributes[0].GetValueAsByteArray();

                        // Prepare attribute template that defines search criteria for public key
                        List<IObjectAttribute> publicKeyAttributes = new List<IObjectAttribute>();
                        publicKeyAttributes.Add(new ObjectAttribute(CKA.CKA_CLASS, CKO.CKO_PUBLIC_KEY));
                        publicKeyAttributes.Add(new ObjectAttribute(CKA.CKA_KEY_TYPE, CKK.CKK_RSA));
                        publicKeyAttributes.Add(new ObjectAttribute(CKA.CKA_ID, ckaId));

                        // Find all objects that match provided attributes
                        List<IObjectHandle> foundPublicKeysResult = session.FindAllObjects(publicKeyAttributes);
                        if (foundPublicKeysResult == null || foundPublicKeysResult.Count == 0)
                        {
                            return new byte[0];
                        }
                        List<ObjectHandle> foundPublicKeys = foundPublicKeysResult.ConvertAll(x => (ObjectHandle)x);

                        // Keep public key handle
                        ObjectHandle publicKeyHandle = foundPublicKeys[0];

                        // Specify encryption mechanism
                        IMechanism mechanism = session.Factories.MechanismFactory.Create(CKM.CKM_RSA_PKCS);

                        // Decrypt data
                        encryptedData = session.Encrypt(mechanism, publicKeyHandle, sourceData);
                    }
                    else
                    {
                        encryptedData = new byte[0];
                    }

                    session.Logout();
                }
            }

            return encryptedData;
        }
    }
}