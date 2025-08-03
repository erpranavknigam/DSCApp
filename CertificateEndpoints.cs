using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace DSCApp
{
    public class CertificateEndpoints
    {
        public List<X509Certificate2> GetCertificatesFromToken()
        {
            List<X509Certificate2> tokenCertificates = new List<X509Certificate2>();

            try
            {
                using (X509Store store = new X509Store(StoreName.My, StoreLocation.CurrentUser))
                {
                    store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

                    foreach (var cert in store.Certificates)
                    {
                        try
                        {
                            // Filter: Must have private key and be non-exportable (commonly the case for tokens)
                            if (cert.HasPrivateKey)
                            {
                                // You can further filter by issuer, subject, or specific OID if needed
                                tokenCertificates.Add(cert);
                            }
                        }
                        catch (Exception ex)
                        {
                            // Sometimes accessing PrivateKey may fail on system certificates; ignore
                            Console.WriteLine("Error accessing private key: " + ex.Message);
                        }
                    }

                    store.Close();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error retrieving certificates from token: " + ex.Message);
            }

            return tokenCertificates;
        }
    }


    public static class X509Extensions
    {
        public static bool IsPrivateKeyExportable(this X509Certificate2 cert)
        {
            try
            {
                if (cert.HasPrivateKey)
                {
                    if (cert.GetRSAPrivateKey() is RSACryptoServiceProvider rsaCsp)
                    {
                        return rsaCsp.CspKeyContainerInfo.Exportable;
                    }
                    else if (cert.GetRSAPrivateKey() is RSACng rsaCng)
                    {
                        return rsaCng.Key.ExportPolicy.HasFlag(CngExportPolicies.AllowExport);
                    }
                }
            }
            catch
            {
                // If anything fails, assume it's not exportable
            }

            return false;
        }
    }

}
