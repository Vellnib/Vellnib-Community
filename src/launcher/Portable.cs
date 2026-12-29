using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;

class Launcher
{
    [STAThread]
    static void Main(string[] args)
    {
        try
        {
            Assembly self = Assembly.GetExecutingAssembly();
            string root =
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                             "VellnibCommunity", "app");
            Directory.CreateDirectory(root);
            string dir = Path.Combine(root, self.ManifestModule.ModuleVersionId.ToString("N"));
            if (!Directory.Exists(dir))
            {
                string tmp = dir + "-" + Guid.NewGuid().ToString("N");
                using (Stream zip = self.GetManifestResourceStream("app.zip")) using (
                    ZipArchive bundle = new ZipArchive(zip, ZipArchiveMode.Read))
                    bundle.ExtractToDirectory(tmp);
                try
                {
                    Directory.Move(tmp, dir);
                }
                catch (IOException)
                {
                    if (!Directory.Exists(dir))
                        throw;
                    Directory.Delete(tmp, true);
                }
            }
            string arg = String.Join(" ", Array.ConvertAll(args, p => "\"" + Path.GetFullPath(p) + "\""));
            Process.Start(new ProcessStartInfo(Path.Combine(dir, "VellnibCommunity.exe"),
                                               arg) { UseShellExecute = false, WorkingDirectory = dir });
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, "Vellnib · 启动失败");
        }
    }
}
