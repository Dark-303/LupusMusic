using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.Storage;

public class Song
{
    private static readonly string LibraryPath = Path.Combine(ApplicationData.Current.LocalFolder.Path, "LupusMusic", "MusicLibrary");

    // Metadata
    public string Id { get; set; } = "sError";
    public string Title { get; set; } = "Unknown";
    public string Artist { get; set; } = "Unknown";
    public string Album { get; set; } = "Unknown";
    public string Cover { get; set; } = "cover.png";
    public Dictionary<string, string> LyricFiles { get; set; } = new Dictionary<string, string>();

    // Assembled based on metadata
    public Dictionary<string, string> Lyrics { get; set; } = new Dictionary<string, string>();

    public Uri AudioPath => new Uri(Id != "sError" ? $"file:///{Path.Combine(LibraryPath, Id, "track.mp3").Replace('\\', '/')}" : $"ms-appx:///Assets/sError/track.mp3");
    public Uri CoverPath => new Uri(Id != "sError" ? $"file:///{Path.Combine(LibraryPath, Id, Cover).Replace('\\', '/')}" : $"ms-appx:///Assets/sError/cover.png");

    public KeyValuePair<string, string> GetLyrics(string primary, string secondary)
    {
        if (!string.IsNullOrEmpty(primary) && Lyrics.ContainsKey(primary))
        {
            return new KeyValuePair<string, string>(primary, Lyrics[primary]);
        } else if (!string.IsNullOrEmpty(secondary) && Lyrics.ContainsKey(secondary))
        {
            return new KeyValuePair<string, string>(secondary, Lyrics[secondary]);
        }
        string first = Lyrics.FirstOrDefault().Key;
        return !string.IsNullOrEmpty(first) ? new KeyValuePair<string, string>(first, Lyrics[first]) : new KeyValuePair<string,string>("Lyrics not available", "No lyrics found");
    }
}