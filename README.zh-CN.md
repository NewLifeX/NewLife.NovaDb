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
🌐 [English](README.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [한국어](README.ko.md) | [العربية](README.ar.md)
<!-- lang:end -->

> ℹ️ 本中文版与 [English README](README.md) 同批维护；若两者内容不一致，以英文版为对外口径。

以 **C#** 实现，运行于 **.NET 平台**（支持 .NET Framework 4.5 ~ .NET 10）的中大型混合数据库，支持嵌入式/网络双模，融合关系型、时序、消息队列、NoSQL(KV) 能力。

## 产品介绍

`NewLife.NovaDb`（简称 `Nova`）是 NewLife 生态核心基础设施，面向 .NET 应用的一体化数据引擎。通过裁剪大量冷门能力（如存储过程/触发器/窗口函数等），换取更高的读写性能与更低的运维成本；数据量逻辑上无上限（受磁盘与切分策略约束），可替代 SQLite/MySQL/Redis/TDengine 在特定场景的使用。

### 核心特性

- **双部署模式**：
  - **嵌入模式**：像 SQLite 一样以库的形式运行，数据存储在本地文件夹，零配置
  - **网络模式**：独立进程 + TCP 协议，像 MySQL 一样网络访问；支持集群部署与主从同步（一主多从）
- **文件夹即数据库**：拷贝文件夹即可完成迁移/备份，无需 dump/restore 流程。每表独立文件（`.rlog` 行日志、`.hidx`/`.oidx` 主键索引、每个二级索引独立 `.hidx`、`.wal`），运维可在运行期直接删除（Linux）或移走（Windows）任意单个索引/数据文件，引擎按文件角色降级并继续服务。
- **四引擎融合**：
  - **Nova Engine**（通用关系型）：MMF 哈希索引 + 磁盘有序段 + MVCC 事务（Read Committed），支持 CRUD、SQL 查询、JOIN
  - **Flux Engine**（时序 + MQ）：按时间分片 Append Only，支持 TTL 自动清理、Redis Stream 风格消费组 + Pending + Ack；列式块封存与类型感知编码（Delta/DeltaDelta/XOR/RLE/字典）+ LZ4 块压缩，Rollup 预聚合与聚合查询自动路由，SESSION/STATE 窗口分组，压缩比通过 `_sys.flux_compression` 上报
  - **KV 模式**（键值存储）：独立 Bitcask 引擎（内存索引 + 磁盘值），支持 TTL、多表隔离
  - **ADO.NET Provider**：嵌入/网络自动识别，兼容 XCode ORM 原生集成
- **索引落盘与按需换页**：哈希桶、键节点与值链直接住在内存映射的索引文件里，点查只触碰映射页，托管堆不保留全表索引；行载荷同样走内存映射的行日志，千万行表不需要装进内存。
- **纯托管代码**：不依赖 Native 组件（纯 C#/.NET），便于跨平台与受限环境部署。

### 存储引擎

| 引擎 | 数据结构 | 适用场景 |
|------|----------|----------|
| **Nova Engine** | MMF 哈希索引 + 磁盘有序段 | 通用 CRUD、配置表、业务订单、用户数据 |
| **Flux Engine** | 按时间分片（Append Only） | IoT 传感器、日志收集、内部消息队列、审计日志 |
| **KV 模式** | Bitcask（内存索引 + 磁盘值） | 分布式锁、缓存、会话存储、计数器、配置中心 |

### 数据类型

| 类别 | SQL 类型 | C# 映射 | 说明 |
|------|----------|---------|------|
| 布尔 | `BOOL` | `Boolean` | 1 字节 |
| 整数 | `INT` / `BIGINT` | `Int32` / `Int64` | 4/8 字节 |
| 浮点 | `DOUBLE` | `Double` | 8 字节 |
| 定点 | `DECIMAL` | `Decimal` | 128 位，统一精度 |
| 字符串 | `STRING` / `STRING(n)` | `String` | UTF-8；`(n)` 为最大字符数，写入校验 |
| 二进制 | `BINARY` / `BINARY(n)` | `Byte[]` | 变长；`(n)` 为最大字节数，写入校验 |
| 时间 | `DATETIME` | `DateTime` | 精确到 Ticks（100 纳秒） |
| 地理编码 | `GEOPOINT` | 自定义结构 | 经纬度坐标，支持距离/多边形查询 |
| 向量 | `VECTOR(n)` | `Single[]` | AI 向量检索，支持 KNN 最近邻查询 |

### SQL 能力

已实现标准 SQL 子集，覆盖约 60% 常用业务场景：

| 功能 | 状态 | 说明 |
|------|------|------|
| DDL | ✅ | CREATE/DROP TABLE/INDEX/DATABASE，ALTER TABLE（ADD/MODIFY/CHANGE/DROP COLUMN、COMMENT、RENAME），RENAME TABLE，CREATE TABLE 内联 UNIQUE/KEY 索引，含 IF NOT EXISTS、PRIMARY KEY、UNIQUE、ENGINE |
| DML | ✅ | INSERT（多行）、UPDATE、DELETE、UPSERT（ON DUPLICATE KEY UPDATE）、TRUNCATE TABLE |
| 查询 | ✅ | SELECT/WHERE/ORDER BY/GROUP BY/HAVING/LIMIT/OFFSET（含 `LIMIT m,n` 逗号分页） |
| 聚合 | ✅ | COUNT/SUM/AVG/MIN/MAX |
| JOIN | ✅ | INNER/LEFT/RIGHT JOIN（Nested Loop），支持表别名 |
| 参数化 | ✅ | @param 占位符 |
| 事务 | ✅ | MVCC, Read Committed, COMMIT/ROLLBACK |
| SQL 函数 | ✅ | 字符串/数值/日期/转换/条件/哈希（80+ 函数） |
| 子查询 | ✅ | IN/EXISTS 子查询 |
| MySQL 方言 | ✅ | 反斜杠转义、`库.表` 限定符、`BIT` 类型、`bool列 = 0/1`、`information_schema` 元数据、`FOR UPDATE`（语法接受，不加锁） |
| 全文检索 | ✅ | 全文索引 + BM25 评分，Top-K 结果，支持 RAG 混合检索 |
| 高级 | ❌ | 无视图/触发器/存储过程/窗口函数 |

---

## 使用说明

### 安装

通过 NuGet 安装 NovaDb 核心包：

```shell
dotnet add package NewLife.NovaDb
```

### 接入方式

NovaDb 提供两种客户端接入方式，适用于不同场景：

| 接入方式 | 适用引擎 | 说明 |
|---------|---------|------|
| **ADO.NET + SQL** | Nova（关系型）、Flux（时序） | 标准 `DbConnection`/`DbCommand`/`DbDataReader`，兼容所有 ORM |
| **NovaClient** | MQ（消息队列）、KV（键值存储） | RPC 客户端，提供消息发布/消费/确认、KV 读写等高级 API |

---

### 一、关系型数据库（ADO.NET + SQL）

关系型引擎（Nova Engine）使用标准 ADO.NET 接口访问，连接字符串中 `Data Source` 指向本地路径为嵌入模式，`Server` 指向远程地址为网络模式。

#### 1.1 嵌入模式（5 分钟上手）

嵌入模式无需启动独立服务，适合桌面应用、IoT 设备、单元测试等场景。

```csharp
using NewLife.NovaDb.Client;

// 创建连接（嵌入模式，文件夹即数据库）
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

// 建表
using var cmd = conn.CreateCommand();
cmd.CommandText = @"CREATE TABLE IF NOT EXISTS users (
    id   INT PRIMARY KEY AUTO_INCREMENT,
    name STRING(50) NOT NULL,
    age  INT DEFAULT 0,
    created DATETIME
)";
cmd.ExecuteNonQuery();

// 插入数据
cmd.CommandText = "INSERT INTO users (name, age, created) VALUES ('Alice', 25, NOW())";
cmd.ExecuteNonQuery();

// 批量插入
cmd.CommandText = @"INSERT INTO users (name, age) VALUES
    ('Bob', 30),
    ('Charlie', 28)";
cmd.ExecuteNonQuery();

// 查询数据
cmd.CommandText = "SELECT * FROM users WHERE age >= 25 ORDER BY age";
using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"id={reader["id"]}, name={reader["name"]}, age={reader["age"]}");
}
```

#### 1.2 网络模式

网络模式通过 TCP 提供远程访问，支持多客户端并发连接。连接字符串中的每个数据库（`Database=mydb`）映射到服务器数据目录下的独立引擎目录，实现单服务器多库路由。

**启动服务端：**

```csharp
using NewLife.NovaDb.Server;

var svr = new NovaServer(3306) { DbPath = "./data" };
svr.Start();
Console.ReadLine();
svr.Stop("手动关闭");
```

**ADO.NET 客户端连接（与嵌入模式完全相同的 API）：**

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

#### 1.3 参数化查询

参数化查询防止 SQL 注入，使用 `@name` 命名参数：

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

#### 1.4 聚合与标量查询

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT COUNT(*) FROM users";
var count = Convert.ToInt32(cmd.ExecuteScalar());
Console.WriteLine($"总用户数: {count}");

cmd.CommandText = "SELECT AVG(age) FROM users WHERE age > 0";
var avgAge = Convert.ToDouble(cmd.ExecuteScalar());
Console.WriteLine($"平均年龄: {avgAge:F1}");
```

#### 1.5 事务

NovaDb 基于 MVCC 实现事务隔离，默认隔离级别为 Read Committed：

```csharp
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

using var tx = conn.BeginTransaction();
try
{
    using var cmd = conn.CreateCommand();
    cmd.Transaction = tx;

    // 扣减库存
    cmd.CommandText = "UPDATE products SET stock = stock - 1 WHERE id = 1 AND stock > 0";
    var affected = cmd.ExecuteNonQuery();
    if (affected == 0) throw new InvalidOperationException("库存不足");

    // 创建订单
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

#### 1.6 多表连接查询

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
    Console.WriteLine($"订单 {reader["id"]}: {reader["name"]} - ¥{reader["total"]}");
}
```

#### 1.7 DDL 操作

```sql
-- 创建/删除数据库
CREATE DATABASE shop;
DROP DATABASE shop;

-- 修改表结构
ALTER TABLE products ADD COLUMN category STRING;
ALTER TABLE products MODIFY COLUMN name STRING(200);
ALTER TABLE products DROP COLUMN category;

-- 索引管理
CREATE INDEX idx_name ON users (name);
CREATE UNIQUE INDEX idx_email ON users (email);
DROP INDEX idx_name ON users;
```

#### 1.8 UPSERT

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = @"
    INSERT INTO products (id, name, price) VALUES (1, '笔记本电脑', 5499.00)
    ON DUPLICATE KEY UPDATE price = 5499.00";
cmd.ExecuteNonQuery();
```

#### 1.9 连接字符串参考

| 参数 | 示例 | 说明 |
|------|------|------|
| `Data Source` | `Data Source=./mydb` | 嵌入模式，指定数据库路径 |
| `Server` | `Server=127.0.0.1` | 网络模式，指定服务器地址 |
| `Port` | `Port=3306` | 服务器端口（默认 3306） |
| `Database` | `Database=mydb` | 数据库名称 |
| `WalMode` | `WalMode=Full` | WAL 模式（Full/Normal/None） |
| `ReadOnly` | `ReadOnly=true` | 只读模式 |

> 数据层与 XCode 同进程运行时，XCode 在首次计数发现数据表缺失或为空时会自动丢弃持久化的行数缓存（`Data/DataCache.config`）。清空或恢复数据库目录后，`InitData` 不会再误判“表已有数据”而跳过初始化。

---

### 二、时序数据库（ADO.NET + SQL）

时序引擎（Flux Engine）同样通过 ADO.NET + SQL 访问，建表时指定 `ENGINE=FLUX`。

#### 2.1 创建时序表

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

#### 2.2 写入时序数据

```csharp
// 单条写入
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity)
    VALUES (NOW(), 'sensor-001', 23.5, 65.0)";
cmd.ExecuteNonQuery();

// 批量写入
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity) VALUES
    ('2025-07-01 10:00:00', 'sensor-001', 22.1, 60.0),
    ('2025-07-01 10:01:00', 'sensor-001', 22.3, 61.0),
    ('2025-07-01 10:02:00', 'sensor-002', 25.0, 55.0)";
cmd.ExecuteNonQuery();
```

#### 2.3 时间范围查询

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
        $"温度={reader["temperature"]}°C, 湿度={reader["humidity"]}%");
}
```

#### 2.4 聚合分析

```csharp
// 按设备统计平均温度
cmd.CommandText = @"SELECT device_id, COUNT(*) AS cnt, AVG(temperature) AS avg_temp,
        MIN(temperature) AS min_temp, MAX(temperature) AS max_temp
    FROM metrics
    WHERE timestamp >= @start
    GROUP BY device_id";
