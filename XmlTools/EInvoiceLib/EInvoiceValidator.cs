using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Schema;
using System.Xml.Serialization;
using EInvoiceLib.SchematronOutput;

namespace EInvoiceLib
{
    /// <summary>
    /// Checks a UBL e-invoice (Peppol BIS Billing 3) against the business rules: the Peppol and the CEN EN 16931 Schematron
    /// rules, compiled to XSLT, are run with SaxonCS-HE (XmlTools.SaxonValidator) and the SVRL report they produce is read
    /// back; each failed assert becomes an XmlDocumentValidationError (flag "fatal" = error, anything else = warning). The
    /// e-invoice manager uses ValidateUbiDocument2 (in memory) and lists only the errors. The file-based variants
    /// (ValidateUbiDocument, ValidateXmlDocument, …ToFile, the external XmlValidatorCli.exe) are no longer called.
    /// ValidateUbiDocument2 first checks the document against the OASIS UBL 2.1 XSD schemas (ValidateXsd, with
    /// UblSharp.Validation); the Schematron rules run only when that check finds no errors.
    /// </summary>
    public class EInvoiceValidator
    {
        /// <summary>File-based variant of ValidateUbiDocument2: each rule set writes its SVRL report to result_filename. Not called.</summary>
        public static List<XmlDocumentValidationError> ValidateUbiDocument(string xml_filename,
            string peppol_xsl_filename, string cen_xsl_filename, string result_filename)
        {
            var ret1 = ValidateXmlDocument(xml_filename, peppol_xsl_filename, result_filename);
            var ret2 = ValidateXmlDocument(xml_filename, cen_xsl_filename, result_filename);
            var ret = ret1.Concat(ret2)
                .Where(x => x.Severity == XmlSeverityType.Error)
                .ToList();
            return ret;
        }

        /// <summary>
        /// Both rule sets on one file, in memory; only errors (fatal asserts) are returned, warnings are dropped. A missing file,
        /// an unreadable file, a transformation error or an unreadable report comes back as a single error entry.
        /// </summary>
        public static List<XmlDocumentValidationError> ValidateUbiDocument2(string xml_filename,
            string peppol_xsl_filename, string cen_xsl_filename)
        {
            // Schematron rules on a document with a broken structure give mostly noise: stop at XSD errors.
            var xsd_errors = ValidateXsd(xml_filename)
                .Where(x => x.Severity == XmlSeverityType.Error)
                .ToList();
            if (xsd_errors.Count > 0)
                return xsd_errors;

            var ret1 = ValidateXmlDocument2(xml_filename, peppol_xsl_filename);
            var ret2 = ValidateXmlDocument2(xml_filename, cen_xsl_filename);
            var ret = ret1.Concat(ret2)
                .Where(x => x.Severity == XmlSeverityType.Error)
                .ToList();
            return ret;
        }

        /// <summary>
        /// Checks the file against the OASIS UBL 2.1 XSD schemas (Invoice, CreditNote and the other UBL 2.1 documents;
        /// the schemas are embedded in UblSharp.Validation). The XML is checked as it is, not loaded into UblSharp
        /// objects first: that round trip would silently drop unknown or misplaced elements. Returns errors and
        /// warnings (Code "XSD"); a missing file, XML that is not well-formed or a failed check is a single error entry.
        /// </summary>
        public static List<XmlDocumentValidationError> ValidateXsd(string xml_filename)
        {
            var ret = new List<XmlDocumentValidationError>();

            if (!File.Exists(xml_filename))
            {
                ret.Add(new XmlDocumentValidationError($"Fails {xml_filename} nav atrasts.",
                    XmlSeverityType.Error, ""));
                return ret;
            }

            XmlDocument document;
            try
            {
                // PreserveWhitespace: the validator re-saves the document, so line numbers stay close to the file's.
                document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
                var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit };
                using (var reader = XmlReader.Create(xml_filename, settings))
                {
                    document.Load(reader);
                }
            }
            catch (XmlException ex)
            {
                ret.Add(new XmlDocumentValidationError("Fails nav korekts XML.\r\nKļūda: " + ex.Message,
                    XmlSeverityType.Error, "XSD"));
                return ret;
            }
            catch (Exception ex)
            {
                ret.Add(new XmlDocumentValidationError($"Neizdevās nolasīt failu {xml_filename}.\r\nKļūda: " +
                    ex.Message, XmlSeverityType.Error, ""));
                return ret;
            }

