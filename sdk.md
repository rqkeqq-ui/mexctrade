# 📘 MEXC Futures SDK - Полное описание

## **Основная информация**

**MEXC Futures SDK** — это неофициальный TypeScript SDK для торговли фьючерсами на бирже MEXC. Он использует reverse-engineered браузерные endpoints и сессионные токены. SDK позволяет выполнять операции с ордерами, получать данные о рынке и подписываться на обновления в реальном времени через WebSocket.

**Версия:** 1.5.1
**Автор:** oboshto
**Репозиторий:** https://github.com/oboshto/mexc-futures-sdk

---

## **🔧 Установка и зависимости**

```bash
npm install mexc-futures-sdk
```

**Зависимости:**
- `axios` (^1.6.0) — HTTP клиент для REST API
- `ws` (^8.18.2) — WebSocket клиент для real-time данных
- `md5` (^2.3.0) — криптография для подписей

**DevDependencies:** TypeScript, Jest, ts-node, dotenv

---

## **🔑 Аутентификация**

SDK поддерживает два типа аутентификации:

### **REST API - Браузерный токен (WEB token)**
Используется для REST API запросов:

1. Откройте MEXC фьючерсы в браузере
2. Откройте Developer Tools (F12) → Network tab
3. Сделайте любой запрос к `futures.mexc.com`
4. Найдите заголовок `authorization` (начинается с "WEB...")
5. Скопируйте значение токена

```typescript
const client = new MexcFuturesClient({
  authToken: "WEB_YOUR_TOKEN_HERE"
});
```

### **WebSocket - API ключи**
Используются для WebSocket соединений:

1. Перейдите в MEXC API Management
2. Создайте API Key и Secret Key
3. Разрешите permissions для фьючерсов

```typescript
const ws = new MexcFuturesWebSocket({
  apiKey: "YOUR_API_KEY",
  secretKey: "YOUR_SECRET_KEY"
});
```

---

## **📋 REST API - Основные команды (MexcFuturesClient)**

### **Рыночные данные (публичные)**

| Команда | Параметры | Возвращает | Описание |
|---------|-----------|-----------|---------|
| `getTicker(symbol)` | `symbol: string` | `TickerResponse` | Данные о текущей цене и объемах |
| `getContractDetail(symbol?)` | `symbol?: string` | `ContractDetailResponse` | Информация о контрактах (все или конкретный) |
| `getContractDepth(symbol, limit?)` | `symbol: string, limit?: number` | `ContractDepthResponse` | Стакан заявок (порядок книга) |

**Пример:**
```typescript
const ticker = await client.getTicker("BTC_USDT");
console.log(ticker.data.lastPrice); // Текущая цена

const contracts = await client.getContractDetail("BTC_USDT");
console.log(contracts.data.maxLeverage); // Максимальный рычаг

const depth = await client.getContractDepth("BTC_USDT", 5);
console.log(depth.bids[0]); // Лучшая цена покупки
```

---

### **Управление ордерами (приватные)**

| Команда | Параметры | Возвращает | Описание |
|---------|-----------|-----------|---------|
| `submitOrder(params)` | `SubmitOrderRequest` | `SubmitOrderResponse` | Создать ордер |
| `cancelOrder(orderIds)` | `orderIds: number[]` | `CancelOrderResponse` | Отменить ордеры (до 50 одновременно) |
| `cancelOrderByExternalId(params)` | `params: CancelOrderByExternalIdRequest` | `CancelOrderByExternalIdResponse` | Отменить по external ID |
| `cancelAllOrders(params?)` | `params?: CancelAllOrdersRequest` | `CancelAllOrdersResponse` | Отменить все ордеры |
| `getOrder(orderId)` | `orderId: number \| string` | `GetOrderResponse` | Получить информацию об ордере |
| `getOrderByExternalId(symbol, externalOid)` | `symbol: string, externalOid: string` | `GetOrderResponse` | Получить ордер по external ID |
| `getOrderHistory(params)` | `OrderHistoryParams` | `OrderHistoryResponse` | История ордеров |
| `getOrderDeals(params)` | `OrderDealsParams` | `OrderDealsResponse` | Детали исполнений ордеров |