cmd.Parameters.Add(new NovaParameter("@start", DateTime.Now.AddDays(-1)));

using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"{reader["device_id"]}: 平均={reader["avg_temp"]:F1}°C, " +
        $"最低={reader["min_temp"]}°C, 最高={reader["max_temp"]}°C, 共 {reader["cnt"]} 条");
}
```

#### 2.5 数据保留策略

时序表支持 TTL 自动清理过期分片，按时间或容量保留数据：

```csharp
// 通过 DbOptions 配置时序参数
var options = new DbOptions
{
    FluxPartitionHours = 1,        // 每小时一个分区
    FluxDefaultTtlSeconds = 86400, // 数据保留 24 小时
};
```

---

### 三、消息队列（NovaClient）

NovaDb 基于 Flux 时序引擎实现了 Redis Stream 风格的消息队列。消息队列通过 `NovaClient` 的 RPC 接口访问。

#### 3.1 连接服务器

```csharp
using NewLife.NovaDb.Client;

using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();
```

#### 3.2 发布消息

```csharp
// 通过 RPC 执行 SQL 插入消息到 Flux 表
var affected = await client.ExecuteAsync(
    "INSERT INTO order_events (timestamp, orderId, action, amount) " +
    "VALUES (NOW(), 10001, 'created', 299.00)");
