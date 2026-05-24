using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace SnupyLaunch
{
    public partial class MainWindow : Window
    {
        private readonly HttpClient _http = new();
        private readonly AuthService _authService;
        private readonly UpdateService _updateService;
        private string? _latestDownloadUrl;
        private SettingsData _settings = new();

        public MainWindow()
        {
            InitializeComponent();
            LoadSettings();
            LoadVersions();

            var clientId = string.IsNullOrWhiteSpace(_settings.MicrosoftClientId)
                ? AuthService.DefaultClientId
                : _settings.MicrosoftClientId;
            _authService = new AuthService(clientId);
            _updateService = new UpdateService();
            AppVersionText.Text = $"v{AppVersion}";
        }

        private string AppVersion => Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "1.0.0";

        private void LoadSettings()
        {
            try
            {
                var file = Path.Combine(AppContext.BaseDirectory, "settings.json");
                if (File.Exists(file))
                {
                    var json = File.ReadAllText(file);
                    _settings = JsonSerializer.Deserialize<SettingsData>(json) ?? new SettingsData();
                    JavaPathBox.Text = _settings.JavaPath ?? string.Empty;
                    LoginStatusText.Text = !string.IsNullOrWhiteSpace(_settings.MicrosoftAccountName)
                        ? $"Autenticado: {_settings.MicrosoftAccountName}"
                        : "Não autenticado";
                    UpdateStatusText.Text = !string.IsNullOrWhiteSpace(_settings.UpdateFeedUrl)
                        ? $"Feed: {_settings.UpdateFeedUrl}"
                        : "Feed de atualizações não configurado";
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                var file = Path.Combine(AppContext.BaseDirectory, "settings.json");
                var json = JsonSerializer.Serialize(_settings);
                File.WriteAllText(file, json);
            }
            catch { }
        }

        // ==================================================
        // CARREGAR VERSÕES ONLINE (MANIFESTO DA MOJANG)
        // ==================================================
        private async void LoadVersions()
        {
            try
            {
                string url = "https://piston-meta.mojang.com/mc/game/version_manifest.json";
                string json = await _http.GetStringAsync(url);

                using var doc = JsonDocument.Parse(json);
                var versions = new List<string>();

                foreach (var v in doc.RootElement.GetProperty("versions").EnumerateArray())
                {
                    if (v.TryGetProperty("id", out var id))
                    {
                        string? versionId = id.GetString();
                        if (versionId != null)
                        {
                            versions.Add(versionId);
                        }
                    }
                }

                VersionsListBox.ItemsSource = versions;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar versões: " + ex.Message, "SnupyLaunch");
            }
        }

        // ==================================================
        // LOGICA DA ABA DE SERVIDORES (PASSO A PASSO LAN)
        // ==================================================
        private void BtnCriarLocal_Click(object sender, RoutedEventArgs e)
        {
            string nomeSrv = ServerNameBox.Text;
            string versaoSrv = ServerVersionBox.Text;

            MessageBox.Show(
                $"--- PASSO A PASSO: SERVIDOR LOCAL ({nomeSrv}) ---\n\n" +
                $"1. Na aba 'Jogar', inicia a versão {versaoSrv}.\n" +
                $"2. Cria ou entra no teu mundo de sobrevivência normal.\n" +
                $"3. Dentro do jogo, aperta a tecla 'ESC' e clica em 'Abrir para LAN'.\n" +
                $"4. Configura se queres permitir cheats e clica em 'Iniciar mundo em LAN'.\n\n" +
                $"Pronto! O jogo vai gerar uma porta no chat. Qualquer amigo conectado no teu Wi-Fi verá o teu servidor na aba 'Multijogador' automaticamente!",
                "Servidor Local LAN", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ==================================================
        // LOGICA DA ABA DE SERVIDORES (PASSO A PASSO ONLINE)
        // ==================================================
        private void BtnCriarOnline_Click(object sender, RoutedEventArgs e)
        {
            string versaoSrv = ServerVersionBox.Text;

            MessageBox.Show(
                $"--- PASSO A PASSO: SERVIDOR ONLINE GRÁTIS ---\n\n" +
                $"Para criar um servidor online estável para a versão {versaoSrv} sem travar a memória do teu PC:\n\n" +
                $"1. O teu launcher recomenda usar o serviço gratuito do Aternos (aternos.org).\n" +
                $"2. Cria uma conta e escolhe a versão correspondente ({versaoSrv}).\n" +
                $"3. Liga o servidor lá e passa o IP gerado para os teus amigos.\n\n" +
                $"Dica Hacker: Se preferires abrir no teu PC usando console puro, ativa o redirecionamento de portas usando o utilitário 'Ngrok'!",
                "Servidor Online Externo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void VersionsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Mantido para compatibilidade com o XAML
        }

        // ==================================================
        // IDENTIFICAÇÃO INTELIGENTE DO JAVA PELA VERSÃO
        // ==================================================
        private string? FindJava(string version)
        {
            string pastaProcurada = "Java"; // Padrão Java 8

            if (version.Contains("1.18") || version.Contains("1.19") || version.Contains("1.20") || version.StartsWith("1.21"))
            {
                pastaProcurada = "Eclipse Adoptium"; // Java 21 moderno
            }

            var roots = new[]
            {
                $@"C:\Program Files\{pastaProcurada}",
                @"C:\Program Files\Java",
                @"C:\Program Files\Common Files\Oracle\Java\javapath"
            };

            foreach (var root in roots)
            {
                if (!Directory.Exists(root))
                    continue;

                var java = Directory
                    .GetFiles(root, "java.exe", SearchOption.AllDirectories)
                    .FirstOrDefault(p => p.Contains("bin") || p.Contains("javapath"));

                if (java != null)
                    return java;
            }

            return null;
        }

        // ==================================================
        // BOTÃO JOGAR (Sincronizado com o Play_Click do XAML)
        // ==================================================
        private async void Play_Click(object sender, RoutedEventArgs e)
        {
            string? version = VersionsListBox.SelectedItem?.ToString();

            if (version == null)
            {
                MessageBox.Show("Selecione uma versão na lista antes de jogar!", "SnupyLaunch", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string? javaPath = FindJava(version);
            if (javaPath == null)
            {
                javaPath = "java"; 
            }

            string user = UsernameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(user))
            {
                user = "Gamer12"; 
            }

            // Pegamos o botão que disparou o evento dinamicamente para evitar erros de contexto
            Button? botaoJogar = sender as Button;

            try
            {
                if (botaoJogar != null)
                {
                    botaoJogar.IsEnabled = false;
                    botaoJogar.Content = "PREPARANDO...";
                }

                LauncherOffline launcher = new LauncherOffline();
                _settings.JavaPath = javaPath;
                SaveSettings();

                // Hook simple progress/log redirects
                launcher.FileProgressChanged += (s, args) =>
                {
                    AppendLog($"[Baixando] {args.Name} {args.ProgressedTasks}/{args.TotalTasks}");
                    // rough progress estimate
                    Dispatcher.Invoke(() => LaunchProgressBar.Value = Math.Min(100, (args.ProgressedTasks * 100) / Math.Max(1, args.TotalTasks)));
                };

                // Run launcher
                await Task.Run(async () => await launcher.IniciarJogoOffline(user, version, javaPath));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao abrir o Minecraft:\n" + ex.Message, "SnupyLaunch Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                if (botaoJogar != null)
                {
                    botaoJogar.IsEnabled = true;
                    botaoJogar.Content = "JOGAR OFFLINE";
                }
            }
        }

        private void AppendLog(string? text)
        {
            var safeText = text ?? string.Empty;
            Dispatcher.Invoke(() =>
            {
                LogTextBox.AppendText(safeText + Environment.NewLine);
                LogTextBox.ScrollToEnd();
            });
        }

        private void BtnBrowseJava_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "Java Executable|java.exe|All files|*.*";
            if (dlg.ShowDialog() == true)
            {
                JavaPathBox.Text = dlg.FileName;
                _settings.JavaPath = dlg.FileName;
                SaveSettings();
            }
        }

        private async void BtnLoginMicrosoft_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                BtnLoginMicrosoft.IsEnabled = false;
                BtnLoginMicrosoft.Content = "LOGANDO...";
                AppendLog("Iniciando login Microsoft...");

                var deviceCodeMessage = string.Empty;
                var user = await _authService.SignInAsync(message =>
                {
                    deviceCodeMessage = message;
                    AppendLog(message);
                });

                if (!string.IsNullOrWhiteSpace(user))
                {
                    _settings.MicrosoftAccountName = user;
                    SaveSettings();
                    LoginStatusText.Text = $"Autenticado: {user}";
                    AppendLog($"Login completado: {user}");
                    MessageBox.Show("Login Microsoft concluído com sucesso.", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    AppendLog("Login Microsoft não retornou usuário.");
                    MessageBox.Show("Falha no login Microsoft.", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                AppendLog($"Erro de login Microsoft: {ex.Message}");
                MessageBox.Show($"Erro de login Microsoft:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnLoginMicrosoft.IsEnabled = true;
                BtnLoginMicrosoft.Content = "Login Microsoft";
            }
        }

        private void BtnMods_Click(object sender, RoutedEventArgs e)
        {
            var modsWindow = new ModsWindow();
            modsWindow.Owner = this;
            modsWindow.ShowDialog();
        }

        private async void BtnCheckUpdates_Click(object sender, RoutedEventArgs e)
        {
            BtnCheckUpdates.IsEnabled = false;
            BtnCheckUpdates.Content = "BUSCANDO...";
            AppendLog("Verificando atualizações...");

            try
            {
                var feedUrl = !string.IsNullOrWhiteSpace(_settings.UpdateFeedUrl)
                    ? _settings.UpdateFeedUrl!
                    : UpdateService.DefaultFeedUrl;

                var result = await _updateService.CheckForUpdatesAsync(feedUrl, AppVersion);
                UpdateStatusText.Text = result.Message;
                AppendLog(result.Message);

                if (result.HasUpdate && !string.IsNullOrWhiteSpace(result.DownloadUrl))
                {
                    _latestDownloadUrl = result.DownloadUrl;
                    BtnInstallUpdate.IsEnabled = true;
                }
                else
                {
                    _latestDownloadUrl = null;
                    BtnInstallUpdate.IsEnabled = false;
                }
            }
            catch (Exception ex)
            {
                AppendLog($"Erro ao verificar atualizações: {ex.Message}");
                UpdateStatusText.Text = "Falha ao verificar atualizações.";
            }
            finally
            {
                BtnCheckUpdates.IsEnabled = true;
                BtnCheckUpdates.Content = "Check Updates";
            }
        }

        private void BtnInstallUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_latestDownloadUrl))
            {
                MessageBox.Show("Nenhuma atualização disponível para instalar.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(_latestDownloadUrl) { UseShellExecute = true });
                AppendLog($"Abrindo link de atualização: {_latestDownloadUrl}");
            }
            catch (Exception ex)
            {
                AppendLog($"Erro ao abrir link de atualização: {ex.Message}");
                MessageBox.Show($"Erro ao abrir link de atualização:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    internal class SettingsData
    {
        public string? JavaPath { get; set; }
        public string? MicrosoftClientId { get; set; }
        public string? MicrosoftAccountName { get; set; }
        public string? UpdateFeedUrl { get; set; }
    }
}