# NewLife.NovaDb


![GitHub License](https://img.shields.io/github/license/NewLifeX/NewLife.NovaDb?logo=github)
![NuGet Downloads](https://img.shields.io/nuget/dt/NewLife.NovaDb?logo=nuget)
![NuGet](https://img.shields.io/nuget/v/NewLife.NovaDb?logo=nuget)
![NuGet prerelease](https://img.shields.io/nuget/vpre/NewLife.NovaDb?label=dev%20nuget&logo=nuget)
[![test](https://img.shields.io/github/actions/workflow/status/NewLifeX/NewLife.NovaDb/test.yml?branch=master&label=test&logo=github)](https://github.com/NewLifeX/NewLife.NovaDb/actions/workflows/test.yml)
[![locales](https://img.shields.io/badge/locales-11-2ea44f?logo=dotnet)](Doc/多语言本地化.md)
![platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS%20%7C%20Android%20%7C%20iOS-blue)
![arch](https://img.shields.io/badge/arch-x64%20%7C%20arm64%20%7C%20loongarch64%20%7C%20riscv64%20%7C%20s390x-orange)
[![contributors](https://img.shields.io/github/contributors/NewLifeX/NewLife.NovaDb?logo=github)](https://github.com/NewLifeX/NewLife.NovaDb/graphs/contributors)
<!-- lang:start -->
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [한국어](README.ko.md) | [العربية](README.ar.md)
<!-- lang:end -->

> ⚠️ Этот перевод может отставать от последней версии; актуальным является [English README](README.md).

Гибридная база данных среднего и большого размера, реализованная на **C#**, работающая на **платформе .NET** (поддержка .NET Framework 4.5 ~ .NET 10), поддерживающая двойной встроенный/серверный режим, интегрирующая реляционные, временные ряды, очереди сообщений и NoSQL (KV) возможности.

## Представление продукта

`NewLife.NovaDb` (сокращенно `Nova`) — это основная инфраструктура экосистемы NewLife, интегрированный движок данных для приложений .NET. Удалив многие нишевые функции (такие как хранимые процедуры/триггеры/оконные функции), он достигает более высокой производительности чтения/записи и более низких эксплуатационных расходов; объем данных логически не ограничен (ограничен диском и стратегиями разбиения) и может заменить SQLite/MySQL/Redis/TDengine в конкретных сценариях.

### Основные возможности

- **Двойной режим развертывания**:
  - **Встроенный режим**: Работает как библиотека, как SQLite, с данными, хранящимися в локальных папках, нулевая конфигурация
  - **Серверный режим**: Автономный процесс + протокол TCP, сетевой доступ, как MySQL; поддерживает развертывание кластера и репликацию master-slave (один master, несколько slave)
- **Папка как база данных**: Скопируйте папку для завершения миграции/резервного копирования, процесс dump/restore не требуется. Каждая таблица имеет независимые группы файлов (`.data`/`.idx`/`.wal`).
- **Интеграция четырех движков**:
  - **Nova Engine** (общий реляционный): Индекс SkipList + транзакции MVCC (Read Committed), поддерживает CRUD, SQL-запросы, JOIN
  - **Flux Engine** (временные ряды + MQ): Временное разбиение Append Only, поддерживает автоочистку TTL, группы потребителей в стиле Redis Stream + Pending + Ack; колоночное запечатывание блоков с типо-зависимым кодированием (Delta/DeltaDelta/XOR/RLE/словарное) и блочным сжатием LZ4, предварительная агрегация rollup с автоматической маршрутизацией агрегатных запросов, группировка по окнам SESSION/STATE и отчёт о степени сжатия через `_sys.flux_compression`
  - **Режим KV** (хранилище ключ-значение): Независимый движок Bitcask (индекс в памяти + значения на диске), поддержка TTL, изоляция нескольких таблиц
  - **ADO.NET Provider**: Автоматически распознает встроенный/серверный режим, нативная интеграция с XCode ORM
- **Динамическое разделение горячих и холодных индексов**: Горячие данные полностью загружаются в физическую память (узлы SkipList), холодные данные выгружаются в MMF с сохранением только разреженного каталога. Таблица из 10 миллионов строк, запрашивающая только последние 10 000 строк, использует < 20 МБ памяти.
- **Чистый управляемый код**: Нет зависимостей от нативных компонентов (чистый C#/.NET), легко развертывать на разных платформах и в ограниченных средах.

### Движки хранения

| Движок | Структура данных | Варианты использования |
|--------|-----------------|------------------------|
| **Nova Engine** | SkipList (Разделение памяти+MMF горячих-холодных данных) | Общий CRUD, таблицы конфигурации, бизнес-заказы, пользовательские данные |
| **Flux Engine** | Временное разбиение (Append Only) | Датчики IoT, сбор логов, внутренние очереди сообщений, журналы аудита |
| **Режим KV** | Bitcask (индекс в памяти + значения на диске) | Распределенные блокировки, кэширование, хранилище сеансов, счетчики, центр конфигурации |

### Типы данных

| Категория | Тип SQL | Соответствие C# | Описание |
|-----------|---------|-----------------|----------|
| Boolean | `BOOL` | `Boolean` | 1 байт |
| Integer | `INT` / `BIGINT` | `Int32` / `Int64` | 4/8 байт |
| Float | `DOUBLE` | `Double` | 8 байт |
| Decimal | `DECIMAL` | `Decimal` | 128 бит, единая точность |
| String | `STRING` / `STRING(n)` | `String` | UTF-8; `(n)` - максимум символов, проверяется при записи |
| Binary | `BINARY` / `BINARY(n)` | `Byte[]` | Переменная длина; `(n)` - максимум байт, проверяется при записи |
| DateTime | `DATETIME` | `DateTime` | Точность до Ticks (100 наносекунд) |
| GeoPoint | `GEOPOINT` | Пользовательская структура | Координаты широты/долготы, с запросами расстояния/полигона |
| Vector | `VECTOR(n)` | `Single[]` | Поиск AI-векторов, с запросами ближайших соседей KNN |

### Возможности SQL

Реализовано стандартное подмножество SQL, охватывающее примерно 60% распространенных бизнес-сценариев:

| Функция | Статус | Описание |
|---------|--------|----------|
| DDL | ✅ | CREATE/DROP TABLE/INDEX/DATABASE, ALTER TABLE (ADD/MODIFY/DROP COLUMN, COMMENT), с IF NOT EXISTS, PRIMARY KEY, UNIQUE, ENGINE |
| DML | ✅ | INSERT (несколько строк), UPDATE, DELETE, UPSERT (ON DUPLICATE KEY UPDATE), TRUNCATE TABLE |
| Запрос | ✅ | SELECT/WHERE/ORDER BY/GROUP BY/HAVING/LIMIT/OFFSET |
| Агрегация | ✅ | COUNT/SUM/AVG/MIN/MAX |
| JOIN | ✅ | INNER/LEFT/RIGHT JOIN (Nested Loop), поддерживает псевдонимы таблиц |
| Параметризация | ✅ | Заполнители @param |
| Транзакция | ✅ | MVCC, Read Committed, COMMIT/ROLLBACK |
| Функции SQL | ✅ | Строковые/числовые/даты/преобразования/условные/хэш функции (80+ функций) |
| Подзапрос | ✅ | Подзапросы IN/EXISTS |
| Диалект MySQL | ✅ | Экранирование обратной косой чертой, квалификаторы `бд.таблица`, тип `BIT`, `столбец bool = 0/1`, метаданные `information_schema`, `FOR UPDATE` (синтаксис принимается, блокировки нет) |
| Полнотекстовый поиск | ✅ | Полнотекстовый индекс с BM25-оценкой, Top-K результаты для гибридного поиска RAG |
| Расширенный | ❌ | Нет представлений/триггеров/хранимых процедур/оконных функций |

---

## Руководство по использованию

### Установка

Установите основной пакет NovaDb через NuGet:

```shell
dotnet add package NewLife.NovaDb
```

### Способы доступа

NovaDb предоставляет два клиентских способа доступа для различных сценариев:

| Способ доступа | Целевой движок | Описание |
|----------------|----------------|----------|
| **ADO.NET + SQL** | Nova (реляционный), Flux (временные ряды) | Стандартные `DbConnection`/`DbCommand`/`DbDataReader`, совместимы со всеми ORM |
| **NovaClient** | MQ (очередь сообщений), KV (хранилище ключ-значение) | RPC-клиент, предоставляющий API для публикации/потребления/подтверждения сообщений и чтения/записи KV |

---

### 1. Реляционная база данных (ADO.NET + SQL)

Реляционный движок (Nova Engine) доступен через стандартный интерфейс ADO.NET. `Data Source` в строке подключения указывает на встроенный режим; `Server` — на серверный режим.

#### 1.1 Встроенный режим (быстрый старт за 5 минут)

Встроенный режим не требует отдельного сервиса, идеален для настольных приложений, IoT-устройств и модульных тестов.

```csharp
using NewLife.NovaDb.Client;

// Создание подключения (встроенный режим, папка как база данных)
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

// Создание таблицы
using var cmd = conn.CreateCommand();
cmd.CommandText = @"CREATE TABLE IF NOT EXISTS users (
    id   INT PRIMARY KEY AUTO_INCREMENT,
    name STRING(50) NOT NULL,
    age  INT DEFAULT 0,
    created DATETIME
)";
cmd.ExecuteNonQuery();

// Вставка данных
cmd.CommandText = "INSERT INTO users (name, age, created) VALUES ('Alice', 25, NOW())";
cmd.ExecuteNonQuery();

// Пакетная вставка
cmd.CommandText = @"INSERT INTO users (name, age) VALUES
    ('Bob', 30),
    ('Charlie', 28)";
cmd.ExecuteNonQuery();

// Запрос данных
cmd.CommandText = "SELECT * FROM users WHERE age >= 25 ORDER BY age";
using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"id={reader["id"]}, name={reader["name"]}, age={reader["age"]}");
}
```

#### 1.2 Серверный режим

Серверный режим обеспечивает удаленный доступ по TCP, поддерживая множество одновременных клиентских подключений.

**Запуск сервера:**

```csharp
using NewLife.NovaDb.Server;

var svr = new NovaServer(3306) { DbPath = "./data" };
svr.Start();
Console.ReadLine();
svr.Stop("Manual shutdown");
```

**Подключение клиента ADO.NET (API идентичен встроенному режиму):**

```csharp
using var conn = new NovaConnection
{
    ConnectionString = "Server=127.0.0.1;Port=3306;Database=mydb"
};
conn.Open();

using var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT * FROM users WHERE age > 20";
using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"name={reader["name"]}");
}
```

#### 1.3 Параметризованные запросы

Параметризованные запросы предотвращают SQL-инъекции с использованием именованных параметров `@name`:

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT * FROM users WHERE age > @minAge AND name LIKE @pattern";
cmd.Parameters.Add(new NovaParameter("@minAge", 18));
cmd.Parameters.Add(new NovaParameter("@pattern", "A%"));

using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"{reader["name"]}, {reader["age"]}");
}
```

#### 1.4 Агрегация и скалярные запросы

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT COUNT(*) FROM users";
var count = Convert.ToInt32(cmd.ExecuteScalar());
Console.WriteLine($"Total users: {count}");

cmd.CommandText = "SELECT AVG(age) FROM users WHERE age > 0";
var avgAge = Convert.ToDouble(cmd.ExecuteScalar());
Console.WriteLine($"Average age: {avgAge:F1}");
```

#### 1.5 Транзакции

NovaDb реализует изоляцию транзакций на основе MVCC с уровнем изоляции по умолчанию Read Committed:

```csharp
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

using var tx = conn.BeginTransaction();
try
{
    using var cmd = conn.CreateCommand();
    cmd.Transaction = tx;

    // Списание остатка
    cmd.CommandText = "UPDATE products SET stock = stock - 1 WHERE id = 1 AND stock > 0";
    var affected = cmd.ExecuteNonQuery();
    if (affected == 0) throw new InvalidOperationException("Insufficient stock");

    // Создание заказа
    cmd.CommandText = "INSERT INTO orders (product_id, amount) VALUES (1, 1)";
    cmd.ExecuteNonQuery();

    tx.Commit();
}
catch
{
    tx.Rollback();
    throw;
}
```

#### 1.6 JOIN-запросы

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = @"
    SELECT o.id, u.name, o.total
    FROM orders o
    INNER JOIN users u ON o.user_id = u.id
    WHERE o.total > @minTotal
    ORDER BY o.total DESC
    LIMIT 10";
cmd.Parameters.Add(new NovaParameter("@minTotal", 100));

using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"Order {reader["id"]}: {reader["name"]} - ${reader["total"]}");
}
```

#### 1.7 Операции DDL

```sql
-- Создание/удаление базы данных
CREATE DATABASE shop;
DROP DATABASE shop;

-- Изменение структуры таблицы
ALTER TABLE products ADD COLUMN category STRING;
ALTER TABLE products MODIFY COLUMN name STRING(200);
ALTER TABLE products DROP COLUMN category;

-- Управление индексами
CREATE INDEX idx_name ON users (name);
CREATE UNIQUE INDEX idx_email ON users (email);
DROP INDEX idx_name ON users;
```

#### 1.8 UPSERT

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = @"
    INSERT INTO products (id, name, price) VALUES (1, 'Laptop', 5499.00)
    ON DUPLICATE KEY UPDATE price = 5499.00";
cmd.ExecuteNonQuery();
```

#### 1.9 Справочник по строке подключения

| Параметр | Пример | Описание |
|----------|--------|----------|
| `Data Source` | `Data Source=./mydb` | Встроенный режим, путь к папке базы данных |
| `Server` | `Server=127.0.0.1` | Серверный режим, адрес сервера |
| `Port` | `Port=3306` | Порт сервера (по умолчанию 3306) |
| `Database` | `Database=mydb` | Имя базы данных |
| `WalMode` | `WalMode=Full` | Режим WAL (Full/Normal/None) |
| `ReadOnly` | `ReadOnly=true` | Режим только для чтения |

> Если уровень данных работает в одном процессе с XCode, XCode при первом подсчёте отбрасывает сохранённый кэш количества строк (`Data/DataCache.config`), когда обнаруживает отсутствующую или пустую таблицу. Поэтому после очистки или восстановления папки базы `InitData` не считает, что таблица уже заполнена, и не пропускает инициализацию.

---

### 2. База данных временных рядов (ADO.NET + SQL)

Движок временных рядов (Flux Engine) также доступен через ADO.NET + SQL. Укажите `ENGINE=FLUX` при создании таблиц.

#### 2.1 Создание таблицы временных рядов

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = @"CREATE TABLE IF NOT EXISTS metrics (
    timestamp DATETIME,
    device_id STRING(50),
    temperature DOUBLE,
    humidity DOUBLE
) ENGINE=FLUX";
cmd.ExecuteNonQuery();
```

#### 2.2 Запись данных временных рядов

```csharp
// Одиночная вставка
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity)
    VALUES (NOW(), 'sensor-001', 23.5, 65.0)";
cmd.ExecuteNonQuery();

// Пакетная вставка
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity) VALUES
    ('2025-07-01 10:00:00', 'sensor-001', 22.1, 60.0),
    ('2025-07-01 10:01:00', 'sensor-001', 22.3, 61.0),
    ('2025-07-01 10:02:00', 'sensor-002', 25.0, 55.0)";
cmd.ExecuteNonQuery();
```

#### 2.3 Запрос по временному диапазону

```csharp
cmd.CommandText = @"SELECT device_id, temperature, humidity, timestamp
    FROM metrics
    WHERE timestamp >= @start AND timestamp < @end
    ORDER BY timestamp DESC";
cmd.Parameters.Add(new NovaParameter("@start", DateTime.Now.AddHours(-1)));
cmd.Parameters.Add(new NovaParameter("@end", DateTime.Now));

using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"[{reader["timestamp"]}] {reader["device_id"]}: " +
        $"temp={reader["temperature"]}°C, humidity={reader["humidity"]}%");
}
```

#### 2.4 Агрегационный анализ

```csharp
cmd.CommandText = @"SELECT device_id, COUNT(*) AS cnt, AVG(temperature) AS avg_temp,
        MIN(temperature) AS min_temp, MAX(temperature) AS max_temp
    FROM metrics
    WHERE timestamp >= @start
    GROUP BY device_id";
cmd.Parameters.Add(new NovaParameter("@start", DateTime.Now.AddDays(-1)));

using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"{reader["device_id"]}: avg={reader["avg_temp"]:F1}°C, " +
        $"min={reader["min_temp"]}°C, max={reader["max_temp"]}°C, count={reader["cnt"]}");
}
```

#### 2.5 Политика хранения данных

Таблицы временных рядов поддерживают автоматическую очистку устаревших шардов по TTL, сохраняя данные по времени или объёму:

```csharp
// Настройка параметров временных рядов через DbOptions
var options = new DbOptions
{
    FluxPartitionHours = 1,        // Один раздел в час
    FluxDefaultTtlSeconds = 86400, // Хранить данные 24 часа
};
```

---

### 3. Очередь сообщений (NovaClient)

NovaDb реализует очередь сообщений в стиле Redis Stream на основе движка временных рядов Flux. Доступ к очереди сообщений осуществляется через RPC-интерфейс `NovaClient`.

#### 3.1 Подключение к серверу

```csharp
using NewLife.NovaDb.Client;

using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();
```

#### 3.2 Публикация сообщений

```csharp
// Выполнение SQL через RPC для вставки сообщения в таблицу Flux
var affected = await client.ExecuteAsync(
    "INSERT INTO order_events (timestamp, orderId, action, amount) " +
    "VALUES (NOW(), 10001, 'created', 299.00)");
Console.WriteLine($"Message published, affected rows: {affected}");
```

#### 3.3 Потребление сообщений

```csharp
// Чтение сообщений (по временному диапазону)
var messages = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT * FROM order_events WHERE timestamp > @since ORDER BY timestamp LIMIT 10",
    new { since = DateTime.Now.AddMinutes(-5) });