Console.WriteLine($"消息已发布，影响行数: {affected}");
```

#### 3.3 消费消息

```csharp
// 读取消息（按时间范围）
var messages = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT * FROM order_events WHERE timestamp > @since ORDER BY timestamp LIMIT 10",
    new { since = DateTime.Now.AddMinutes(-5) });
```

#### 3.4 心跳检测

```csharp
var serverTime = await client.PingAsync();
Console.WriteLine($"服务器连接正常: {serverTime}");
Console.WriteLine($"是否已连接: {client.IsConnected}");
```

#### 3.5 MQ 核心特性

- **消息 ID**：时间戳 + 序列号（同毫秒自增），全局有序
- **消费组**：`Topic/Stream` + `ConsumerGroup` + `Consumer` + `Pending`
- **可靠性**：At-Least-Once，读取后进入 Pending，业务成功后 Ack
- **数据保留**：支持 TTL（按时间/文件大小自动删除旧分片）
- **延迟消息**：指定延迟时间或具体投递时刻
- **死信队列**：消费失败超过最大重试次数自动进入 DLQ

---

### 四、KV 键值存储（NovaClient）

KV 存储通过 `NovaClient` 访问，建表时指定 `ENGINE=KV`。KV 表固定 Schema 为 `Key + Value + TTL`。

#### 4.1 创建 KV 表

```csharp
using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();