            try
            {
                var errors = UblSharp.Validation.UblDocumentValidator.Default.Validate(document);
                foreach (var error in errors)
                {
                    var line = error.Exception?.LineNumber ?? 0;
                    var msg = line > 0 ? $"XSD; {error.Message} (rinda {line})" : $"XSD; {error.Message}";
                    ret.Add(new XmlDocumentValidationError(msg, error.Severity, "XSD"));
                }
            }
            catch (Exception ex)
            {
                ret.Add(new XmlDocumentValidationError("XSD pārbaude neizdevās.\r\nKļūda: " +
                    ExceptionText(ex), XmlSeverityType.Error, ""));
            }
            return ret;
        }

        public static List<XmlDocumentValidationError> ValidateXmlDocument(string xml_filename, 
            string xsl_filename, string result_filename)
        {
            var ret = new List<XmlDocumentValidationError>();

            if (!File.Exists(xml_filename))
            {
                ret.Add(new XmlDocumentValidationError($"Fails {xml_filename} nav atrasts.",
                    XmlSeverityType.Error, ""));
                return ret;
            }

            if (!File.Exists(xsl_filename))
            {
                ret.Add(new XmlDocumentValidationError($"Fails {xsl_filename} nav atrasts.", 
                    XmlSeverityType.Error, ""));
                return ret;
            }

            try
            {
                if (File.Exists(result_filename))
                    File.Delete(result_filename);
            }
            catch (Exception)
            {
                ret.Add(new XmlDocumentValidationError($"Neizdevās izdzēst failu {result_filename}.",
                    XmlSeverityType.Error, ""));
                return ret;
            }
            
            ret = ValidateXmlDocumentWithDllToFile(xml_filename, xsl_filename, result_filename);
            //ret = ValidateXmlDocumentWithCli(xml_filename, xsl_filename, result_filename);
            return ret;
        }

        public static List<XmlDocumentValidationError> ValidateXmlDocument2(string xml_filename,
            string xsl_filename)
        {
            var ret = new List<XmlDocumentValidationError>();

            if (!File.Exists(xml_filename))
            {
                ret.Add(new XmlDocumentValidationError($"Fails {xml_filename} nav atrasts.",
                    XmlSeverityType.Error, ""));
                return ret;
            }

            if (!File.Exists(xsl_filename))
            {
                ret.Add(new XmlDocumentValidationError($"Fails {xsl_filename} nav atrasts.",
                    XmlSeverityType.Error, ""));
                return ret;
            }

            ret = ValidateXmlDocumentWithDllToString(xml_filename, xsl_filename);
            return ret;
        }

        /// <summary>Old route through the external XmlValidatorCli.exe (exit code 3 = error text in the result file). Not called.</summary>
        public static List<XmlDocumentValidationError> ValidateXmlDocumentWithCli(string xml_filename,
            string xsl_filename, string result_filename)
        {
            var ret = new List<XmlDocumentValidationError>();

            var processStartInfo = new ProcessStartInfo()
            {
                Arguments = $"\"{xml_filename}\" \"{xsl_filename}\" \"{result_filename}\"",
                FileName = "XmlValidatorCli.exe",
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            try
            {
                var process = Process.Start(processStartInfo);
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    string err = "Neizdevās veikt e-rēīna pārbaudi.";
                    if (process.ExitCode == 3)
                    {
                        try
                        {
                            var err2 = File.ReadAllText(result_filename);
                            err += "\r\n Kļūda: " + err2;
                        }
                        catch (Exception) { }
                    }
                    ret.Add(new XmlDocumentValidationError(err, XmlSeverityType.Error, ""));
                    return ret;
                }

                var errors = ReadErrorsFromFile(result_filename);
                return errors;

            }
            catch (Exception ex)
            {
                ret.Add(new XmlDocumentValidationError("Pārbaude neizdevās.\r\nKļūda: " +
                    ex.Message, XmlSeverityType.Error, ""));
                return ret;
            }
        }

        public static List<XmlDocumentValidationError> ValidateXmlDocumentWithDllToFile(string xml_filename,
            string xsl_filename, string result_filename)
        {
            // reading the file is inside RunSaxon too: a locked or unreadable file becomes an error entry
            var call_ret = RunSaxon(() => XmlTools.SaxonValidator.TransformXmlDocumentToFile(
                File.ReadAllText(xml_filename), xsl_filename, result_filename));
            if (call_ret != "Ok")
            {
                var ret = new List<XmlDocumentValidationError>();
                ret.Add(new XmlDocumentValidationError("Pārbaude neizdevās.\r\nKļūda: " +
                    call_ret, XmlSeverityType.Error, ""));
                return ret;
            }

            var errors = ReadErrorsFromFile(result_filename);
            return errors;
        }

