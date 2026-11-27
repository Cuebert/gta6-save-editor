using System;
using System.Diagnostics;
internal static class ConsoleApp {
    public static int Main(string[] args) {
        try {using(var proc=Process.Start(Bridge.Start(args,false))) {proc.WaitForExit();return proc.ExitCode;}}
        catch {Console.Out.WriteLine("{\"apiVersion\":1,\"ok\":false,\"error\":{\"code\":\"io\",\"message\":\"Could not start the bundled runtime.\"}}");return 4;}
    }
}