// 创建 KV 表（指定默认 TTL 为 7200 秒 = 2 小时）
await client.ExecuteAsync(@"CREATE TABLE IF NOT EXISTS session_cache (
    Key STRING(200) PRIMARY KEY, Value BINARY, TTL DATETIME
) ENGINE=KV DEFAULT_TTL=7200");
```

#### 4.2 读写数据

```csharp
// 写入（UPSERT 语义）
await client.ExecuteAsync(
    "INSERT INTO session_cache (Key, Value, TTL) VALUES ('session:1001', 'user-data', " +
    "DATEADD(NOW(), 30, 'MINUTE')) ON DUPLICATE KEY UPDATE Value = 'user-data'");

// 读取
var result = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT Value FROM session_cache WHERE Key = 'session:1001' " +
    "AND (TTL IS NULL OR TTL > NOW())");

// 删除
await client.ExecuteAsync("DELETE FROM session_cache WHERE Key = 'session:1001'");
```

#### 4.3 原子递增（计数器）

```csharp
await client.ExecuteAsync(
    "INSERT INTO counters (Key, Value) VALUES ('page:views', 1) " +
    "ON DUPLICATE KEY UPDATE Value = Value + 1");
```

#### 4.4 分布式锁

```csharp
// 尝试获取锁（仅当 Key 不存在时插入成功）
var locked = await client.ExecuteAsync(
    "INSERT INTO dist_lock (Key, Value, TTL) VALUES ('lock:order:123', 'worker-1', " +
    "DATEADD(NOW(), 30, 'SECOND'))");

