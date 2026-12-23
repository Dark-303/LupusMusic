using LupusMusic.Models;
using LupusMusic.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace LupusMusic.Services
{
    internal class ServiceControl
    {
        private Logger _logger = new Logger("ServiceControl");
        private LibraryService _libraryS = new LibraryService();
        private SongService _songS = new SongService();
        private BuilderService _buildS = new BuilderService();
        private ManagementService _manageS = new ManagementService(new List<Song>());
        private bool _isBooted = false;

        public async Task StartSystem()
        {
            Dictionary<string, string> rawJson = new Dictionary<string, string>();
            List<Song> playlist = new List<Song>();
            int e = 0;
            while (e < 3)
            {
                try
                {
                    Task<Dictionary<string, string>> libraryTask = _libraryS.LoadLibraryAsync();
                    await _logger.Log("Loading Library", libraryTask);
                    if (!_logger.isOkay() || !_libraryS.GetLogger().isOkay())
                    {
                        throw new Exception("Library failed to load");
                    }
                    rawJson = await libraryTask;
                    Debug.WriteLine(_libraryS.GetLogger().GetMostRecentFail());
                    break;
                }
                catch
                {
                    Debug.WriteLine(_libraryS.GetLogger().GetMostRecentFail());
                    e++;
                }
            }

            if (e >= 3) throw new Exception("Raw json is empty. Library failed to load");

            e = 0;
            while (e < 3)
            {
                try
                {
                    Task<List<Song>> songTask = _songS.LoadSongs(_libraryS, rawJson);
                    await _logger.Log("Loading Songs", songTask);
                    if (!_logger.isOkay() || !_songS.GetLogger().isOkay())
                    {
                        throw new Exception("Songs failed to load");
                    }
                    playlist = await songTask;
                    Debug.WriteLine(_songS.GetLogger().GetMostRecentFail());
                    break;
                }
                catch
                {
                    Debug.WriteLine(_songS.GetLogger().GetMostRecentFail());
                    e++;
                }
            }

            if (e >= 3) throw new Exception("Playlist is empty. Library failed to load");

            if(playlist.Count <= 0)
            {
                //throw new Exception("Playlist is empty");
                Song s = new Song();
                s.Title = "Empty Playlist";
                playlist.Add(s);
            }

            _manageS = new ManagementService(playlist);
            _isBooted = true;
            _logger.LogMsg("System is Booted");
        }

        public async Task SetRepeatMode(ManagementService.RepeatMode mode)
        {
            Task repeatTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return;
                }
                else
                {
                    await _manageS.SetRepeatMode(mode);
                }
            });
            await _logger.Log("Changing repeat mode", repeatTask);
            if (!_logger.isOkay() || !_manageS.GetLogger().isOkay())
            {
                throw new Exception("Failed to change repeat mode");
            }
        }

        public async Task<ManagementService.RepeatMode> GetRepeatMode()
        {
            Task<ManagementService.RepeatMode> repeatTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return ManagementService.RepeatMode.Off;
                }
                else
                {
                    return await _manageS.GetRepeatMode();
                }
            });
            await _logger.Log("Fetching repeat mode", repeatTask);
            if (!_logger.isOkay() || !_manageS.GetLogger().isOkay())
            {
                throw new Exception("Failed to fetch repeat mode");
            }
            return await repeatTask;
        }

        public async Task<Song> GetCurrentSong()
        {
            Task<Song> songTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return new Song();
                }
                else
                {
                    return await _manageS.GetCurrentSong();
                }
            });
            await _logger.Log("Getting current song", songTask);
            if (!_logger.isOkay() || !_manageS.GetLogger().isOkay())
            {
                throw new Exception("Failed to get current song");
            }
            return await songTask;
        }

        public async Task<Song> GetSong(string songId)
        {
            Task<Song> songTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return new Song();
                }
                else
                {
                    return await _manageS.GetSong(songId);
                }
            });
            await _logger.Log($"Getting song {songId}", songTask);
            if (!_logger.isOkay() || !_manageS.GetLogger().isOkay())
            {
                throw new Exception("Failed to get song");
            }
            return await songTask;
        }

        public async Task<Song?> GetNextSong()
        {
            Task<Song?> nextSongTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return new Song();
                }
                else
                {
                    return await _manageS.GetNextSong();
                }
            });
            await _logger.Log("Getting next song", nextSongTask);
            if (!_logger.isOkay() || !_manageS.GetLogger().isOkay())
            {
                throw new Exception("Failed to get next song");
            }
            return await nextSongTask;
        }

        public async Task<Song> GetPreviousSong()
        {
            Task<Song> prevSongTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return new Song();
                }
                else
                {
                    return await _manageS.GetPreviousSong();
                }
            });
            await _logger.Log("Getting previous song", prevSongTask);
            if (!_logger.isOkay() || !_manageS.GetLogger().isOkay())
            {
                throw new Exception("Failed to get previous song");
            }
            return await prevSongTask;
        }

        public async Task<List<Song>> GetPlaylist()
        {
            Task<List<Song>> playlistTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return new List<Song>();
                }
                else
                {
                    return await _manageS.GetPlaylist();
                }
            });
            await _logger.Log("Getting playlist", playlistTask);
            if (!_logger.isOkay() || !_manageS.GetLogger().isOkay())
            {
                throw new Exception("Failed to get playlist");
            }
            return await playlistTask;
        }

        public async Task DeleteSong(Song song)
        {
            Task deleteTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return;
                }
                else
                {
                    if (song.Title == "Empty Playlist" && song.Id == "sError")
                    {
                        return;
                    } else {
                        await _libraryS.DeleteDirectory(song.Id);
                        return;
                    }
                }
            });
            await _logger.Log("Deleting song", deleteTask);
            if (!_logger.isOkay() || !_libraryS.GetLogger().isOkay())
            {
                throw new Exception("Failed to delete song");
            }

            Task removeTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return;
                }
                else
                {
                    if (song.Title == "Empty Playlist" && song.Id == "sError")
                    {
                        return;
                    }
                    else
                    {
                        await _manageS.RemoveSong(song);
                        return;
                    }
                }
            });
            await _logger.Log("Removing song from playlist", removeTask);
            if (!_logger.isOkay() || !_manageS.GetLogger().isOkay())
            {
                throw new Exception("Failed to remove song");
            }
            return;
        }

        public async Task<Song> EditSong(Song s, string title, string artist, string album, string? sound, string? cover, Dictionary<string, string> lyricFiles)
        {
            Task<Song> editTask = Task.Run(async () =>
            {
                if (!_isBooted)
                {
                    return new Song();
                }
                else
                {
                    return await _buildS.EditSong(_libraryS, s, title, artist, album, sound, cover, lyricFiles);
                }
            });
            await _logger.Log("Editing song", editTask);
            if (!_logger.isOkay() || !_buildS.GetLogger().isOkay())
            {
                Debug.WriteLine($"BuildService Failure: {_buildS.GetLogger().GetMostRecentFail()}");
                Debug.WriteLine($"Service control logger: {_logger.GetMostRecentFail()}");
                throw new Exception("Failed to edit song");
            }
            return await editTask;
        }

        public bool IsBooted()
        {
            return _isBooted;
        }
    }
}
