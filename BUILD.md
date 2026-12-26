# Сборка / Building CatCursor

## Windows

Для сборки нужен .NET 8 SDK или совместимый SDK. Для запуска нужен WebView2 Runtime. В корне проекта выполни команду ниже.

Use the .NET 8 SDK or a compatible SDK. Install WebView2 Runtime to run the app. Run the following from the repository root.

```powershell
dotnet publish CatCursor.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o ./publish
```

Результат — `publish/CatCursor.exe`. Сохрани рядом папку CursorArt. Для варианта Lite замени `--self-contained true` на `--self-contained false`. Для запуска Lite нужен .NET Desktop Runtime 8 x64.

The output is `publish/CatCursor.exe`. Keep CursorArt next to it. For Lite, use `--self-contained false` and install .NET Desktop Runtime 8 x64 on the target machine.

Исходники установщика в Setup. При повторной упаковке обнови SHA-256 и размер приложения в Package.cs под свою сборку. Для Lite используй символ LITE. Для удаления собери Package.cs с символом REMOVE. Установщик использует три встроенных ресурса — App.zip, Uninstall.exe и Window.png. Список файлов для App.zip указан в Package.Files.

The installer sources are in Setup. Update the app size and SHA-256 in Package.cs for your own build. Define LITE for the smaller build. Compile Package.cs with REMOVE for the uninstaller. Embed App.zip, Uninstall.exe and Window.png in the installer. The package file list is in Package.Files.

## Linux / macOS

Сборка обоих пакетов из корня репозитория через Node.js 24. Команда создаёт файлы в Portable.

Use Node.js 24 from the repository root. The command produces both packages in Portable.

```sh
node Portable/pack.cjs
```

[Linux](Portable/Linux.txt) · [macOS](Portable/Mac.txt) · [SHA-256](downloads/SHA256SUMS.txt)
