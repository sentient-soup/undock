using System.Drawing;
using Windows.Media.Control;

namespace Undock.SystemInfo;

internal readonly record struct MediaStatus(
    string Title,
    string Artist,
    bool IsPlaying,
    bool HasSession);

internal static class MediaInfo
{
    private static GlobalSystemMediaTransportControlsSessionManager? _manager;
    private static Bitmap? _thumbnail;
    private static string _thumbKey = "";

    public static MediaStatus Query()
    {
        try
        {
            _manager ??= GlobalSystemMediaTransportControlsSessionManager.RequestAsync()
                .AsTask().GetAwaiter().GetResult();

            var session = _manager.GetCurrentSession();
            if (session == null)
                return default;

            var props = session.TryGetMediaPropertiesAsync()
                .AsTask().GetAwaiter().GetResult();

            var playback = session.GetPlaybackInfo();
            bool isPlaying = playback.PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

            // Cache thumbnail — only reload when track changes
            string key = $"{props.Title}|{props.Artist}";
            if (key != _thumbKey)
            {
                LoadThumbnail(props.Thumbnail, key);
            }

            return new MediaStatus(
                props.Title ?? "",
                props.Artist ?? "",
                isPlaying,
                true);
        }
        catch
        {
            return default;
        }
    }

    public static Bitmap? Thumbnail => _thumbnail;

    public static void PlayPause()
    {
        try
        {
            _manager?.GetCurrentSession()?
                .TryTogglePlayPauseAsync().AsTask().GetAwaiter().GetResult();
        }
        catch { }
    }

    public static void Next()
    {
        try
        {
            _manager?.GetCurrentSession()?
                .TrySkipNextAsync().AsTask().GetAwaiter().GetResult();
        }
        catch { }
    }

    public static void Previous()
    {
        try
        {
            _manager?.GetCurrentSession()?
                .TrySkipPreviousAsync().AsTask().GetAwaiter().GetResult();
        }
        catch { }
    }

    private static void LoadThumbnail(Windows.Storage.Streams.IRandomAccessStreamReference? streamRef, string key)
    {
        _thumbKey = key;

        if (streamRef == null)
        {
            _thumbnail?.Dispose();
            _thumbnail = null;
            return;
        }

        try
        {
            using var ras = streamRef.OpenReadAsync().AsTask().GetAwaiter().GetResult();
            using var netStream = ras.AsStreamForRead();
            // Copy to MemoryStream — Bitmap needs the stream to stay alive
            var ms = new MemoryStream();
            netStream.CopyTo(ms);
            ms.Position = 0;

            var old = _thumbnail;
            _thumbnail = new Bitmap(ms);
            old?.Dispose();
        }
        catch
        {
            _thumbnail?.Dispose();
            _thumbnail = null;
        }
    }
}