```

#### 3.4 Проверка соединения (Heartbeat)

```csharp
var serverTime = await client.PingAsync();
Console.WriteLine($"Server connected: {serverTime}");
Console.WriteLine($"Is connected: {client.IsConnected}");
```

#### 3.5 Основные возможности MQ

- **ID сообщения**: Временная метка + порядковый номер (автоинкремент в той же миллисекунде), глобально упорядочены
- **Группа потребителей**: `Topic/Stream` + `ConsumerGroup` + `Consumer` + `Pending`
- **Надёжность**: At-Least-Once, входит в Pending после чтения, Ack после успеха бизнес-логики
- **Хранение данных**: Поддерживает TTL (автоматически удаляет старые шарды по времени/размеру файла)
- **Отложенные сообщения**: Укажите длительность задержки или точное время доставки
- **Очередь недоставленных сообщений**: Автоматически попадает в DLQ после превышения максимального числа повторов

---

### 4. KV-хранилище ключ-значение (NovaClient)

Доступ к KV-хранилищу осуществляется через `NovaClient`. Укажите `ENGINE=KV` при создании таблиц. KV-таблицы имеют фиксированную схему `Key + Value + TTL`.

#### 4.1 Создание KV-таблицы

```csharp
using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();

// Создание KV-таблицы (TTL по умолчанию 7200 секунд = 2 часа)
await client.ExecuteAsync(@"CREATE TABLE IF NOT EXISTS session_cache (
    Key STRING(200) PRIMARY KEY, Value BINARY, TTL DATETIME
) ENGINE=KV DEFAULT_TTL=7200");
```

#### 4.2 Чтение/запись данных

```csharp
// Запись (семантика UPSERT)
await client.ExecuteAsync(
    "INSERT INTO session_cache (Key, Value, TTL) VALUES ('session:1001', 'user-data', " +
    "DATEADD(NOW(), 30, 'MINUTE')) ON DUPLICATE KEY UPDATE Value = 'user-data'");

