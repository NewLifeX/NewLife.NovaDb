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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [한국어](README.ko.md)
<!-- lang:end -->

> ⚠️ قد تتأخر هذه الترجمة عن أحدث نسخة؛ المحتوى المعتمد هو [README الإنجليزي](README.md).

قاعدة بيانات هجينة متوسطة إلى كبيرة الحجم، مُنفَّذة بلغة **C#**، تعمل على **منصة .NET** (تدعم .NET Framework 4.5 حتى .NET 10)، وتدعم الوضعين المضمَّن والشبكي، وتجمع بين القدرات العلائقية والسلاسل الزمنية وطوابير الرسائل وNoSQL (KV).

## تقديم المنتج

`NewLife.NovaDb` (ويُختصر إلى `Nova`) هو البنية التحتية الأساسية لمنظومة NewLife، ومحرّك بيانات متكامل موجَّه لتطبيقات .NET. وبحذف كثير من الميزات النادرة (مثل الإجراءات المخزّنة والمُشغّلات ودوال النوافذ)، يحقّق أداءً أعلى في القراءة والكتابة وتكلفة تشغيل أقل؛ وحجم البيانات غير محدود منطقيًا (رهنًا بالقرص واستراتيجية التقسيم)، ويمكنه أن يحل محل SQLite/MySQL/Redis/TDengine في سيناريوهات محدّدة.

### الخصائص الأساسية

- **وضعا النشر**:
  - **الوضع المضمَّن**: يعمل كمكتبة على غرار SQLite، وتُخزَّن البيانات في مجلدات محلية، بلا أي إعدادات
  - **الوضع الشبكي**: عملية مستقلة + بروتوكول TCP، ووصول شبكي على غرار MySQL؛ ويدعم النشر العنقودي والنسخ من الرئيسي إلى التابع (رئيسي واحد وعدة تابعين)
- **المجلد هو قاعدة البيانات**: يكفي نسخ المجلد لإتمام الترحيل/النسخ الاحتياطي، دون الحاجة إلى عمليات dump/restore. ولكل جدول مجموعة ملفات مستقلة (`.data`/`.idx`/`.wal`).
- **تكامل أربعة محرّكات**:
  - **Nova Engine** (علائقي عام): فهرس SkipList + معاملات MVCC (Read Committed)، ويدعم CRUD واستعلامات SQL وJOIN
  - **Flux Engine** (سلاسل زمنية + MQ): تقسيم زمني بأسلوب Append Only، ويدعم التنظيف التلقائي بـ TTL، ومجموعات المستهلكين على نمط Redis Stream مع Pending وAck؛ وتخزين عمودي في كتل مغلقة بترميز واعٍ بالنوع (Delta/DeltaDelta/XOR/RLE/قاموس) مع ضغط كتل LZ4، وتجميع مسبق Rollup مع توجيه تلقائي لاستعلامات التجميع، وتجميع نوافذ SESSION/STATE، والإبلاغ عن نسبة الضغط عبر `_sys.flux_compression`
  - **وضع KV** (مخزن مفتاح-قيمة): محرّك Bitcask مستقل (فهرس في الذاكرة + قيم على القرص)، ويدعم TTL وعزل الجداول المتعددة
  - **موفّر ADO.NET**: يتعرّف تلقائيًا على الوضع المضمَّن/الشبكي، ويتكامل أصليًا مع ORM الخاص بـ XCode
