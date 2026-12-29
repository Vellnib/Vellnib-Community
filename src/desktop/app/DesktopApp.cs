using Microsoft.VisualBasic.ApplicationServices;
using System.Linq;
using System.Windows.Forms;
using System;

partial class EditorTab
{
    sealed class DesktopApp : WindowsFormsApplicationBase
    {
        public DesktopApp()
        {
            IsSingleInstance = true;
            ShutdownStyle = ShutdownMode.AfterAllFormsClose;
            EnableVisualStyles = true;
        }
        protected override void OnCreateMainForm()
        {
            while (true)
            {
                try
                {
                    PrepareStorage();
                    break;
                }
                catch (Exception ex)
                {
                    if (MessageBox.Show("存储位置暂不可用，数据已保留。恢复目录或磁盘后请重试。\n" +
                                            ex.Message + "\n位置记录：" + Locator,
                                        "Vellnib", MessageBoxButtons.RetryCancel,
                                        MessageBoxIcon.Warning) == DialogResult.Retry)
                        continue;
                    Environment.Exit(2);
                    return;
                }
            }
            MainForm = new WorkspaceWindow(CommandLineArgs.ToArray());
        }
        protected override void OnStartupNextInstance(StartupNextInstanceEventArgs e)
        {
            var target = WorkspaceWindow.LastActive;
            if (target == null || target.IsDisposed)
                target = Application.OpenForms.OfType<WorkspaceWindow>().FirstOrDefault();
            if (target != null)
            {
                e.BringToForeground = false;
                target.Receive(e.CommandLine.ToArray());
            }
        }
    }
}