// Чтение
var result = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT Value FROM session_cache WHERE Key = 'session:1001' " +
    "AND (TTL IS NULL OR TTL > NOW())");

// Удаление
await client.ExecuteAsync("DELETE FROM session_cache WHERE Key = 'session:1001'");
```

#### 4.3 Атомарный инкремент (счётчик)

```csharp
await client.ExecuteAsync(
    "INSERT INTO counters (Key, Value) VALUES ('page:views', 1) " +
    "ON DUPLICATE KEY UPDATE Value = Value + 1");
```

#### 4.4 Распределённая блокировка

```csharp
// Попытка захвата блокировки (вставка проходит только когда ключа ещё нет)
var locked = await client.ExecuteAsync(
    "INSERT INTO dist_lock (Key, Value, TTL) VALUES ('lock:order:123', 'worker-1', " +
    "DATEADD(NOW(), 30, 'SECOND'))");

if (locked > 0)
{
    try
    {
        // Блокировка захвачена, выполняем бизнес-логику
    }
    finally
    {
        await client.ExecuteAsync("DELETE FROM dist_lock WHERE Key = 'lock:order:123'");
    }
}
```

#### 4.5 Обзор возможностей KV

| Операция | Описание |
|----------|----------|
| `Get` | Чтение значения с ленивой проверкой TTL |
| `Set` | Установка значения с опциональным TTL |
| `Add` | Добавление только при отсутствии ключа (распределённая блокировка) |
| `Delete` | Удаление ключа |
| `Inc` | Атомарный инкремент/декремент (счётчик) |
| `TTL` | Автоматическая невидимость по истечении, периодическая фоновая очистка |

---

## Безопасность данных и режимы WAL

NovaDb предоставляет три стратегии персистентности WAL:

| Режим | Описание | Варианты использования |
|-------|----------|------------------------|
| `FULL` | Синхронная запись на диск, немедленный сброс при каждом коммите | Финансовые/торговые сценарии, максимальная безопасность данных |
| `NORMAL` | Асинхронный сброс каждую 1с (по умолчанию) | Большинство бизнес-сценариев, баланс производительности и безопасности |
| `NONE` | Полностью асинхронный, без проактивного сброса | Временные данные/кэш сценарии, максимальная пропускная способность |

> Выбор режима, отличного от синхронного (`FULL`), означает принятие возможной потери данных в сценариях сбоя/отключения питания.

## Кластерное развертывание

NovaDb поддерживает архитектуру **один master — несколько slave** с асинхронной репликацией данных через Binlog:

```
┌──────────┐    Binlog Sync    ┌──────────┐
│  Master   │ ──────────────→  │  Slave 1  │
│  (R/W)    │                  │  (R/O)    │
└──────────┘                  └──────────┘
      │         Binlog Sync    ┌──────────┐
      └──────────────────────→ │  Slave 2  │
                               │  (R/O)    │
                               └──────────┘