- **فصل ديناميكي للفهارس الساخنة والباردة**: تُحمَّل البيانات الساخنة كاملة في الذاكرة الفيزيائية (عُقد SkipList)، بينما تُفرَّغ البيانات الباردة إلى MMF ويُحتفظ بدليل متفرّق فقط. جدول بـ 10 ملايين صف، عند الاستعلام عن أحدث 10,000 صف فقط، يستهلك أقل من 20MB من الذاكرة.
- **شيفرة مُدارة بالكامل**: لا تبعيات على مكوّنات أصلية (C#/.NET خالصة)، ما يسهّل النشر عبر المنصات وفي البيئات المقيّدة.

### محرّكات التخزين

| المحرّك | بنية البيانات | حالات الاستخدام |
|--------|----------------|-----------|
| **Nova Engine** | SkipList (فصل ساخن/بارد بين الذاكرة وMMF) | CRUD عام، جداول الإعدادات، طلبات الأعمال، بيانات المستخدمين |
| **Flux Engine** | تقسيم زمني (Append Only) | مستشعرات إنترنت الأشياء، جمع السجلات، طوابير الرسائل الداخلية، سجلات التدقيق |
| **وضع KV** | Bitcask (فهرس في الذاكرة + قيم على القرص) | الأقفال الموزّعة، التخزين المؤقت، تخزين الجلسات، العدّادات، مركز الإعدادات |

### أنواع البيانات

| الفئة | نوع SQL | مقابل C# | الوصف |
|----------|----------|------------|-------------|
| منطقي | `BOOL` | `Boolean` | بايت واحد |
| صحيح | `INT` / `BIGINT` | `Int32` / `Int64` | 4/8 بايت |
| عائم | `DOUBLE` | `Double` | 8 بايت |
| عشري | `DECIMAL` | `Decimal` | 128 بت، دقة موحّدة |
| نصي | `STRING` / `STRING(n)` | `String` | UTF-8؛ `(n)` هو الحد الأقصى للأحرف، يُفحص عند الكتابة |
| ثنائي | `BINARY` / `BINARY(n)` | `Byte[]` | طول متغير؛ `(n)` هو الحد الأقصى للبايتات، يُفحص عند الكتابة |
| تاريخ ووقت | `DATETIME` | `DateTime` | دقة حتى Ticks (100 نانوثانية) |
| نقطة جغرافية | `GEOPOINT` | بنية مخصّصة | إحداثيات خط العرض/الطول، مع استعلامات المسافة/المضلّع |
| متجه | `VECTOR(n)` | `Single[]` | بحث متجهات الذكاء الاصطناعي، مع استعلامات KNN لأقرب جار |

### قدرات SQL

تم تنفيذ مجموعة فرعية قياسية من SQL، تغطي نحو 60% من سيناريوهات الأعمال الشائعة:

| الميزة | الحالة | الوصف |
|---------|--------|-------------|
| DDL | ✅ | CREATE/DROP TABLE/INDEX/DATABASE، وALTER TABLE (ADD/MODIFY/DROP COLUMN، COMMENT)، مع IF NOT EXISTS وPRIMARY KEY وUNIQUE وENGINE |
| DML | ✅ | INSERT (صفوف متعددة)، UPDATE، DELETE، UPSERT (ON DUPLICATE KEY UPDATE)، TRUNCATE TABLE |
| الاستعلام | ✅ | SELECT/WHERE/ORDER BY/GROUP BY/HAVING/LIMIT/OFFSET |
| التجميع | ✅ | COUNT/SUM/AVG/MIN/MAX |
| JOIN | ✅ | INNER/LEFT/RIGHT JOIN (Nested Loop)، ويدعم الأسماء المستعارة للجداول |
| المعلَّمات | ✅ | عناصر بديلة `@param` |
| المعاملات | ✅ | MVCC، Read Committed، COMMIT/ROLLBACK |
| دوال SQL | ✅ | نصية/عددية/تاريخية/تحويلية/شرطية/تجزئة (أكثر من 80 دالة) |
| الاستعلامات الفرعية | ✅ | استعلامات IN/EXISTS الفرعية |
| لهجة MySQL | ✅ | تهريب الشرطة العكسية، محدِّدات `قاعدة.جدول`، نوع `BIT`، `عمود bool = 0/1`، بيانات `information_schema` الوصفية، `FOR UPDATE` (تُقبل الصيغة دون قفل) |
| البحث النصي الكامل | ✅ | فهرس نصي كامل بترجيح BM25، ونتائج Top-K لاسترجاع RAG الهجين |
| متقدّم | ❌ | لا توجد طرق عرض/مُشغّلات/إجراءات مخزّنة/دوال نوافذ |

---

## دليل الاستخدام

### التثبيت

ثبّت حزمة NovaDb الأساسية عبر NuGet:

```shell
dotnet add package NewLife.NovaDb
```

### طرق الوصول

يوفّر NovaDb طريقتين للوصول من جهة العميل تناسبان سيناريوهات مختلفة:

| طريقة الوصول | المحرّك المستهدف | الوصف |
|--------------|---------------|-------------|
| **ADO.NET + SQL** | Nova (علائقي)، Flux (سلاسل زمنية) | `DbConnection`/`DbCommand`/`DbDataReader` قياسية، ومتوافقة مع جميع مكتبات ORM |
| **NovaClient** | MQ (طابور رسائل)، KV (مخزن مفتاح-قيمة) | عميل RPC يوفّر واجهات نشر الرسائل واستهلاكها والاعتراف بها، وواجهات قراءة/كتابة KV |

---

### 1. قاعدة البيانات العلائقية (ADO.NET + SQL)

يُوصَل إلى المحرّك العلائقي (Nova Engine) عبر واجهة ADO.NET القياسية. ووجود `Data Source` في سلسلة الاتصال يعني الوضع المضمَّن، ووجود `Server` يعني الوضع الشبكي.

#### 1.1 الوضع المضمَّن (بدء سريع في 5 دقائق)

لا يحتاج الوضع المضمَّن إلى خدمة مستقلة، وهو مثالي لتطبيقات سطح المكتب وأجهزة إنترنت الأشياء واختبارات الوحدة.

```csharp
using NewLife.NovaDb.Client;

// إنشاء الاتصال (الوضع المضمَّن، والمجلد هو قاعدة البيانات)
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

// إنشاء الجدول
using var cmd = conn.CreateCommand();
cmd.CommandText = @"CREATE TABLE IF NOT EXISTS users (
    id   INT PRIMARY KEY AUTO_INCREMENT,
    name STRING(50) NOT NULL,
    age  INT DEFAULT 0,
    created DATETIME
)";
cmd.ExecuteNonQuery();

// إدراج بيانات
cmd.CommandText = "INSERT INTO users (name, age, created) VALUES ('Alice', 25, NOW())";
cmd.ExecuteNonQuery();

// إدراج دفعة من الصفوف
cmd.CommandText = @"INSERT INTO users (name, age) VALUES
    ('Bob', 30),
    ('Charlie', 28)";
cmd.ExecuteNonQuery();

// الاستعلام عن البيانات
cmd.CommandText = "SELECT * FROM users WHERE age >= 25 ORDER BY age";
using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"id={reader["id"]}, name={reader["name"]}, age={reader["age"]}");
}
```

#### 1.2 الوضع الشبكي

يوفّر الوضع الشبكي وصولًا عن بُعد عبر TCP، ويدعم عدة اتصالات عميل متزامنة. وكل قاعدة بيانات محدّدة في سلسلة الاتصال (`Database=mydb`) تُقابل مجلد محرّك مستقلًا داخل مجلد بيانات الخادم، ما يتيح توجيه قواعد بيانات متعددة على خادم واحد.

**تشغيل الخادم:**

```csharp
using NewLife.NovaDb.Server;

var svr = new NovaServer(3306) { DbPath = "./data" };
svr.Start();
Console.ReadLine();
svr.Stop("Manual shutdown");
```

**اتصال عميل ADO.NET (واجهة برمجية مطابقة للوضع المضمَّن):**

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

#### 1.3 الاستعلامات ذات المعلَّمات

تمنع الاستعلامات ذات المعلَّمات حقن SQL باستخدام معلَّمات مسماة `@name`:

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

#### 1.4 استعلامات التجميع والقيم المفردة

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT COUNT(*) FROM users";
var count = Convert.ToInt32(cmd.ExecuteScalar());
Console.WriteLine($"Total users: {count}");

cmd.CommandText = "SELECT AVG(age) FROM users WHERE age > 0";
var avgAge = Convert.ToDouble(cmd.ExecuteScalar());
Console.WriteLine($"Average age: {avgAge:F1}");
```

#### 1.5 المعاملات

ينفّذ NovaDb عزل المعاملات اعتمادًا على MVCC، وبمستوى عزل افتراضي هو Read Committed:

```csharp
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

using var tx = conn.BeginTransaction();
try
{
    using var cmd = conn.CreateCommand();
    cmd.Transaction = tx;

    // خصم من المخزون
    cmd.CommandText = "UPDATE products SET stock = stock - 1 WHERE id = 1 AND stock > 0";
    var affected = cmd.ExecuteNonQuery();
    if (affected == 0) throw new InvalidOperationException("Insufficient stock");

    // إنشاء الطلب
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

#### 1.6 استعلامات JOIN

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

#### 1.7 عمليات DDL

```sql
-- إنشاء/حذف قاعدة البيانات
CREATE DATABASE shop;
DROP DATABASE shop;

-- تعديل بنية الجدول
ALTER TABLE products ADD COLUMN category STRING;
ALTER TABLE products MODIFY COLUMN name STRING(200);
ALTER TABLE products DROP COLUMN category;

-- إدارة الفهارس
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

#### 1.9 مرجع سلسلة الاتصال

| المعلَّمة | مثال | الوصف |
|-----------|---------|-------------|
| `Data Source` | `Data Source=./mydb` | الوضع المضمَّن، مسار مجلد قاعدة البيانات |
| `Server` | `Server=127.0.0.1` | الوضع الشبكي، عنوان الخادم |
| `Port` | `Port=3306` | منفذ الخادم (الافتراضي 3306) |
| `Database` | `Database=mydb` | اسم قاعدة البيانات |
| `WalMode` | `WalMode=Full` | وضع WAL (Full/Normal/None) |
| `ReadOnly` | `ReadOnly=true` | وضع القراءة فقط |

> عندما تعمل طبقة البيانات في نفس عملية XCode، يتخلى XCode عن ذاكرة عدد الصفوف الدائمة (`Data/DataCache.config`) بمجرد أن يكشف العد الأول أن الجدول مفقود أو فارغ. لذلك لن يفترض `InitData` بعد تفريغ مجلد قاعدة البيانات أو استعادته أن الجدول ممتلئ بالفعل، ولن يتخطى التهيئة.

---

### 2. قاعدة بيانات السلاسل الزمنية (ADO.NET + SQL)

يُوصَل إلى محرّك السلاسل الزمنية (Flux Engine) أيضًا عبر ADO.NET + SQL. حدّد `ENGINE=FLUX` عند إنشاء الجداول.

#### 2.1 إنشاء جدول سلاسل زمنية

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

#### 2.2 كتابة بيانات السلاسل الزمنية

```csharp
// إدراج سجل واحد
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity)
    VALUES (NOW(), 'sensor-001', 23.5, 65.0)";
cmd.ExecuteNonQuery();

// إدراج دفعة من الصفوف
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity) VALUES
    ('2025-07-01 10:00:00', 'sensor-001', 22.1, 60.0),
    ('2025-07-01 10:01:00', 'sensor-001', 22.3, 61.0),
    ('2025-07-01 10:02:00', 'sensor-002', 25.0, 55.0)";
