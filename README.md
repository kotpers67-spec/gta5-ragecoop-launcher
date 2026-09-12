# GTA 5 RageCoop Launcher v2.0 (WinUI 3 & .NET 8)

![GTA5 RAGECOOP Launcher](assets/github-avatar.png)

Современный нативный Windows-лаунчер для GTA V RAGECOOP/RageCoop+, созданный на базе **C# .NET 8 LTS**, **WinUI 3** и **Windows App SDK** с поддержкой Fluent Design 2 (Mica), встроенными VPN-клиентами, протоколом быстрого подключения друзей в один клик и менеджером модов.

Главная идея v2.0: **минимальный путь от установки до совместной игры**. Хост выбирает сеть или туннель, запускает сервер и отправляет другу ссылку `ragecoop://`. Друг просто кликает по ссылке — лаунчер сам открывается, настраивает клиент и запускает GTA V!

---

## 🚀 Новые возможности v2.0

### 🌐 Сеть и Вшитые VPN-клиенты
- **Автоматическое распознавание сетевых интерфейсов**: сканирует все активные адаптеры с индикацией типа сети (Radmin VPN, WireGuard, ZeroTier, Tailscale, Wi-Fi, Ethernet).
- **Вшитые установщики VPN прямо в лаунчере**:
  - **Radmin VPN** — простой виртуальный LAN для кооператива без белого IP и проброса портов.
  - **ZeroTier One** — глобальная виртуальная P2P сеть.
  - **WireGuard** — скоростной туннель.
  - **Tailscale** — удобная mesh-сеть.
  - **Playit.gg** — встроенный агент публичного UDP туннеля (подключающимся друзьям вообще не нужен VPN-клиент!).
- Установка и запуск VPN в один клик прямо из вкладки «Хост».

### 🔗 Подключение друга в 1 клик (Deep Linking Protocol `ragecoop://`)
- Кнопка **«Отправить ссылку другу»** формирует ссылку вида `ragecoop://connect?ip=...&port=4499&name=...&vpn=...` и копирует приглашение в буфер обмена.
- При переходе по ссылке:
  - Лаунчер открывает диалоговое окно подключения с предзаполненными параметрами сервера.
  - Проверяет путь к GTA V (предлагает указать, если еще не выбран).
  - Предоставляет одну кнопку: **«Записать настройки и запустить GTA V»**.

### 📦 Вшитые моды и Менеджер компонентов
- Базовые компоненты вшиты в дистрибутив: **Script Hook V**, **ScriptHookVDotNet**, **RageCoop Client**, **RageCoop Server (win-x64)**.
- Оффлайн установка всех компонентов в один клик.
- **Сброс модов до заводских настроек**: чистый откат к эталонным версиям при конфликтах или сбоях.
- **Проверка обновлений онлайн**: поиск свежих релизов модов через GitHub API.

### 💻 Нативный UI/UX на WinUI 3
- Полная интеграция с Windows 11/10 (Mica backdrop, Fluent Design 2, тёмная и светлая темы).
- Адаптивные стили навигации: боковая панель (Sidebar), вкладки (Tabs) или дашборд (Dashboard).
- Логирование в реальном времени с экспортом логов.

---

## 📥 Скачать и Установить

Доступны 2 варианта релиза в [Releases](https://github.com/santiyastudio-lgtm/gta5-ragecoop-launcher/releases):

1. **`GTA5RageCoopLauncher-v2.0.0-Setup.exe` (Инсталлятор)**:
   - Автоматическая установка в систему, ярлыки в меню Пуск и на Рабочий стол.
   - Регистрация системного протокола `ragecoop://` для перехода по ссылкам из браузера и мессенджеров.
   - Чистое обновление поверх предыдущих версий с сохранением настроек.
2. **`GTA5RageCoopLauncher-v2.0.0-Portable.zip` (Портативная версия)**:
   - Распакуйте архив в любое удобное место и запустите `GTA5RageCoopLauncher.exe`. Не требует установки.

---

## 🎮 Инструкция для Хоста

1. Запустите **GTA 5 RageCoop Launcher**.
2. Перейдите на вкладку **«Хост»**.
3. Укажите папку с установленной GTA V (лаунчер попытается найти её автоматически).
4. Выберите сетевой адаптер (например, ваш **Radmin VPN** или **Playit.gg UDP туннель**). Если VPN еще не установлен — выберите его в списке вшитых и нажмите *«Установить VPN»*.
5. Нажмите **«Запустить сервер»**.
6. Нажмите **«Отправить ссылку другу»** — ссылка и приглашение скопируются в буфер обмена. Отправьте её друзьям в Telegram, Discord или VK!

---

## 🕹️ Инструкция для Игрока (Друга)

1. Кликните по ссылке `ragecoop://...`, полученной от хоста (или вставьте адрес на вкладке «Игрок»).
2. В открывшемся окне нажмите кнопку **«Записать настройки и запустить GTA V»**.
3. В игре после загрузки сюжетного режима нажмите клавишу вызова меню мода (**F12** или **F9**) — лаунчер уже настроил все параметры для подключения к серверу друга!

---

## 🛠️ Сборка из исходников

Требования:
- Windows 10/11 (x64)
- .NET 8.0 SDK
- Inno Setup 6 (для сборки инсталлятора)

```powershell
# Восстановление зависимостей и сборка
dotnet restore
dotnet build -c Release

# Публикация автономного дистрибутива
dotnet publish GTA5RageCoopLauncher\GTA5RageCoopLauncher.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64 --output dist

# Сборка инсталлятора
& "C:\Users\kotpe\AppData\Local\Programs\Inno Setup 6\ISCC.exe" installer\GTA5RageCoopLauncher.iss
```

---

<!-- SANTIYA_SUPPORT_START -->
## Support / Поддержать проект

If this project has been useful to you, thank you for supporting it. Your help
gives me time to keep improving it, fixing rough edges, and shipping updates.
Please take a moment to double-check the network before sending funds.

Wallets / Кошельки:

- Bitcoin (BTC, Bitcoin network): `bc1qhft9dxkn0g07zm9ht8zrfqyrh85djhueu4q49k`
- Ethereum (ETH, Ethereum network): `0x5311B0318A24F63196A572b447609bc336A4C7b2`
- Solana (SOL, Solana network): `9i76uPGouNh8KVB8LtippfFY7p6kG2ZSLbtLwPqb6i76`
- USDT (Tether, Solana/SPL network): `9i76uPGouNh8KVB8LtippfFY7p6kG2ZSLbtLwPqb6i76`
<!-- SANTIYA_SUPPORT_END -->
