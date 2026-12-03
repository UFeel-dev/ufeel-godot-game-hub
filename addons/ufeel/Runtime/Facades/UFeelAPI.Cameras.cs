using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace UFeel
{
    public sealed partial class UFeelAPI
    {
        public static class Cameras
        {
            private const string CameraKey = "Camera";
            private const string HighResolutionKey = "CameraHighResolution";
            private const int HighWidth = 1280;
            private const int HighHeight = 720;

            /// <summary>Gets the selected camera identifier, null while the default camera is used.</summary>
            public static string? SelectedId => session?.SelectedCameraId;

            /// <summary>Gets whether the camera runs at 1280x720 in MJPG instead of its default size.</summary>
            public static bool IsHighResolution => UFeelPreferences.GetString(HighResolutionKey) == "1";

            public static Task<IReadOnlyList<CameraDevice>> GetAsync()
            {
                return session?.GetCamerasAsync() ?? Task.FromResult<IReadOnlyList<CameraDevice>>(Array.Empty<CameraDevice>());
            }

            /// <summary>Saves the choice for the next startups. Null selects the default camera. Call it from the main thread.</summary>
            /// <returns>False when the camera is no longer listed.</returns>
            public static async Task<bool> SelectAsync(string? id, bool highResolution)
            {
                if (session is null || DemoVideo != null || !await Apply(session, id, highResolution))
                    return false;

                if (string.IsNullOrEmpty(id))
                    UFeelPreferences.Remove(CameraKey);
                else
                    UFeelPreferences.SetString(CameraKey, id);

                UFeelPreferences.SetString(HighResolutionKey, highResolution ? "1" : "0");
                GD.Print($"Camera: {id ?? "default"}{(highResolution ? ", 1280x720 MJPG" : string.Empty)}");
                return true;
            }

            internal static async void Restore(UFeelSession running)
            {
                if (DemoVideo != null)
                    return;

                try
                {
                    string? id = UFeelPreferences.GetString(CameraKey);
                    if (id.Length == 0)
                        id = await AvoidInfrared(running);

                    if ((id != null || IsHighResolution) && !await Apply(running, id, IsHighResolution))
                        GD.PushWarning($"Saved camera \"{id}\" is unavailable.");
                }
                catch (OperationCanceledException)
                {
                }
                catch (InvalidOperationException exception)
                {
                    LogException(exception);
                }
            }

            private static Task<bool> Apply(UFeelSession running, string? id, bool highResolution)
            {
                return highResolution
                    ? running.SelectCameraAsync(id, HighWidth, HighHeight, CameraFormat.Mjpg)
                    : running.SelectCameraAsync(id);
            }

            private static async Task<string?> AvoidInfrared(UFeelSession running)
            {
                IReadOnlyList<CameraDevice> cameras = await running.GetCamerasAsync();
                if (!cameras.Any(camera => camera.IsDefault && camera.IsInfrared))
                    return null;

                foreach (CameraDevice camera in cameras)
                {
                    if (!camera.IsInfrared)
                        return camera.Id;
                }

                return null;
            }
        }
    }
}