cmd.ExecuteNonQuery();
```

#### 2.3 الاستعلام عن نطاق زمني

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

#### 2.4 تحليل التجميع

```csharp
// متوسط درجة الحرارة لكل جهاز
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

#### 2.5 سياسة الاحتفاظ بالبيانات

تدعم جداول السلاسل الزمنية التنظيف التلقائي للشرائح المنتهية صلاحيتها اعتمادًا على TTL، مع الاحتفاظ بالبيانات حسب الزمن أو السعة:

```csharp
// تكوين معلَّمات السلاسل الزمنية عبر DbOptions
var options = new DbOptions
{
    FluxPartitionHours = 1,        // قسم واحد كل ساعة
    FluxDefaultTtlSeconds = 86400, // الاحتفاظ بالبيانات لمدة 24 ساعة
};
```

---

### 3. طابور الرسائل (NovaClient)

ينفّذ NovaDb طابور رسائل على نمط Redis Stream اعتمادًا على محرّك السلاسل الزمنية Flux. ويُوصَل إلى طابور الرسائل عبر واجهة RPC الخاصة بـ `NovaClient`.

#### 3.1 الاتصال بالخادم

```csharp
using NewLife.NovaDb.Client;

using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();
```

#### 3.2 نشر الرسائل

```csharp
// تنفيذ SQL عبر RPC لإدراج رسالة في جدول Flux
var affected = await client.ExecuteAsync(
    "INSERT INTO order_events (timestamp, orderId, action, amount) " +
    "VALUES (NOW(), 10001, 'created', 299.00)");
Console.WriteLine($"Message published, affected rows: {affected}");
```

