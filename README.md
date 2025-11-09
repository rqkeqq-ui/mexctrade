# 🚀 MEXC Trading Bot - Полная документация

Полнофункциональное приложение на C# для торговли фьючерсами MEXC с защитой через прокси (Kill Switch).

---

## ⚠️ Важно: Kill Switch и прокси

**Это приложение ТРЕБУЕТ использование HTTP прокси:**
- ✅ Все соединения идут только через прокси
- ❌ Прямые подключения автоматически блокируются
- 🔐 Kill Switch проверяет прокси каждые 10 секунд
- 🚨 При потере прокси приложение останавливается

---

## 📋 Требования

- **.NET 8.0** или выше
- **Node.js 16+** и npm
- **HTTP прокси** (обязателен)
- **MEXC аккаунт** с API ключами

---

## 🛠️ Установка

### Шаг 1: Получите учетные данные (5 минут)

#### A) AUTH_TOKEN из браузера

1. Откройте https://futures.mexc.com в браузере
2. Войдите в свой аккаунт
3. Нажмите **F12** (откроется Developer Tools)
4. Перейдите на вкладку **Network**
5. Сделайте любой запрос на сайте (например, обновите страницу)
6. В сетевых запросах найдите любой запрос к `futures.mexc.com`
7. Кликните на него → **Headers** tab
8. Найдите в заголовках: `authorization: WEB_...`
9. **Скопируйте всё значение** (включая `WEB_`)

**Пример AUTH_TOKEN:**
```
WEB_eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

#### B) API_KEY и API_SECRET

1. На MEXC перейдите в **Account** → **API Management**
2. Нажмите **Create API Key**
3. Введите название (например "TradingBot")
4. **Скопируйте API Key**
5. **Скопируйте Secret Key** (появляется один раз!)
6. Сохраните в безопасном месте
7. Разрешите permissions для **Futures Trading**

#### C) PROXY_URL

У вас должен быть готов URL прокси в формате:
```
http://username:password@proxy-ip:port
```

**Пример:**
```
http://user333655:euz8ji@149.126.250.245:3005
```

### Шаг 2: Отредактируйте .env файл (2 минуты)

1. Откройте файл: `c:\Users\rqke\Desktop\projects\mexc2\.env`

2. Заполните все значения:

```env
# 1. AUTH_TOKEN из браузера
AUTH_TOKEN=WEB_ваше_значение_здесь

# 2. API KEY из MEXC
API_KEY=ваше_api_key_здесь

# 3. API SECRET из MEXC
API_SECRET=ваш_api_secret_здесь

# 4. Прокси (ОБЯЗАТЕЛЕН!)
PROXY_URL=http://username:password@proxy-ip:port

# 5. Режим отладки
DEBUG=false

# 6. Порт Node.js сервера
NODE_SERVER_PORT=3000
```

3. **Сохраните файл** (Ctrl+S)

⚠️ **ВАЖНО:**
- ❌ НЕ коммитьте `.env` в Git
- ❌ НЕ делитесь `.env` с кем-либо
- ✅ Храните в безопасности

### Шаг 3: Установка зависимостей (3 минуты)

Откройте **две** консоли в папке проекта:

**Консоль 1 - Node.js зависимости:**
```bash
cd c:\Users\rqke\Desktop\projects\mexc2\node-server
npm install
```

**Консоль 2 - .NET зависимости:**
```bash
cd c:\Users\rqke\Desktop\projects\mexc2
dotnet restore
```

### Шаг 4: Запуск приложения (30 секунд)

#### Консоль 1 - Запустите Node.js сервер:

```bash
cd c:\Users\rqke\Desktop\projects\mexc2\node-server
npm start
```

**Ожидаемый вывод:**
```
✅ MEXC SDK Server running on port 3000
Health check: http://localhost:3000/health
```

✅ Если видите это - сервер готов!

#### Консоль 2 - Запустите приложение:

```bash
cd c:\Users\rqke\Desktop\projects\mexc2
dotnet run --project MexcTradingBot.csproj
```

**Ожидаемый вывод:**
```
🚀 MEXC Trading Bot Starting...
⚙️ Loading configuration from .env...
✅ Configuration loaded successfully
🔐 Initializing Kill Switch and proxy validation...
✅ Kill Switch: Proxy connection validated successfully!
🔌 Initializing Node.js SDK server wrapper...
⏳ Waiting for Node.js server to be ready...
✅ Node.js server is ready!
📊 Loading current open positions...
✅ Loaded 0 open positions
╔═════════════════════════════════════════════════════════╗
║       MEXC Trading Bot - CLI Interface                  ║
║       Secured with Proxy & Kill Switch                  ║
╚═════════════════════════════════════════════════════════╝
Type 'help' for available commands

>
```

✅ Приложение готово к торговле!

---

## ✅ Проверка работы

### 1. Проверить баланс

```bash
> balance
```

**Ожидаемый вывод:**
```
💰 Fetching account balance...
✅ Account Balance:
   Available: 500.00 USDT
   Cash Balance: 500.00 USDT
   Equity: 500.00 USDT
