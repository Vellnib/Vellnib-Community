using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    async Task<bool> HandleTestCommand(string op, string value, Dictionary<string, string> request)
    {
        if (op == "test")
        {
            await RunTest(value);
            return true;
        }
        if (op == "failure")
        {
            Fail(value);
            return true;
        }
        if (op == "allTest")
        {
            var fmt = outputs.Single(f => f.id == request["id"]);
            string dest = Path.Combine(check, "formats");
            Directory.CreateDirectory(dest);
            await WriteExport(fmt, value, Path.Combine(dest, fmt.id + "." + fmt.ext));
            File.AppendAllText(log, "format " + fmt.id + "\n");
            Send(new { type = "continue" });
            return true;
        }
        if (op == "docTest")
        {
            ConvertFormat(outputs.Single(f => f.id == "docx"), value, Path.Combine(check, "report.docx"));
            Send(new { type = "continue" });
            return true;
        }
        if (op == "webTest")
        {
            File.WriteAllText(Path.Combine(check, "report.html"), value);
            Send(new { type = "continue" });
            return true;
        }
        return false;
    }
}