**Пример создания ордера:**
```typescript
// Market order (мгновенное исполнение)
const order = await client.submitOrder({
  symbol: "BTC_USDT",
  price: 50000,        // обязателен даже для market orders
  vol: 0.001,          // объем
  side: 1,             // 1=open long, 2=close short, 3=open short, 4=close long
  type: 5,             // 5=market order
  openType: 1,         // 1=isolated margin, 2=cross margin
  leverage: 10,        // требуется для isolated margin
  externalOid: "my-order-123", // опционально
  stopLossPrice: 45000,         // опционально
  takeProfitPrice: 55000        // опционально
});
```

---

### **Информация об аккаунте (приватные)**

| Команда | Параметры | Возвращает | Описание |
|---------|-----------|-----------|---------|
| `getAccountAsset(currency)` | `currency: string` | `AccountAssetResponse` | Баланс конкретной валюты |
| `getOpenPositions(symbol?)` | `symbol?: string` | `OpenPositionsResponse` | Открытые позиции |
| `getPositionHistory(params)` | `PositionHistoryParams` | `PositionHistoryResponse` | История позиций |
| `getRiskLimit()` | — | `AccountResponse<RiskLimit[]>` | Лимиты риска |
| `getFeeRate()` | — | `AccountResponse<FeeRate[]>` | Комиссии по контрактам |
| `testConnection()` | — | `boolean` | Проверить соединение с API |

**Пример:**
```typescript
const asset = await client.getAccountAsset("USDT");
console.log(asset.data.availableBalance); // Доступный баланс

const positions = await client.getOpenPositions();
positions.data.forEach(pos => {
  console.log(`${pos.symbol}: ${pos.holdVol} (PnL: ${pos.realised})`);
});
```

---

## **🔌 WebSocket API - Real-time обновления**

### **Конфигурация подключения**
```typescript
const ws = new MexcFuturesWebSocket({
  apiKey: "YOUR_API_KEY",
  secretKey: "YOUR_SECRET_KEY",
  autoReconnect: true,        // автоматическое переподключение
  reconnectInterval: 5000,    // интервал переподключения
  pingInterval: 15000,        // интервал ping (10-20 сек рекомендуется)
  logLevel: "INFO"            // "SILENT", "ERROR", "WARN", "INFO", "DEBUG"
});

// Подключиться и войти
ws.on("connected", () => {
  ws.login(false).then(() => {
    console.log("Вход успешен");
    ws.subscribeToAll(); // Подписаться на все приватные данные
  });
});

await ws.connect();
```

---

### **События приватных данных (приватные потоки)**

| Событие | Данные | Описание |
|---------|--------|---------|
| `orderUpdate` | Order details | Изменения статуса ордера |
| `orderDeal` | Trade details | Исполнения ордеров |
| `positionUpdate` | Position data | Изменения позиций |
| `assetUpdate` | Balance data | Изменения баланса |
| `stopOrder` | Stop order data | Stop-loss / Take-profit |
| `liquidateRisk` | Risk data | Предупреждения ликвидации |
| `planOrder` | Plan order data | Плановые ордеры |
| `stopPlanOrder` | Stop plan data | Стоп-плановые ордеры |
| `adlLevel` | ADL level data | Уровень ADL (Auto Deleveraging) |
| `riskLimit` | Risk limit data | Лимиты риска |

**Пример слушателей:**
```typescript
ws.on("orderUpdate", (data) => {
  console.log(`Ордер обновлен: ${data.orderId}, статус: ${data.state}`);
});

ws.on("positionUpdate", (data) => {
  console.log(`Позиция: ${data.symbol}, объем: ${data.holdVol}, PnL: ${data.pnl}`);
});

ws.on("assetUpdate", (data) => {
  console.log(`Баланс: ${data.currency}, доступно: ${data.availableBalance}`);
});
```

---

### **События публичных данных (рыночные потоки)**

| Событие | Описание |
|---------|---------|
| `tickers` | Цены всех символов |
| `ticker` | Цена одного символа |
| `depth` | Стакан заявок (incremental) |
| `kline` | Свечи (OHLCV) |
| `deal` | Последние сделки |
| `fundingRate` | Коэффициент финансирования |
| `indexPrice` | Индексная цена |
| `fairPrice` | Справедливая цена |

---

### **Методы подписки**

**Приватные данные:**
```typescript
// Вариант 1: Все приватные данные (рекомендуется)
ws.subscribeToAll();

// Вариант 2: Фильтрованные по символам
ws.subscribeToMultiple([
  { filter: "order", rules: ["BTC_USDT", "ETH_USDT"] },
  { filter: "position", rules: ["BTC_USDT", "ETH_USDT"] },
  { filter: "asset" } // все балансы
]);

// Вариант 3: Конкретные типы
ws.subscribeToOrders(["BTC_USDT"]);
ws.subscribeToPositions(["BTC_USDT"]);
ws.subscribeToAssets();
ws.subscribeToADLLevels();
```

