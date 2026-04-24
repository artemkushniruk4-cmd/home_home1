using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace home_home1
{
    public partial class MainWindow : Window
    {
        public ObservableCollection<DownloadItem> Downloads { get; set; } = new ObservableCollection<DownloadItem>();

        public MainWindow()
        {
            InitializeComponent();
            dgDownloads.ItemsSource = Downloads; 
        }

        private async void btnDownload_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUrl.Text))
            {
                MessageBox.Show("Будь ласка, введіть URL!");
                return;
            }

            var newItem = new DownloadItem
            {
                Url = txtUrl.Text,
                SavePath = txtPath.Text,
                FileName = Path.GetFileName(txtPath.Text),
                Tags = txtTags.Text.Split(',').Select(t => t.Trim()).Where(t => !string.IsNullOrEmpty(t)).ToList(),
                Status = "Активне"
            };

            Downloads.Add(newItem);
            await StartDownload(newItem);
        }

        private async Task StartDownload(DownloadItem item)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    item.Cts = new CancellationTokenSource();
                    var response = await client.GetAsync(item.Url, HttpCompletionOption.ResponseHeadersRead, item.Cts.Token);

                    using (var fs = new FileStream(item.SavePath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true))
                    {
                        await response.Content.CopyToAsync(fs);
                    }
                    item.Status = "Вдало";
                }
            }
            catch (OperationCanceledException)
            {
                item.Status = "Зупинено";
            }
            catch (Exception ex)
            {
                item.Status = "Помилка";
                MessageBox.Show($"Помилка завантаження: {ex.Message}");
            }

            dgDownloads.Items.Refresh(); 
        }

        private void btnPause_Click(object sender, RoutedEventArgs e)
        {
            if (dgDownloads.SelectedItem is DownloadItem selected)
            {
                selected.IsPaused = !selected.IsPaused;
                selected.Status = selected.IsPaused ? "Пауза" : "Активне";
                dgDownloads.Items.Refresh();
            }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgDownloads.SelectedItem is DownloadItem selected)
            {
                selected.Cts?.Cancel(); 

                try
                {
                    if (File.Exists(selected.SavePath)) File.Delete(selected.SavePath);
                }
                catch { }

                Downloads.Remove(selected);
            }
        }

        private void btnOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (dgDownloads.SelectedItem is DownloadItem selected)
            {
                if (File.Exists(selected.SavePath))
                {
                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{selected.SavePath}\"");
                }
                else
                {
                    MessageBox.Show("Файл не знайдено на диску.");
                }
            }
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filter = txtSearch.Text.ToLower();
            if (string.IsNullOrEmpty(filter))
            {
                dgDownloads.ItemsSource = Downloads;
            }
            else
            {
                dgDownloads.ItemsSource = Downloads.Where(d =>
                    d.TagsString.ToLower().Contains(filter) ||
                    d.FileName.ToLower().Contains(filter)).ToList();
            }
        }
    }

    public class DownloadItem
    {
        public string FileName { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string SavePath { get; set; } = string.Empty;
        public string Status { get; set; } = "Очікування";
        public List<string> Tags { get; set; } = new List<string>();
        public string TagsString => string.Join(", ", Tags);
        public bool IsPaused { get; set; }
        public CancellationTokenSource? Cts { get; set; }
    }
}
