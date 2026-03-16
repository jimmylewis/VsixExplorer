using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace VsixExplorer.Helpers;

/// <summary>
/// Provides formatting utilities for XML and JSON content.
/// </summary>
public static class ContentFormatter
{
    private static readonly HashSet<string> XmlExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".xml", ".config", ".csproj", ".vbproj", ".fsproj", ".props", ".targets",
        ".vsixmanifest", ".vsct", ".resx", ".xaml", ".axaml"
    };

    private static readonly HashSet<string> JsonExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".json", ".vsomanifest"
    };

    /// <summary>
    /// Determines if the file extension supports pretty-printing.
    /// </summary>
    public static bool SupportsPrettyPrint(string? extension)
    {
        if (string.IsNullOrEmpty(extension))
            return false;

        return XmlExtensions.Contains(extension) || JsonExtensions.Contains(extension);
    }

    /// <summary>
    /// Determines if the extension is XML-based.
    /// </summary>
    public static bool IsXmlExtension(string? extension)
    {
        return !string.IsNullOrEmpty(extension) && XmlExtensions.Contains(extension);
    }

    /// <summary>
    /// Determines if the extension is JSON-based.
    /// </summary>
    public static bool IsJsonExtension(string? extension)
    {
        return !string.IsNullOrEmpty(extension) && JsonExtensions.Contains(extension);
    }

    /// <summary>
    /// Pretty-prints the content based on the file extension.
    /// Returns the original content if formatting fails.
    /// </summary>
    public static string PrettyPrint(string content, string? extension)
    {
        if (string.IsNullOrEmpty(content) || string.IsNullOrEmpty(extension))
            return content;

        try
        {
            if (IsXmlExtension(extension))
            {
                return PrettyPrintXml(content);
            }
            else if (IsJsonExtension(extension))
            {
                return PrettyPrintJson(content);
            }
        }
        catch
        {
            // If formatting fails, return original content
        }

        return content;
    }

        private static string PrettyPrintXml(string xml)
        {
            var doc = XDocument.Parse(xml, LoadOptions.None);

            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                NewLineChars = Environment.NewLine,
                NewLineHandling = NewLineHandling.Replace,
                Encoding = Encoding.UTF8,
                OmitXmlDeclaration = !xml.TrimStart().StartsWith("<?xml", StringComparison.OrdinalIgnoreCase)
            };

            using var memoryStream = new MemoryStream();
            using (var xmlWriter = XmlWriter.Create(memoryStream, settings))
            {
                doc.Save(xmlWriter);
            }

            return Encoding.UTF8.GetString(memoryStream.ToArray());
        }

            private static string PrettyPrintJson(string json)
            {
                using var doc = JsonDocument.Parse(json);
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                return JsonSerializer.Serialize(doc.RootElement, options);
            }
        }
