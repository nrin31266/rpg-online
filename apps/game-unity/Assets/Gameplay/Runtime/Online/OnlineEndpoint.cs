using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using UnityEngine;
using UnityEngine.Networking;

namespace HuyenLo.Probes.Online
{
    // Installed beside the player by the operator. No account, credentials or
    // settings from a previously contacted server are used to select a realm.
    [Serializable]
    public sealed class OnlineEndpoint
    {
        public string apiUrl;
        public string world;
        public int gamePort;
        public bool Accepts(string host, int port) => Valid && port == gamePort &&
            string.Equals(new Uri(apiUrl).Host, host, StringComparison.OrdinalIgnoreCase);

        public string certificateSha256;

        public bool Valid =>
            OnlineConfig.IsValidApiUrl(apiUrl) && new Uri(apiUrl).Scheme == Uri.UriSchemeHttps &&
            gamePort is > 0 and <= 65535 && !string.IsNullOrWhiteSpace(world) && world.Length <= 40 &&
            !Array.Exists(world.ToCharArray(), char.IsControl) &&
            (string.IsNullOrEmpty(certificateSha256) ||
                certificateSha256.Length == 64 && Array.TrueForAll(certificateSha256.ToCharArray(), Uri.IsHexDigit));

        internal static OnlineEndpoint Read(string file)
        {
            if (!File.Exists(file)) return null;
            try
            {
                if (new FileInfo(file).Length <= 4096)
                {
                    var entry = JsonUtility.FromJson<OnlineEndpoint>(File.ReadAllText(file));
                    if (entry != null && entry.Valid)
                    {
                        entry.apiUrl = entry.apiUrl.TrimEnd('/');
                        return entry;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { }
            // An invalid deployment must not silently log the user into localhost.
            return new OnlineEndpoint { apiUrl = "", world = "Cấu hình máy chủ không hợp lệ" };
        }

        internal void Configure(UnityWebRequest request)
        {
            if (string.IsNullOrEmpty(certificateSha256)) return; // Standard OS trust for cloud TLS.
            request.certificateHandler = new PinnedLeaf(certificateSha256);
            request.disposeCertificateHandlerOnDispose = true;
        }

        // A self-signed LAN leaf is trusted only by this configured endpoint.
        // Redirects are disabled. Never change TLS validation globally.
        sealed class PinnedLeaf : CertificateHandler
        {
            readonly string pin;
            internal PinnedLeaf(string pin) => this.pin = pin;

            protected override bool ValidateCertificate(byte[] certificateData)
            {
                if (certificateData == null || certificateData.Length == 0) return false;
                try
                {
                    using var hash = SHA256.Create();
                    string actual = BitConverter.ToString(hash.ComputeHash(certificateData)).Replace("-", "");
                    if (!string.Equals(actual, pin, StringComparison.OrdinalIgnoreCase)) return false;
                    using var leaf = new X509Certificate2(certificateData);
                    DateTime now = DateTime.UtcNow;
                    return leaf.NotBefore.ToUniversalTime() <= now && now <= leaf.NotAfter.ToUniversalTime();
                }
                catch (CryptographicException) { return false; }
            }
        }
    }
}