**Публичные данные (рынок):**
```typescript
ws.subscribeToAllTickers();           // Все цены
ws.subscribeToTicker("BTC_USDT");     // Один символ
ws.subscribeToDepth("BTC_USDT");      // Стакан (incremental)
ws.subscribeToFullDepth("BTC_USDT", 20); // Полный стакан (5, 10, или 20)
ws.subscribeToKline("BTC_USDT", "Min1"); // 1-минутные свечи
ws.subscribeToDeals("BTC_USDT");      // Последние сделки
ws.subscribeToFundingRate("BTC_USDT");
ws.subscribeToIndexPrice("BTC_USDT");
ws.subscribeToFairPrice("BTC_USDT");
```

**Интервалы свечей (KLine):**
`Min1`, `Min5`, `Min15`, `Min30`, `Min60`, `Hour4`, `Hour8`, `Day1`, `Week1`, `Month1`

---

## **📊 Типы данных и структуры**

### **Ордеры (SubmitOrderRequest)**
```typescript
interface SubmitOrderRequest {
  symbol: string;                // BTC_USDT, ETH_USDT и т.д.
  price: number;                 // Цена (обязательна для всех типов)
  vol: number;                   // Объем
  leverage?: number;             // Рычаг (обязателен для isolated)
  side: 1 | 2 | 3 | 4;          // 1=open long, 2=close short, 3=open short, 4=close long
  type: 1 | 2 | 3 | 4 | 5 | 6;  // 1=limit, 2=Post Only, 3=IOC, 4=FOK, 5=market, 6=convert
  openType: 1 | 2;              // 1=isolated margin, 2=cross margin
  positionId?: number;           // ID позиции (рекомендуется при закрытии)
  externalOid?: string;          // Внешний ID ордера
  stopLossPrice?: number;        // Цена стоп-лосса
  takeProfitPrice?: number;      // Цена тейк-профита
  positionMode?: 1 | 2;          // 1=hedge, 2=one-way
  reduceOnly?: boolean;          // Только сокращение (one-way)
}
```

### **Позиции (Position)**
```typescript
interface Position {
  positionId: number;         // ID позиции
  symbol: string;             // BTC_USDT
  positionType: 1 | 2;        // 1=long, 2=short
  openType: 1 | 2;            // 1=isolated, 2=cross
  state: 1 | 2 | 3;           // 1=holding, 2=auto-holding, 3=closed
  holdVol: number;            // Объем открытой позиции
  frozenVol: number;          // Замороженный объем
  holdAvgPrice: number;       // Средняя цена входа
  liquidatePrice: number;     // Цена ликвидации
  leverage: number;           // Рычаг
  realised: number;           // Реализованная прибыль
  adlLevel?: number;          // Уровень ADL (1-5)
  createTime: number;         // Timestamp создания
  updateTime: number;         // Timestamp обновления
}
```

### **Тикер (TickerData)**
```typescript
interface TickerData {
  symbol: string;            // BTC_USDT
  lastPrice: number;         // Последняя цена
  bid1: number;              // Лучшая цена покупки
  ask1: number;              // Лучшая цена продажи
  volume24: number;          // Объем за 24ч
  amount24: number;          // Сумма за 24ч
  holdVol: number;           // Open interest
  high24Price: number;       // Максимум за 24ч
  lower24Price: number;      // Минимум за 24ч
  riseFallRate: number;      // Изменение цены (%)
  indexPrice: number;        // Индексная цена
  fairPrice: number;         // Справедливая цена
  fundingRate: number;       // Коэффициент финансирования
  timestamp: number;         // Timestamp
}
```

### **Баланс (AccountAsset)**
```typescript
interface AccountAsset {
  currency: string;          // USDT, BTC и т.д.
  positionMargin: number;    // Маржа позиции
  availableBalance: number;  // Доступный баланс
  cashBalance: number;       // Кэш баланс
  frozenBalance: number;     // Замороженный баланс
  equity: number;            // Собственный капитал
  unrealized: number;        // Нереализованная прибыль
  bonus: number;             // Бонусы
}
```

---

