using LupusMusic.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Windows.Storage;

namespace LupusMusic.Services
{
    internal class LibraryService
    {
        private Logger _logger = new Logger("LibraryService");
        private IReadOnlyList<StorageFolder> _folders = new List<StorageFolder>();
        private string _libraryPath = Path.Combine(ApplicationData.Current.LocalFolder.Path, "LupusMusic", "MusicLibrary");

        public async Task<Dictionary<string, string>> LoadLibraryAsync()
        {

            if (!Directory.Exists(_libraryPath))
            {
                Directory.CreateDirectory(_libraryPath);
            }

            Dictionary<string, string> rawJson = new Dictionary<string, string>();
            Task<StorageFolder> musicFolderTask = StorageFolder.GetFolderFromPathAsync(_libraryPath).AsTask<StorageFolder>();
            await _logger.Log("Fetching MusicLibrary", musicFolderTask);
            if (!_logger.isOkay())
            {
                throw new Exception("[FATAL] Failed to fetch MusicLibrary");
            }
            StorageFolder musicFolder = await musicFolderTask;
            Task<IReadOnlyList<StorageFolder>> foldersTask = musicFolder.GetFoldersAsync().AsTask<IReadOnlyList<StorageFolder>>();
            await _logger.Log("Fetching folders from MusicLibrary", foldersTask);
            if (!_logger.isOkay())
            {
                throw new Exception("[FATAL] Failed to fetch folders");
            }
            _folders = await foldersTask;

            int count = 0;

            foreach (var folder in _folders)
            {
                count++;
                try
                {
                    string json = await LoadFile(folder.Name, "metadata.json");

                    if (string.IsNullOrEmpty(json))
                    {
                        throw new Exception("metadata.json returned null or empty");
                    }

                    rawJson.Add(folder.Name, json);
                }
                catch
                {
                    rawJson.Add(folder.Name, @"{ 
                                                ""Id"": ""sError"", 
                                                ""Title"": ""Error"", 
                                                ""Artist"": ""json could not be read"", 
                                                ""Album"": ""Error"",
                                                ""Cover"": ""cover.png"", 
                                                ""LyricFiles"": {
                                                    ""Error"": ""lyricsError.txt""
                                                } 
                                                }");
                }
                _logger.SetIsOkay(true);
                _logger.LogMsg("Okayed by LibraryService. Replaced error with sError");
            }
            if (count != rawJson.Count)
            {
                throw new Exception("Number of entries did not match number of folders");
            }
            return rawJson;
        }

        public async Task SaveTextFile(string folderName, string fileName, string s)
        {
            if (!Directory.Exists(Path.Combine(_libraryPath, folderName)))
            {
                Directory.CreateDirectory(Path.Combine(_libraryPath, folderName));
            }

            Task<StorageFolder> musicFolderTask = StorageFolder.GetFolderFromPathAsync(_libraryPath).AsTask<StorageFolder>();
            await _logger.Log("Fetching MusicLibrary", musicFolderTask);
            if (!_logger.isOkay())
            {
                throw new Exception("[FATAL] Failed to fetch MusicLibrary");
            }
            StorageFolder musicFolder = await musicFolderTask;
            Task<IReadOnlyList<StorageFolder>> foldersTask = musicFolder.GetFoldersAsync().AsTask<IReadOnlyList<StorageFolder>>();
            await _logger.Log("Fetching folders from MusicLibrary", foldersTask);
            if (!_logger.isOkay())
            {
                throw new Exception("[FATAL] Failed to fetch folders");
            }
            _folders = await foldersTask;

            StorageFolder? folder = _folders.FirstOrDefault(f => f.Name == folderName);
            if (folder == null)
            {
                throw new Exception($"Folder {folderName} not found. Can't read {fileName}.");
            }
            Task writeTask = File.WriteAllTextAsync(Path.Combine(_libraryPath, folderName, fileName), s);
            await _logger.Log($"Saving {fileName} for folder {folderName}", writeTask);
            if (!_logger.isOkay())
            {
                throw new Exception($"Failed to save {fileName}");
            }
        }

