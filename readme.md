# DSCApp

A .NET 7 application for running a local HTTP server to digitally sign PDF files using X.509 certificates from a token (smart card/USB). The server exposes endpoints for listing available certificates and signing PDFs.

---

## Table of Contents

- [Project Files and Usage](#project-files-and-usage)
- [Endpoints](#endpoints)
- [Building the Project](#building-the-project)
- [Creating an Executable (.exe)](#creating-an-executable-exe)
- [Dependencies](#dependencies)
- [Usage](#usage)
- [Notes](#notes)

---

## Project Files and Usage

| File                      | Purpose / Usage                                                                                  |
|---------------------------|--------------------------------------------------------------------------------------------------|
| `Program.cs`              | Entry point. Starts the HTTP server on `http://127.0.0.1:5555`.                                 |
| `ServerListener.cs`       | Implements the HTTP server, handles requests, CORS, and routes to endpoints.                     |
| `PdfSignerHelper.cs`      | Contains logic for digitally signing PDFs and sanitizing PDF files.                              |
| `X509Certificate2Signature.cs` | Implements the iText `IExternalSignature` interface for signing with .NET X509Certificate2.   |
| `CertificateEndpoints.cs` | (Not shown) Should provide `GetCertificatesFromToken()` to enumerate certificates from the token. |

---

## Endpoints

- `GET /get-certificates`  
  Returns a list of available certificates (non-exportable private keys) from the token.

- `POST /sign-pdf`  
  Accepts JSON with `thumbprint` and `fileBase64` (PDF as base64). Returns the signed PDF.

---

## Building the Project

1. **Requirements:**
   - [.NET 7 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/7.0)
   - Visual Studio 2022 or later

2. **Restore dependencies:**
   - Open the solution in Visual Studio.
   - Dependencies (NuGet):  
     - `iText7` (and related iText signing packages)
     - `BouncyCastle` (for certificate handling)

3. **Build:**
   - Use __Build Solution__ (`Ctrl+Shift+B`) in Visual Studio.
   - Or, from command line:
     ```
     dotnet build
     ```

---

## Creating an Executable (.exe)

- When you build the project in **Release** mode, .NET will generate an `.exe` in the `bin\Release\net7.0\` directory.
- To publish a self-contained executable (no .NET runtime required on target machine):
   ```sh
   dotnet publish -c Release -r win-x64 --self-contained
   ```
  - Find the `.exe` in the `bin\Release\net7.0\win-x64\publish\` folder.

---

## Dependencies

- [.NET 7](https://dotnet.microsoft.com/)
- [iText 7](https://itextpdf.com/) (for PDF signing)
- Windows OS (uses Windows certificate store)

---

## Usage

1. **Run the server:**
 - Double-click the `.exe` or run from command line:
   ```
   DSCApp.exe
   ```
 - The server listens on `http://127.0.0.1:5555`.

2. **API Usage:**
 - Use tools like Postman or curl to interact with the endpoints.
 - Example: Get certificates
   ```
   curl http://127.0.0.1:5555/get-certificates
   ```
 - Example: Sign PDF (POST JSON with `thumbprint` and `fileBase64`).

---

## Notes

- The `CertificateEndpoints.cs` file must implement `GetCertificatesFromToken()` to enumerate certificates from the user's token.
- The application only lists certificates whose private keys are **not exportable**.
- Signing uses SHA-256 and appends a visible signature annotation to each page.
- CORS is enabled for all origins (as sent in the request).

---

## Troubleshooting

- Ensure your token drivers are installed and accessible to .NET.
- If you encounter port conflicts, change the port in `ServerListener.cs`.
- For certificate/token issues, check the implementation of `CertificateEndpoints`.

---