#### 3.3 استهلاك الرسائل

```csharp
// قراءة الرسائل (حسب النطاق الزمني)
var messages = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT * FROM order_events WHERE timestamp > @since ORDER BY timestamp LIMIT 10",
    new { since = DateTime.Now.AddMinutes(-5) });
```

#### 3.4 نبض الحياة (Heartbeat)

```csharp
var serverTime = await client.PingAsync();
Console.WriteLine($"Server connected: {serverTime}");
Console.WriteLine($"Is connected: {client.IsConnected}");
```

#### 3.5 الخصائص الأساسية لطابور الرسائل

- **معرّف الرسالة**: طابع زمني + رقم تسلسلي (يتزايد تلقائيًا داخل الميلي ثانية نفسها)، وترتيب عالمي
- **مجموعة المستهلكين**: `Topic/Stream` + `ConsumerGroup` + `Consumer` + `Pending`
- **الموثوقية**: تسليم مرة على الأقل (At-Least-Once)، فتُدرج الرسالة في Pending بعد القراءة، ثم تُؤكَّد بـ Ack بعد نجاح معالجة العمل
- **الاحتفاظ بالبيانات**: يدعم TTL (يحذف الشرائح القديمة تلقائيًا حسب الزمن/حجم الملف)
- **الرسائل المؤجّلة**: تحديد مدة التأخير أو وقت التسليم الدقيق
- **طابور الرسائل الميتة**: تدخل الرسالة DLQ تلقائيًا بعد تجاوز الحد الأقصى لعدد المحاولات

---

### 4. مخزن المفتاح-قيمة KV (NovaClient)

يُوصَل إلى تخزين KV عبر `NovaClient`. حدّد `ENGINE=KV` عند إنشاء الجداول. ولجداول KV مخطط ثابت هو `Key + Value + TTL`.

#### 4.1 إنشاء جدول KV

```csharp
using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();

// إنشاء جدول KV (TTL الافتراضي 7200 ثانية = ساعتان)
await client.ExecuteAsync(@"CREATE TABLE IF NOT EXISTS session_cache (
    Key STRING(200) PRIMARY KEY, Value BINARY, TTL DATETIME
) ENGINE=KV DEFAULT_TTL=7200");
```

#### 4.2 قراءة/كتابة البيانات

```csharp
// كتابة (بدلالات UPSERT)
await client.ExecuteAsync(
    "INSERT INTO session_cache (Key, Value, TTL) VALUES ('session:1001', 'user-data', " +
    "DATEADD(NOW(), 30, 'MINUTE')) ON DUPLICATE KEY UPDATE Value = 'user-data'");

// قراءة
var result = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT Value FROM session_cache WHERE Key = 'session:1001' " +
    "AND (TTL IS NULL OR TTL > NOW())");

// حذف
await client.ExecuteAsync("DELETE FROM session_cache WHERE Key = 'session:1001'");
```

#### 4.3 الزيادة الذرّية (العدّاد)

```csharp
await client.ExecuteAsync(
    "INSERT INTO counters (Key, Value) VALUES ('page:views', 1) " +
    "ON DUPLICATE KEY UPDATE Value = Value + 1");
```

#### 4.4 القفل الموزّع

```csharp
// محاولة الحصول على القفل (لا ينجح الإدراج إلا عندما لا يكون المفتاح موجودًا)
var locked = await client.ExecuteAsync(
    "INSERT INTO dist_lock (Key, Value, TTL) VALUES ('lock:order:123', 'worker-1', " +
    "DATEADD(NOW(), 30, 'SECOND'))");

if (locked > 0)
{
    try
    {
        // تم الحصول على القفل، نفّذ منطق العمل
    }
    finally
    {
        await client.ExecuteAsync("DELETE FROM dist_lock WHERE Key = 'lock:order:123'");
    }
}
```

#### 4.5 نظرة عامة على قدرات KV

| العملية | الوصف |
|-----------|-------------|
| `Get` | قراءة القيمة مع فحص TTL كسول |
| `Set` | تعيين القيمة مع TTL اختياري |
| `Add` | الإضافة فقط عندما لا يكون المفتاح موجودًا (قفل موزّع) |
| `Delete` | حذف المفتاح |
| `Inc` | زيادة/إنقاص ذرّي (عدّاد) |
| `TTL` | يصبح المفتاح غير مرئي عند انتهاء صلاحيته، مع تنظيف دوري في الخلفية |

---

## أمان البيانات وأوضاع WAL

يوفّر NovaDb ثلاث استراتيجيات لاستمرارية WAL:

