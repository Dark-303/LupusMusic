using LupusMusic.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Windows.Media.Playlists;

namespace LupusMusic.Services
{
    internal class ManagementService
    {
        private Logger _logger;
        private List<Song> _playlist;
        private Song _current;
        private RepeatMode _repeatMode;
        private int _index;

        public enum RepeatMode 
        { 
            Off, 
            Playlist, 
            Song 
        }

        public ManagementService(List<Song> playlist)
        {
            _playlist = playlist;
            _logger = new Logger("ManagementService");
            _index = 0;
            if (_playlist.Count > 0)
            {
                _current = _playlist[_index];
            }
            else
            {
                _current = new Song();
            }
            _repeatMode = RepeatMode.Off;
        }

        public async Task SetRepeatMode(RepeatMode repeatMode)
        {
            Task repeatTask = Task.Run(() => { _repeatMode = repeatMode; });
            await _logger.Log($"Changing repeat mode to {repeatMode}", repeatTask);
            if (!_logger.isOkay())
            {
                throw new Exception("Repeat mode failed to change");
            }
        }

        public async Task<RepeatMode> GetRepeatMode()
        {
            return _repeatMode;
        }

        public async Task<Song> GetCurrentSong()
        {
            return _current;
        }

        public async Task<Song> GetSong(string songId)
        {
            int i = _playlist.FindIndex(s => s.Id == songId);
            _index = i < 0 ? _index : i;
            _current = _playlist[_index];
            return _current;
        }

        public async Task<List<Song>> GetPlaylist()
        {
            return _playlist;
        }

        public async Task<Song?> GetNextSong()
        {
            Task<Song?> nextSongTask = Task.Run(() =>
            {
                switch (_repeatMode)
                {
                    case RepeatMode.Off:
                        if (_index >= _playlist.Count - 1)
                        {
                            return null;
                        }
                        else
                        {
                            _index++;
                            _current = _playlist[_index];
                            return _current;
                        }
                    case RepeatMode.Playlist:
                        if (_index >= _playlist.Count - 1)
                        {
                            _index = 0;
                            _current = _playlist[_index];
                            return _current;
                        }
                        else
                        {
                            _index++;
                            _current = _playlist[_index];
                            return _current;
                        }
                    case RepeatMode.Song:
                        return _current;
                    default:
                        throw new Exception("Unknown repeat mode");
                }
            });

            await _logger.Log("Getting next song", nextSongTask);
            if (!_logger.isOkay())
            {
                throw new Exception("Failed to get next song");
            }
            return await nextSongTask;
        }

        public async Task<Song> GetPreviousSong()
        {
            Task<Song> prevSongTask = Task.Run(() =>
            {
                switch (_repeatMode)
                {
                    case RepeatMode.Off:
                        if (_index <= 0)
                        {
                            return _current;
                        }
                        else
                        {
                            _index--;
                            _current = _playlist[_index];
                            return _current;
                        }
                    case RepeatMode.Playlist:
                        if (_index <= 0)
                        {
                            _index = _playlist.Count - 1;
                            _current = _playlist[_index];
                            return _current;
                        }
                        else
                        {
                            _index--;
                            _current = _playlist[_index];
                            return _current;
                        }
                    case RepeatMode.Song:
                        return _current;
                    default:
                        throw new Exception("Unknown repeat mode");
                }
            });

            await _logger.Log("Getting previous song", prevSongTask);
            if (!_logger.isOkay())
            {
                throw new Exception("Failed to get previous song");
            }
            return await prevSongTask;
        }

        public async Task RemoveSong(Song song)
        {
            if (song.Equals(_current))
            {
                if (_playlist.Count <= 1)
                {
                    Song s = new Song();
                    s.Title = "Empty Playlist";
                    _playlist.Add(s);
                    _current = s;
                    _index = 0;
                }
                else if (_index >= _playlist.Count - 1 && _index > 0)
                {
                    await GetPreviousSong();
                }
                else if (_index >= 0)
                {
                    await GetNextSong();
                }
            }

            int i = _playlist.IndexOf(song);
            _playlist.Remove(song);

            if (song.Equals(_current))
            {
                _index = _playlist.IndexOf(_current);
            }
            else
            {
                if (i < _index && _index > 0)
                {
                    _index--;
                }
            }
        }

        public Logger GetLogger()
        {
            return _logger;
        }
    }
}
