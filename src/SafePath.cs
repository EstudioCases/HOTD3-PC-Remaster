using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

namespace Cases.Patch
{
    internal static class SafePath
    {
        public static string FileAt(string root,string relative)
        {
            if(string.IsNullOrEmpty(relative) || relative.Length>155 || relative.Contains("\\") || relative.StartsWith("/") ||
                relative.Split('/').Any(x=>string.IsNullOrEmpty(x)||x[0]=='.'||x.EndsWith(".")||
                x.IndexOfAny(Path.GetInvalidFileNameChars())>=0||x.Trim()!=x||
                Regex.IsMatch(x,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)))
                throw new InvalidDataException("Path / Ruta");
            string prefix=Path.GetFullPath(root).TrimEnd('\\')+"\\";
            string result=Path.GetFullPath(Path.Combine(prefix,relative.Replace('/','\\')));
            if(!result.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Path / Ruta");
            return result;
        }
        public static string Hash(Stream stream)
        {
            using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
        }
        public static string HashFile(string path)
        {
            using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,131072,FileOptions.SequentialScan))return Hash(f);
        }
    }
}
