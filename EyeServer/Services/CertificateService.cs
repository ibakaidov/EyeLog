using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace EyeServer.Services
{
    public sealed class CertificateService
    {
        private const string SubjectName = "CN=EyeServer Local";
        private const string FriendlyName = "EyeServer Local Development";
        private static readonly string CertPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "EyeServer", "https", "EyeServer.pfx");

        public X509Certificate2 GetOrCreateCertificate()
        {
            var existing = LoadFromFile();
            if (existing != null)
            {
                EnsureTrusted(existing);
                return existing;
            }

            existing = FindInStore(StoreName.My, StoreLocation.CurrentUser);
            if (existing != null)
            {
                EnsureTrusted(existing);
                SaveToFile(existing);
                return existing;
            }

            var created = CreateSelfSigned();
            EnsureTrusted(created);
            SaveToFile(created);
            return created;
        }

        private static X509Certificate2 LoadFromFile()
        {
            if (!File.Exists(CertPath))
            {
                return null;
            }

            try
            {
                var cert = new X509Certificate2(
                    CertPath,
                    string.Empty,
                    X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet);

                return IsValid(cert) ? cert : null;
            }
            catch
            {
                return null;
            }
        }

        private static void SaveToFile(X509Certificate2 certificate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CertPath));
            var bytes = certificate.Export(X509ContentType.Pfx, string.Empty);
            File.WriteAllBytes(CertPath, bytes);
        }

        private static X509Certificate2 FindInStore(StoreName storeName, StoreLocation storeLocation)
        {
            using (var store = new X509Store(storeName, storeLocation))
            {
                store.Open(OpenFlags.ReadOnly);
                var match = store.Certificates
                    .Find(X509FindType.FindBySubjectDistinguishedName, SubjectName, validOnly: false)
                    .OfType<X509Certificate2>()
                    .FirstOrDefault(IsValid);

                return match;
            }
        }

        private static X509Certificate2 CreateSelfSigned()
        {
            using (var rsa = RSA.Create(2048))
            {
                var request = new CertificateRequest(
                    new X500DistinguishedName(SubjectName),
                    rsa,
                    HashAlgorithmName.SHA256,
                    RSASignaturePadding.Pkcs1);

                request.CertificateExtensions.Add(
                    new X509BasicConstraintsExtension(false, false, 0, false));

                request.CertificateExtensions.Add(
                    new X509KeyUsageExtension(
                        X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment,
                        false));

                var eku = new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") };
                request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(eku, false));

                var sanBuilder = new SubjectAlternativeNameBuilder();
                sanBuilder.AddDnsName("localhost");
                sanBuilder.AddIpAddress(IPAddress.Loopback);
                sanBuilder.AddIpAddress(IPAddress.IPv6Loopback);
                request.CertificateExtensions.Add(sanBuilder.Build());

                var cert = request.CreateSelfSigned(
                    DateTimeOffset.Now.AddDays(-1),
                    DateTimeOffset.Now.AddYears(5));

                cert.FriendlyName = FriendlyName;

                return new X509Certificate2(
                    cert.Export(X509ContentType.Pfx, string.Empty),
                    string.Empty,
                    X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet);
            }
        }

        private static bool IsValid(X509Certificate2 certificate)
        {
            if (certificate == null || !certificate.HasPrivateKey)
            {
                return false;
            }

            var now = DateTimeOffset.Now;
            return certificate.NotBefore <= now && certificate.NotAfter >= now;
        }

        private static void EnsureTrusted(X509Certificate2 certificate)
        {
            InstallIfMissing(StoreName.My, StoreLocation.CurrentUser, certificate);
            InstallIfMissing(StoreName.Root, StoreLocation.CurrentUser, certificate);
        }

        private static void InstallIfMissing(StoreName storeName, StoreLocation storeLocation, X509Certificate2 certificate)
        {
            using (var store = new X509Store(storeName, storeLocation))
            {
                store.Open(OpenFlags.ReadWrite);
                var exists = store.Certificates
                    .OfType<X509Certificate2>()
                    .Any(c => string.Equals(c.Thumbprint, certificate.Thumbprint, StringComparison.OrdinalIgnoreCase));

                if (!exists)
                {
                    store.Add(certificate);
                }
            }
        }
    }
}
