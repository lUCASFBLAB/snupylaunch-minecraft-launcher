using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;

namespace SnupyLaunch
{
    public partial class ModsWindow : Window
    {
        private readonly string _modsFolder;
        private readonly ObservableCollection<string> _mods = new();

        public ModsWindow()
        {
            InitializeComponent();
            _modsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft", "mods");
            ModsListBox.ItemsSource = _mods;
            LoadMods();
        }

        private void LoadMods()
        {
            _mods.Clear();
            if (!Directory.Exists(_modsFolder))
            {
                Directory.CreateDirectory(_modsFolder);
            }

            foreach (var file in Directory.GetFiles(_modsFolder, "*.jar"))
            {
                _mods.Add(Path.GetFileName(file));
            }
        }

        private void BtnRefreshMods_Click(object sender, RoutedEventArgs e)
        {
            LoadMods();
        }

        private void BtnAddMod_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "Mod JAR Files|*.jar|All Files|*.*";
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var dest = Path.Combine(_modsFolder, Path.GetFileName(dlg.FileName));
                    File.Copy(dlg.FileName, dest, overwrite: true);
                    LoadMods();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Falha ao adicionar mod:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnRemoveMod_Click(object sender, RoutedEventArgs e)
        {
            if (ModsListBox.SelectedItem == null)
            {
                MessageBox.Show("Selecione um mod para remover.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var selected = ModsListBox.SelectedItem.ToString();
            if (string.IsNullOrWhiteSpace(selected))
                return;

            var filePath = Path.Combine(_modsFolder, selected);
            if (File.Exists(filePath))
            {
                try
                {
                    File.Delete(filePath);
                    LoadMods();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Falha ao remover mod:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnOpenModsFolder_Click(object sender, RoutedEventArgs e)
        {
            if (!Directory.Exists(_modsFolder))
                Directory.CreateDirectory(_modsFolder);

            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(_modsFolder) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Falha ao abrir a pasta de mods:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
