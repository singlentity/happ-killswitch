<p align="center">
  <img src="unix/icon.png" width="96" alt="">
</p>

<h1 align="center">Happ Kill Switch</h1>

<p align="center">
  VPN отвалился — интернет закрыт. Ничего не уходит мимо Happ, пока он не переподключится.
</p>

<p align="center">
  <a href="https://github.com/singlentity/happ-killswitch/releases/latest"><img src="https://img.shields.io/github/v/release/singlentity/happ-killswitch?style=flat-square&label=%D0%B2%D0%B5%D1%80%D1%81%D0%B8%D1%8F&color=0b0b0d" alt="версия"></a>
  <a href="https://github.com/singlentity/happ-killswitch/releases"><img src="https://img.shields.io/github/downloads/singlentity/happ-killswitch/total?style=flat-square&label=%D1%81%D0%BA%D0%B0%D1%87%D0%B8%D0%B2%D0%B0%D0%BD%D0%B8%D0%B9&color=0b0b0d" alt="скачиваний"></a>
</p>

## Скачать

<p align="center">
  <a href="https://github.com/singlentity/happ-killswitch/releases/latest/download/HappKillSwitch.exe"><img src="docs/download-windows.svg" width="260" alt="Скачать для Windows"></a>
  <a href="https://github.com/singlentity/happ-killswitch/releases/latest/download/HappKillSwitch-macos-arm64.tar.gz"><img src="docs/download-macos.svg" width="260" alt="Скачать для macOS"></a>
  <a href="https://github.com/singlentity/happ-killswitch/releases/latest/download/happ-killswitch-linux-x64.tar.gz"><img src="docs/download-linux.svg" width="260" alt="Скачать для Linux"></a>
</p>

<p align="center">
  <sub>
    Другие версии: <a href="https://github.com/singlentity/happ-killswitch/releases/latest/download/HappKillSwitch-macos-x64.tar.gz">macOS на Intel</a> ·
    <a href="https://github.com/singlentity/happ-killswitch/releases/latest/download/happ-killswitch-linux-arm64.tar.gz">Linux ARM64</a> ·
    <a href="https://github.com/singlentity/happ-killswitch/releases">все релизы</a>
  </sub>
</p>

<p align="center">
  <img src="docs/screen-on.png" width="240" alt="Защищено">
  &nbsp;&nbsp;
  <img src="docs/screen-lost.png" width="240" alt="VPN отключился — интернет перекрыт">
</p>

## Как пользоваться

1. Запустите Happ и подключитесь.
2. Откройте Kill Switch и нажмите **«Включить»**.
3. Закройте окно — защита остаётся и переживает перезагрузку.

Выключить: откройте программу и нажмите **«Выключить»**. Если что-то пошло не так — **«Аварийно вернуть интернет»** внизу окна.

Наведите на **«i»** в углу окна — там коротко объяснено, что происходит. 15 языков, переключаются кнопкой `RU`.

Когда выходит новая версия, в окне появляется плашка **«Вышла версия … — скачать»**.

## Первый запуск

- **Windows** — просто запустите `.exe` и подтвердите права администратора.
- **macOS** (12 и новее) — откройте «Терминал», вставьте строку и нажмите Enter. Программа установится и сразу откроется:

  ```sh
  curl -fsSL https://raw.githubusercontent.com/singlentity/happ-killswitch/main/install-macos.sh | sh
  ```

  Если скачали архив через браузер, macOS один раз остановит запуск, потому что у программы нет платного сертификата Apple. Откройте «Системные настройки» → «Конфиденциальность и безопасность» и внизу нажмите «Всё равно открыть».
- **Linux** — распакуйте и запустите `./happ-killswitch`. Нужны `nftables` и `pkexec`, в обычных дистрибутивах с рабочим столом они уже есть.

## Собрать самому

Windows: `build.cmd`. Linux: `build-unix.cmd` или `build-unix.sh` (нужен .NET 9 SDK). macOS: `build-unix.sh` на Mac — подписать программу можно только там.

> На Windows проверено в работе. На macOS проверены установка и запуск, но не сама блокировка вместе с Happ. Версия для Linux на настоящих машинах пока не запускалась. Будем рады отзывам в Issues.