| الوضع | الوصف | حالات الاستخدام |
|------|-------------|-----------|
| `FULL` | كتابة متزامنة على القرص، مع تفريغ فوري عند كل تأكيد | سيناريوهات مالية/تداول، أعلى مستوى لأمان البيانات |
| `NORMAL` | تفريغ غير متزامن كل ثانية (افتراضي) | معظم سيناريوهات الأعمال، يوازن بين الأداء والأمان |
| `NONE` | غير متزامن بالكامل، بلا تفريغ استباقي | بيانات مؤقتة/تخزين مؤقت، أعلى إنتاجية |

> اختيار أي وضع غير الوضع المتزامن (`FULL`) يعني قبول احتمال فقدان البيانات في سيناريوهات الانهيار أو انقطاع الطاقة.

## النشر العنقودي

يدعم NovaDb بنية **رئيسي واحد وعدة تابعين**، مع نسخ غير متزامن للبيانات عبر Binlog:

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

- تتولى العقدة الرئيسية جميع عمليات الكتابة، بينما تقدّم العقد التابعة استعلامات للقراءة فقط
- نسخ غير متزامن عبر Binlog مع دعم استئناف النسخ من نقطة الانقطاع
- تتحمّل طبقة التطبيق مسؤولية فصل القراءة عن الكتابة

## خريطة الطريق

| الإصدار | الميزات المخطَّطة |
|---------|------------------|
| **v1.0** (مكتمل) | الوضع المزدوج المضمَّن + الخادم، محرّكات Nova/Flux/KV، SQL DDL/DML/SELECT/JOIN، المعاملات/MVCC، WAL/الاستعادة، الفصل الساخن/البارد، التقسيم، مجموعات مستهلكي MQ، موفّر ADO.NET، المزامنة العنقودية رئيسي-تابع |
| **v1.1** (مكتمل) | دوال SQL من المستوى P0 (نصية/عددية/تاريخية/تحويلية/شرطية، نحو 30 دالة) |
| **v1.2** (مكتمل) | القراءة الحاجزة في MQ، عمليات Add/Inc في KV، دوال SQL من المستوى P1 |
| **v1.3** (مكتمل) | الرسائل المؤجّلة في MQ، طابور الرسائل الميتة |
| **v2.0** (مكتمل) | ترميز GeoPoint الجغرافي + نوع Vector (بحث متجهات الذكاء الاصطناعي)، امتداد GIS، البحث النصي الكامل (BM25)، NovaVectorStore (IVectorStore، متعدد المجموعات)، طرق عرض مادّية تزايدية، إدارة Binlog، أدوات الرصد والإدارة |
| **v2.1** (مكتمل) | تخزين عمودي في كتل مغلقة للسلاسل الزمنية + ضغط الكتل (ترميز رقمي + LZ4)، تجميع مسبق Rollup مع إعادة التعبئة والتوجيه التلقائي للاستعلامات، تجميع SESSION/STATE_WINDOW، الإبلاغ عن نسبة الضغط، دعم NativeAOT مع CI متعدد المعرّفات (win-x64/linux-x64/linux-arm64/loongarch64) |

## التموضع

لا يسعى NovaDb إلى مطابقة معيار SQL92 بالكامل، بل يغطي 80% من مجموعة الأعمال الشائعة الاستخدام، مقابل القدرات التالية المتميّزة:

| التمايز | الوصف |
|-----------------|-------------|
| **مُدار بالكامل بـ .NET** | لا تبعيات أصلية، والنشر بنسخ الملفات (xcopy)، وبلا أي كلفة تسلسل داخل العملية نفسها مع تطبيقات .NET |
| **وضع مزدوج: مضمَّن + خادم** | التضمين للتطوير والتنقيح على غرار SQLite، والخدمة المستقلة للإنتاج على غرار MySQL، بنفس واجهة البرمجة |
| **المجلد هو قاعدة البيانات** | نسخ المجلد يكفي لإتمام الترحيل/النسخ الاحتياطي، دون حاجة إلى dump/restore |
| **فصل الفهارس الساخنة والباردة** | جدول بـ 10 ملايين صف عند الاستعلام عن النقاط الساخنة فقط يستهلك أقل من 20MB من الذاكرة، مع تفريغ البيانات الباردة تلقائيًا إلى MMF |
| **تكامل أربعة محرّكات** | مكوّن واحد يغطّي سيناريوهات SQLite + TDengine + Redis الشائعة، ويقلّل عدد مكوّنات التشغيل |
| **تكامل أصلي مع NewLife** | تكييف مباشر مع ORM الخاص بـ XCode + ADO.NET، دون حاجة إلى برامج تشغيل من طرف ثالث |

## خريطة المنظومة

تُنظَّم منظومة NewLife في طبقات حسب التبعيات، ولكل مشروع إصداره المستقل ونشره المستقل. الخريطة أدناه متطابقة حرفيًا في جميع مستودعات NewLife؛ ويرتبط كل مشروع بمستودع الشيفرة وبحزمة NuGet المقابلة له.

