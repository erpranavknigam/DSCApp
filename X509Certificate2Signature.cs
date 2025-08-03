using iText.Kernel.Crypto;
using iText.Signatures;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

public class X509Certificate2Signature : IExternalSignature
{
    private readonly X509Certificate2 cert;
    private readonly string hashAlgorithm;

    public X509Certificate2Signature(X509Certificate2 cert, string hashAlgorithm)
    {
        this.cert = cert;
        this.hashAlgorithm = DigestAlgorithms.GetDigest(DigestAlgorithms.GetAllowedDigest(hashAlgorithm));
    }

    public string GetHashAlgorithm() => hashAlgorithm;

    public string GetEncryptionAlgorithm() => "RSA";

    public byte[] Sign(byte[] message)
    {
        using var rsa = cert.GetRSAPrivateKey();
        return rsa.SignData(message, new HashAlgorithmName(hashAlgorithm), RSASignaturePadding.Pkcs1);
    }

    // Optional but required by PdfSigner.SignDetached (internally called)
    public string GetDigestAlgorithmName()
    {
        return hashAlgorithm;
    }

    public string GetSignatureAlgorithmName()
    {
        return $"{hashAlgorithm.ToUpper()}withRSA";
    }

    public ISignatureMechanismParams GetSignatureMechanismParameters()
    {
        return null;
    }
}