```

❌ Если ошибка аутентификации - проверьте AUTH_TOKEN

### 2. Проверить открытые позиции

```bash
> positions
```

**Ожидаемый вывод:**
```
📊 Fetching open positions...
ℹ️ No open positions
```

### 3. Тестовый ордер

```bash
> l DOGE 10 5
```

---

## 📚 Команды

### Торговля

```bash
# Открыть LONG позицию
l DOGE 100 10      # Тикер DOGE, размер 100, плечо 10x
l BTC 0.001 20     # Тикер BTC, размер 0.001, плечо 20x

# Открыть SHORT позицию
s ETH 5 15         # Тикер ETH, размер 5, плечо 15x
s CAKE 50 10       # Тикер CAKE, размер 50, плечо 10x

# Закрыть позицию
c DOGE             # Закрыть DOGE позицию
c BTC              # Закрыть BTC позицию
```

### Аккаунт

```bash
# Показать баланс USDT
balance

# Показать открытые позиции
positions
```

### Система

```bash
# Справка по командам
help

# Включить/выключить режим отладки
debug on
debug off

# Выход из приложения
exit
```

---

## 🔍 Что происходит при открытии позиции

Программа выполняет **4 проверки** перед открытием позиции:

1. **Минимальный/максимальный размер (minVol/maxVol)**
   - Проверяет ограничения контракта
   - Пример: для BTC минимум 0.001

2. **Максимальное плечо (maxLeverage)**
   - Проверяет лимит рычага контракта
   - Пример: максимум 125x для BTC

3. **Текущая цена и баланс**
   - Получает актуальную цену
   - Проверяет достаточность средств для маржи
   - Маржа = (размер × цена) / плечо

4. **Расчет требуемой маржи**
   - Показывает точный расход средств
   - Сравнивает с доступным балансом

### Пример вывода:

```
📈 Opening LONG position: BTC_USDT 0.001 @ 10x leverage
✅ Validation passed:
   Contract: BTC_USDT
   Size: 0.001 (min: 0.001, max: 100)
   Leverage: 10x (max: 125x)
   Current Price: $43500
   Required Margin: 4.35 USDT
   Available Balance: 100.00 USDT
```

Если какая-то проверка не пройдена:

```
❌ Validation failed:
  • LEVERAGE_EXCEEDED: Leverage 200x exceeds maximum 125x for BTC_USDT
  • INSUFFICIENT_BALANCE: Insufficient balance. Need: 8.7 USDT, Available: 1.23 USDT
```

---

## 🔐 Kill Switch - Как это работает

### 1. **Инициализация (на старте)**
- Проверяет переменную `PROXY_URL` в .env
- Пытается подключиться к прокси (10 секунд retry)
- Если неудачно → приложение не запускается

### 2. **Перед каждой командой**
- Делает проверочный запрос через прокси
- Если прокси недоступна → команда блокируется
- Выводит ошибку: "Kill Switch: Proxy connection lost!"

### 3. **Детекция прямого подключения**
- SDK работает ТОЛЬКО через HTTP прокси
- Попытка прямого подключения → автоматический отказ

### Debug мод для отладки Kill Switch:

```bash
# Включите DEBUG в .env
DEBUG=true

# Теперь видно что происходит:
# [HH:mm:ss.fff] 🔍 DEBUG: Proxy validation attempt 1...
# [HH:mm:ss.fff] 🔍 DEBUG: Proxy connection test successful
```

---

## 📊 Логирование

Все события записываются в:

```
logs/trading_YYYY-MM-DD.log
```

**Уровни логирования:**

| Символ | Уровень | Пример |
|--------|---------|--------|
| ✅ | INFO | Connection successful |
| ❌ | ERROR | Order failed |
| ⚠️ | WARNING | Low balance |
| 🚨 | CRITICAL | Kill Switch activated |
| 🔍 | DEBUG | Proxy validation step |
| 🎉 | SUCCESS | Order executed |

---

## 💡 Примеры использования

### Простая торговля:

```bash
# 1. Проверить баланс
> balance
💰 Account Balance:
   Available: 500.00 USDT

# 2. Открыть LONG позицию
> l DOGE 100 10
📈 Opening LONG position: DOGE_USDT 100 @ 10x leverage
✅ Validation passed...
🎉 LONG position opened successfully!

# 3. Проверить открытые позиции
> positions
📊 Open Positions (1):
   DOGE_USDT (LONG): 100 @ $0.35

# 4. Закрыть позицию при прибыли
> c DOGE
🔒 Closing position for: DOGE_USDT
✅ Position found:
   Type: LONG
   Size: 100
   PnL: +50 USDT
🎉 Position closed successfully!
```

### Параллельные позиции:

```bash
# Открыть несколько позиций
> l BTC 0.001 20
> l ETH 1 15
> s DOGE 100 10

