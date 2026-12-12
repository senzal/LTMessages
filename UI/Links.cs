using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Blish_HUD;

namespace LTMessages.UI
{
    internal static class Links
    {
        public const string Documentation = "https://senzall.com/ltmessages";
        public const string GitHub = "https://github.com/senzal/LTMessages";
        public const string KoFi = "https://ko-fi.com/senzall";

        private static readonly Logger Logger = Logger.GetLogger(typeof(Links));

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processId);

        public static void Open(string url)
        {
            try
            {
                // Lets the browser come to the front of the game.
                AllowSetForegroundWindow(-1);
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Failed to open {url}", url);
            }
        }
    }
}
