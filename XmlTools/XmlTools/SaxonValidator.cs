using System;
using System.Collections.Concurrent;
using System.IO;
using System.Xml;
using Saxon.Api;

namespace XmlTools
{
    /// <summary>
    /// Runs XSLT 2.0/3.0 stylesheets (the EN 16931 / Peppol Schematron rules) with SaxonCS-HE.
    /// Compiled stylesheets are cached per file name; XsltExecutable is thread-safe,
    /// a new Xslt30Transformer is loaded for every run.
    /// </summary>
    public static class SaxonValidator
    {
        static readonly Processor Processor = new Processor();
        static readonly ConcurrentDictionary<string, XsltExecutable> CachedExecutables =
            new ConcurrentDictionary<string, XsltExecutable>(StringComparer.OrdinalIgnoreCase);

        // Base URI given to the in-memory source document (the rules don't resolve relative URIs from it).
        static readonly Uri SourceBaseUri = new Uri("file:///input.xml");

        /// <summary>Runs the stylesheet on the XML text and writes the result (the SVRL report) to a file.</summary>
        public static void TransformXmlDocumentToFile(string xml, string xsl_filename, string result_filename)
        {
            var executable = GetExecutable(xsl_filename);
            using (var writer = File.CreateText(result_filename))
            {
                Transform(executable, xml, writer);
            }
        }

        /// <summary>Runs the stylesheet on the XML text and returns the result (the SVRL report) as text.</summary>
        public static string TransformXmlDocumentToString(string xml, string xsl_filename)
        {
            var executable = GetExecutable(xsl_filename);
            using (var writer = new StringWriter())
            {
                Transform(executable, xml, writer);
                return writer.ToString();
            }
        }

        /// <summary>Compiled stylesheet from the cache, compiled from the file on first use.</summary>
        public static XsltExecutable GetExecutable(string xsl_filename)
        {
            var fullpath = Path.GetFullPath(xsl_filename);
            return CachedExecutables.GetOrAdd(fullpath, CompileStylesheet);
        }

        /// <summary>Compiles a stylesheet from a file (its file URI is the base URI for includes).</summary>
        public static XsltExecutable CompileStylesheet(string xsl_filename)
        {
            var compiler = Processor.NewXsltCompiler();
            return compiler.Compile(new Uri(Path.GetFullPath(xsl_filename)));
        }

        static void Transform(XsltExecutable executable, string xml, TextWriter output)
        {
            // The rules' global variables (e.g. /*/cbc:ProfileID) need the document as the
            // global context item; ApplyTemplates(TextReader, ...) does not set it.
            var document = BuildDocument(xml);
            var transformer = executable.Load30();
            transformer.GlobalContextItem = document;
            var serializer = Processor.NewSerializer(output);
            transformer.ApplyTemplates(document, serializer);
            output.Flush();
        }

        /// <summary>Parses the XML text (DTDs prohibited) into a Saxon document.</summary>
        static XdmNode BuildDocument(string xml)
        {
            var builder = Processor.NewDocumentBuilder();
            builder.BaseUri = SourceBaseUri;
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit };
            using (var stringReader = new StringReader(xml))
            using (var xmlReader = XmlReader.Create(stringReader, settings, SourceBaseUri.ToString()))
            {
                return builder.Build(xmlReader);
            }
        }
    }
}
