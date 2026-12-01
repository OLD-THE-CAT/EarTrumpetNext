# Privacy / Конфиденциальность

**English** · [Русский](#русский)

EarTrumpet Next doesn't collect or send any data.

- No error reports, telemetry or analytics. The original EarTrumpet can send crash reports to its authors through
  Bugsnag; EarTrumpet Next has that removed entirely, along with its on/off switch.
- The app itself makes no internet connections. Links on the About page and in the welcome window open in your browser
  only when you click them.
- Settings are stored on your computer only, in the registry under `HKEY_CURRENT_USER\Software\EarTrumpet`.
- **Settings > About > Collect troubleshooting data** writes diagnostic information (versions, Windows settings, recent log messages)
  to a text file in your temporary folder and opens it. It stays on your computer unless you share it yourself.
- A trace log (`%TEMP%\EarTrumpetTrace.log`) is written only if you hold the left Alt key while EarTrumpet Next starts,
  or set the `EARTRUMPET_TRACE=1` environment variable.

EarTrumpet Next is provided "as is", without warranty of any kind (see [LICENSE](LICENSE)).

---

## Русский

EarTrumpet Next не собирает и не отправляет никаких данных.

- Никаких отчётов об ошибках, телеметрии и аналитики. Оригинальный EarTrumpet может отправлять отчёты о сбоях своим
  авторам через Bugsnag; в EarTrumpet Next это полностью убрано вместе с переключателем.
- Сама программа не подключается к интернету. Ссылки на странице «О приложении» и в приветственном окне открываются в
  браузере, только когда вы по ним нажимаете.
- Настройки хранятся только на вашем компьютере, в реестре: `HKEY_CURRENT_USER\Software\EarTrumpet`.
- **Параметры > О приложении > Сбор данных для устранения неполадок** записывает диагностические сведения (версии,
  настройки Windows, последние сообщения журнала) в текстовый файл во временной папке и открывает его. Файл остаётся
  на вашем компьютере, пока вы сами им не поделитесь.
- Журнал трассировки (`%TEMP%\EarTrumpetTrace.log`) пишется, только если при запуске EarTrumpet Next удерживать левый
  Alt или задать переменную среды `EARTRUMPET_TRACE=1`.

EarTrumpet Next предоставляется «как есть», без каких-либо гарантий (см. [LICENSE](LICENSE)).
