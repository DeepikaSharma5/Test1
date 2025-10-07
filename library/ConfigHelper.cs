using System;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace Library
{
    public static class ConfigHelper
    {
        private static readonly string _privateKey =
            "<RSAKeyValue><Modulus>uKYIEN2fu3/h/fCbbIEmDBauyavDkV4HCc1zuIUlQnjuNFsoAnRavPcKSW657EfvB4cuNwAIB5bUQVHWV6QqLpGp8XYQF5DrsB/0sgFaTbKF4mQuTuRZqYJG89EqD98MpPWnem4dn/6x4yZBBb9uMjXUoNlLt9Iy1Ku9aOCTKkU=</Modulus><Exponent>AQAB</Exponent><P>4Cg58Dhxdypjy86+FbbkE9mzcloVfq4EB+rlufpwd8SYMizm6U8DqetRIuhO8YwAZlejEhbgqLEoc0852lkhJw==</P><Q>0uEF62E6KX+hatDVzvAw2rdPvZ9U9ShcQNclhKWzQA5JvqMh/OeHQWovU96VjxI2QdIRs0X7j5uDL7UO51yksw==</Q><DP>nAAi4mXFwbNEpNCLRb102cPGuSysjO86avA1VMtQfmnZqgHJ6lFNMXJNk0etuTlABfmzyaEWVRCGIEng727cPQ==</DP><DQ>nVlkdlas9GwUgMRk1S1p9rkTWfU6ildcRtGCYDDXyHMg2YuV/8SuqsPVnqoWRJQdQg3CQVd1tpkeUQmznjUFew==</DQ><InverseQ>hKs88v5BjprmXzN2uUaNMkkPWYIHyMG6mPu3NgCb9tUV4S6mRAY+SBZ7oVAsImbS7Ulp8hgo50ttC7xU+NGEsw==</InverseQ><D>geqX3D4C6Cq3ODO1N2e6/GBtRInsxPfyXcxHcnmD2Lw7ZW0JvohdW305qKcWe4+1N4e+VYZZH/XYi8jn1aw03HMbfzqdvZ5Cpd0cPV6WHweI4A7cdCpRxRCKWhTYo+aJdpSOfVvQk/yWUP0EIiYOsgBgVVBFDA/BZ/eyQU5WGRU=</D></RSAKeyValue>";

        public static string GetString(string keyName)
        {
            var value = ConfigurationManager.AppSettings[keyName];
            var strRtn = Decrypt(value);

            return strRtn;
        }

        public static bool GetBool(string keyName)
        {
            var value = ConfigurationManager.AppSettings[keyName];
            var strRtn = Decrypt(value);
            var boolRtn = Convert.ToBoolean(strRtn);

            return boolRtn;
        }

        private static string Decrypt(string value)
        {
            RSACryptoServiceProvider rsa = new RSACryptoServiceProvider();
            rsa.FromXmlString(_privateKey);
            var encryptedBytes = Convert.FromBase64String(value);
            byte[] decryptedBytes;

            string OAEPEnabled = ConfigurationManager.AppSettings["OAEPEnabled"];
            if (OAEPEnabled == "true")
            {
                decryptedBytes = rsa.Decrypt(encryptedBytes, RSAEncryptionPadding.OaepSHA1);
            }
            else
            {
                decryptedBytes = rsa.Decrypt(encryptedBytes, RSAEncryptionPadding.Pkcs1);
            }
            var decryptedString = Encoding.UTF8.GetString(decryptedBytes);

            return decryptedString;
        }
    }
}