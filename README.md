# ShieldNet

Современный Windows-клиент для Xray / sing-box (Proxy и TUN режимы) с кастомизацией интерфейса, авто-фейловером, Kill Switch и автообновлением через GitHub Releases.

## Сборка

```powershell
# 1. Собрать основное приложение
dotnet publish ShieldNet.csproj -c Release -o publish

# 2. Собрать установщик в один файл ShieldNetSetup.exe
Compress-Archive -Path publish\ShieldNet.exe,publish\xray.exe,publish\sing-box.exe,publish\libcronet.dll,publish\geoip.dat,publish\geosite.dat -DestinationPath Installer\payload.zip -Force
dotnet publish Installer\ShieldNetSetup.csproj -c Release -o .
```

## Автообновления через GitHub

1. Залейте проект в свой репозиторий на GitHub.
2. В настройках ShieldNet (`Настройки приложения -> Основные -> GitHub`) укажите `owner/ShieldNet`.
3. Создавайте релизы с тегами вида `v2.0.1` и прикрепляйте `ShieldNetSetup.exe` (или используйте встроенный workflow `.github/workflows/release.yml`).
