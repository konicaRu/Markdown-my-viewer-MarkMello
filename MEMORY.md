# MEMORY

Рабочий контекст форка MarkMello (`konicaRu/Markdown-my-viewer-MarkMello`, ветка `feat/document-outline`).
Upstream: `dartdavros/MarkMello`. Доработки согласованы с владельцем upstream.

## Статус

- Основная рабочая ветка форка: `feat/document-outline` (оглавление документа, вкладки, single-instance, подтверждение закрытия).
- Портативная сборка для себя: `.\packaging\windows\build-portable.ps1 -OutputDir ..\MarkMello-outline`.

## Решения

- **Картинки с закодированным путём.** `DefaultImageSourceResolver` сначала ищет относительный путь как написан, затем в декодированном виде (`%20`, `%D0%…`). Запрет выхода за папку документа проверяется после декодирования.
- **Портативная сборка — Native AOT.** JIT-сборка открывала окно за ~1,1–1,2 с, AOT — за ~0,27–0,34 с (замер `--smoke-exit-after-open sample.md`). Нужны компоненты C++ из Visual Studio. Файлы `.pdb` (~775 МБ) после сборки удаляются.

## Открытые вопросы

- Подъём выше папки документа (`../images/…`) для картинок по-прежнему запрещён. Разрешать ли его в пределах открытой папки — решать с владельцем upstream.
- `tools/measure-startup.ps1` не разбирается Windows PowerShell 5 (UTF-8 без BOM), а `pwsh` не установлен.

## Журнал сессий

- **2026-12-04.** Исправлена загрузка картинок с `%`-кодированным путём (тесты в `DefaultImageSourceResolverTests`). Портативная сборка переведена на Native AOT, README обновлён.
