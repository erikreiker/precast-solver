// Port of eriksson_beam/codec.py: decode / encode Eriksson Beam project files (.ebf) to and from plain JSON.
//
// Format (from Eriksson.Core.Project.Beam.BeamProject, ErikssonDataStructure.dll v5):
//   * The project is serialized with Newtonsoft.Json (TypeNameHandling.All,
//     PreserveReferencesHandling.Objects, full assembly-qualified "$type" names).
//   * Every UTF-16 code unit of that JSON is shifted by BeamProject.JsonShift (+14),
//     wrapping by 0xFFFF, and the result is written as UTF-8 text.
//   * On open, a file whose first char minus 14 is '{' is treated as shifted JSON;
//     anything else is a legacy BinaryFormatter file, which this module does not read.
//
// Needs neither Eriksson Beam nor pythonnet (only the file format is ported).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PrecastSolver
{
    public static class EbfCodec
    {
        public const int JsonShift = 14;
        public const int Wrap = 0xFFFF;

        /// <summary>Shift every character by `amount`, wrapping by 0xFFFF.
        /// PY-NOTE: Python shifts code points; C# shifts UTF-16 code units (as Eriksson's .NET code does). They differ
        /// only for characters outside the BMP, which .ebf files do not contain.</summary>
        public static string Shift(string text, int amount)
        {
            var sb = new StringBuilder(text.Length);
            foreach (char ch in text)
            {
                int code = ch + amount;
                if (code > Wrap) code -= Wrap;
                else if (code < 0) code += Wrap;
                sb.Append((char)code);
            }
            return sb.ToString();
        }

        /// <summary>Re-indent (or minify, indent=null) JSON without re-serializing it, so number
        /// spellings such as Newtonsoft's 6E-06 and key order survive byte for byte.</summary>
        public static string Reformat(string text, int? indent = null)
        {
            var out_ = new List<string>();
            int depth = 0;
            bool inStr = false, esc = false;
            bool ind = indent.HasValue && indent.Value != 0;
            Func<string> newline = ind ? (Func<string>)(() => "\n" + new string(' ', indent!.Value * Math.Max(depth, 0))) : (() => "");
            foreach (char ch in text)
            {
                if (inStr)
                {
                    out_.Add(ch.ToString());
                    if (esc) esc = false;
                    else if (ch == '\\') esc = true;
                    else if (ch == '"') inStr = false;
                }
                else if (ch == '"')
                {
                    inStr = true;
                    out_.Add(ch.ToString());
                }
                else if (ch == ' ' || ch == '\t' || ch == '\r' || ch == '\n')
                {
                    continue;
                }
                else if (ch == '{' || ch == '[')
                {
                    depth += 1;
                    out_.Add(ch + newline());
                }
                else if (ch == '}' || ch == ']')
                {
                    depth -= 1;
                    if (out_.Count > 0 && (out_[out_.Count - 1].Trim() == "{" || out_[out_.Count - 1].Trim() == "["))
                        out_[out_.Count - 1] = out_[out_.Count - 1].Trim();   // keep empty {} and [] on one line
                    else
                        out_.Add(newline());
                    out_.Add(ch.ToString());
                }
                else if (ch == ',')
                {
                    out_.Add("," + newline());
                }
                else if (ch == ':')
                {
                    out_.Add(ind ? ": " : ":");
                }
                else
                {
                    out_.Add(ch.ToString());
                }
            }
            return string.Concat(out_);
        }

        /// <summary>The decoded JSON text of .ebf file bytes (exactly as Eriksson wrote it). `name` is used in the error message.</summary>
        public static string ReadJsonTextBytes(byte[] data, string name)
        {
            // open(path, "r", encoding="utf-8-sig", errors="surrogatepass"): BOM dropped, universal newlines
            string raw = DecodeUtf8SurrogatePass(data);
            if (raw.Length > 0 && raw[0] == '﻿') raw = raw.Substring(1);
            raw = raw.Replace("\r\n", "\n").Replace('\r', '\n');
            if (raw.Length == 0 || raw[0] - JsonShift != '{')
                throw new PyValueError($"{name}: not shifted JSON (legacy BinaryFormatter .ebf?)");
            return Shift(raw, -JsonShift);
        }

        /// <summary>Return the decoded JSON text of an .ebf file (exactly as Eriksson wrote it).</summary>
        public static string ReadJsonText(string path) => ReadJsonTextBytes(File.ReadAllBytes(path), path);

        /// <summary>Parse an .ebf file into Python-like objects (PyDict / List&lt;object?&gt;).</summary>
        public static object? Load(string path) => PyJson.Loads(ReadJsonText(path));

        /// <summary>Parse .ebf bytes into Python-like objects.</summary>
        public static object? LoadBytes(byte[] data, string name = "<bytes>") => PyJson.Loads(ReadJsonTextBytes(data, name));

        /// <summary>.ebf -> indented JSON file.</summary>
        public static void Decode(string src, string dst)
        {
            string text = ReadJsonText(src);
            PyJson.Loads(text);   // validate
            File.WriteAllBytes(dst, EncodeUtf8SurrogatePass(Reformat(text, 2)));
        }

        /// <summary>JSON text -> .ebf file text (shifted, minified). Whitespace is stripped; everything else is kept as written.</summary>
        public static string EncodeText(string text)
        {
            PyJson.Loads(text);   // validate edits before writing a file Eriksson Beam would reject
            // Eriksson writes Formatting.None; key order matters since "$id"/"$type" must come first.
            return Shift(Reformat(text), JsonShift);
        }

        /// <summary>JSON file -> .ebf. Whitespace is stripped; everything else is kept as written.</summary>
        public static void Encode(string src, string dst)
        {
            // open(src, "r", encoding="utf-8"): universal newlines (whitespace is stripped anyway outside strings)
            string text = DecodeUtf8SurrogatePass(File.ReadAllBytes(src)).Replace("\r\n", "\n").Replace('\r', '\n');
            File.WriteAllBytes(dst, EncodeUtf8SurrogatePass(EncodeText(text)));
        }

        // ------------------------------------------------------------------ UTF-8 with errors="surrogatepass"

        /// <summary>UTF-8 decode that lets encoded lone surrogates (ED A0..BF xx) through, as Python's surrogatepass.
        /// Invalid bytes raise ValueError (UnicodeDecodeError is a ValueError).</summary>
        public static string DecodeUtf8SurrogatePass(byte[] b)
        {
            var sb = new StringBuilder(b.Length);
            int i = 0;
            while (i < b.Length)
            {
                int c = b[i];
                if (c < 0x80) { sb.Append((char)c); i++; continue; }
                int need, cp;
                if ((c & 0xE0) == 0xC0) { need = 1; cp = c & 0x1F; }
                else if ((c & 0xF0) == 0xE0) { need = 2; cp = c & 0x0F; }
                else if ((c & 0xF8) == 0xF0) { need = 3; cp = c & 0x07; }
                else throw new PyValueError($"'utf-8' codec can't decode byte 0x{c:x2} in position {i}: invalid start byte");
                if (i + need >= b.Length) throw new PyValueError($"'utf-8' codec can't decode byte 0x{c:x2} in position {i}: unexpected end of data");
                for (int k = 1; k <= need; k++)
                {
                    int cc = b[i + k];
                    if ((cc & 0xC0) != 0x80) throw new PyValueError($"'utf-8' codec can't decode byte 0x{c:x2} in position {i}: invalid continuation byte");
                    cp = (cp << 6) | (cc & 0x3F);
                }
                i += need + 1;
                if (cp >= 0x10000)
                {
                    cp -= 0x10000;
                    sb.Append((char)(0xD800 + (cp >> 10)));
                    sb.Append((char)(0xDC00 + (cp & 0x3FF)));
                }
                else sb.Append((char)cp);
            }
            return sb.ToString();
        }

        /// <summary>UTF-8 encode that writes lone surrogates as 3-byte sequences (Python's surrogatepass); pairs as 4 bytes.</summary>
        public static byte[] EncodeUtf8SurrogatePass(string s)
        {
            var o = new List<byte>(s.Length + 16);
            for (int i = 0; i < s.Length; i++)
            {
                int c = s[i];
                if (c >= 0xD800 && c <= 0xDBFF && i + 1 < s.Length && s[i + 1] >= 0xDC00 && s[i + 1] <= 0xDFFF)
                {
                    int cp = 0x10000 + ((c - 0xD800) << 10) + (s[i + 1] - 0xDC00);
                    i++;
                    o.Add((byte)(0xF0 | (cp >> 18))); o.Add((byte)(0x80 | ((cp >> 12) & 0x3F)));
                    o.Add((byte)(0x80 | ((cp >> 6) & 0x3F))); o.Add((byte)(0x80 | (cp & 0x3F)));
                }
                else if (c < 0x80) o.Add((byte)c);
                else if (c < 0x800) { o.Add((byte)(0xC0 | (c >> 6))); o.Add((byte)(0x80 | (c & 0x3F))); }
                else { o.Add((byte)(0xE0 | (c >> 12))); o.Add((byte)(0x80 | ((c >> 6) & 0x3F))); o.Add((byte)(0x80 | (c & 0x3F))); }
            }
            return o.ToArray();
        }
    }
}
