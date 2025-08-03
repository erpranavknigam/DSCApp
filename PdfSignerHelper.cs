using iText.IO.Font.Constants;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Signatures;
using iText.Commons.Bouncycastle.Cert;
using iText.Commons.Bouncycastle.Crypto;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using iText.Bouncycastle.Crypto;
using iText.Bouncycastle.X509;
using X509Certificate = Org.BouncyCastle.X509.X509Certificate;

namespace DSCApp
{
    public static class PdfSignerHelper
    {
        public static byte[] SignPdf(byte[] inputPdf, X509Certificate2 cert)
        {
            try
            {
                var bcCert = Org.BouncyCastle.Security.DotNetUtilities.FromX509Certificate(cert);
                var signature = new X509Certificate2Signature(cert, "SHA-256");
                var iTextCertChain = new IX509Certificate[] { new X509CertificateBC(bcCert) };

                var cleanedPdf = SanitizePdf(inputPdf);
                using var signedOutput = new MemoryStream();
                var reader = new PdfReader(new MemoryStream(cleanedPdf));
                var signer = new PdfSigner(reader, signedOutput, new StampingProperties().UseAppendMode());

                
                var pdfDoc = signer.GetDocument();
                var font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
                int totalPages = pdfDoc.GetNumberOfPages();

                for (int i = 1; i <= totalPages; i++)
                {
                    var page = pdfDoc.GetPage(i);
                    var canvas = new PdfCanvas(page.NewContentStreamAfter(), page.GetResources(), pdfDoc);

                    canvas.BeginText()
                          .SetFontAndSize(font, 8)
                          .MoveText(400, 20)
                          .SetColor(ColorConstants.BLACK, true)
                          .ShowText($"Digitally signed by {(string.IsNullOrEmpty(cert.FriendlyName) ? cert.GetNameInfo(X509NameType.SimpleName, false) : cert.FriendlyName)}")
                          .MoveText(0, -10)
                          .ShowText($"Date: {DateTime.Now:dd-MM-yyyy HH:mm:ss}")
                          .EndText();
                }

                // You can optionally set field name if the PDF has a predefined signature field
                // signer.SetFieldName("Signature1");
                signer.SignDetached(signature, iTextCertChain, null, null, null, 0, PdfSigner.CryptoStandard.CADES);

                return signedOutput.ToArray();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error during signing: " + ex.Message);
                return null;
            }
        }

        public static byte[] SanitizePdf(byte[] inputPdf)
        {
            using var input = new MemoryStream(inputPdf);
            using var output = new MemoryStream();

            var reader = new PdfReader(input);
            var writer = new PdfWriter(output);

            using (var pdfDoc = new PdfDocument(reader, writer))
            {
                pdfDoc.Close(); // Forces clean re-save
            }

            return output.ToArray();
        }


    }
}