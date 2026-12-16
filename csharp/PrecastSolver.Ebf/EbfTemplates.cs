// document.py: bundled templates. The Python reads ebf_api/templates/*.json from disk; here they are
// embedded resources of this assembly ("EbfTemplates/<name>.json", see PrecastSolver.Ebf.csproj).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace PrecastSolver.Ebf
{
    public sealed partial class EbfDocument
    {
        const string TemplatePrefix = "EbfTemplates/";
        static readonly object TemplateLock = new object();
        static PyDict? _templates;

        /// <summary>{name: {"type", "lists", "object", "source"}} from the embedded templates (sorted by file name).</summary>
        public static PyDict Templates()
        {
            lock (TemplateLock)
            {
                if (_templates == null)
                {
                    var t = new PyDict();
                    var asm = typeof(EbfDocument).Assembly;
                    var names = asm.GetManifestResourceNames()
                        .Where(n => n.StartsWith(TemplatePrefix, StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal))
                        .Select(n => n.Substring(TemplatePrefix.Length))
                        .OrderBy(n => n, StringComparer.Ordinal);
                    foreach (var fn in names)
                    {
                        using (var s = asm.GetManifestResourceStream(TemplatePrefix + fn)!)
                        using (var r = new StreamReader(s, new UTF8Encoding(false)))
                        {
                            var text = r.ReadToEnd();
                            if (text.Length > 0 && text[0] == (char)0xFEFF) text = text.Substring(1);
                            t[fn.Substring(0, fn.Length - 5)] = EbfJson.Loads(text);
                        }
                    }
                    _templates = t;
                }
                return _templates;
            }
        }

        public static PyDict? LoadTemplate(string? listPath = null, string? typeName = null, string? name = null)
        {
            var tp = Templates();
            if (!string.IsNullOrEmpty(name)) return tp.Get(name!) as PyDict;
            var lp = !string.IsNullOrEmpty(listPath) ? FormatPath(ParsePath(listPath!)) : null;
            foreach (var kv in tp)
            {
                var t = (PyDict)kv.Value!;
                var ttype = t["type"] as string;
                if (!string.IsNullOrEmpty(typeName) && ShortType(ttype) != ShortType(typeName) && ttype != typeName) continue;
                var lists = t.Get("lists") as List<object?> ?? new List<object?>();
                if (lp != null && !lists.Any(x => x as string == lp) && string.IsNullOrEmpty(typeName)) continue;
                return t;
            }
            return null;
        }
    }
}