```

- Узел master обрабатывает все операции записи; узлы slave обеспечивают запросы только для чтения
- Асинхронная репликация через Binlog с поддержкой возобновления с точки прерывания
- Уровень приложения отвечает за разделение чтения/записи

## Дорожная карта

| Версия | Планируемые функции |
|--------|---------------------|
| **v1.0** (Завершено) | Двойной встроенный+серверный режим, движки Nova/Flux/KV, SQL DDL/DML/SELECT/JOIN, транзакции/MVCC, WAL/восстановление, разделение горячих-холодных данных, разбиение, группы потребителей MQ, ADO.NET Provider, синхронизация master-slave кластера |
| **v1.1** (Завершено) | Функции SQL уровня P0 (строковые/числовые/даты/преобразования/условные ~30 функций) |
| **v1.2** (Завершено) | Блокирующее чтение MQ, операции KV Add/Inc, функции SQL уровня P1 |
| **v1.3** (Завершено) | Отложенные сообщения MQ, очередь недоставленных сообщений |
| **v2.0** (Завершено) | Геокодирование GeoPoint + тип Vector (поиск AI-векторов), расширение GIS, полнотекстовый поиск (BM25), NovaVectorStore (IVectorStore, многоколлекционная), инкрементальные материализованные представления, управление Binlog, наблюдаемость и инструменты управления |
| **v2.1** (Завершено) | Колоночное запечатывание временных рядов + блочное сжатие (числовое кодирование + LZ4), предварительная агрегация rollup с дозаполнением и автоматической маршрутизацией запросов, группировка SESSION/STATE_WINDOW, отчёт о степени сжатия, поддержка NativeAOT с многоплатформенным CI (win-x64/linux-x64/linux-arm64/loongarch64) |

## Позиционирование

NovaDb не стремится к полному соответствию стандарту SQL92, а охватывает 80% часто используемого бизнес-подмножества в обмен на следующие дифференцированные возможности:

| Дифференциация | Описание |
|----------------|----------|
| **Чистый .NET управляемый** | Нет нативных зависимостей, развертывание через xcopy, нулевые накладные расходы на сериализацию в том же процессе с приложениями .NET |
| **Двойной встроенный+серверный режим** | Встроенный для разработки/отладки, как SQLite, автономный сервис для продакшена, как MySQL, тот же API |
| **Папка как база данных** | Скопируйте папку для завершения миграции/резервного копирования, dump/restore не требуется |
| **Разделение горячих-холодных индексов** | Таблица из 10M строк, запрашивающая только горячие точки, использует < 20 МБ памяти, холодные данные автоматически выгружаются в MMF |
| **Интеграция четырех движков** | Один компонент охватывает распространенные сценарии SQLite + TDengine + Redis, уменьшает количество операционных компонентов |
| **Нативная интеграция NewLife** | Прямая адаптация с XCode ORM + ADO.NET, драйверы третьих сторон не требуются |

## Карта экосистемы

NewLife — это многоуровневая экосистема независимо версионируемых open-source проектов. Карта ниже дословно используется во всех репозиториях NewLife; каждый проект ссылается на свой репозиторий и свой основной пакет NuGet.

| Проект | Что делает | Загрузки |
| --- | --- | --- |
| **Базовый** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Логирование, конфигурация, кэширование, сеть, сериализация, планирование и APM-трассировка. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Промежуточное ПО данных: отдельные таблицы масштаба десятков миллиардов строк, автоматическое секционирование, разделение чтения и записи, более 10 баз данных. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Высокопроизводительная сетевая библиотека: 1,77M pps / 14,5 Гбит/с на машину (TCP 1KB, 2026-10), 4M долгоживущих TCP-соединений. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Протокольная связь и RPC-фреймворк для клиент-серверных приложений и IoT-устройств. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Устанавливает .NET-приложения как демоны ОС: службы Windows и systemd в Linux. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Шаблоны проектов `dotnet new` для консоли, web, API, службы, данных и IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Данные и обмен сообщениями** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Клиент Redis с микросекундной задержкой, миллионами операций в секунду и встроенными очередями сообщений. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Полностью управляемый клиент RocketMQ для Apache RocketMQ и Alibaba Cloud Message Queue. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Клиент и сервер MQTT, включая подключение к Alibaba Cloud IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Гибридная база данных на C#: встроенная или сетевая, реляционная, временных рядов, очередь сообщений и KV в одном. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Драйвер MySql и вспомогательный слой на основе стека данных NewLife. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Полностью управляемый ADO.NET-драйвер TDengine с транспортами REST, WebSocket и нативного RPC, без нативных зависимостей. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Чистый C#-драйвер ADO.NET для Presto/Trino без сторонних зависимостей, с интеграцией с XCode ORM. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web и распределённые системы** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Фреймворк быстрой разработки админ-платформ: права, SSO, сервер OAuth и CRUD-скаффолдинг. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Пример разделённого фронтенда для Cube: backend WebAPI со Swagger и клиенты React, Vue и Blazor. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Распределённая сервисная платформа: управление узлами, APM, центр конфигурации, реестр и центр публикации. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Распределённая платформа задач и планирования данных в реальном времени с секционированием, повторами и дозаполнением. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI и компьютерное зрение** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Единый клиент для 46 поставщиков LLM плюс ChatAI — готовое веб-приложение для чата. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Полностью управляемая основа для работы с изображениями: модель пикселей, контракты кодеков, рисование и метаданные без нативных зависимостей. | — |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Алгоритмы компьютерного зрения: OCR, штрихкоды, обнаружение объектов и распознавание лиц на базе NewLife.Imaging. | — |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Табличное машинное обучение для .NET: таблицы базы данных и листы Excel превращаются в готовые к развёртыванию модели прогнозирования и классификации. | — |
| **Промышленность и IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Стандартная библиотека IoT, определяющая контракты протоколов и абстракции устройств. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Реализация Modbus TCP/RTU/ASCII поверх NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Протокол Siemens PLC поверх NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Протокол Omron PLC поверх NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Протокол Mitsubishi Melsec PLC поверх NewLife.IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Драйвер связи с ПЛК Schneider на основе Modbus TCP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Клиент OPC для доступа к промышленным данным. | — |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Стек протокола автоматизации зданий BACnet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Протокол LoRaWAN со сверхнизким энергопотреблением для дальней связи IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Лёгкая open-source платформа IoT с управлением шлюзами и устройствами. | — |
| **Телематика транспорта** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Протокол позиционирования транспорта JT/T 808: более 70 типов сообщений, 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Межплатформенный протокол JT/T 809 для органов управления транспортом. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Автомобильное видео JT/T 1078: разбор RTP, ремультиплексирование в FLV/fMP4 и прямая трансляция. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Прикладные компоненты** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Один пакет для Excel, Word, PPT, PDF и более 15 форматов документов. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Кроссплатформенное аудио: кодеки, ввод-вывод устройств, DSP, контейнеры и потоковая передача. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Видеокодеки, форматы контейнеров, обработка кадров и потоковая передача. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Единый интерфейс к Baidu, AMap, Tencent и Tianditu с геокодированием и преобразованием координат. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Геолокация IPv4 с офлайн-базой, отображаемой в память, и онлайн-API как резервом. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Библиотека определения китайских праздников и переносов рабочих дней со встроенными данными по годам и поддержкой лунных праздников, полностью офлайн. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Инструменты и продукты** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Инструменты разработчика: сеть, последовательный порт, шифрование, регулярные выражения, Modbus и MQTT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Расширения для модульных тестов: базовые классы, тесты на основе данных и поддержка внедрения зависимостей. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Самостоятельно размещаемая система управления исходным кодом Git. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Автоматически устанавливает подходящую среду выполнения .NET при запуске на старом хосте. | — |

> Бейджи показывают основной пакет каждого проекта; пакеты тем, расширений и сателлитов перечислены на соответствующих страницах NuGet. Более 30 пакетов, не перечисленных здесь (FTP, расширения Office, драйверы протоколов и другие), доступны в [организации NewLifeX](https://github.com/NewLifeX) и на [newlifex.com](https://newlifex.com).


## Команда

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

Команда NewLife основана в 2002 году и более двух десятилетий работает в экосистеме .NET и IoT, поддерживает около 100 проектов с открытым кодом (44 из них — основные) и предлагает интегрированные программно-аппаратные решения для энергетики, логистики, здравоохранения, промышленной автоматизации и интернет-отрасли. Мы следуем девизу «в учении нет старших — мастерство приносит уважение».

Open-source компоненты скачали <!--nuget-total:start-->6.48M<!--nuget-total:end--> раз с NuGet (по всей экосистеме, по состоянию на 2026-10).

Сайт: https://newlifex.com · Организация open source: https://github.com/NewLifeX

<details>
<summary>Официальный аккаунт WeChat: 智能大石头 (отсканируйте, чтобы подписаться)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

