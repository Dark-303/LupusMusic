using LupusMusic.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace LupusMusic.Services
{
    internal class SongService
    {
        private Logger _logger = new Logger("SongService");
        public async Task<List<Song>> LoadSongs(LibraryService l, Dictionary<string, string> jsonList)
        {
            List<Song> songs = new List<Song>();
            int count = 0;
            foreach(KeyValuePair<string, string> raw in jsonList)
            {
                count++;
                try
                {
                    Task<Song> songTask = Task.Run(() => { return JsonSerializer.Deserialize<Song>(raw.Value, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new Song(); });
                    await _logger.Log($"Parsing song for {raw.Key}", songTask);
                    if (!_logger.isOkay())
                    {
                        throw new Exception("Failed to parse song");
                    }
                    Song song = await songTask;
                    System.Diagnostics.Debug.WriteLine($"DEBUG: Folder: {raw.Key}, SongId from JSON: {song.Id}");

                    if (raw.Key != song.Id && song.Id != "sError")
                    {
                        throw new Exception("Id and folder do not match");
                    }

                    Dictionary<string, string> paths = song.LyricFiles;
                    foreach (KeyValuePair<string, string> path in paths)
                    {
                        Task<string> lyricTask = l.LoadFile(raw.Key, path.Value);
                        await _logger.Log($"Getting lyrics from {path.Value}", lyricTask);
                        if (!_logger.isOkay())
                        {
                            throw new Exception("Failed to get lyrics");
                        }
                        song.Lyrics[path.Key] = await lyricTask;
                    }
                    songs.Add(song);
                }
                catch (Exception ex)
                {
                    _logger.LogMsg($"[FAIL] Folder {raw.Key} failed because: {ex.Message}");
                    songs.Add(new Song());
                    _logger.SetIsOkay(true);
                    _logger.LogMsg("Okayed by SongService. Replaced error with new Song");
                }
            }
            if (count != songs.Count) 
            {
                throw new Exception("Number of entries did not match number of song");
            }
            return songs;
        }

        public Logger GetLogger()
        {
            return _logger;
        }
    }
}
