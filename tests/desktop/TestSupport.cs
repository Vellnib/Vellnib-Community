using System.IO;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    static int cancelPromptCount;
    async Task Until(Func<bool> ok, string stage)
    {
        for (int tick = 0; tick < 150; tick++)
        {
            if (ok())
                return;
            await Task.Delay(80);
        }
        throw new Exception("timeout " + stage);
    }
    async Task CheckJS(EditorTab t, string expr, string stage)
    {
        for (int i = 0; i < 70; i++)
        {
            if ("true" == await t.editorPage.ExecuteScriptAsync("!!(" + expr + ")"))
            {
                File.AppendAllText(log, stage + "\n");
                return;
            }
            await Task.Delay(80);
        }
        throw new Exception(stage);
    }
}
