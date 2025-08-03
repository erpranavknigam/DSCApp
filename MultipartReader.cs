using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace DSCApp
{
    public class MultipartFormData
    {
        private readonly Dictionary<string, string> fields = new();
        private readonly Dictionary<string, byte[]> files = new();

        public string this[string key] => fields.ContainsKey(key) ? fields[key] : null;

        public void AddField(string name, string value) => fields[name] = value;
        public void AddFile(string name, byte[] data) => files[name] = data;
        public byte[] GetFile(string name) => files.ContainsKey(name) ? files[name] : null;
    }

    public class MultipartReader
    {
        private readonly string boundary;
        private readonly Stream stream;

        public MultipartReader(string boundary, Stream stream)
        {
            this.boundary = "--" + boundary;
            this.stream = stream;
        }

        public MultipartFormData Parse()
        {
            MultipartFormData formData = new MultipartFormData();
            StreamReader reader = new StreamReader(stream);
            string line;
            string currentFieldName = null;
            MemoryStream fileBuffer = null;
            bool isFile = false;

            while ((line = reader.ReadLine()) != null)
            {
                if (line.StartsWith(boundary))
                {
                    if (fileBuffer != null && currentFieldName != null && isFile)
                    {
                        formData.AddFile(currentFieldName, fileBuffer.ToArray());
                        fileBuffer = null;
                        isFile = false;
                    }
                    currentFieldName = null;
                }
                else if (line.StartsWith("Content-Disposition"))
                {
                    Match match = Regex.Match(line, @"name=""([^\""]+)""(?:; filename=""([^\""]+)"")?");
                    if (match.Success)
                    {
                        currentFieldName = match.Groups[1].Value;
                        isFile = !string.IsNullOrEmpty(match.Groups[2].Value);
                    }
                }
                else if (line.StartsWith("Content-Type"))
                {
                    // Skip Content-Type
                    reader.ReadLine(); // Skip blank line
                    fileBuffer = new MemoryStream();
                    while ((line = reader.ReadLine()) != null && !line.StartsWith(boundary))
                    {
                        byte[] bytes = Encoding.UTF8.GetBytes(line + "\r\n");
                        fileBuffer.Write(bytes, 0, bytes.Length);
                    }

                    if (currentFieldName != null && fileBuffer != null)
                    {
                        formData.AddFile(currentFieldName, fileBuffer.ToArray());
                    }

                    if (line != null && line.StartsWith(boundary))
                    {
                        continue;
                    }
                }
                else if (!string.IsNullOrEmpty(currentFieldName))
                {
                    string value = line;
                    formData.AddField(currentFieldName, value);
                    currentFieldName = null;
                }
            }

            return formData;
        }
    }
}
