# SnupyLaunch

Launcher de Minecraft com UI melhorada, suporte a mods e autenticação Microsoft.

## Build & Run

```powershell
dotnet build
dotnet run
```

## Publicar (packaging)

Gera um pacote único para Windows x64:

```powershell
dotnet publish -c Release -r win-x64 /p:PublishSingleFile=true --self-contained false
```

O output ficará em `bin\Release\net10.0-windows\win-x64\publish`.

## Atualizações

O launcher procura um arquivo `update.json` local ou remoto. Adicione um `update.json` com esta estrutura:

```json
{
  "Version": "1.0.1",
  "DownloadUrl": "https://example.com/snupylaunch.zip",
  "Notes": "Bug fixes e melhorias."
}
```

## Mods

Use o botão `Manage Mods` para abrir o gerenciador de mods do Minecraft.
