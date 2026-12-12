using System;
using System.IO;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Debug;

namespace LTMessages.UI
{
    /// <summary>Runs file operations and tells the user when they fail.</summary>
    internal static class StoreGuard
    {
        private static readonly Logger Logger = Logger.GetLogger(typeof(StoreGuard));

        public static bool Try(string folder, string action, Action operation)
        {
            try
            {
                operation();
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                Logger.Warn(ex, "Access denied while trying to {action}", action);
                Contingency.NotifyFileSaveAccessDenied(folder, action);
            }
            catch (IOException ex)
            {
                // Environmental problems are warnings so they do not flood the Blish HUD error reports.
                Logger.Warn(ex, "Could not {action}", action);
                ScreenNotification.ShowNotification($"LT Messages: Could not {action}. See the log for details.",
                                                    ScreenNotification.NotificationType.Error);
            }

            return false;
        }
    }
}
