using System;
using System.Collections.Generic;
using System.IO;
using Saxon.Api;

namespace SchToXslt
{
    /// <summary>
    /// Turns an ISO Schematron schema (.sch) into an XSLT 2.0 stylesheet that writes an SVRL report,
    /// with the standard ISO Schematron "skeleton" stylesheets, run by SaxonCS:
    ///   1. iso_dsdl_include.xsl     - resolves sch:include / sch:extends;
    ///   2. iso_abstract_expand.xsl  - expands abstract patterns and rules;
    ///   3. iso_svrl_for_xslt2.xsl   - compiles to XSLT (imports iso_schematron_skeleton_for_saxon.xsl).
    /// The result is what EInvoiceXSL holds (CEN-EN16931-UBL.xsl, PEPPOL-EN16931-UBL.xsl).
    /// </summary>
    public class SchematronCompiler
    {
        public const string IncludeXsl = "iso_dsdl_include.xsl";
        public const string AbstractExpandXsl = "iso_abstract_expand.xsl";
        public const string SvrlXsl = "iso_svrl_for_xslt2.xsl";

        readonly Processor processor = new Processor();
        readonly XsltExecutable includeStep;
        readonly XsltExecutable expandStep;
        readonly XsltExecutable svrlStep;

        /// <summary>Folder that holds the transformer stylesheets.</summary>
        public string TransformersDir { get; }

        /// <summary>Parameters for the last step (e.g. phase, generate-paths, generate-fired-rule).</summary>
        public Dictionary<string, string> SvrlParameters { get; } =
            new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Also write the output of steps 1 and 2 next to the result (for debugging).</summary>
        public bool KeepSteps { get; set; }

        /// <summary>Compile the generated stylesheet once with Saxon, to check that it is usable.</summary>
        public bool CheckResult { get; set; } = true;

        public SchematronCompiler(string transformersDir)
        {
            TransformersDir = Path.GetFullPath(transformersDir);
            includeStep = CompileTransformer(IncludeXsl);
            expandStep = CompileTransformer(AbstractExpandXsl);
            svrlStep = CompileTransformer(SvrlXsl);
        }

        /// <summary>True when all three transformer stylesheets are in the folder.</summary>
        public static bool HasTransformers(string dir)
        {
            return File.Exists(Path.Combine(dir, IncludeXsl))
                && File.Exists(Path.Combine(dir, AbstractExpandXsl))
                && File.Exists(Path.Combine(dir, SvrlXsl));
        }

        XsltExecutable CompileTransformer(string fileName)
        {
            var path = Path.Combine(TransformersDir, fileName);
            if (!File.Exists(path))
                throw new FileNotFoundException("Transformer stylesheet not found: " + path, path);
            var compiler = processor.NewXsltCompiler();
            // The file URI is the base URI, so iso_svrl_for_xslt2.xsl finds the skeleton it imports.
            return compiler.Compile(new Uri(path));
        }

        /// <summary>Compiles one .sch file into an .xsl file.</summary>
        public void Compile(string schFile, string xslFile)
        {
            schFile = Path.GetFullPath(schFile);
            xslFile = Path.GetFullPath(xslFile);
            var schUri = new Uri(schFile);

            var schema = processor.NewDocumentBuilder().Build(schUri);

            var included = RunToNode(includeStep, schema, schUri, null);
            if (KeepSteps) WriteNode(included, Path.ChangeExtension(xslFile, ".step1-include.sch"));

            var expanded = RunToNode(expandStep, included, schUri, null);
            if (KeepSteps) WriteNode(expanded, Path.ChangeExtension(xslFile, ".step2-expand.sch"));

            var dir = Path.GetDirectoryName(xslFile);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            // Write to a temporary file first, so a failed run does not leave a broken .xsl behind.
            var tmpFile = xslFile + ".tmp";
            try
            {
                using (var stream = File.Create(tmpFile))
                {
                    var transformer = Load(svrlStep, expanded, SvrlParameters);
                    var serializer = processor.NewSerializer(stream);
                    transformer.ApplyTemplates(expanded, serializer);
                }

                if (CheckResult)
                {
                    // Throws if the generated stylesheet does not compile.
                    processor.NewXsltCompiler().Compile(new Uri(Path.GetFullPath(tmpFile)));
                }

                File.Move(tmpFile, xslFile, true);
            }
            finally
            {
                if (File.Exists(tmpFile)) File.Delete(tmpFile);
            }
        }

        /// <summary>Runs one step and keeps the result in memory, with the .sch file's URI as base URI.</summary>
        XdmNode RunToNode(XsltExecutable step, XdmNode input, Uri baseUri,
            Dictionary<string, string> parameters)
        {
            var transformer = Load(step, input, parameters);
            var destination = new XdmDestination { BaseUri = baseUri };
            transformer.ApplyTemplates(input, destination);
            return destination.XdmNode;
        }

        static Xslt30Transformer Load(XsltExecutable step, XdmNode input,
            Dictionary<string, string> parameters)
        {
            var transformer = step.Load30();
            // The skeleton stylesheets use global variables that read the source document.
            transformer.GlobalContextItem = input;
            if (parameters != null && parameters.Count > 0)
            {
                var values = new Dictionary<QName, XdmValue>();
                foreach (var p in parameters)
                    values[new QName(p.Key)] = new XdmAtomicValue(p.Value);
                transformer.SetStylesheetParameters(values);
            }
            return transformer;
        }

        void WriteNode(XdmNode node, string fileName)
        {
            var dir = Path.GetDirectoryName(fileName);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            using (var stream = File.Create(fileName))
            {
                var serializer = processor.NewSerializer(stream);
                serializer.SetOutputProperty(Serializer.INDENT, "yes");
                processor.WriteXdmValue(node, serializer);
            }
        }
    }
}
