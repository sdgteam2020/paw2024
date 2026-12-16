
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;

namespace swas.BAL.Utility
{
    public class Error
    {
        // NEW: Common lock object
        private static readonly object _errorFileLock = new object();

        public static int ExceptionHandle(string message)
        {
            lock (_errorFileLock)
            {
                try
                {
                    string docPath = Path.Combine(
                        AppContext.BaseDirectory, "Logs");

                    string filePath = Path.Combine(docPath, "Error.txt");

                    Directory.CreateDirectory(docPath);

                    List<string> lines = File.Exists(filePath)
                        ? File.ReadAllLines(filePath).ToList()
                        : new List<string>();

                    lines.Add("--------------------------------------------------");
                    lines.Add("Date : " + DateTime.Now.ToString());
                    lines.Add(message);

                    if (lines.Count > 900)
                    {
                        int startIndex = lines.Count - 900;
                        lines = lines.Skip(startIndex).ToList();
                    }

                    File.WriteAllLines(filePath, lines);

                    return 0;
                }
                catch (Exception ex)
                {
                    Trace.TraceError("Error logging failed: " + ex.Message);

                    return -1;
                }
            }
        }
    }
}