| المشروع | الوظيفة | التنزيلات |
| --- | --- | --- |
| **الأساس** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | المكتبة الأساسية الجوهرية لمنظومة NewLife: توفّر بشكل موحّد التسجيل والتهيئة والتخزين المؤقت والشبكات والتسلسل والجدولة الزمنية وتتبّع APM، مع الجمع بين الأداء العالي وانخفاض تخصيص الذاكرة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | وسيط بيانات .NET عالي الأداء: يوفّر التخزين المؤقت متعدد المستويات والتقسيم التلقائي للجداول وقواعد البيانات والاستعلامات قوية الأنواع، فيدعم جداول مفردة بمستوى عشرات المليارات من الصفوف ويتوافق مع عشرات قواعد البيانات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | مكتبة اتصالات شبكية .NET عالية الأداء: تدعم TCP/UDP وبروتوكول SRMP، وسجّلت على جهاز واحد 1.77 مليون pps و4 ملايين اتصال طويل الأمد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | إطار اتصال عن بُعد موحّد لـ .NET: يحمل RPC والدفع المتدفّق وإرسال أوامر الأجهزة والتحديث التلقائي عبر SRMP وHTTP وWebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | إطار خدمات متعدّد المنصات لتطبيقات .NET طويلة التشغيل: يثبّت البرنامج خدمة نظام، ويوفّر بشكل موحّد التشغيل والإيقاف والمراقبة وإعادة التشغيل والتعافي الذاتي. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | مجموعة قوالب dotnet new لمشاريع NewLife: تغطي لوحة الإدارة وWebApi وطبقة البيانات والمهام الخلفية وحراسة النظام وخدمات الشبكة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **تخزين البيانات والرسائل** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | عميل Redis عالي الأداء لـ .NET: زمن استجابة بمستوى الميكروثانية، مع تجمّع اتصالات وقوائم رسائل مدمجين، ومتوافق مع Redis في Alibaba Cloud وTencent Cloud وHuawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | عميل RocketMQ مُدار بالكامل لـ .NET: يدعم الاتصال عبر Remoting وgRPC معًا، بلا اعتماديات خارجية، ومتوافق مع Apache RocketMQ وخدمات رسائل سحابية من مزوّدين متعددين. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | تنفيذ بروتوكول MQTT بلا اعتماديات خارجية: توفّر الحزمة نفسها العميل والوسيط Broker، وتغطي الإصدارات من 3.1 إلى 5.0، مع دعم العناقيد والتجسير ومحرّك قواعد مدمج. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | قاعدة بيانات هجينة بلغة C# خالصة: تعمل بوضعين مدمج وشبكي، ويدمج محرّك واحد العلائقية والسلاسل الزمنية وقوائم الرسائل ومخازن المفتاح-القيمة، ويكفي نسخ المجلد للنسخ الاحتياطي والترحيل. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | برنامج تشغيل MySQL ADO.NET بلغة C# خالصة وبلا اعتماديات خارجية: يرفع الإنتاجية عبر الكتابة الدفعية بأسلوب خط الأنابيب والتنفيذ غير المتزامن الشامل، ويدعم XCode وEF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | برنامج تشغيل TDengine ADO.NET بلغة C# خالصة: يختار تلقائيًا وفق العنوان بين REST وWebSocket وRPC الأصلي، ولا يحتاج الأولان إلى مكتبات ديناميكية محلية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | برنامج تشغيل ADO.NET بلغة C# خالصة وبلا اعتماديات خارجية: حزمة واحدة تتوافق مع PrestoDB وTrino، مع أولوية لدعم XCode ودعم EF Core/EF6 للقراءة فقط. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web والأنظمة الموزّعة** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | بنية تحتية سريعة لتطوير لوحات الإدارة على .NET: يكفي تعريف الكيانات لتحصل على لوحة إدارة بصلاحيات المستخدمين وواجهات API قياسية، مع دعم مدمج لـ SSO وخادم OAuth وتعدّد المستأجرين. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | سمة واجهة أمامية لـ Cube مبنية على Vue 3 + Element Plus: يكفي تعريف المتحكّمات وبيانات الحقول الوصفية في الخلفية للحصول على صفحات CRUD جاهزة، مع دعم التجاوز الجزئي والتجميع بالواجهات المصغّرة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | سمة واجهة أمامية لـ Cube مبنية على React 19 + Ant Design 6: تولّد القوائم والنماذج وفق بيانات الحقول الوصفية من الخلفية، ومع NewLife.Cube يكفي إضافة الحزمة للحصول على لوحة إدارة متكاملة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | تجمع منصة واحدة تسجيل التطبيقات الموزّعة واكتشافها والتهيئة والمراقبة والنشر والبوابة؛ ويكفي التطبيق سطران من الشيفرة وتثبيت وكيل واحد على العقدة للانضمام. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | منصة توزيع المهام والحوسبة الفورية للبيانات بلغة .NET خالصة: تقسّم المهام الكبيرة إلى أجزاء متوازية وتعيد المحاولة تلقائيًا عند الفشل، ويكفي العمل كتابة Handler واحد. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **الذكاء الاصطناعي والواجهات والرؤية** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | مكتبة ذكاء اصطناعي مفتوحة المصدر لـ .NET: تربط 47 مزوّد خدمة نماذج عبر واجهة IChatClient الموحّدة، وتوفّر استدعاء الدوال وMCP والقدرات متعدّدة الوسائط والمتعدّدة الوكلاء. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | نظام محادثة ويب قياسي مفتوح المصدر وبوابة AI مبنيان على NewLife.AI: يوفّران المحادثة متعدّدة النماذج وإدارة المهارات والاستخدام، ويمكن نشرهما مستقلين أو تضمينهما في ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | مكتبة صور .NET مُدارة بالكامل: تنجز الترميز وفك الترميز للصيغ المتعددة ومعالجة البكسلات والرسم ثنائي الأبعاد دون الحاجة إلى مكوّنات رسوميات النظام، وتدعم NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | إطار واجهات متعدّد المنصات للواجهات البشرية-الآلية HMI في التحكّم الصناعي ولوحات المراقبة ومكاتب الابتكار التقني المحلي: يوفّر بأسلوب مُدار بالكامل شجرة الواجهة والتخطيط والأنماط وتوجيه الإدخال، مع أولوية للجسر الأصلي والرسم الذاتي كبديل احتياطي. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | مكتبة فهم بصري لـ .NET: تحوّل البكسلات إلى نصوص وباركود وأجسام ووجوه قابلة للبحث واتخاذ القرار، مع محرّك تعرّف قابل للاستبدال. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | مكتبة تعلّم آلي لبيانات الجداول والبيانات المتدفّقة لـ .NET: تحوّل جداول العمل إلى نماذج قابلة للنشر عبر أربع خطوات هي جلب البيانات والتدريب والحفظ والتنبؤ، وتعيد استخدام نتائج التدريب الخارجية عبر ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **الصناعة وإنترنت الأشياء** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | مكتبة معايير لإنترنت الأشياء: تعرّف واجهة موحّدة لبرامج التشغيل ونموذج الأجهزة وعقود النقل، وتفصل منصات IoT عن برامج تشغيل العتاد، وتوفّر برامج تشغيل عامة للمنفذ التسلسلي وTCP وHTTP. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | مكتبة بروتوكول Modbus للمواقع الصناعية: تجمع طرفي الرئيس والتابع، وتغطي 19 رمز وظيفة والنقل عبر TCP/UDP/RTU/ASCII، وتدعم الجمع الدفعي بدمج العناوين المتتالية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | مكتبة بروتوكول Siemens S7: تصل بأسلوب مُدار بالكامل إلى سلاسل S7-200 حتى S7-1500 وغيرها، وتدعم قراءة نطاقات DB ومناطق الإدخال/الإخراج وكتابتها، وتضمّ محاكي PLC مدمجًا ويمكن استخدامها برنامج تشغيل قياسيًا لـ IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | مكتبة بروتوكول PLC من Omron: تغطي طرازات الشبكة والمنفذ التسلسلي عبر FINS/TCP وFINS/UDP وHostLink، وتنجز قراءة مناطق التخزين وكتابتها ومراقبة الأجهزة بلا اعتماديات خارجية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | مكتبة اتصال PLC من Mitsubishi: تغطي سلاسل FX وQ وiQ-R وغيرها عبر FxLinks التسلسلي وإطارات MC وSLMP الإيثرنت، وهي مُدارة بالكامل ولا تعتمد على مكتبات ترخيص تجارية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | برنامج تشغيل اتصال PLC من Schneider: يحلّل العناوين الأصلية مثل %MW و%M و%I و%QW عبر Modbus TCP، ويخفي تفاصيل البروتوكول بالقراءة والكتابة على شكل وسوم والتحويل التلقائي للأنواع. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | برنامج تشغيل بروتوكولي OPC UA وOPC DA: يوحّد نوعَي خادم OPC في واجهة قراءة وكتابة لنقاط IoT، ويعيد نتائج مع رمز الجودة والطابع الزمني، موجّهًا للتحكّم في العمليات والجمع في التصنيع. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | مكدّس بروتوكول BACnet/IP لأتمتة المباني: ينفّذ بأسلوب مُدار بالكامل اكتشاف الأجهزة وقراءة الخصائص وكتابتها والاشتراك في تغييرات COV ومعالجة الإنذارات، ويجمع العميل والخادم، ويمكن استخدامه برنامج تشغيل لمنصات IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | مكدّس كامل لخادمَي شبكة LoRaWAN وتطبيقاتها: منفّذ بلغة C# خالصة، يتصل ببوابات Semtech وينجز انضمام OTAA/ABP وجدولة الإرسال الهابط لفئتي Class A/C وحفظ البيانات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | منصة إنترنت أشياء خفيفة وبوابة طرفية: تتصل بالأجهزة في الاتجاه الجنوبي عبر برامج تشغيل NewLife.IoT، وترفع البيانات وتنزّل التحكّم في الاتجاه الشمالي عبر HTTP/MQTT، ويمكن استخدامها هيكلًا لمنصة مخصّصة. | — |
| **تليماتيكا المركبات** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | سلسلة كاملة لتحديد مواقع المركبات ومراقبتها وفق JT/T 808: تغطي إصدارات البروتوكول 2011/2013/2019 وأكثر من 70 جسم رسالة، مع بوابة TCP ولوحة إدارة ويب وخدمات استهلاك البيانات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | بروتوكول JT/T 809 لربط المنصّات وفق المعيار الوزاري: يوفّر العميل والخادم لمنصّات الإشراف على النقل بين المستويات الأعلى والأدنى، ويدعم تشفير الوصلة، ويغطي رسائل الأعمال في الإصدارات 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | بروتوكول JT/T 1078 لفيديو المركبات: يحلّل RTP ويعيد تغليفه بصيغتي FLV/fMP4، ويوفّر الوصول عبر TCP/UDP والبث المباشر عبر HTTP/WebSocket وإعادة تشغيل التسجيلات. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **مكوّنات المجال** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | مكتبة مستندات مكتبية مفتوحة المصدر لـ .NET: تقرأ وتكتب Excel وWord وPPT وPDF وغيرها بشكل موحّد بلا اعتماديات خارجية، وتوفّر للتحرير بالذكاء الاصطناعي لقطات للبنية ورقعًا مرتبطة بنقاط إرساء. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | مكتبة معالجة صوتية متعدّدة المنصات لـ .NET: تنفّذ الترميز وفك الترميز وDSP والمعالجة المسبقة للكلام وقراءة الحاويات وكتابتها بأسلوب مُدار أولًا، مع إمكانية تركيب سلسلة الإشارات بحرية. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | مكتبة فيديو لـ .NET موجّهة لمراقبة إنترنت الأشياء والبث المباشر: تنظّم الترميز وفك الترميز والحاويات ودفع البث عبر API على مستوى الإطار، وتغطي ONVIF وGB/T 28181 وغيرها من سيناريوهات الفيديو. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | توحّد واجهة IMap واحدة خدمات الخرائط مثل Baidu وAMap وTencent وTianditu، مع تحويل الإحداثيات وقاطع الدائرة متعدّد المفاتيح مدمجين، بحيث ينتقل التطبيق بين المزوّدين دون تعديل الشيفرة. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | مكتبة تحديد موقع عناوين IPv4 موجّهة للخوادم: تعتمد دون اتصال بحثًا ثنائيًا بالتعيين في الذاكرة لتجنّب تحميل الجدول كاملًا، وتوفّر في الوضع المتصل استعلامًا اختياريًا مع تخزين مؤقت، وملف البيانات يُحدَّث تلقائيًا. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | مكتبة عطل صينية تعمل دون اتصال للحضور والجداول والفوترة: تضمّ ترتيبات العطل وأيام العمل المعدّلة للسنوات السابقة، ويمكنها استنتاج السنوات المستقبلية، مع التقويم القمري والفصول الشمسية الأربعة والعشرين. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **الأدوات والمنتجات** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | صندوق أدوات متعدّد المنصات ويعمل دون اتصال للمطوّرين وفِرق التشغيل: يدمج توليد الشيفرة وتصحيح الشبكات والأجهزة الصناعية والتشفير وفك التشفير والتعبيرات النمطية ومعالجة النصوص وغيرها. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | مكتبة للتحكّم في ترتيب تنفيذ اختبارات xUnit: تدعم التنفيذ بترتيب الشيفرة المصدرية، ويمكنها تحديد الأولوية بسمة TestOrder، لتعمل الحالات المعتمدة على تسلسل معيّن كما هو متوقّع. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | مضيف خادم وكيل: تستضيف العملية الواحدة إعادة توجيه منافذ NAT والوكيل الأمامي والعكسي لـ HTTP، ويمكن تثبيتها خدمة نظام، وتدعم التحديث الفوري للتهيئة وNativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | منصة Git للاستضافة الذاتية جاهزة للاستخدام: تدعم المستودعات العامة والخاصة والصلاحيات على مستويي الفِرق والأفراد، وتضمّ تصفّح الشيفرة ومراجعة Blame وتدقيق العمليات. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | مثبّت بيئة تشغيل .NET يمكن تشغيله من مضيف أقدم: يختار تلقائيًا إصدار LTS/STS وفق النظام ويثبّته بصمت، ويغطي إصدارات Windows القديمة وLinux. | — |