# Проверить все
> positions

# Закрыть нужные
> c BTC
> c ETH
```

---

## 🐛 Troubleshooting

### Ошибка: "Kill Switch: Proxy connection failed"

**Решение:**
1. Проверьте URL прокси в .env
2. Убедитесь что прокси доступна
3. Проверьте логи для деталей: `logs/trading_*.log`
4. Включите DEBUG режим: `DEBUG=true`

### Ошибка: "Node.js server is not responding"

**Решение:**
1. Убедитесь что Node.js сервер запущен в другом терминале
2. Проверьте что PORT 3000 не занят
3. Запустите: `cd node-server && npm start`
4. Проверьте установку зависимостей: `npm install`

### Ошибка: "AUTH_TOKEN not configured"

**Решение:**
1. Откройте браузер на MEXC futures
2. Откройте F12 → Network tab
3. Сделайте любой запрос
4. Найдите заголовок `authorization` (начинается с WEB...)
5. Скопируйте значение в .env → AUTH_TOKEN

### Ошибка: "Order validation failed"

**Проверьте:**
1. **Размер позиции:** Не меньше минимума, не больше максимума
2. **Плечо:** Не превышает максимум контракта
3. **Баланс:** Достаточно для требуемой маржи
4. Отладка: Включите DEBUG режим для деталей

---

## 🏗️ Архитектура проекта

```
MexcTradingBot/
├── Program.cs                    # Точка входа, CLI loop
├── MexcTradingBot.csproj        # Конфигурация проекта
├── .env                          # Ваши учетные данные (не коммитить!)
├── .env.example                  # Шаблон .env
├── sdk.md                        # Документация SDK
├── README.md                     # Этот файл
│
├── Models/
│   ├── Order.cs                  # Структура ордера
│   ├── Position.cs               # Структура позиции
│   └── CommandResult.cs          # Результат команды
│
├── Services/
│   ├── Logger.cs                 # Логирование в консоль и файл
│   ├── ConfigManager.cs          # Загрузка .env
│   └── TradingService.cs         # Бизнес-логика торговли
│
├── Core/
│   ├── CommandParser.cs          # Парсинг команд (l, s, c, help...)
│   ├── ValidationService.cs      # Проверка параметров (4 шага)
│   └── Helpers.cs                # Вспомогательные функции
│
├── Integration/
│   ├── ProxyValidator.cs         # Kill Switch и проверка прокси
│   └── NodeSdkWrapper.cs         # HTTP клиент к Node.js серверу
│
├── logs/
│   └── trading_YYYY-MM-DD.log   # Логи торговли
│
└── node-server/
    ├── index.js                  # Express HTTP сервер
    ├── package.json              # Node.js зависимости
    └── README.md                 # Инструкции Node.js сервера
```

---

## 📝 Технические детали

### Аутентификация

**REST API:** WEB token из браузера (находится в заголовке Authorization)
**WebSocket:** API Key + Secret Key для HMAC подписи

### Типы ордеров

- `1` = Limit (лимитный)
- `5` = Market (рыночный - используется в приложении)

### Стороны ордеров

- `1` = Open long (открыть лонг)
- `3` = Open short (открыть шорт)
- `2` = Close short (закрыть шорт)
- `4` = Close long (закрыть лонг)

### Марж (Margin)

```
Требуемая маржа = (Размер позиции × Текущая цена) / Плечо

Пример:
- Размер: 0.001 BTC
- Цена: $45,000
- Плечо: 10x
- Маржа = (0.001 × 45,000) / 10 = 4.5 USDT
```

---

## ⚡ Производительность

- **Инициализация:** ~3-5 сек (проверка прокси)
- **Открытие позиции:** ~1-2 сек (валидация + ордер)
- **Закрытие позиции:** ~1-2 сек
- **Получение баланса:** ~0.5 сек

Все команды выполняются через HTTP (быстро) с полной валидацией.

---

## 🔄 Будущие улучшения

- [ ] Поддержка 10 параллельных аккаунтов
- [ ] WebSocket для real-time обновлений
- [ ] Сохранение истории команд
- [ ] GUI интерфейс вместо CLI
- [ ] Автоматические стратегии торговли

---

## ⚖️ Ответственность

⚠️ **Важно:**
- Используйте малые суммы для тестирования
- Проверяйте параметры перед открытием позиций
- Kill Switch защищает от утечки IP, но не от ошибок пользователя
- Всегда проверяйте баланс перед торговлей

---

## 📞 Поддержка

При возникновении проблем:
1. Проверьте логи: `logs/trading_*.log`
2. Включите DEBUG режим: `DEBUG=true` в .env
3. Убедитесь что прокси доступна
4. Проверьте что Node.js сервер запущен

---

## 📄 Лицензия

MIT License - используйте на свой риск!

---

**Создано:** Ноябрь 2024
**Версия:** 1.0.0
**Статус:** Production Ready (с Kill Switch)
