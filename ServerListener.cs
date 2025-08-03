using System;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;
using iText.Kernel.Pdf;

namespace DSCApp
{
    public class ServerListener
    {
        private readonly HttpListener listener;

        public ServerListener(HttpListener listener)
        {
            this.listener = listener;
        }

        public void StartServer()
        {
            try
            {
                if (listener != null)
                {
                    listener.Prefixes.Add("http://127.0.0.1:5555/");
                    listener.Start();

                    if (listener.IsListening)
                    {
                        Console.WriteLine("Listening to the server: http://127.0.0.1:5555");

                        while (true)
                        {
                            var context = listener.GetContext();
                            var request = context.Request;
                            var response = context.Response;

                            // Handle CORS preflight

                            string origin = request.Headers["Origin"];
                            // Handle CORS preflight
                            if (request.HttpMethod == "OPTIONS")
                            {
                                response.AddHeader("Access-Control-Allow-Origin", origin);
                                response.AddHeader("Access-Control-Allow-Headers", "Content-Type");
                                response.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
                                response.StatusCode = 200;
                                response.Close();
                                continue;
                            }

                            // Apply CORS to all other requests
                            response.AddHeader("Access-Control-Allow-Origin", origin);
                            response.KeepAlive = false;
                            response.ContentType = "application/json";

                            if (request.HttpMethod == "GET" && request.RawUrl == "/get-certificates")
                            {
                                HandleGetCertificates(response);
                            }
                            else if (request.HttpMethod == "POST" && request.RawUrl == "/sign-pdf")
                            {
                                HandleSignPdf(request, response);
                            }
                            else
                            {
                                string html = "<html><body><h1>DSC Server is running</h1></body></html>";
                                byte[] buffer = Encoding.UTF8.GetBytes(html);
                                response.ContentLength64 = buffer.Length;
                                response.OutputStream.Write(buffer, 0, buffer.Length);
                                response.OutputStream.Close();
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine("Listener is not running.");
                    }
                }
                else
                {
                    Console.WriteLine("Listener object is null.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred during listening: " + ex.Message);
            }
        }

        private void HandleGetCertificates(HttpListenerResponse response)
        {
            try
            {
                var certHelper = new CertificateEndpoints();
                var certs = certHelper.GetCertificatesFromToken();

                // Serialize basic info to JSON
                var certSummaries = new List<object>();
                foreach (var cert in certs)
                {
                    if(cert.IsPrivateKeyExportable() == false)
                    {
                        certSummaries.Add(new
                        {
                            Subject = cert.Subject,
                            Issuer = cert.Issuer,
                            Thumbprint = cert.Thumbprint,
                            ValidFrom = cert.NotBefore,
                            ValidTo = cert.NotAfter,
                            IsExportable = cert.IsPrivateKeyExportable()
                        });
                    }
                }
                
                string json = JsonSerializer.Serialize(certSummaries, new JsonSerializerOptions
                {
                    WriteIndented = true
                });

                byte[] buffer = Encoding.UTF8.GetBytes(json);
                response.ContentType = "application/json";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.OutputStream.Close();
            }
            catch (Exception ex)
            {
                byte[] buffer = Encoding.UTF8.GetBytes("{\"error\":\"" + ex.Message + "\"}");
                response.StatusCode = 500;
                response.ContentType = "application/json";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.OutputStream.Close();
            }
        }

        
        private void HandleSignPdf(HttpListenerRequest request, HttpListenerResponse response)
        {
            try
            {
                using var reader = new StreamReader(request.InputStream);
                var body = reader.ReadToEnd();

                var model = JsonSerializer.Deserialize<SignPdfModel>(body);

                if (string.IsNullOrEmpty(model.Thumbprint) || string.IsNullOrEmpty(model.FileBase64))
                {
                    response.StatusCode = 400;
                    WriteResponse(response, "Missing thumbprint or file.");
                    return;
                }

                byte[] pdfBytes = Convert.FromBase64String(model.FileBase64);

                // Load cert and sign
                var certHelper = new CertificateEndpoints();
                var cert = certHelper.GetCertificatesFromToken()
                                     .FirstOrDefault(c => c.Thumbprint.Equals(model.Thumbprint, StringComparison.OrdinalIgnoreCase));

                if (cert == null)
                {
                    response.StatusCode = 404;
                    WriteResponse(response, "Certificate not found.");
                    return;
                }

                byte[] signedPdf = PdfSignerHelper.SignPdf(pdfBytes, cert);

                response.ContentType = "application/pdf";
                response.ContentLength64 = signedPdf.Length;
                response.OutputStream.Write(signedPdf, 0, signedPdf.Length);
                response.OutputStream.Close();
            }
            catch (Exception ex)
            {
                response.StatusCode = 500;
                WriteResponse(response, "Error: " + ex.Message);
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

        private string GetBoundary(string contentType)
        {
            string boundary = contentType.Split(';')
                .FirstOrDefault(part => part.Trim().StartsWith("boundary=", StringComparison.OrdinalIgnoreCase))?
                .Split('=')[1].Trim('"');
            return boundary;
        }

        private void WriteResponse(HttpListenerResponse response, string message)
        {
            byte[] buffer = Encoding.UTF8.GetBytes(message);
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.OutputStream.Close();
        }

    }

    public class SignPdfModel
    {
        public string Thumbprint { get; set; }
        public string FileBase64 { get; set; }
    }
}