        public static List<XmlDocumentValidationError> ValidateXmlDocumentWithDllToString(string xml_filename,
            string xsl_filename)
        {
            string result = null;
            // reading the file is inside RunSaxon too: a locked or unreadable file becomes an error entry
            var call_ret = RunSaxon(() => result = XmlTools.SaxonValidator.TransformXmlDocumentToString(
                File.ReadAllText(xml_filename), xsl_filename));
            if (call_ret != "Ok")
            {
                var ret = new List<XmlDocumentValidationError>();
                ret.Add(new XmlDocumentValidationError("Pārbaude neizdevās.\r\nKļūda: " +
                    call_ret, XmlSeverityType.Error, ""));
                return ret;
            }

            var errors = ReadErrorsFromString(result);
            return errors;
        }

        /// <summary>Runs a Saxon transformation; "Ok" or the exception message.</summary>
        static string RunSaxon(Action action)
        {
            try
            {
                action();
                return "Ok";
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        public static List<XmlDocumentValidationError> ReadErrorsFromFile(string filename)
        {
            try
            {
                var ret = ReadErrorsFromFileA(filename);
                return ret;
            }
            catch(Exception ex)
            {
                var err = new XmlDocumentValidationError($"Neizdevās nolasīt pārbaudes rezultātu failu: {filename}.\r\nKļūda: " +
                    ExceptionText(ex), XmlSeverityType.Error, "");
                return new List<XmlDocumentValidationError>() { err };

            }
        }

        public static List<XmlDocumentValidationError> ReadErrorsFromString(string text)
        {
            try
            {
                var ret = ReadErrorsFromStringA(text);
                return ret;
            }
            catch (Exception ex)
            {
                var err = new XmlDocumentValidationError($"Neizdevās nolasīt pārbaudes rezultātus.\r\nKļūda: " +
                    ExceptionText(ex), XmlSeverityType.Error, "");
                return new List<XmlDocumentValidationError>() { err };
            }
        }

        /// <summary>Exception message, with the inner one (XmlSerializer puts the actual reason there).</summary>
        static string ExceptionText(Exception ex)
        {
            if (ex.InnerException == null) return ex.Message;
            return ex.Message + " " + ex.InnerException.Message;
        }

        /// <summary>Deserialises an SVRL report; throws with the reason if it cannot (unlike Utils.LoadDataFromXML…).</summary>
        static schematronoutput DeserializeReport(TextReader reader)
        {
            var xs = Utils.CreateDefaultXmlSerializer(typeof(schematronoutput));
            return (schematronoutput)xs.Deserialize(reader);
        }

        public static List<XmlDocumentValidationError> ReadErrorsFromFileA(string filename)
        {
            schematronoutput schematronoutput;
            using (var reader = File.OpenText(filename))
            {
                schematronoutput = DeserializeReport(reader);
            }
            var assertresults = schematronoutput.Items ?? new assertresult[0];
            var ret = assertresults
                .OfType<failedassert>()
                .Select(x => FormatError(x))
                .ToList();
            return ret;
        }

        /// <summary>
        /// Failed asserts of an SVRL report (empty text = no findings). A report that does not deserialise throws with the
        /// reason, which ReadErrorsFromString turns into an error entry.
        /// </summary>
        public static List<XmlDocumentValidationError> ReadErrorsFromStringA(string text)
        {
            if (string.IsNullOrEmpty(text))
                return new List<XmlDocumentValidationError>();
            schematronoutput schematronoutput;
            using (var reader = new StringReader(text))
            {
                schematronoutput = DeserializeReport(reader);
            }
            var assertresults = schematronoutput.Items ?? new assertresult[0];
            var ret = assertresults
                .OfType<failedassert>()
                .Select(x => FormatError(x))
                .ToList();
            return ret;
        }

        /// <summary>"rule id; message" from a failed assert; flag "fatal" is an error, other flags (warning) a warning.</summary>
        static XmlDocumentValidationError FormatError(failedassert fart)
        {
            var texts = fart.text?.Text ?? new string[0];
            var text = string.Join("\r\n", texts);
            var msg = $"{fart.id}; {text}";
            var severity = fart.flag == "fatal" ? XmlSeverityType.Error : XmlSeverityType.Warning;
            var ubierror = new XmlDocumentValidationError(msg, severity, fart.id);
            return ubierror;
        }

    }
}