> تعرض الشارات الحزمة الرئيسية لكل مشروع؛ ويعرض OPC حزمتي UA وDA جنبًا إلى جنب، أما بقية حزم السمات وحزم الإضافات والحزم التابعة فمذكورة في صفحاتها على NuGet. للمكوّنات الأخرى غير المدرجة في الجدول (إضافات Office وبرامج تشغيل البروتوكولات والسمات وغيرها) انظر [منظمة NewLifeX](https://github.com/NewLifeX) و[newlifex.com](https://newlifex.com).

## الفريق

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

تأسّس فريق NewLife في عام 2002، وكرّس أكثر من عشرين عامًا لمنظومة تقنيات .NET وإنترنت الأشياء والذكاء الاصطناعي، ويقود ما يقارب 100 مشروع مفتوح المصدر (تضمّ خريطة المنظومة 48 مشروعًا رئيسيًا)، ومبدؤه "لا أسبقية في التعلّم — الإتقان يكسب الاحترام".

تغطي المشاريع مفتوحة المصدر قطاعات الطاقة والخدمات اللوجستية والشحن السريع والرعاية الصحية وإلكترونيات السيارات والتحكّم الصناعي والتعليم والتجارة الإلكترونية العابرة للحدود وإدارة المؤسسات والإنترنت والبيانات الضخمة والابتكار التقني المحلي، وتقدّم لهذه القطاعات حلولًا متكاملة تجمع البرمجيات والعتاد.

نُزّلت المكوّنات مفتوحة المصدر <!--nuget-total:start-->6.97M<!--nuget-total:end--> مرة من NuGet (على مستوى المنظومة بأكملها، حتى 2026-12).

الموقع: https://newlifex.com · المنظمة مفتوحة المصدر: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>حساب WeChat الرسمي: 智能大石头 (امسح للاشتراك)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## الترخيص

هذا المشروع مرخّص بموجب رخصة [MIT](LICENSE).
