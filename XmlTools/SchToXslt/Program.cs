using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SchToXslt
{
    /// <summary>
    /// Console tool: compiles Schematron (.sch) files into XSLT stylesheets (see SchematronCompiler).
    /// Exit code 0 = all files compiled, 1 = some file failed, 2 = bad command line.
    /// </summary>
    static class Program
    {
        const string Usage =
@"SchToXslt - compiles ISO Schematron (.sch) files into XSLT 2.0 (SVRL output)

Usage:
  SchToXslt <file.sch | folder>... [options]

  A folder means every *.sch file in it.

Options:
  -o, --out <folder>          Output folder (default: the folder of each .sch file).
                              The result is <name>.xsl.
  -t, --transformers <folder> Folder with iso_dsdl_include.xsl, iso_abstract_expand.xsl,
                              iso_svrl_for_xslt2.xsl and iso_schematron_skeleton_for_saxon.xsl
                              (default: 'transformers' next to the .sch file).
  -p, --phase <id>            Schematron phase to compile (default: #ALL).
      --param <name=value>    Parameter for iso_svrl_for_xslt2.xsl, may repeat
                              (e.g. generate-fired-rule=false, generate-paths=true).
      --keep-steps            Also write the output of the include and expand steps.
      --no-check              Do not test-compile the generated stylesheet.
  -h, --help                  This text.

Example:
  SchToXslt ..\sch -o ..\EInvoiceXSL
";

        static int Main(string[] args)
        {
            var inputs = new List<string>();
            string outDir = null;
            string transformersDir = null;
            bool keepSteps = false;
            bool check = true;
            var svrlParams = new Dictionary<string, string>(StringComparer.Ordinal);

            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    var a = args[i];
                    switch (a)
                    {
                        case "-h": case "--help": case "/?":
                            Console.WriteLine(Usage);
                            return 0;
                        case "-o": case "--out":
                            outDir = NextArg(args, ref i, a);
                            break;
                        case "-t": case "--transformers":
                            transformersDir = NextArg(args, ref i, a);
                            break;
                        case "-p": case "--phase":
                            svrlParams["phase"] = NextArg(args, ref i, a);
                            break;
                        case "--param":
                            var nv = NextArg(args, ref i, a);
                            int eq = nv.IndexOf('=');
                            if (eq <= 0) throw new ArgumentException("--param needs name=value: " + nv);
                            svrlParams[nv.Substring(0, eq)] = nv.Substring(eq + 1);
                            break;
                        case "--keep-steps":
                            keepSteps = true;
                            break;
                        case "--no-check":
                            check = false;
                            break;
                        default:
                            if (a.StartsWith("-") && a.Length > 1)
                                throw new ArgumentException("Unknown option: " + a);
                            inputs.Add(a);
                            break;
                    }
                }

                if (inputs.Count == 0)
                {
                    Console.WriteLine(Usage);
                    return 2;
                }
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine(ex.Message);
                Console.Error.WriteLine("Use --help for usage.");
                return 2;
            }

            List<string> schFiles;
            try
            {
                schFiles = ExpandInputs(inputs);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 2;
            }
            if (schFiles.Count == 0)
            {
                Console.Error.WriteLine("No .sch files found.");
                return 2;
            }

            // One compiler per transformer folder; the transformer stylesheets are compiled once.
            var compilers = new Dictionary<string, SchematronCompiler>(StringComparer.OrdinalIgnoreCase);
            int failed = 0;

            foreach (var sch in schFiles)
            {
                var xsl = Path.Combine(outDir ?? Path.GetDirectoryName(sch),
                    Path.GetFileNameWithoutExtension(sch) + ".xsl");
                Console.WriteLine(sch);
                Console.WriteLine("  -> " + Path.GetFullPath(xsl));
                try
                {
                    var tdir = Path.GetFullPath(transformersDir
                        ?? Path.Combine(Path.GetDirectoryName(sch), "transformers"));
                    if (!compilers.TryGetValue(tdir, out var compiler))
                    {
                        compiler = new SchematronCompiler(tdir);
                        foreach (var p in svrlParams) compiler.SvrlParameters[p.Key] = p.Value;
                        compiler.KeepSteps = keepSteps;
                        compiler.CheckResult = check;
                        compilers[tdir] = compiler;
                    }

                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    compiler.Compile(sch, xsl);
                    Console.WriteLine($"  done ({watch.ElapsedMilliseconds} ms)");
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.Error.WriteLine("  FAILED: " + ex.Message);
                    if (ex.InnerException != null)
                        Console.Error.WriteLine("  " + ex.InnerException.Message);
                }
            }

            Console.WriteLine($"{schFiles.Count - failed} of {schFiles.Count} compiled.");
            return failed == 0 ? 0 : 1;
        }

        static string NextArg(string[] args, ref int i, string option)
        {
            if (i + 1 >= args.Length) throw new ArgumentException(option + " needs a value.");
            return args[++i];
        }

        /// <summary>Files as given, folders as their *.sch files (not recursive).</summary>
        static List<string> ExpandInputs(List<string> inputs)
        {
            var result = new List<string>();
            foreach (var input in inputs)
            {
                var path = Path.GetFullPath(input);
                if (Directory.Exists(path))
                    result.AddRange(Directory.GetFiles(path, "*.sch").OrderBy(f => f, StringComparer.OrdinalIgnoreCase));
                else if (File.Exists(path))
                    result.Add(path);
                else
                    throw new FileNotFoundException("Not found: " + input);
            }
            return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
