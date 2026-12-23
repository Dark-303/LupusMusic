using LupusMusic.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace LupusMusic
{
    public sealed partial class MainWindow : Window
    {
        private ServiceControl _control;
        private DispatcherTimer _timer;
        private bool _isInitialBoot;
        private bool _pause = false;

        public MainWindow()
        {
            this.InitializeComponent();
            this.AppWindow.TitleBar.ExtendsContentIntoTitleBar = true;
            this.AppWindow.TitleBar.ButtonBackgroundColor = Microsoft.UI.Colors.Transparent;

            if (this.Content is FrameworkElement rootElement)
            {
                rootElement.RequestedTheme = AppSettings.IsDarkMode ? ElementTheme.Dark : ElementTheme.Light;
            }

            RectInt32 bounds = new RectInt32(250, 250, 2000, 1500);
            this.AppWindow.MoveAndResize(bounds);

            _control = new ServiceControl();
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(20);
            _timer.Tick += Timer_Tick;
            _isInitialBoot = true;
            VerticalVolume.Value = 100;
            MusicPlayer.MediaPlayer.Volume = 1.0;

            MusicPlayer.Loaded += (s, e) =>
            {
                MediaPlayer player = MusicPlayer.MediaPlayer;
                if (player == null) return;

                player.MediaEnded -= MediaPlayer_MediaEnded;
                player.MediaEnded += MediaPlayer_MediaEnded;

                player.MediaOpened -= MediaPlayer_MediaOpened;
                player.MediaOpened += MediaPlayer_MediaOpened;
            };
        }

        private async void MainWindow_Activated(object sender, WindowActivatedEventArgs args)
        {
            this.Activated -= MainWindow_Activated;

            try
            {
                await _control.StartSystem();
                List<Song> allSongs = await _control.GetPlaylist();
                RootNavigation.FooterMenuItems.Clear();

                ReloadLibrary(allSongs);

                NavigationViewItem libraryItem = new NavigationViewItem
                {
                    Content = "Manage Library",
                    Tag = "ManageLibraryAction",
                    Icon = new FontIcon { Glyph = "\uE8F1" }
                };
                RootNavigation.FooterMenuItems.Add(libraryItem);

                foreach (object key in Application.Current.Resources.Keys)
                {
                    Debug.WriteLine(key.ToString());
                }

                UpdateUI(await _control.GetCurrentSong());
                ToSong(await _control.GetCurrentSong());
            }
            catch (Exception ex)
            {
                Debug.WriteLine("BOOT ERROR: " + ex.Message);
            }
        }

        // Trigger Methods

        private async void RootNavigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (_control == null) return;
            if (args.IsSettingsSelected)
            {
                OpenSettingsDialog(sender);
            }
            else if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
            {
                if (tag == "ManageLibraryAction")
                {
                    await OpenLibraryManagerDialog();
                }
                else if (_control.IsBooted())
                {
                    UpdateUI(await _control.GetSong(tag));
                }
            }
        }

        private void Timer_Tick(object? sender, object? e)
        {
            UpdateSlider();
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (MusicPlayer.MediaPlayer.PlaybackSession.PlaybackState == MediaPlaybackState.Playing)
            {
                MusicPlayer.MediaPlayer.Pause();
                PlayIcon.Glyph = "\uF5B0";
                _timer.Stop();
            }
            else
            {
                MusicPlayer.MediaPlayer.Play();
                PlayIcon.Glyph = "\uF8AE";
                _timer.Start();
            }
        }

        private async void MediaPlayer_MediaEnded(MediaPlayer sender, object args)
        {
            if (_control == null) return;
            Song? next = await _control.GetNextSong();

            if (next != null)
            {
                this.DispatcherQueue.TryEnqueue(() =>
                {
                    UpdateUI(next);
                    ToSong(next);
                });
            }
        }

        private void MediaPlayer_MediaOpened(MediaPlayer sender, object args)
        {
            MediaPlaybackSession session = sender.PlaybackSession;
            TimeSpan duration = session.NaturalDuration;

            this.DispatcherQueue.TryEnqueue(() =>
            {
                TrackSlider.Minimum = 0;
                TrackSlider.Maximum = duration.TotalMilliseconds;
                TimeDisplay.Text = $"0:00 / {duration:m\\:ss}";

                if (_pause || _isInitialBoot)
                {
                    sender.Pause();
                    _isInitialBoot = false;
                    _timer.Stop();
                    PlayIcon.Glyph = "\uF5B0";
                    _pause = false; 
                }
                else
                {
                    sender.Play();
                    _timer.Start();
                    PlayIcon.Glyph = "\uF8AE";
                }
                UpdateSlider();
            });
        }

        private async void LoopStateButton_Click(object sender, RoutedEventArgs e)
        {
            if (_control == null) return;
            ManagementService.RepeatMode mode = await _control.GetRepeatMode();

            switch (mode)
            {
                case ManagementService.RepeatMode.Off:
                    LoopIcon.Glyph = "\uE8EE";
                    LoopIcon.Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemControlHighlightAccentBrush"];
                    LoopStatusText.Text = "Playlist";
                    await _control.SetRepeatMode(ManagementService.RepeatMode.Playlist);
                    break;
                case ManagementService.RepeatMode.Playlist:
                    LoopIcon.Glyph = "\uE1CA";
                    LoopStatusText.Text = "Song";
                    await _control.SetRepeatMode(ManagementService.RepeatMode.Song);
                    break;
                case ManagementService.RepeatMode.Song:
                    LoopIcon.Glyph = "\uE8EE";
                    LoopIcon.Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorPrimaryBrush"];
                    LoopStatusText.Text = "Off";
                    await _control.SetRepeatMode(ManagementService.RepeatMode.Off);
                    break;
            }
        }

        private void VolumeButton_Click(object sender, RoutedEventArgs e)
        {
            if (MusicPlayer != null)
            {
                VolumePopup.IsOpen = !VolumePopup.IsOpen;
            }
        }

        private async void LanguagePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_control == null || sender is not ComboBox combo) return;
            if (combo.SelectedItem is not ComboBoxItem item) return;

            string selectedLang = item.Content?.ToString() ?? "English";

            Song curr = await _control.GetCurrentSong();
            if (curr != null)
            {
                LyricsDisplay.Text = curr.GetLyrics(selectedLang, AppSettings.PrimaryLanguage).Value;
            }
        }

        private void TrackSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            var newPos = TimeSpan.FromMilliseconds(e.NewValue);
            var currentPos = MusicPlayer.MediaPlayer.PlaybackSession.Position;

            if (Math.Abs(newPos.TotalMilliseconds - currentPos.TotalMilliseconds) > 500)
            {
                MusicPlayer.MediaPlayer.PlaybackSession.Position = newPos;

                if (MusicPlayer.MediaPlayer.PlaybackSession.PlaybackState != MediaPlaybackState.Playing)
                {
                    var duration = MusicPlayer.MediaPlayer.PlaybackSession.NaturalDuration;
                    TimeDisplay.Text = $"{newPos:m\\:ss} / {duration:m\\:ss}";
                }
            }
        }

        private void VolumeSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            if (MusicPlayer?.MediaPlayer != null)
            {
                MusicPlayer.MediaPlayer.Volume = e.NewValue / 100.0;
            }
        }

        // Helper Methods (UI & Data)

        private void UpdateUI(Song song)
        {
            if (song == null) return;

            this.DispatcherQueue.TryEnqueue(() =>
            {
                _timer.Stop();

                MusicPlayer.Source = null;

                TrackSlider.Value = 0;

                TimeDisplay.Text = "0:00 / --:--";

                SongTitle.Text = song.Title;
                AlbumName.Text = song.Album;
                ArtistName.Text = song.Artist;
                BitmapImage cover = new BitmapImage();
                cover.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                cover.UriSource = song.CoverPath;
                AlbumArt.Source = cover;

                UpdateLyricsUI(song);

                MusicPlayer.Source = MediaSource.CreateFromUri(song.AudioPath);
            });
        }

        private void UpdateSlider()
        {
            MediaPlaybackSession? session = MusicPlayer.MediaPlayer?.PlaybackSession;
            if (session == null || session.NaturalDuration.TotalMilliseconds <= 0) return;

            TrackSlider.Value = session.Position.TotalMilliseconds;
            TimeDisplay.Text = $"{session.Position:m\\:ss} / {session.NaturalDuration:m\\:ss}";
        }

        private void UpdateLyricsUI(Song song)
        {
            LanguagePicker.SelectionChanged -= LanguagePicker_SelectionChanged;

            LanguagePicker.Items.Clear();
            KeyValuePair<string, string> lyrics = song.GetLyrics(AppSettings.PrimaryLanguage, AppSettings.SecondaryLanguage);
            ComboBoxItem keyOption = new ComboBoxItem { Content = lyrics.Key };

            foreach (string lang in song.Lyrics.Keys)
            {
                if (lang.Equals(lyrics.Key))
                {
                    LanguagePicker.Items.Add(keyOption);
                }
                else
                {
                    LanguagePicker.Items.Add(new ComboBoxItem { Content = lang });
                }
            }
            if (!LanguagePicker.Items.Contains(keyOption))
            {
                LanguagePicker.Items.Add(keyOption);
            }

            LanguagePicker.SelectedItem = keyOption;
            LyricsDisplay.Text = lyrics.Value;

            LanguagePicker.SelectionChanged += LanguagePicker_SelectionChanged;
        }

        private void ReloadLibrary(List<Song> songs)
        {
            RootNavigation.MenuItems.Clear();
            foreach (Song song in songs)
            {
                BitmapImage cover = new BitmapImage();
                cover.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                cover.UriSource = song.CoverPath;

                ImageIcon icon = new ImageIcon
                {
                    Source = cover,
                    Width = 300,
                    Height = 300
                };

                NavigationViewItem navItem = new NavigationViewItem
                {
                    Content = song.Title,
                    Tag = song.Id,
                    Icon = icon
                };
                RootNavigation.MenuItems.Add(navItem);
                navItem.MinHeight = 24;
                navItem.Resources["NavigationViewItemOnLeftIconBoxHeight"] = 24.0;
                navItem.Resources["NavigationViewItemOnLeftIconBoxWidth"] = 24.0;
                navItem.Resources["NavigationViewItemContentPresenterMargin"] = new Thickness(12, 0, 0, 0);
            }
        }

        private void ToSong(Song song)
        {
            RootNavigation.SelectionChanged -= RootNavigation_SelectionChanged;
            foreach (NavigationViewItem item in RootNavigation.MenuItems)
            {
                if (item.Tag != null && song.Id.Equals(item.Tag.ToString()))
                {
                    RootNavigation.SelectedItem = item;
                    break;
                }
            }
            RootNavigation.SelectionChanged += RootNavigation_SelectionChanged;
        }

        private async void OpenSettingsDialog(NavigationView sender)
        {
            StackPanel panel = new StackPanel { Spacing = 10, Padding = new Thickness(10) };

            ToggleSwitch themeToggle = new ToggleSwitch { Header = "Dark Mode", IsOn = AppSettings.IsDarkMode };

            ComboBox primaryLang = new ComboBox { Header = "Primary Language", HorizontalAlignment = HorizontalAlignment.Stretch };
            primaryLang.Items.Add("English"); primaryLang.Items.Add("Romaji"); primaryLang.Items.Add("Kanji");
            primaryLang.SelectedItem = AppSettings.PrimaryLanguage;

            ComboBox secondaryLang = new ComboBox { Header = "Secondary Language", HorizontalAlignment = HorizontalAlignment.Stretch };
            secondaryLang.Items.Add("English"); secondaryLang.Items.Add("Romaji"); secondaryLang.Items.Add("Kanji");
            secondaryLang.SelectedItem = AppSettings.SecondaryLanguage;

            panel.Children.Add(themeToggle);
            panel.Children.Add(primaryLang);
            panel.Children.Add(secondaryLang);

            ContentDialog settingsDialog = new ContentDialog
            {
                Title = "User Preferences",
                Content = panel,
                PrimaryButtonText = "Save",
                CloseButtonText = "Cancel",
                XamlRoot = this.Content.XamlRoot
            };

            if (await settingsDialog.ShowAsync() == ContentDialogResult.Primary)
            {
                AppSettings.IsDarkMode = themeToggle.IsOn;
                AppSettings.PrimaryLanguage = primaryLang.SelectedItem?.ToString() ?? "English";
                AppSettings.SecondaryLanguage = secondaryLang.SelectedItem?.ToString() ?? "Romaji";

                if (this.Content is FrameworkElement rootElement)
                {
                    rootElement.RequestedTheme = AppSettings.IsDarkMode ? ElementTheme.Dark : ElementTheme.Light;
                }
                UpdateLyricsUI(await _control.GetCurrentSong());
            }
            ToSong(await _control.GetCurrentSong());
        }

        private async Task OpenLibraryManagerDialog()
        {
            // 1. Root Container
            Grid listPanel = new Grid();
            listPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Add Button
            listPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // ScrollList

            ContentDialog managerDialog = new ContentDialog
            {
                Title = "Library Manager",
                Content = listPanel,
                CloseButtonText = "Close",
                XamlRoot = this.Content.XamlRoot,
                Width = 500,
                Height = 600
            };

            // 2. Add Song Button at the top
            Button addSongBtn = new Button
            {
                Content = "+ Add New Song",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 0, 0, 10)
            };
            addSongBtn.Click += (s, e) =>
            {
                managerDialog.Hide();
                ShowSongEditorForm(null); // Passing null means "Add Song"
            };
            Grid.SetRow(addSongBtn, 0);
            listPanel.Children.Add(addSongBtn);

            // 3. Scrollable list of current items
            ScrollViewer scrollViewer = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel songListStack = new StackPanel { Spacing = 8 };
            scrollViewer.Content = songListStack;
            Grid.SetRow(scrollViewer, 1);
            listPanel.Children.Add(scrollViewer);

            List<Song> currentLibrary = await _control.GetPlaylist();
            foreach (Song song in currentLibrary)
            {
                Grid row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                BitmapImage cover = new BitmapImage();
                cover.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                cover.UriSource = song.CoverPath;

                Image thumb = new Image { Source = cover, Width = 32, Height = 32 };
                Grid.SetColumn(thumb, 0);

                StackPanel labels = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                labels.Children.Add(new TextBlock { Text = song.Title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
                labels.Children.Add(new TextBlock { Text = song.Artist, FontSize = 12, Opacity = 0.7 });
                Grid.SetColumn(labels, 1);

                Button optionsBtn = new Button { Content = "···", Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
                MenuFlyout flyout = new MenuFlyout();
                MenuFlyoutItem editItem = new MenuFlyoutItem { Text = "Edit Song", Icon = new SymbolIcon(Symbol.Edit) };
                MenuFlyoutItem deleteItem = new MenuFlyoutItem { Text = "Delete Song", Icon = new SymbolIcon(Symbol.Delete) };

                editItem.Click += (s, e) =>
                {
                    managerDialog.Hide();
                    ShowSongEditorForm(song); // Passing the song means "Edit Song"
                };

                deleteItem.Click += async (s, e) =>
                {
                    await _control.DeleteSong(song);
                    songListStack.Children.Remove(row);
                    ReloadLibrary(await _control.GetPlaylist());
                    Song currentSong = await _control.GetCurrentSong();
                    _pause = true;
                    MusicPlayer.MediaPlayer.SetUriSource(currentSong.AudioPath);
                    UpdateUI(currentSong);
                };

                flyout.Items.Add(editItem);
                flyout.Items.Add(deleteItem);
                optionsBtn.Flyout = flyout;
                Grid.SetColumn(optionsBtn, 2);

                row.Children.Add(thumb);
                row.Children.Add(labels);
                row.Children.Add(optionsBtn);
                songListStack.Children.Add(row);
            }

            managerDialog.CloseButtonClick += async (senderDialog, eventArgs) =>
            {
                ToSong(await _control.GetCurrentSong());
            };

            await managerDialog.ShowAsync();
        }

        private async void ShowSongEditorForm(Song? targetSong)
        {
            bool isEditing = targetSong != null;
            bool wasPlaying = MusicPlayer.MediaPlayer.PlaybackSession.PlaybackState == MediaPlaybackState.Playing;
            _pause = !wasPlaying;
            TimeSpan currentPosition = MusicPlayer.MediaPlayer.PlaybackSession.Position;

            if (isEditing)
            {
                Debug.WriteLine($"wasPlaying: {wasPlaying}");
                MusicPlayer.MediaPlayer.SetUriSource(null);
            }

            TextBox titleBox = new TextBox { Header = "Title", Text = isEditing ? targetSong!.Title : "", HorizontalAlignment = HorizontalAlignment.Left, Width = 320, AcceptsReturn = false };
            TextBox artistBox = new TextBox { Header = "Artist", Text = isEditing ? targetSong!.Artist : "", HorizontalAlignment = HorizontalAlignment.Left, Width = 320, AcceptsReturn = false };
            TextBox albumBox = new TextBox { Header = "Album", Text = isEditing ? targetSong!.Album : "", HorizontalAlignment = HorizontalAlignment.Left, Width = 320, AcceptsReturn = false };

            TextBox soundPathBox = new TextBox { Header = "Audio File", IsReadOnly = true, Text = isEditing ? "[Default System Audio Track]" : "No file selected", Width = 320, HorizontalAlignment = HorizontalAlignment.Left, AcceptsReturn = false };
            TextBox coverPathBox = new TextBox { Header = "Cover Image", IsReadOnly = true, Text = isEditing ? "[Default System Cover Image]" : "No file selected", Width = 320, HorizontalAlignment = HorizontalAlignment.Left, AcceptsReturn = false };

            string realSoundPath = isEditing ? targetSong!.AudioPath.LocalPath : "";
            string realCoverPath = isEditing ? targetSong!.CoverPath.LocalPath : "";

            Dictionary<string, string> workingLyrics = isEditing && targetSong!.LyricFiles != null
                ? new Dictionary<string, string>(targetSong.LyricFiles)
                : new Dictionary<string, string>();

            Grid formLayout = new Grid { RowSpacing = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
            for (int i = 0; i < 8; i++) formLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid.SetRow(titleBox, 0); formLayout.Children.Add(titleBox);
            Grid.SetRow(artistBox, 1); formLayout.Children.Add(artistBox);
            Grid.SetRow(albumBox, 2); formLayout.Children.Add(albumBox);

            Grid audioGrid = new Grid { HorizontalAlignment = HorizontalAlignment.Left, MaxWidth = 450 };
            audioGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
            audioGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(soundPathBox, 0); audioGrid.Children.Add(soundPathBox);
            Button browseAudioBtn = new Button { Content = "Browse...", Margin = new Thickness(8, 24, 0, 0) };
            Grid.SetColumn(browseAudioBtn, 1); audioGrid.Children.Add(browseAudioBtn);
            Grid.SetRow(audioGrid, 3); formLayout.Children.Add(audioGrid);

            Grid coverGrid = new Grid { HorizontalAlignment = HorizontalAlignment.Left, MaxWidth = 450 };
            coverGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
            coverGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(coverPathBox, 0); coverGrid.Children.Add(coverPathBox);
            Button browseCoverBtn = new Button { Content = "Browse...", Margin = new Thickness(8, 24, 0, 0) };
            Grid.SetColumn(browseCoverBtn, 1); coverGrid.Children.Add(browseCoverBtn);
            Grid.SetRow(coverGrid, 4); formLayout.Children.Add(coverGrid);

            TextBlock lyricsHeader = new TextBlock { Text = "Lyric Translations", Margin = new Thickness(0, 12, 0, 0), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
            Grid.SetRow(lyricsHeader, 5); formLayout.Children.Add(lyricsHeader);

            StackPanel lyricEntriesContainer = new StackPanel { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Stretch };
            Grid.SetRow(lyricEntriesContainer, 6); formLayout.Children.Add(lyricEntriesContainer);

            Button addLyricBtn = new Button { Content = "+ Add Lyrics", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 12) };
            Grid.SetRow(addLyricBtn, 7); formLayout.Children.Add(addLyricBtn);

            // Track the inputs alongside their real local paths directly
            List<(TextBox LangInput, TextBox PathInput, Func<string> GetCurrentPath)> dynamicRowTrackers = new();

            Action<string, string> renderLyricRow = null!;
            renderLyricRow = (initialLangKey, initialFilePath) =>
            {
                Grid lyricRow = new Grid { Margin = new Thickness(0, 2, 0, 2), HorizontalAlignment = HorizontalAlignment.Left, MaxWidth = 410 };
                lyricRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
                lyricRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
                lyricRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                lyricRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                TextBox langBox = new TextBox { PlaceholderText = "Lang", Text = initialLangKey, HorizontalAlignment = HorizontalAlignment.Stretch, AcceptsReturn = false };
                Grid.SetColumn(langBox, 0); lyricRow.Children.Add(langBox);

                bool hasInitialFile = !string.IsNullOrEmpty(initialFilePath);
                TextBox pathBox = new TextBox { IsReadOnly = true, Margin = new Thickness(8, 0, 0, 0), Text = hasInitialFile ? $"[lyrics_{initialLangKey}.txt]" : "No file selected", HorizontalAlignment = HorizontalAlignment.Stretch, AcceptsReturn = false };
                Grid.SetColumn(pathBox, 1); lyricRow.Children.Add(pathBox);

                string localRealTxtPath = initialFilePath;
                string oldKey = initialLangKey;

                // Keep a direct reference to the path inside this row scope
                dynamicRowTrackers.Add((langBox, pathBox, () => localRealTxtPath));

                langBox.LostFocus += (s, e) =>
                {
                    if (string.IsNullOrEmpty(langBox.Text)) return;
                    if (!string.IsNullOrEmpty(oldKey) && workingLyrics.ContainsKey(oldKey))
                    {
                        workingLyrics.Remove(oldKey);
                    }
                    workingLyrics[langBox.Text] = localRealTxtPath;
                    oldKey = langBox.Text;
                };

                Button browseTxtBtn = new Button { Content = "Browse...", Margin = new Thickness(8, 0, 0, 0) };
                Grid.SetColumn(browseTxtBtn, 2); lyricRow.Children.Add(browseTxtBtn);

                browseTxtBtn.Click += async (s, e) =>
                {
                    var picker = new Windows.Storage.Pickers.FileOpenPicker();
                    WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
                    picker.FileTypeFilter.Add(".txt");
                    var file = await picker.PickSingleFileAsync();
                    if (file != null)
                    {
                        localRealTxtPath = file.Path;
                        pathBox.Text = file.Name;

                        if (!string.IsNullOrEmpty(langBox.Text))
                        {
                            workingLyrics[langBox.Text] = localRealTxtPath;
                        }
                    }
                };

                Button rowOptionsBtn = new Button { Content = "···", Margin = new Thickness(4, 0, 0, 0), Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
                MenuFlyout rowFlyout = new MenuFlyout();
                MenuFlyoutItem deleteLyricItem = new MenuFlyoutItem { Text = "Delete Lyrics", Icon = new SymbolIcon(Symbol.Delete) };

                deleteLyricItem.Click += (s, e) =>
                {
                    if (workingLyrics.ContainsKey(langBox.Text)) workingLyrics.Remove(langBox.Text);
                    if (!string.IsNullOrEmpty(oldKey) && workingLyrics.ContainsKey(oldKey)) workingLyrics.Remove(oldKey);

                    var trackingItem = dynamicRowTrackers.Find(t => t.LangInput == langBox);
                    if (trackingItem.LangInput != null) dynamicRowTrackers.Remove(trackingItem);

                    lyricEntriesContainer.Children.Remove(lyricRow);
                };

                rowFlyout.Items.Add(deleteLyricItem);
                rowOptionsBtn.Flyout = rowFlyout;
                Grid.SetColumn(rowOptionsBtn, 3); lyricRow.Children.Add(rowOptionsBtn);

                lyricEntriesContainer.Children.Add(lyricRow);
            };

            foreach (var lyricKvp in workingLyrics)
            {
                renderLyricRow(lyricKvp.Key, lyricKvp.Value);
            }

            addLyricBtn.Click += (s, e) => { renderLyricRow("", ""); };

            ScrollViewer modalScrollContainer = new ScrollViewer
            {
                Content = formLayout,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollMode = ScrollMode.Enabled,
                HorizontalScrollMode = ScrollMode.Disabled,
                Height = 420,
                MaxWidth = 460,
                Margin = new Thickness(0, 0, -15, 0)
            };

            ContentDialog editorDialog = new ContentDialog
            {
                Title = isEditing ? "Edit Track Properties" : "Add New Track",
                Content = modalScrollContainer,
                PrimaryButtonText = isEditing ? "Save Changes" : "Create Song",
                CloseButtonText = "Cancel",
                XamlRoot = this.Content.XamlRoot
            };

            if (editorDialog.Content is FrameworkElement dialogContent)
            {
                dialogContent.MinWidth = 500;
                dialogContent.Width = 500;
            }

            browseAudioBtn.Click += async (s, e) =>
            {
                var picker = new Windows.Storage.Pickers.FileOpenPicker();
                WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
                picker.FileTypeFilter.Add(".mp3");
                var file = await picker.PickSingleFileAsync();
                if (file != null)
                {
                    realSoundPath = file.Path;
                    soundPathBox.Text = file.Name;
                }
            };

            browseCoverBtn.Click += async (s, e) =>
            {
                var picker = new Windows.Storage.Pickers.FileOpenPicker();
                WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
                picker.FileTypeFilter.Add(".png"); picker.FileTypeFilter.Add(".jpg"); picker.FileTypeFilter.Add(".jpeg");
                var file = await picker.PickSingleFileAsync();
                if (file != null)
                {
                    realCoverPath = file.Path;
                    coverPathBox.Text = file.Name;
                }
            };

            editorDialog.PrimaryButtonClick += async (senderDialog, eventArgs) =>
            {
                eventArgs.Cancel = true;

                // Clear and rebuild cleanly on click using our tracking functions to guarantee no paths are lost
                workingLyrics.Clear();
                foreach (var tracker in dynamicRowTrackers)
                {
                    if (!string.IsNullOrWhiteSpace(tracker.LangInput.Text))
                    {
                        workingLyrics[tracker.LangInput.Text] = tracker.GetCurrentPath();
                    }
                }

                if (isEditing)
                {
                    Song s = await _control.EditSong(targetSong!, titleBox.Text, artistBox.Text, albumBox.Text, realSoundPath, realCoverPath, workingLyrics);
                    List<Song> p = await _control.GetPlaylist();
                    if (targetSong != null)
                    {
                        int n = p.IndexOf(targetSong);
                        p[n] = s;
                    }
                }
                else
                {
                    Song n = new Song();
                    List<Song> p = await _control.GetPlaylist();
                    string id = "s0001";
                    if (p.Count > 0)
                    {
                        string lastId = p[p.Count - 1].Id;
                        if (lastId != "sError")
                        {
                            string num = lastId.Substring(1);
                            if (int.TryParse(num, out int currentNumber))
                            {
                                int nextNumber = currentNumber + 1;
                                id = "s" + nextNumber.ToString("D4");
                            }
                        }
                    }
                    n.Id = id;
                    Song s = await _control.EditSong(n, titleBox.Text, artistBox.Text, albumBox.Text, realSoundPath, realCoverPath, workingLyrics);
                    p.Add(s);
                }

                Song c = await _control.GetCurrentSong();
                MusicPlayer.MediaPlayer.SetUriSource(c.AudioPath);
                MusicPlayer.MediaPlayer.Position = currentPosition;
               

                ReloadLibrary(await _control.GetPlaylist());

                editorDialog.Hide();
                await OpenLibraryManagerDialog();
            };

            editorDialog.CloseButtonClick += async (senderDialog, eventArgs) =>
            {
                //Song c = await _control.GetCurrentSong();
                //if (c != null && c.AudioPath != null)
                //{
                //    MusicPlayer.MediaPlayer.SetUriSource(c.AudioPath);
                //    MusicPlayer.MediaPlayer.Position = currentPosition;
                //    if (wasPlaying)
                //    {
                //        MusicPlayer.MediaPlayer.Play();
                //    }
                //}
                await OpenLibraryManagerDialog();
            };

            await editorDialog.ShowAsync();
        }
    }
}