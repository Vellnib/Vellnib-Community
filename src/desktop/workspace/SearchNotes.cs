using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System;

partial class EditorTab
{
    async void SearchNotes(string query, string token)
    {
        int v = ++searchVersion;
        string[] snapshot = files;
        if (String.IsNullOrWhiteSpace(query))
            return;
        var hits = new List<object>();
        int skipped = 0;
        try
        {
            await Task.Run(() =>
                           {
                               for (int i = 0;
                                    i < snapshot.Length && hits.Count < 180 && v == searchVersion; i++)
                               {
                                   try
                                   {
                                       if (new FileInfo(snapshot[i]).Length > DocumentText.MaxBytes)
                                       {
                                           skipped++;
                                           continue;
                                       }
                                       int n = 0;
                                       foreach (string line in File.ReadLines(
                                                    snapshot[i], new UTF8Encoding(false, true)))
                                       {
                                           n++;
                                           int at = line.IndexOf(query, StringComparison.OrdinalIgnoreCase);
                                           if (at < 0)
                                               continue;
                                           int start = Math.Max(0, at - 25);
                                           hits.Add(new { id = i, line = n,
                                                          excerpt = line.Substring(
                                                              start, Math.Min(120, line.Length - start)) });
                                           if (hits.Count == 180)
                                               break;
                                       }
                                   }
                                   catch (UnauthorizedAccessException)
                                   {
                                       skipped++;
                                   }
                                   catch (IOException)
                                   {
                                       skipped++;
                                   }
                                   catch (DecoderFallbackException)
                                   {
                                       skipped++;
                                   }
                               }
                           });
            if (!closing && v == searchVersion)
                Send(new { type = "hits", token = token, hits = hits, skipped = skipped });
        }
        catch (Exception ex)
        {
            if (!closing)
                Error(ex);
        }
    }
}