if (locked > 0)
{
    try
    {
        // 获得锁，执行业务逻辑
    }
    finally
    {
        await client.ExecuteAsync("DELETE FROM dist_lock WHERE Key = 'lock:order:123'");
    }
}
```

#### 4.5 KV 能力概览

| 操作 | 说明 |
|------|------|
| `Get` | 读取值，惰性检查 TTL |
| `Set` | 设置值，支持指定 TTL |
| `Add` | 仅当 Key 不存在时添加（分布式锁场景） |
| `Delete` | 删除键 |
| `Inc` | 原子递增/递减（计数器场景） |
| `TTL` | 到期自动不可见，后台定期清理 |

---

## 数据安全与 WAL 模式

NovaDb 提供三种 WAL 持久化策略：

| 模式 | 说明 | 适用场景 |
|------|------|----------|
| `FULL` | 同步落盘，每次提交立即刷盘 | 金融/交易场景，最强数据安全 |
| `NORMAL` | 异步 1s 刷盘（默认） | 大多数业务场景，平衡性能与安全 |
| `NONE` | 全异步，不主动刷盘 | 临时数据/缓存场景，最高吞吐 |

> 只要不选择同步模式（`FULL`），就意味着接受在崩溃/断电等场景下可能发生数据丢失。

## 集群部署

NovaDb 支持**一主多从**架构，通过 Binlog 实现异步数据同步：

```
┌──────────┐    Binlog 同步    ┌──────────┐
│  主节点   │ ──────────────→  │  从节点 1  │
│  (读写)   │                  │  (只读)    │
└──────────┘                  └──────────┘
      │         Binlog 同步    ┌──────────┐
      └──────────────────────→ │  从节点 2  │
                               │  (只读)    │
                               └──────────┘
