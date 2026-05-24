using System;
using System.IO;
using System.Threading.Tasks;
using CmlLib.Core;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.Auth;
using System.Collections.Generic;

namespace SnupyLaunch
{
    public class LauncherOffline
    {
        public event EventHandler<FileProgressInfo>? FileProgressChanged;

        public class FileProgressInfo
        {
            public string? Name { get; set; }
            public int ProgressedTasks { get; set; }
            public int TotalTasks { get; set; }
        }
        public async Task IniciarJogoOffline(string nick, string versao, string javaExe)
        {
            // Criamos a execução em uma Task limpa
            var path = MinecraftPath.GetOSDefaultPath();
            var launcher = new MinecraftLauncher(path);

            // Mostra o progresso do download no terminal para sabermos o que está travando
            launcher.FileProgressChanged += (sender, args) =>
            {
                try
                {
                    // forward to own event with selected fields
                    var nameProp = args.GetType().GetProperty("Name");
                    var progressedProp = args.GetType().GetProperty("ProgressedTasks");
                    var totalProp = args.GetType().GetProperty("TotalTasks");

                    var info = new FileProgressInfo
                    {
                        Name = nameProp?.GetValue(args)?.ToString(),
                        ProgressedTasks = progressedProp != null ? (int)(progressedProp.GetValue(args) ?? 0) : 0,
                        TotalTasks = totalProp != null ? (int)(totalProp.GetValue(args) ?? 0) : 0
                    };

                    Console.WriteLine($"[Baixando] Arquivo: {info.Name} | {info.ProgressedTasks}/{info.TotalTasks}");
                    FileProgressChanged?.Invoke(this, info);
                }
                catch
                {
                }
            };

            var launchOption = new MLaunchOption
            {
                Session = MSession.CreateOfflineSession(nick),
                MaximumRamMb = 2048
            };

            Console.WriteLine($"A preparar a versão {versao} do Minecraft...");

            // Método oficial que baixa as fontes (assets), bibliotecas e cria o processo junto!
            var process = await launcher.InstallAndBuildProcessAsync(versao, launchOption);

            // Força o uso do Java 8 ou Java 21 que calculamos no seu script inteligente
            if (!string.IsNullOrEmpty(javaExe) && javaExe != "java")
            {
                process.StartInfo.FileName = javaExe;
            }

            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardError = true;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.CreateNoWindow = false;

            process.OutputDataReceived += (sender, args) =>
            {
                if (!string.IsNullOrWhiteSpace(args.Data))
                    Console.WriteLine("[JAVA OUT] " + args.Data);
            };

            process.ErrorDataReceived += (sender, args) =>
            {
                if (!string.IsNullOrWhiteSpace(args.Data))
                    Console.WriteLine("[JAVA ERR] " + args.Data);
            };

            Console.WriteLine("A dar partida no processo do jogo...");
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();
        }
    }
}