        public async Task DeleteFile(string folderName, string fileName)
        {
            StorageFolder? folder = _folders.FirstOrDefault(f => f.Name == folderName);
            if (folder == null)
            {
                //throw new Exception($"Folder {folderName} not found. Can't delete {fileName}.");
                _logger.LogMsg($"{folderName} does not exist");
                return;
            }

            string path = Path.Combine(_libraryPath, folderName, fileName);

            Task deleteTask = Task.Run(() =>
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                else
                {
                    _logger.LogMsg($"File does not exist in {folderName}");
                }
            });

            await _logger.Log($"Deleting file {fileName} from {folderName}", deleteTask);
            if (!_logger.isOkay())
            {
                throw new Exception($"Failed to delete file: {fileName}");
            }
        }

        public async Task DeleteDirectory(string folderName)
        {
            StorageFolder? folder = _folders.FirstOrDefault(f => f.Name == folderName);
            if (folder == null)
            {
                throw new Exception($"Folder {folderName} not found");
            }

            string path = Path.Combine(_libraryPath, folderName);

            Task deleteTask = Task.Run(() =>
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            });

            await _logger.Log($"Deleting {folderName}", deleteTask);
            if (!_logger.isOkay())
            {
                throw new Exception($"Failed to delete directory: {folderName}");
            }
        }

        public async Task CopyFile(string sourcePath, string folderName, string fileName)
        {
            if (!Directory.Exists(Path.Combine(_libraryPath, folderName)))
            {
                Directory.CreateDirectory(Path.Combine(_libraryPath, folderName));
            }

            Task<StorageFolder> musicFolderTask = StorageFolder.GetFolderFromPathAsync(_libraryPath).AsTask<StorageFolder>();
            await _logger.Log("Fetching MusicLibrary", musicFolderTask);
            if (!_logger.isOkay())
            {
                throw new Exception("[FATAL] Failed to fetch MusicLibrary");
            }
            StorageFolder musicFolder = await musicFolderTask;
            Task<IReadOnlyList<StorageFolder>> foldersTask = musicFolder.GetFoldersAsync().AsTask<IReadOnlyList<StorageFolder>>();
            await _logger.Log("Fetching folders from MusicLibrary", foldersTask);
            if (!_logger.isOkay())
            {
                throw new Exception("[FATAL] Failed to fetch folders");
            }
            _folders = await foldersTask;

            StorageFolder? folder = _folders.FirstOrDefault(f => f.Name == folderName);
            if (folder == null)
            {
                throw new Exception($"Folder {folderName} not found. Can't read {fileName}.");
            }

            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
            {
                throw new FileNotFoundException($"Source path tracking missing or inaccessible: '{sourcePath}'");
            }

            string target = Path.Combine(_libraryPath, folderName, fileName);
            if (sourcePath == target)
            {
                return;
            }
            Task copyTask = Task.Run(() =>
            {
                string trashPath = target + ".old";
                if (File.Exists(trashPath))
                {
                    try { File.Delete(trashPath); } catch { }
                }

                if (File.Exists(target))
                {
                    File.Move(target, trashPath);
                }

                using (FileStream sourceStream = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (FileStream targetStream = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
                {
                    sourceStream.CopyTo(targetStream);
                }
            });
            await _logger.Log($"Copying {sourcePath} to {target}", copyTask);
            if (!_logger.isOkay())
            {
                throw new Exception($"Failed to copy {sourcePath}");
            }
        }

        public async Task<string> LoadFile(string folderName, string fileName)
        {
            StorageFolder? folder = _folders.FirstOrDefault(f => f.Name == folderName);
            if (folder == null)
            {
                throw new Exception($"Folder {folderName} not found. Can't read {fileName}.");
            }
            Task<StorageFile> fileTask = folder.GetFileAsync(fileName).AsTask<StorageFile>();
            await _logger.Log($"Fetching {fileName} for folder {folderName}", fileTask);
            if (!_logger.isOkay())
            {
                throw new Exception($"Failed to fetch {fileName}");
            }
            StorageFile file = await fileTask;
            string fullPath = Path.Combine(folder.Path, fileName);
            Task<string> stringTask = File.ReadAllTextAsync(fullPath);
            await _logger.Log($"Reading {fileName} for folder {folderName}", stringTask);
            if (!_logger.isOkay())
            {
                throw new Exception($"Failed to read {fileName}");
            }
            return await stringTask;
        }

        public Logger GetLogger()
        {
            return _logger;
        }
    }
}