## **⚠️ Коды ошибок и обработка**

SDK предоставляет специализированные классы ошибок:

```typescript
import {
  MexcAuthenticationError,    // 401 - проблемы с токеном
  MexcSignatureError,         // 602 - ошибка подписи
  MexcApiError,               // 4xx, 5xx - ошибки API
  MexcNetworkError,           // Проблемы подключения
  MexcValidationError,        // Ошибки валидации параметров
  MexcRateLimitError,         // 429 - превышен лимит запросов
  MexcFuturesError            // Базовый класс
} from "mexc-futures-sdk";
```

**Обработка ошибок:**
```typescript
try {
  const asset = await client.getAccountAsset("USDT");
} catch (error) {
  if (error instanceof MexcAuthenticationError) {
    console.log(error.getUserFriendlyMessage());
    // "Authentication failed. Your token may be expired..."
  } else if (error instanceof MexcRateLimitError) {
    console.log(`Retry after ${error.retryAfter} seconds`);
  } else if (error instanceof MexcFuturesError) {
    console.log(error.getDetails()); // Полная информация об ошибке
  }
}
```

---

## **🔐 Криптография и подписи**

SDK использует **MD5** для создания подписей:

```typescript
// mexcCrypto(key: string, obj: any): { time: string, sign: string }
const signature = mexcCrypto(authToken, requestBody);
// Добавляет headers:
// x-mxc-nonce: timestamp
// x-mxc-sign: MD5 hash
```

---

## **📌 Важные переменные и константы**

**API Base URL:**
```
https://futures.mexc.com/api/v1
```

**WebSocket URL:**
```
wss://contract.mexc.com/edge
```

**Состояния ордеров (state):**
- `1` = New (новый)
- `2` = Pending (в ожидании)
- `3` = Filled (исполнен)
- `4` = Cancelled (отменен)

**Типы ордеров (type):**
- `1` = Limit order (лимитный)
- `2` = Post Only Maker
- `3` = IOC (Immediate or Cancel)
- `4` = FOK (Fill or Kill)
- `5` = Market order (рыночный)
- `6` = Convert market to current price

**Стороны (side):**
- `1` = Open long (открыть лонг)
- `2` = Close short (закрыть шорт)
- `3` = Open short (открыть шорт)
- `4` = Close long (закрыть лонг)

---

## **🏗️ Архитектура SDK**

```
mexc-futures-sdk/
├── src/
│   ├── client.ts              # REST API клиент (MexcFuturesSDK)
│   ├── websocket.ts           # WebSocket клиент
│   ├── index.ts               # Экспорты
│   ├── types/
│   │   ├── orders.ts          # Типы ордеров
│   │   ├── account.ts         # Типы аккаунта
│   │   └── market.ts          # Типы рынка
│   └── utils/
│       ├── constants.ts       # API endpoints, headers
│       ├── headers.ts         # Генерация заголовков и подписей
│       ├── errors.ts          # Классы ошибок
│       └── logger.ts          # Логирование
├── examples/
│   ├── basic.ts               # Базовые примеры REST API
│   └── websocket.ts           # Примеры WebSocket
└── package.json
```

---

## **💡 Практические примеры**

**Полный цикл торговли:**
```typescript
import { MexcFuturesClient, MexcFuturesWebSocket } from "mexc-futures-sdk";

// 1. REST API для рынка
const client = new MexcFuturesClient({
  authToken: "WEB_YOUR_TOKEN"
});

// Получить текущую цену
const ticker = await client.getTicker("BTC_USDT");
const currentPrice = ticker.data.lastPrice;

// 2. Создать ордер
const order = await client.submitOrder({
  symbol: "BTC_USDT",
  price: currentPrice,
  vol: 0.001,
  side: 1,
  type: 5,    // market
  openType: 1,
  leverage: 10
});

const orderId = order.data; // number

// 3. WebSocket для real-time обновлений
const ws = new MexcFuturesWebSocket({
  apiKey: "YOUR_API_KEY",
  secretKey: "YOUR_SECRET_KEY"
});

ws.on("connected", () => {
  ws.login().then(() => {
    ws.subscribeToAll();
  });
});

ws.on("orderUpdate", (order) => {
  console.log(`Ордер ${order.orderId}: ${order.state}`);
});

await ws.connect();

// 4. Отменить ордер
await client.cancelOrder([orderId]);
```

---

**Это полное описание MEXC Futures SDK! 🚀**