```

- 主节点处理所有写操作，从节点提供只读查询
- 基于 Binlog 异步复制，支持断点续传
- 应用层负责读写分离

## 规划能力（Roadmap）

| 版本 | 计划内容 |
|------|----------|
| **v1.0**（已完成） | 嵌入式+网络双模、Nova/Flux/KV 引擎、SQL DDL/DML/SELECT/JOIN、事务/MVCC、WAL/恢复、冷热分离、分片、MQ 消费组、ADO.NET Provider、集群主从同步 |
| **v1.1**（已完成） | P0 级 SQL 函数（字符串/数值/日期/转换/条件约 30 个函数） |
| **v1.2**（已完成） | MQ 阻塞读取、KV Add/Inc 操作、P1 级 SQL 函数 |
| **v1.3**（已完成） | MQ 延迟消息、死信队列 |
| **v2.0**（已完成） | GeoPoint 地理编码 + Vector 向量类型（AI 向量检索）、GIS 地理扩展、全文检索（BM25）、NovaVectorStore（IVectorStore 多集合）、增量物化视图、Binlog 管理、可观测性与管理工具 |
| **v2.1**（已完成） | 时序列式封存 + 块压缩（数值编码 + LZ4）、Rollup 预聚合与回填及聚合查询自动路由、SESSION/STATE_WINDOW 分组、压缩比报表、NativeAOT 支持与多 RID CI（win-x64/linux-x64/linux-arm64/loongarch64） |

## 对比定位

NovaDb 不追求完整 SQL92 标准，而是覆盖 80% 业务常用子集，换取以下差异化能力：

| 差异化 | 说明 |
|--------|------|
| **纯 .NET 托管** | 无 Native 依赖，部署即 xcopy，与 .NET 应用同进程零序列化开销 |
| **嵌入+服务双模** | 开发调试嵌入如 SQLite，生产部署独立服务如 MySQL，同一套 API |
| **文件夹即数据库** | 拷贝文件夹完成迁移/备份，无需 dump/restore |
| **表文件可单独移除** | 运行期可直接删除（Linux）或移走（Windows）任意单个索引/数据文件，引擎按文件角色降级并继续服务 |
| **四引擎融合** | 单一组件覆盖 SQLite + TDengine + Redis 常见场景，减少运维组件数 |
| **NewLife 原生集成** | XCode ORM + ADO.NET 直接适配，无需第三方驱动 |

## 生态版图

NewLife 生态按依赖分层，各项目独立版本、独立发版。下面的版图在所有 NewLife 仓库中逐字一致；每个项目链接到代码仓库与对应的 NuGet 包。

| 项目 | 一句话定位 | 下载量 |
| --- | --- | --- |
| **基础底座** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | NewLife 生态的基础核心库：统一提供日志、配置、缓存、网络、序列化、定时调度与 APM 追踪，兼顾高性能与低分配。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | 高性能 .NET 数据中间件：以多级缓存、自动分表分库与强类型查询支撑百亿级单表，兼容数十种数据库。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | 高性能 .NET 网络通信库，支持 TCP/UDP 与 SRMP 协议，单机实测 177 万 pps、400 万长连接。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | 统一的 .NET 远程通信框架：以 SRMP、HTTP 与 WebSocket 承载 RPC、流式推送、设备指令下发与自动更新。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | 面向长期运行 .NET 应用的跨平台服务框架：把程序安装为系统服务，统一提供启停、监控、重启与自愈。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | NewLife 项目的 dotnet new 模板集：覆盖管理后台、WebApi、数据层、后台任务、系统守护与网络服务。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **数据存储与消息** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | 高性能 .NET Redis 客户端：微秒级延迟，内置连接池与消息队列，并适配阿里云、腾讯云和华为云 Redis。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | 纯托管 .NET RocketMQ 客户端：支持 Remoting 与 gRPC 双协议接入，零第三方依赖，适配 Apache RocketMQ 与多家云消息队列。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | 零第三方依赖的 MQTT 协议实现：同一包提供客户端与 Broker，覆盖 3.1 至 5.0，内置集群、桥接与规则引擎。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | 纯 C# 混合数据库：嵌入与网络双模运行，一套引擎融合关系型、时序、消息队列与键值存储，拷贝文件夹即可备份迁移。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | 纯 C#、零第三方依赖的 MySQL ADO.NET 驱动：以管道化批量写入和全链路异步提升吞吐，支持 XCode 与 EF。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | 纯 C# TDengine ADO.NET 驱动：按地址自动选择 REST、WebSocket 或原生 RPC，前两者无需本机动态库。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | 纯 C#、零第三方依赖的 ADO.NET 驱动：一个包兼容 PrestoDB 与 Trino，优先适配 XCode，并支持只读 EF Core/EF6。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web 与分布式** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | 面向 .NET 的后台快速开发基础设施：定义实体即得带用户权限与标准 API 的管理后台，内置 SSO、OAuth 服务端与多租户能力。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | 魔方 Vue 3 + Element Plus 前端皮肤：后端定义控制器与字段元数据后即得可用 CRUD 页面，支持局部覆盖与微前端装配。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | 魔方 React 19 + Ant Design 6 前端皮肤：按后端字段元数据生成列表与表单，与 NewLife.Cube 配合引包即可获得完整管理后台。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | 把分布式应用的注册发现、配置、监控、发布与网关收进一个平台，应用加两行代码、节点装一个代理即可接入。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | 纯 .NET 的分布式任务调度与实时数据计算平台：把大任务切成并行分片，失败自动重试，业务只需写一个 Handler。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI、界面与视觉** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | 面向 .NET 的开源 AI 基础库：用统一 IChatClient 接口接入 47 家模型服务商，提供函数调用、MCP、多模态与多智能体能力。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | 基于 NewLife.AI 的开源标准 Web 对话系统与 AI 网关：提供多模型对话、技能与用量管理，可独立部署或嵌入 ASP.NET Core。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | 纯托管的 .NET 图像基础库：无需系统图形组件即可完成多格式编解码、像素处理与 2D 渲染，并支持 NativeAOT。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | 面向工控 HMI、监控面板与信创办公的跨平台界面框架：纯托管提供界面树、布局、样式与输入路由，原生桥接优先、自绘兜底。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | 面向 .NET 的视觉理解库：把像素变成可检索、可决策的文字、条码、目标与人脸结果，识别引擎可替换。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | 面向 .NET 的表格与流水数据机器学习库：用取数、训练、保存、预测四步把业务表变成可部署模型，并通过 ONNX 复用外部训练成果。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **工业与物联网** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | 物联网标准库：定义统一的驱动接口、物模型与传输契约，解耦 IoT 平台与硬件驱动，并提供串口、TCP、HTTP 等通用驱动。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | 工业现场 Modbus 协议库：主从双端齐备，覆盖 19 个功能码与 TCP/UDP/RTU/ASCII 传输，支持连续地址合并批量采集。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | 西门子 S7 协议库：纯托管访问 S7-200 至 S7-1500 等系列，支持 DB 与输入输出区读写，内置 PLC 模拟器并可作为 IoT 标准驱动。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | 欧姆龙 PLC 协议库：以 FINS/TCP、FINS/UDP 与 HostLink 覆盖网口和串口机型，零第三方依赖实现存储区读写与设备监控。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | 三菱 PLC 通信库：以串口 FxLinks 与 MC、SLMP 以太网帧覆盖 FX、Q、iQ-R 等系列，纯托管且不依赖商业授权库。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | 施耐德 PLC 通信驱动：基于 Modbus TCP 解析 %MW、%M、%I、%QW 等原生地址，以标签式读写和自动类型转换屏蔽协议细节。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC UA 与 OPC DA 协议驱动：把两类 OPC 服务器统一为 IoT 点位读写接口，返回带质量码与时间戳的结果，面向过程控制和制造业采集。 | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP 楼宇自控协议栈：纯托管实现设备发现、属性读写、COV 变更订阅与报警处理，客户端与服务端兼备，可作 IoT 平台驱动。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN 网络与应用服务器全栈：纯 C# 实现，接入 Semtech 网关并完成 OTAA/ABP 入网、Class A/C 下行调度与数据持久化。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | 轻量级物联网平台与边缘网关：南向以 NewLife.IoT 驱动采集设备数据，北向经 HTTP/MQTT 上报并下发控制，可作自定义平台脚手架。 | — |
| **车联网** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 车辆定位与监控全链路：覆盖 2011/2013/2019 三版协议与 70+ 消息体，并配套 TCP 网关、Web 管理与消费服务。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 部标平台互联协议：提供上下级运输监管平台的客户端与服务端，支持链路加密，覆盖 2011/2013/2019 三版业务消息。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 车载视频协议：解析 RTP 并转封装为 FLV/fMP4，提供 TCP/UDP 接入、HTTP/WebSocket 直播与录像回放。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **领域组件** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | 面向 .NET 的开源办公文档库：以零外部依赖统一读写 Excel、Word、PPT、PDF 等格式，并面向 AI 编辑提供结构快照与锚点补丁。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | 面向 .NET 的跨平台音频处理库：以纯托管优先实现编解码、DSP、语音前处理与容器读写，信号链可自由组合。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | 面向物联网监控与实时流媒体的 .NET 视频库：以帧级 API 组织编解码、容器与推流，覆盖 ONVIF、GB/T 28181 等视频场景。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | 用一套 IMap 接口统一百度、高德、腾讯、天地图等地理服务，内置坐标互转与多 Key 熔断，业务切换厂商无需改代码。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | 面向服务端的 IPv4 归属地库：离线以内存映射二分检索避免整表加载，在线可选并带缓存，数据文件自动更新。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | 面向考勤、排班与计费的离线中国假期库：内置历年放假与调休安排，可推算未来年份，并附农历与二十四节气。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **工具与产品** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | 面向开发者与运维的跨平台离线工具箱：集成代码生成、网络与工业设备调试、加解密、正则与文本处理等常用能力。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | xUnit 测试执行顺序控制库：支持按源码顺序执行，也可用 TestOrder 特性指定优先级，让有先后依赖的用例按预期运行。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | 代理服务器宿主：单进程同时托管 NAT 端口转发、HTTP 正向与反向代理，可装为系统服务，支持配置热更新和 NativeAOT。 | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | 开箱即用的自托管 Git 平台：支持公有、私有仓库和团队、个人两级权限，内置代码浏览、Blame 审阅与操作审计。 | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | 可从低版本宿主启动的 .NET 运行时安装器：按系统自动选择 LTS/STS 版本并静默安装，覆盖老旧 Windows 及 Linux。 | — |

> 徽章取各项目主要 NuGet 包；OPC 并列展示 UA 与 DA 两个包，其它主题包、扩展包与卫星包见对应 NuGet 页面。未在表中列出的其它组件（Office 扩展、各类协议驱动与皮肤等）见 [NewLifeX 组织](https://github.com/NewLifeX) 与 [newlifex.com](https://newlifex.com)。

## 新生命开发团队

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

新生命团队（NewLife）成立于 2002 年，二十余年专注 .NET、物联网与 AI 技术生态，主导开源项目近百个（生态版图收录 48 个主干项目），以“学无先后达者为师”为信条。

开源项目覆盖电力、物流快递、医疗健康、汽车电子、工业控制、教育、跨境电商、企业管理、互联网、大数据与信创等行业，为这些行业提供软硬件一体化解决方案。

开源组件在 NuGet 累计下载 <!--nuget-total:start-->6.97M<!--nuget-total:end--> 次（全生态口径，截至 2026-12）。

官网：https://newlifex.com · 开源组织：https://github.com/NewLifeX · NuGet：https://www.nuget.org/profiles/newlife

<details>
<summary>微信公众号：智能大石头（扫码关注）</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## 许可证

本项目采用 [MIT](LICENSE) 许可证。

