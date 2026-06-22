using OSLab1.Command;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace OSLab1.ViewModel
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private MainWindow? _mainWindow;
        private CancellationTokenSource _cancelToken = new CancellationTokenSource();

        private string _filePath = string.Empty;
        private string _searchWord = string.Empty;
        private string _resultMessage = "Введите путь к файлу и слово для поиска";
        private bool _isProcessing;

        public MainViewModel(MainWindow mainWindow)
        {
            _mainWindow = mainWindow;
        }

        #region Properties
        public string FilePath
        {
            get => _filePath;
            set
            {
                _filePath = value;
                OnPropertyChanged();
            }
        }

        public string SearchWord
        {
            get => _searchWord;
            set
            {
                _searchWord = value;
                OnPropertyChanged();
            }
        }

        public string ResultMessage
        {
            get => _resultMessage;
            set
            {
                _resultMessage = value;
                OnPropertyChanged();
            }
        }

        public bool IsProcessing
        {
            get => _isProcessing;
            set
            {
                _isProcessing = value;
                OnPropertyChanged();
                // Принудительно обновляем состояние команд
                CommandManager.InvalidateRequerySuggested();
            }
        }
        #endregion

        #region Commands
        private RelayCommand? _searchCommand;
        public RelayCommand SearchCommand
        {
            get
            {
                return _searchCommand ??= new RelayCommand(
                    obj => Task.Factory.StartNew(() => CountWords()),
                    obj => !IsProcessing
                           && !string.IsNullOrWhiteSpace(FilePath)
                           && !string.IsNullOrWhiteSpace(SearchWord));
            }
        }

        private RelayCommand? _cancelCommand;
        public RelayCommand CancelCommand
        {
            get
            {
                return _cancelCommand ??= new RelayCommand(
                    obj => _cancelToken.Cancel(),
                    obj => IsProcessing);
            }
        }

        private RelayCommand? _browseCommand;
        public RelayCommand BrowseCommand
        {
            get
            {
                return _browseCommand ??= new RelayCommand(
                    obj => BrowseFile(),
                    obj => !IsProcessing);
            }
        }
        #endregion

        #region Methods
        private void BrowseFile()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
                Title = "Выберите файл для анализа"
            };

            if (dialog.ShowDialog() == true)
            {
                FilePath = dialog.FileName;
            }
        }

        private void CountWords()
        {
            if (!File.Exists(FilePath))
            {
                UpdateUI(() => ResultMessage = "Ошибка: указанный файл не существует!");
                return;
            }

            IsProcessing = true;
            _cancelToken = new CancellationTokenSource();
            UpdateUI(() => _mainWindow!.Title = "Идёт поиск...");

            try
            {
                int totalCount = 0;
                // \b — граница слова, Regex.Escape — экранирует спецсимволы в слове
                string pattern = $@"\b{Regex.Escape(SearchWord)}\b";
                Regex regex = new Regex(pattern, RegexOptions.IgnoreCase);

                // Читаем файл построчно — работает даже с большими файлами
                using (var reader = new StreamReader(FilePath))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        _cancelToken.Token.ThrowIfCancellationRequested();

                        totalCount += regex.Matches(line).Count;
                    }
                }

                UpdateUI(() => ResultMessage = $"Найдено вхождений слова \"{SearchWord}\": {totalCount}");
            }
            catch (OperationCanceledException)
            {
                UpdateUI(() => ResultMessage = "Операция была отменена пользователем.");
            }
            catch (Exception ex)
            {
                UpdateUI(() => ResultMessage = $"Ошибка при обработке: {ex.Message}");
            }
            finally
            {
                IsProcessing = false;
                UpdateUI(() => _mainWindow!.Title = "Поиск слов в файле");
            }
        }

        private void UpdateUI(Action action)
        {
            _mainWindow?.Dispatcher?.Invoke(action);
        }
        #endregion

        #region INotifyPropertyChanged
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion
    }
}