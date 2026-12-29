using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    async Task HandleTransferCommand(string op, string value, Dictionary<string, string> request)
    {
        switch (op)
        {
        case "paste":
        case "pastePlain":
            await PasteClipboard(op);
            break;
        case "import":
            if (!await Task.Run(() => DetectPlugin(PluginLocations())))
            {
                Send(new { type = "needsImport" });
                break;
            }
            await ImportDoc();
            break;
        case "print":
            core.ShowPrintUI();
            break;
        case "pasteImage":
            if ((file ?? "") == request["id"])
                await PasteImage(value);
            break;
        case "catalog":
        case "choosePlugin":
            await CheckPlugin(op == "choosePlugin");
            break;
        case "installPlugin":
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                "https://pandoc.org/installing.html") { UseShellExecute = true });
            break;
        case "exportFile":
            await ExportFile(request["id"], value);
            break;
        case "image":
            await AddImage();
            break;
        case "imageBrowse":
        case "imageApply":
        case "imageOpen":
        case "imageReveal":
            ImageSettings(request);
            break;
        }
    }

    async Task PasteClipboard(string op)
    {
        if (op == "paste" && Clipboard.ContainsImage())
        {
            if (!await PrepareImage())
                return;
            using (var bitmap = Clipboard.GetImage()) using (var memory = new MemoryStream())
            {
                await InsertImage(".png", () =>
                                          {
                                              bitmap.Save(memory, System.Drawing.Imaging.ImageFormat.Png);
                                              return memory.ToArray();
                                          });
            }
        }
        else if (Clipboard.ContainsText())
            Send(new { type = "clipboard", plain = op == "pastePlain", text = Clipboard.GetText() });
    }
}
