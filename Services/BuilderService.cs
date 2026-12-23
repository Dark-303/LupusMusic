using LupusMusic.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Windows.Storage;

namespace LupusMusic.Services
{
    internal class BuilderService
    {
        private readonly Logger _logger = new Logger("BuilderService");

        public async Task<Song> EditSong(LibraryService l, Song s, string title, string artist, string album, string? sound, string? cover, Dictionary<string, string> lyricFiles)
        {
            // note to self lyrics is (language, new lyric path)
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(artist) || string.IsNullOrWhiteSpace(album))
            {
                throw new ArgumentException("Title, artist, or album name is missing.");
            }

            if (string.IsNullOrWhiteSpace(sound) || string.IsNullOrWhiteSpace(cover))
            {
                throw new ArgumentException("Sound or cover path is missing.");
            }

            string id = s.Id;
            string coverFile = $"cover{Path.GetExtension(cover).ToLower()}";

            if (!string.IsNullOrEmpty(cover))
            {
                if (Path.GetExtension(s.Cover).ToLower() != Path.GetExtension(cover).ToLower())
                {
                    Task deleteTask = l.DeleteFile(id, s.Cover);
                    await _logger.Log("Deleting cover file", deleteTask);
                    if (!_logger.isOkay())
                    {
                        throw new Exception("Failed to delete cover file");
                    }
                }
            }

            Dictionary<string, string> lyricMap = new Dictionary<string, string>();
            foreach (var entry in lyricFiles)
            {
                string lang = entry.Key.Replace(" ", "");
                lyricMap.Add(entry.Key, $"lyrics{lang}.txt");
            }

            var metadata = new
            {
                Id = id,
                Title = title,
                Artist = artist,
                Album = album,
                Cover = coverFile,
                LyricFiles = lyricMap
            };

            Task<string> jsonTask = Task.Run(() =>
            {
                return JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true });
            });
            await _logger.Log("Serializing json", jsonTask);
            if (!_logger.isOkay())
            {
                throw new Exception("Failed to serialize json");
            }

            string json = await jsonTask;

            Task saveMetaTask = l.SaveTextFile(id, "metadata.json", json);
            await _logger.Log("Saving json", saveMetaTask);
            if (!_logger.isOkay())
            {
                throw new Exception("Failed to save json");
            }

            Task copySoundTask = l.CopyFile(sound, id, "track.mp3");
            await _logger.Log("Copying .mp3", copySoundTask);
            if (!_logger.isOkay())
            {
                throw new Exception("Failed to copy .mp3");
            }

            Task copyCoverTask = l.CopyFile(cover, id, coverFile);
            await _logger.Log("Copying cover image", copyCoverTask);
            if (!_logger.isOkay())
            {
                throw new Exception("Failed to copy cover image");
            }

            Dictionary<string, string> lyrics = new Dictionary<string, string>();

            foreach (KeyValuePair<string, string> file in lyricFiles)
            {
                string fileName = lyricMap[file.Key];
                bool isInLib = file.Value.Contains(Path.Combine(ApplicationData.Current.LocalFolder.Path, "LupusMusic", "MusicLibrary"), StringComparison.OrdinalIgnoreCase)
                           || file.Value.Equals(fileName, StringComparison.OrdinalIgnoreCase);
                if (!isInLib)
                {
                    Task copyLyricTask = l.CopyFile(file.Value, id, fileName);
                    await _logger.Log($"Copying lyrics for {file.Key}", copyLyricTask);
                    if (!_logger.isOkay())
                    {
                        throw new Exception($"Failed to copy lyrics for {file.Key}");
                    }
                }
                else
                {
                    _logger.LogMsg("Lyrics already in library");
                }

                Task<string> lyricTask = l.LoadFile(id, fileName);
                await _logger.Log($"Getting lyrics from {fileName}", lyricTask);
                if (!_logger.isOkay())
                {
                    throw new Exception("Failed to get lyrics");
                }
                lyrics[file.Key] = await lyricTask;
            }

            s.Title = title;
            s.Artist = artist;
            s.Album = album;
            s.Cover = coverFile;
            s.LyricFiles = lyricMap;
            s.Lyrics = lyrics;

            return s;
        }

        public Logger GetLogger()
        {
            return _logger;
        }
    }
}
