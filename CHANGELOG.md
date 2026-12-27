# История / Releases

## 1.2.0 Beta

- Подробный печатный HTML-отчёт (PDF через Ctrl+P в браузере) и расширенный JSON: оборудование, Windows, драйверы, диски, доступность температуры и ручные проверки.
- Инвентаризация SSD/HDD через Windows Storage; доступные счётчики здоровья, температуры, износа, наработки и ошибок. Для неизвестных данных отдельная отметка, без утверждения об исправности. ACPI термозоны отделены от CPU/GPU; температура NVIDIA при наличии установленной nvidia-smi. Без стресс-тестов и системных изменений.
- Уменьшен QR TikTok, сохранена целая матрица и проверено декодирование со снимка окна.
- Detailed printable HTML report (browser Ctrl+P for PDF) and extended JSON: hardware, Windows, drivers, disks, available temperatures and manual results.
- Windows Storage inventory and available health, temperature, wear, power-on and error counters; unknown values explicitly marked. ACPI thermal zones distinct from CPU/GPU; NVIDIA temperature through installed nvidia-smi when available. No stress tests or system changes.
- Smaller TikTok QR; full matrix preserved, decoded from a dialog screenshot.
## Luma PC Check 1.1.1 Beta

**RU** · На главной панели нажмите «Ссылки Luma». Откройте [GitHub](https://github.com/ingraveyard) или [Boosty](https://boosty.to/ingraveyard) во внешнем браузере. QR ведёт на [профиль TikTok](https://www.tiktok.com/@luma.by.ingraveyard). Esc закрывает окно.

**EN** · Click “Ссылки Luma” on the dashboard. Choose GitHub or Boosty to open the external browser. Scan the QR code for the TikTok profile. Press Esc to close. This beta is unsigned.

## 1.1 Beta

- Адаптер отладки ядра перенесён в прочие сетевые устройства. Предупреждение Microsoft Basic Display относится только к видеоадаптерам.
- Exclude the kernel debug adapter from LAN and limit the basic display warning to display adapters.

- Маскот Luma встроен в EXE и виден только на главной панели. Шаблоны монитора, измерения и отчёт не содержат иллюстраций.
- Updated the dashboard with the embedded Luma mascot. Test patterns, measurements and JSON reports remain free of artwork.

# 1.0 Beta

- Первое издание. Экран, клавиатура, питание, звук, камера, микрофон, сводка ПК и экспорт JSON.
- Добавлены чтение драйверов Windows, версии и поставщики, коды проблем, базовый адаптер Microsoft, локальный Hardware ID, подсказки и официальные страницы поддержки по запросу. Без автоматического скачивания или установки.
- Initial release with display patterns, keyboard feedback, power, stereo, camera, microphone, PC summary and JSON export.
- Read-only Windows driver inventory with provider, version, problem codes, basic display fallback, local hardware ID and optional support links. No automated downloads or installs.
