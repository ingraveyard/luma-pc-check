# NOX PC Check · 1.2.0 Beta

> **Обновление бренда:** NOX PC Check — новое название в каталоге NOX Vector. Текущие загружаемые сборки могут сохранять прежнее имя и имена файлов; инструкции ниже относятся к опубликованному выпуску.

## Ссылки Luma / Luma links · 1.2.0

**RU** · На главной панели нажмите «Ссылки Luma». Откройте [GitHub](https://github.com/ingraveyard) или [Boosty](https://boosty.to/ingraveyard) во внешнем браузере. QR ведёт на [профиль TikTok](https://www.tiktok.com/@luma.by.ingraveyard). Esc закрывает окно.

**EN** · Click “Ссылки Luma” on the dashboard. Choose GitHub or Boosty to open the external browser. Scan the QR code for the TikTok profile. Press Esc to close. This beta is unsigned.

![Ссылки / Links](screenshots/links.png)

[Скачать / Download portable ZIP](https://github.com/ingraveyard/luma-pc-check/releases/download/v1.2.0/Luma-PC-Check-1.2.0-Beta-portable.zip) · [SHA-256](SHA256SUMS.txt)

В версии 1.1 маскот Luma появляется только на главной панели. / The Luma mascot appears only on the dashboard in 1.1. Run the embedded app without separate artwork files.

**RU** · Предпродажная проверка вручную. Распакуйте portable ZIP и запустите `Luma-PC-Check.exe`. Можно перенести один EXE. Целевая система — Windows 10/11 x64 с .NET Framework 4.8, мышь, от 1024 × 720. Интерфейс на русском. Сборка без цифровой подписи, установка и права администратора не нужны.

![Главная панель / Dashboard](screenshots/dashboard.png)

1. Перетащите окно на нужный монитор. В разделе «Экран» включите полный экран. Клик или → переключает белый, чёрный, красный, зелёный, синий, градиент и сетку. ← возвращает назад, Esc или правый клик закрывает показ. Осмотрите экран сами, автоматического поиска битых пикселей нет.
2. «Клавиатура» подсвечивает основные клавиши по кодам Windows. Зелёный означает удержание, фиолетовый — уже нажата. Остальные смотрите в строке последней клавиши. Системные комбинации и Fn могут не доходить. Не вводите пароли. Выйдите мышью.
3. «Батарея» показывает данные Windows. Отключите и подключите питание, нажимая «Обновить». На ПК без батареи выберите «Нет / недоступно». Износ и автономность не оцениваются.
4. Убавьте громкость перед проверкой L и R. Тон 440 Гц длится 0,5 с, пик ниже 3% цифровой шкалы. Реальная громкость зависит от оборудования.
5. Камера и микрофон открывают общую локальную страницу в браузере по умолчанию. Выберите нужное разрешение на странице. Проверьте изображение или реакцию шкалы на голос. «Стоп», скрытие вкладки или выход со страницы останавливают поток. Закройте вкладку отдельно перед выходом из программы. Если браузер блокирует локальные файлы, нет устройства или разрешения, отметьте недоступность.
6. В каждом разделе выберите оценку. «О системе» показывает CPU, адаптеры вывода Windows, физическую RAM, ёмкости готовых фиксированных томов и питание. Это не список всех GPU или физических дисков. Прочерк означает отсутствие данных.

![Клавиатура / Keyboard](screenshots/keyboard.png)

«Сохранить отчёт» создаёт подробный HTML (по умолчанию) или JSON с текущими характеристиками, данными драйверов, дисков, доступными температурами и шестью ручными отметками. Просмотрите его перед передачей. Программа не включает логин, серийные номера, пути, клавиши или медиаданные. Без автоматических сетевых вызовов, служб, стресс-тестов и изменения настроек. При открытии медиатеста в %TEMP% остаётся статическая страница Luma-*.html без результатов. Браузер может сохранять историю и разрешения.

**EN** · Manual pre-sale checklist with Russian UI. Extract the portable archive and run `Luma-PC-Check.exe` or copy the EXE alone. Targets Windows 10/11 x64 with .NET Framework 4.8, a mouse and 1024 × 720 or larger. Unsigned beta, no installation or elevation.

- Move the window to the target monitor. Open Экран and enter full screen. Click or use arrows for white, black, RGB, grayscale ramp and grid. Esc or right-click exits. Inspect pixels visually.
- Клавиатура shows held keys in green and tested keys in purple. Other Windows key codes appear below. Fn and system shortcuts may be intercepted. Avoid sensitive input. Exit with the mouse.
- Батарея reports charge and power source. Refresh after unplugging. No wear estimate. Mark absent hardware unavailable.
- Стереозвук plays each channel separately for half a second at 440 Hz, under 3% peak. Lower volume first and listen.
- Камера and Микрофон open a shared local page in the default browser. Choose camera preview or microphone level and allow access. Stop, hide or close the tab to release the stream. Close it separately before exiting the app. Browser policies may block local access.
- О системе lists CPU, Windows display adapters, RAM, fixed volume capacities and power. Some GPUs may be missing. A dash means unknown.

Choose a result at the bottom of each test. From left to right the JSON values are `untested`, `ok`, `issue`, `unavailable`. Сохранить отчёт exports a detailed HTML report (default) or JSON with product, version, hardware, available storage/temperature data, manual results and a driver inventory. Review hardware details before sharing. No key history, serial numbers, recordings, automatic network calls, services or system changes. A static Luma-*.html remains in %TEMP% after opening media tests. Browser history and permissions may persist.

## Диагностический отчёт / Diagnostic report · 1.2.0 Beta

**RU** · На главном экране выберите «Сохранить отчёт» и формат HTML или JSON. HTML открывается локально в браузере без интернета. Для PDF откройте файл, нажмите Ctrl+P и выберите «Сохранить как PDF» или «Microsoft Print to PDF». В отчёте: модель CPU и видеоадаптеры, RAM, сборка Windows, архитектура, заряд, свободное место и ёмкости томов; инвентаризация физических дисков; тип SSD/HDD и состояние из Windows Storage; температура, износ, наработка, неисправленные ошибки чтения/записи (если сообщает контроллер); доступные термозоны ACPI и температура NVIDIA GPU при наличии установленной nvidia-smi; установленная версия и состояние драйверов, шесть ручных отметок и время выгрузки.

Данные читаются без нагрузки, обновления драйверов и установки дополнительных компонентов. Доступность счётчиков зависит от диска, контроллера, прошивки и прав доступа. Если Windows Storage недоступен, используется список Win32_DiskDrive без предположений о типе накопителя. ACPI — не температура CPU; прямая температура CPU и неподдерживаемых GPU обозначается недоступной. Показания Windows и ручные отметки не доказывают исправность, ноль не является гарантией. Сверьте сведения перед передачей. Пример отчёта содержит только вымышленные данные: [HTML](docs/sample-report.html).

**EN** · Choose Save report on the dashboard and select HTML (default) or JSON. Open the saved HTML in a local browser, press Ctrl+P and choose Save as PDF or Microsoft Print to PDF. Reports include CPU, display adapters, RAM, Windows build and architecture, power, fixed-volume free/total capacity; physical storage inventory with media type and Windows health state; temperature, wear, power-on hours and uncorrected read/write errors where exposed; available ACPI thermal zones and NVIDIA GPU readings through an already-installed nvidia-smi; installed driver versions and status, six manual results and export time.

This is read-only collection: no benchmarks, stress tests, downloads, driver upgrades or extra components. Storage counters depend on hardware, controllers and Windows access. Win32_DiskDrive fallback intentionally leaves media type and health unknown. ACPI zones are not CPU package readings; direct CPU and unsupported GPU sensors are unavailable. Neither driver/provider status nor manual marks certify health. Review reports before sharing. [HTML sample](docs/sample-report.html) contains fictional data.

Storage source: [MSFT_PhysicalDisk](https://learn.microsoft.com/en-us/windows-hardware/drivers/storage/msft-physicaldisk), [MSFT_StorageReliabilityCounter](https://learn.microsoft.com/en-us/windows-hardware/drivers/storage/msft-storagereliabilitycounter), local Windows ACPI WMI.
## Драйверы / Drivers

![Демонстрационный пример / Sample data](screenshots/drivers.png)

**RU** · Раздел «Драйверы» читает присутствующие устройства через SetupAPI, состояние через Configuration Manager и версию с поставщиком из системного реестра. Видео, Wi-Fi, LAN, звук, Bluetooth, системные устройства (включая компоненты чипсета), прочие сетевые устройства и ошибки. Виртуальные адаптеры и компоненты могут считаться отдельно. Группировка приблизительная. Просматривайте карточки стрелками «Назад» и «Далее». Восклицательный знак выделяет код проблемы или базовый видеодрайвер Microsoft. Ноль устройств означает, что в группе ничего не распознано. Код 28 означает отсутствие установленного драйвера, 22 — отключённое устройство. Нулевой код не гарантирует исправность или актуальность.

«Где найти?» показывает модель и первый Hardware ID локально. Для Dell, HP, Lenovo, Acer и ASUS приоритет у сайта марки. Выберите точную модель и версию Windows вручную. Для распознанных компонентов доступны официальные каталоги NVIDIA, AMD, Intel или Realtek. Если марка ПК не определена, для ноутбука или готового ПК сначала найдите поддержку его модели. Альтернатива — справка Microsoft о необязательных обновлениях Windows. Только явное нажатие открывает браузер. Проверка сетевого интерфейса не гарантирует доступ к сайту. Без сети можно записать ID. Утилита ничего не устанавливает и не обновляет.

В JSON раздел drivers содержит complete (завершён ли перебор) и devices (описание устройства, группа, поставщик, версия, статус, код проблемы или null). Модель ПК и Hardware ID отдельными полями не экспортируются. Описания от производителей могут содержать идентифицирующие сведения. Не публикуйте отчёты без проверки.

**EN** · Драйверы lists present Windows devices, driver providers, versions and problem codes via SetupAPI, Configuration Manager and read-only registry access. Groups include display, Wi-Fi, LAN, sound, Bluetooth, system/chipset, other network and other problems. Classification is approximate and includes virtual devices. Zero means none recognized. An exclamation mark flags problems or Microsoft Basic Display Adapter. Code 28 means missing driver, 22 disabled. This does not assess currency.

Где найти? shows a local model and hardware ID. Select the exact model and OS manually on the PC maker’s support page first. Fallback options include component vendors and Microsoft’s Windows Update guide. Links open only on request. No automatic downloads or driver changes. Network availability does not guarantee internet access. The JSON drivers object includes enumeration completeness and device descriptions, provider, version and state. Check manufacturer descriptions before sharing.

### Официальные ресурсы / Official support

[NVIDIA](https://www.nvidia.com/en-us/drivers/) · [AMD](https://www.amd.com/en/support/download/drivers.html) · [Intel](https://www.intel.com/content/www/us/en/download-center/home.html) · [Realtek](https://www.realtek.com/Download/Index) · [Lenovo](https://support.lenovo.com/) · [Dell](https://www.dell.com/support/home/en-us) · [HP](https://support.hp.com/us-en/drivers) · [ASUS](https://www.asus.com/support/download-center/) · [Acer](https://www.acer.com/us-en/support/drivers-and-manuals) · [Microsoft](https://support.microsoft.com/en-us/windows/hardware/drivers/automatically-get-recommended-and-updated-hardware-drivers)

## Сборка / Build

В исходниках запустите / From the source folder run `./build.ps1` in PowerShell with the .NET Framework 4.x compiler. For an offline smoke test run the compiled EXE with `--self-test` from an empty writable directory. It renders dashboard.png, keyboard.png, drivers.png and links.png, checks report HTML escaping and JSON privacy, writes sample-report.html/json with synthetic data, and test.html/json with local hardware and simulated manual marks. Keep test.html/json private. Exit code 0 means success. No media capture, stress testing or audio playback.

Снимки получены из окна приложения в режиме самопроверки. / Screenshots are actual offscreen window renders from the self-test.
