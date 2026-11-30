using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;
using SkiaSharp;

namespace PlatformJobsApi.Services.Files;

public static class FileContentValidator
{
    public const int ImageLimit = 10 * 1024 * 1024;
    public const int ResumeLimit = 20 * 1024 * 1024;

    public static async Task<byte[]> ReadAsync(IFormFile file, int limit)
    {
        if (file.Length <= 0 || file.Length > limit) throw new ArgumentException("Invalid file size.");
        using var output = new MemoryStream();
        using var input = file.OpenReadStream();
        var buffer = new byte[81920];
        int count;
        while ((count = await input.ReadAsync(buffer)) > 0)
        {
            if (output.Length + count > limit) throw new ArgumentException("File too large.");
            output.Write(buffer, 0, count);
        }
        return output.ToArray();
    }

    public static byte[] Image(byte[] bytes, string extension)
    {
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        var format = extension.ToLowerInvariant() switch
        {
            ".png" => SKEncodedImageFormat.Png,
            ".jpg" or ".jpeg" => SKEncodedImageFormat.Jpeg,
            ".webp" => SKEncodedImageFormat.Webp,
            _ => throw new ArgumentException("Only PNG, JPEG and WebP images are allowed.")
        };
        if (codec == null || codec.EncodedFormat != format || codec.Info.Width <= 0 || codec.Info.Height <= 0 ||
            (long)codec.Info.Width * codec.Info.Height > 16_000_000 || codec.FrameCount > 1)
            throw new ArgumentException("Invalid or unsupported image content.");
        using var bitmap = new SKBitmap(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            throw new ArgumentException("Invalid image content.");
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        if (encoded == null || encoded.Size > ImageLimit) throw new ArgumentException("Decoded image too large.");
        return encoded.ToArray(); // Strip metadata, trailing payloads and original container bytes.
    }

    public static byte[] Resume(byte[] bytes, string extension)
    {
        try
        {
            return extension.ToLowerInvariant() switch
            {
                ".pdf" => Pdf(bytes),
                ".docx" => Docx(bytes),
                _ => throw new ArgumentException("Only PDF and DOCX resumes are allowed.")
            };
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new ArgumentException("Invalid, encrypted, active or unsupported resume content.");
        }
    }

    private static byte[] Pdf(byte[] bytes)
    {
        if (!bytes.AsSpan().StartsWith("%PDF-"u8)) throw new ArgumentException();
        using var input = new MemoryStream(bytes);
        using var document = PdfReader.Open(input, PdfDocumentOpenMode.Modify);
        if (document.PageCount is < 1 or > 200 || document.SecuritySettings.IsEncrypted)
            throw new ArgumentException();
        var forbidden = new HashSet<string>(StringComparer.Ordinal)
        {
            "/A", "/AA", "/OpenAction", "/JS", "/JavaScript", "/AcroForm", "/XFA", "/EmbeddedFiles",
            "/EmbeddedFile", "/Filespec", "/RichMedia", "/Launch", "/SubmitForm", "/ImportData", "/GoToR",
            "/GoToE", "/Sound", "/Movie", "/Rendition", "/Collection", "/Encrypt", "/3D", "/RichMediaContent"
        };
        var seen = new HashSet<PdfItem>(ReferenceEqualityComparer.Instance);
        void Inspect(PdfItem? item, int depth)
        {
            if (item == null) return;
            if (depth > 100 || seen.Count > 100_000) throw new ArgumentException();
            if (!seen.Add(item)) return;
            if (item is PdfReference reference) { Inspect(reference.Value, depth + 1); return; }
            if (item is PdfName name && forbidden.Contains(name.Value)) throw new ArgumentException();
            if (item is PdfDictionary dictionary)
                foreach (var key in dictionary.Elements.Keys)
                {
                    if (forbidden.Contains(key)) throw new ArgumentException();
                    Inspect(dictionary.Elements[key], depth + 1);
                }
            if (item is PdfArray array)
                foreach (var value in array.Elements) Inspect(value, depth + 1);
        }
        foreach (var item in document.Internals.GetAllObjects()) Inspect(item, 0);
        using var output = new MemoryStream();
        document.Save(output, false);
        if (output.Length > ResumeLimit) throw new ArgumentException();
        return output.ToArray();
    }

    private static byte[] Docx(byte[] bytes)
    {
        using var input = new MemoryStream(bytes);
        using var archive = new ZipArchive(input, ZipArchiveMode.Read);
        if (archive.Entries.Count > 1000) throw new ArgumentException();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long total = 0;
        using var output = new MemoryStream();
        using (var clean = new ZipArchive(output, ZipArchiveMode.Create, true))
        foreach (var entry in archive.Entries)
        {
            var name = entry.FullName;
            total += entry.Length;
            if (!names.Add(name) || name.Contains('\\') || name.StartsWith('/') || name.Split('/').Any(p => p is "." or "..") ||
                total > 50 * 1024 * 1024 || entry.Length > ResumeLimit || entry.Length > Math.Max(1, entry.CompressedLength) * 100 ||
                !(name == "[Content_Types].xml" || name == "_rels/.rels" || name.StartsWith("word/") || name.StartsWith("docProps/")))
                throw new ArgumentException();
            if (name.EndsWith('/')) continue;
            var ext = Path.GetExtension(name).ToLowerInvariant();
            using var source = entry.Open();
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int count;
            while ((count = source.Read(chunk, 0, chunk.Length)) > 0)
            {
                if (buffer.Length + count > ResumeLimit || buffer.Length + count > entry.Length)
                    throw new ArgumentException();
                buffer.Write(chunk, 0, count);
            }
            if (buffer.Length != entry.Length) throw new ArgumentException();
            var content = buffer.ToArray();
            if (ext is ".xml" or ".rels")
            {
                using var xml = XmlReader.Create(new MemoryStream(content), new XmlReaderSettings
                { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = ResumeLimit });
                var doc = XDocument.Load(xml);
                XNamespace contentTypes = "http://schemas.openxmlformats.org/package/2006/content-types";
                XNamespace relationships = "http://schemas.openxmlformats.org/package/2006/relationships";
                if (name == "[Content_Types].xml" && (doc.Root?.Name != contentTypes + "Types" ||
                    !doc.Root.Elements(contentTypes + "Override").Any(e => (string?)e.Attribute("PartName") == "/word/document.xml" &&
                        (string?)e.Attribute("ContentType") == "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml")))
                    throw new ArgumentException();
                if (ext == ".rels" && doc.Root?.Name != relationships + "Relationships") throw new ArgumentException();
                if (name == "_rels/.rels" && !doc.Root!.Elements(relationships + "Relationship").Any(e =>
                    (string?)e.Attribute("Target") == "word/document.xml" &&
                    (string?)e.Attribute("Type") == "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"))
                    throw new ArgumentException();
                if (doc.Descendants().Any(e => e.Name.LocalName is "altChunk" or "OLEObject" or "object" or "instrText" or "fldSimple" or "imagedata" or "attachedTemplate" ||
                    e.Attributes().Any(a => (a.Name.LocalName == "TargetMode" && a.Value.Equals("External", StringComparison.OrdinalIgnoreCase)) ||
                        (a.Name.LocalName == "Target" && (a.Value.Contains(':') || a.Value.Contains('%') || a.Value.StartsWith('/') || a.Value.Contains('\\'))) ||
                        a.Value.Contains("macroEnabled", StringComparison.OrdinalIgnoreCase) || a.Value.Contains("vbaProject", StringComparison.OrdinalIgnoreCase) ||
                        a.Value.Contains("activeX", StringComparison.OrdinalIgnoreCase) || a.Value.Contains("oleObject", StringComparison.OrdinalIgnoreCase))))
                    throw new ArgumentException();
                if (name == "word/document.xml" && doc.Root?.Name != XName.Get("document", "http://schemas.openxmlformats.org/wordprocessingml/2006/main"))
                    throw new ArgumentException();
            }
            else if (name.StartsWith("word/media/") && ext is ".png" or ".jpg" or ".jpeg" or ".webp")
            {
                _ = Image(content, ext); // Decode to reject disguised/invalid embedded images.
            }
            else throw new ArgumentException();
            using var target = clean.CreateEntry(name).Open();
            target.Write(content);
        }
        if (!names.Contains("[Content_Types].xml") || !names.Contains("_rels/.rels") || !names.Contains("word/document.xml"))
            throw new ArgumentException();
        if (output.Length > ResumeLimit) throw new ArgumentException();
        return output.ToArray();
    }
}
