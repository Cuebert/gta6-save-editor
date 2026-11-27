using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

internal static class Bridge {
    internal static readonly string Root = Path.GetDirectoryName(typeof(Bridge).Assembly.Location);
    internal static string Quote(string value) {
        var s = new StringBuilder("\"");
        int slashes = 0;
        foreach (char c in value) {
            if (c == '\\') { slashes++; continue; }
            s.Append('\\', c == '"' ? slashes * 2 + 1 : slashes);
            s.Append(c);
            slashes = 0;
        }
        return s.Append('\\', 2 * slashes).Append('"').ToString();
    }
    internal static ProcessStartInfo Start(IEnumerable<string> args, bool capture) {
        return new ProcessStartInfo {
            FileName = Path.Combine(Root, "runtime", "node.exe"),
            Arguments = String.Join(" ", new[]{Path.Combine(Root,"lib","cli.cjs")}.Concat(args).Select(Quote)),
            UseShellExecute = false, CreateNoWindow = capture, RedirectStandardOutput = capture,
            StandardOutputEncoding = capture ? Encoding.UTF8 : null
        };
    }
    internal static Dictionary<string,object> Call(IEnumerable<string> args) {
        using(var proc = Process.Start(Start(args,true))) {
            var text = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();
            var js = new JavaScriptSerializer {MaxJsonLength = 32*1024*1024};
            var data = js.Deserialize<Dictionary<string,object>>(text);
            if (!(bool)data["ok"]) throw new InvalidDataException(((Dictionary<string,object>)data["error"])["message"].ToString());
            return (Dictionary<string,object>)data["result"];
        }
    }
}

