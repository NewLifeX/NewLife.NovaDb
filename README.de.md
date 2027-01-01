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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [한국어](README.ko.md) | [العربية](README.ar.md)
<!-- lang:end -->

> ⚠️ Diese Übersetzung kann veraltet sein; maßgeblich ist das [englische README](README.md).

Eine in **C#** implementierte mittelgroße bis große Hybrid-Datenbank, die auf der **.NET-Plattform** läuft (unterstützt .NET Framework 4.5 ~ .NET 10), den dualen eingebetteten/Server-Modus unterstützt und relationale, Zeitreihen-, Nachrichtenwarteschlangen- und NoSQL (KV)-Funktionen integriert.

## Produkteinführung

`NewLife.NovaDb` (abgekürzt `Nova`) ist die Kerninfrastruktur des NewLife-Ökosystems, eine integrierte Daten-Engine für .NET-Anwendungen. Durch den Verzicht auf viele Nischenfunktionen (wie gespeicherte Prozeduren/Trigger/Fensterfunktionen) erreicht es eine höhere Lese-/Schreibleistung und niedrigere Betriebskosten; das Datenvolumen ist logisch unbegrenzt (eingeschränkt durch Festplatte und Partitionierungsstrategien) und kann SQLite/MySQL/Redis/TDengine in bestimmten Szenarien ersetzen.

### Kernfunktionen

- **Duale Bereitstellungsmodi**:
  - **Eingebetteter Modus**: Läuft als Bibliothek wie SQLite, mit Daten in lokalen Ordnern gespeichert, keine Konfiguration
  - **Server-Modus**: Eigenständiger Prozess + TCP-Protokoll, Netzwerkzugriff wie MySQL; unterstützt Cluster-Bereitstellung und Master-Slave-Replikation (ein Master, mehrere Slaves)
- **Ordner als Datenbank**: Kopieren Sie den Ordner, um Migration/Backup abzuschließen, kein dump/restore-Prozess erforderlich. Jede Tabelle hat unabhängige Dateigruppen (`.data`/`.idx`/`.wal`).
- **Vier-Motoren-Integration**:
  - **Nova Engine** (Allgemein relational): SkipList-Index + MVCC-Transaktionen (Read Committed), unterstützt CRUD, SQL-Abfragen, JOIN
  - **Flux Engine** (Zeitreihen + MQ): Zeitbasierte Sharding Append Only, unterstützt TTL-Auto-Cleanup, Redis Stream-ähnliche Consumer-Gruppen + Pending + Ack; spaltenweise Blockversiegelung mit typbewusster Kodierung (Delta/DeltaDelta/XOR/RLE/Wörterbuch) plus LZ4-Blockkompression, Rollup-Voraggregation mit automatischem Routing von Aggregatabfragen, SESSION/STATE-Fenstergruppierung und Bericht der Kompressionsrate über `_sys.flux_compression`
  - **KV-Modus** (Schlüssel-Wert-Speicher): Unabhängiger Bitcask-Engine (In-Memory-Index + On-Disk-Werte), unterstützt TTL, Multi-Tabellen-Isolation
  - **ADO.NET Provider**: Erkennt automatisch eingebetteten/Server-Modus, native Integration mit XCode ORM
- **Dynamische Hot-Cold-Index-Trennung**: Hot-Daten vollständig in den physischen Speicher geladen (SkipList-Knoten), Cold-Daten in MMF entladen mit nur spärlichem Verzeichnis beibehalten. 10 Millionen Zeilen Tabelle, die nur die neuesten 10.000 Zeilen abfragt, verwendet < 20 MB Speicher.
- **Reiner verwalteter Code**: Keine nativen Komponentenabhängigkeiten (reines C#/.NET), einfach plattformübergreifend und in eingeschränkten Umgebungen bereitzustellen.

### Speicher-Engines

| Engine | Datenstruktur | Anwendungsfälle |
|--------|---------------|-----------------|
| **Nova Engine** | SkipList (Speicher+MMF Hot-Cold-Trennung) | Allgemeines CRUD, Konfigurationstabellen, Geschäftsbestellungen, Benutzerdaten |
| **Flux Engine** | Zeitbasierte Sharding (Append Only) | IoT-Sensoren, Log-Sammlung, interne Nachrichtenwarteschlangen, Audit-Logs |
| **KV-Modus** | Bitcask (In-Memory-Index + On-Disk-Werte) | Verteilte Sperren, Caching, Sitzungsspeicher, Zähler, Konfigurationszentrum |

### Datentypen

| Kategorie | SQL-Typ | C#-Mapping | Beschreibung |
|-----------|---------|------------|--------------|
| Boolean | `BOOL` | `Boolean` | 1 Byte |
| Integer | `INT` / `BIGINT` | `Int32` / `Int64` | 4/8 Bytes |
| Float | `DOUBLE` | `Double` | 8 Bytes |
| Decimal | `DECIMAL` | `Decimal` | 128-Bit, einheitliche Präzision |
| String | `STRING` / `STRING(n)` | `String` | UTF-8; `(n)` = maximale Zeichen, beim Schreiben geprüft |
| Binary | `BINARY` / `BINARY(n)` | `Byte[]` | Variabel; `(n)` = maximale Bytes, beim Schreiben geprüft |
| DateTime | `DATETIME` | `DateTime` | Präzision auf Ticks (100 Nanosekunden) |
| GeoPoint | `GEOPOINT` | Benutzerdefinierte Struktur | Breiten-/Längenkoordinaten, mit Distanz-/Polygonabfragen |
| Vector | `VECTOR(n)` | `Single[]` | AI-Vektorsuche, mit KNN-Nachbarschaftsabfragen |

### SQL-Fähigkeiten

Implementierte Standard-SQL-Teilmenge, die etwa 60% der gängigen Geschäftsszenarien abdeckt:

| Funktion | Status | Beschreibung |
|----------|--------|--------------|
| DDL | ✅ | CREATE/DROP TABLE/INDEX/DATABASE, ALTER TABLE (ADD/MODIFY/DROP COLUMN, COMMENT), mit IF NOT EXISTS, PRIMARY KEY, UNIQUE, ENGINE |
| DML | ✅ | INSERT (mehrere Zeilen), UPDATE, DELETE, UPSERT (ON DUPLICATE KEY UPDATE), TRUNCATE TABLE |
| Abfrage | ✅ | SELECT/WHERE/ORDER BY/GROUP BY/HAVING/LIMIT/OFFSET |
| Aggregation | ✅ | COUNT/SUM/AVG/MIN/MAX |
| JOIN | ✅ | INNER/LEFT/RIGHT JOIN (Nested Loop), unterstützt Tabellenaliase |
| Parametrisierung | ✅ | @param-Platzhalter |
| Transaktion | ✅ | MVCC, Read Committed, COMMIT/ROLLBACK |
| SQL-Funktionen | ✅ | String-/Numerische/Datum-/Konvertierungs-/Bedingte/Hash-Funktionen (80+ Funktionen) |
| Unterabfrage | ✅ | IN/EXISTS-Unterabfragen |
| MySQL-Dialekt | ✅ | Backslash-Escapes, `db.tabelle`-Qualifizierer, `BIT`-Typ, `boolspalte = 0/1`, `information_schema`-Metadaten, `FOR UPDATE` (Syntax akzeptiert, kein Locking) |
| Volltextsuche | ✅ | Volltextindex mit BM25-Bewertung, Top-K-Ergebnisse für hybride RAG-Abfrage |
| Erweitert | ❌ | Keine Views/Trigger/Gespeicherte Prozeduren/Fensterfunktionen |

---

## Nutzungsanleitung

### Installation

Installieren Sie das NovaDb-Kernpaket über NuGet:

```shell
dotnet add package NewLife.NovaDb
```

### Zugriffsmethoden

NovaDb bietet zwei Client-Zugriffsmethoden für verschiedene Szenarien:

| Zugriffsmethode | Ziel-Engine | Beschreibung |
|-----------------|-------------|--------------|
| **ADO.NET + SQL** | Nova (Relational), Flux (Zeitreihen) | Standard `DbConnection`/`DbCommand`/`DbDataReader`, kompatibel mit allen ORMs |
| **NovaClient** | MQ (Nachrichtenwarteschlange), KV (Key-Value-Speicher) | RPC-Client mit Nachrichten-Publish/Consume/Acknowledge und KV-Lese-/Schreib-APIs |

---

### 1. Relationale Datenbank (ADO.NET + SQL)

Die relationale Engine (Nova Engine) wird über die Standard-ADO.NET-Schnittstelle angesprochen. Ein `Data Source` in der Verbindungszeichenfolge gibt den eingebetteten Modus an; ein `Server` gibt den Server-Modus an.

#### 1.1 Eingebetteter Modus (5-Minuten-Schnellstart)

Der eingebettete Modus erfordert keinen eigenständigen Dienst, ideal für Desktop-Apps, IoT-Geräte und Unit-Tests.

```csharp
using NewLife.NovaDb.Client;

// Verbindung erstellen (eingebetteter Modus, Ordner als Datenbank)
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

// Tabelle erstellen
using var cmd = conn.CreateCommand();
cmd.CommandText = @"CREATE TABLE IF NOT EXISTS users (
    id   INT PRIMARY KEY AUTO_INCREMENT,
    name STRING(50) NOT NULL,
    age  INT DEFAULT 0,
    created DATETIME
)";
cmd.ExecuteNonQuery();

// Daten einfügen
cmd.CommandText = "INSERT INTO users (name, age, created) VALUES ('Alice', 25, NOW())";
cmd.ExecuteNonQuery();

// Batch-Einfügung
cmd.CommandText = @"INSERT INTO users (name, age) VALUES
    ('Bob', 30),
    ('Charlie', 28)";
cmd.ExecuteNonQuery();

// Daten abfragen
cmd.CommandText = "SELECT * FROM users WHERE age >= 25 ORDER BY age";
using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"id={reader["id"]}, name={reader["name"]}, age={reader["age"]}");
}
```

#### 1.2 Server-Modus

Der Server-Modus bietet Fernzugriff über TCP und unterstützt mehrere gleichzeitige Client-Verbindungen. Jede Datenbank in der Verbindungszeichenfolge (`Database=mydb`) entspricht einem eigenen Engine-Verzeichnis unter dem Datenordner des Servers, wodurch Multi-Datenbank-Routing auf einem einzigen Server möglich ist.

**Server starten:**

```csharp
using NewLife.NovaDb.Server;

var svr = new NovaServer(3306) { DbPath = "./data" };
svr.Start();
Console.ReadLine();
svr.Stop("Manual shutdown");
```

**ADO.NET-Client-Verbindung (identische API wie im eingebetteten Modus):**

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

#### 1.3 Parametrisierte Abfragen

Parametrisierte Abfragen verhindern SQL-Injection mit `@name`-benannten Parametern:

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

#### 1.4 Aggregation und Skalarabfragen

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT COUNT(*) FROM users";
var count = Convert.ToInt32(cmd.ExecuteScalar());
Console.WriteLine($"Total users: {count}");

cmd.CommandText = "SELECT AVG(age) FROM users WHERE age > 0";
var avgAge = Convert.ToDouble(cmd.ExecuteScalar());
Console.WriteLine($"Average age: {avgAge:F1}");
```

#### 1.5 Transaktionen

NovaDb implementiert Transaktionsisolation basierend auf MVCC mit einer Standard-Isolationsstufe von Read Committed:

```csharp
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

using var tx = conn.BeginTransaction();
try
{
    using var cmd = conn.CreateCommand();
    cmd.Transaction = tx;

    // Bestand abbuchen
    cmd.CommandText = "UPDATE products SET stock = stock - 1 WHERE id = 1 AND stock > 0";
    var affected = cmd.ExecuteNonQuery();
    if (affected == 0) throw new InvalidOperationException("Insufficient stock");

    // Bestellung anlegen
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

#### 1.6 JOIN-Abfragen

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

#### 1.7 DDL-Operationen

```sql
-- Datenbank erstellen/löschen
CREATE DATABASE shop;
DROP DATABASE shop;

-- Tabellenstruktur ändern
ALTER TABLE products ADD COLUMN category STRING;
ALTER TABLE products MODIFY COLUMN name STRING(200);
ALTER TABLE products DROP COLUMN category;

-- Indexverwaltung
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

#### 1.9 Verbindungszeichenfolgen-Referenz

| Parameter | Beispiel | Beschreibung |
|-----------|----------|--------------|
| `Data Source` | `Data Source=./mydb` | Eingebetteter Modus, Datenbank-Ordnerpfad |
| `Server` | `Server=127.0.0.1` | Server-Modus, Serveradresse |
| `Port` | `Port=3306` | Server-Port (Standard 3306) |
| `Database` | `Database=mydb` | Datenbankname |
| `WalMode` | `WalMode=Full` | WAL-Modus (Full/Normal/None) |
| `ReadOnly` | `ReadOnly=true` | Nur-Lese-Modus |

> Läuft die Datenschicht im selben Prozess wie XCode, verwirft XCode den persistenten Zeilenzahl-Cache (`Data/DataCache.config`), sobald die erste Zählung eine fehlende oder leere Tabelle feststellt. Nach Leeren oder Wiederherstellen des Datenbankordners geht `InitData` daher nicht davon aus, dass die Tabelle bereits gefüllt ist, und überspringt die Initialisierung nicht.

---

### 2. Zeitreihen-Datenbank (ADO.NET + SQL)

Die Zeitreihen-Engine (Flux Engine) wird ebenfalls über ADO.NET + SQL angesprochen. Geben Sie `ENGINE=FLUX` beim Erstellen von Tabellen an.

#### 2.1 Zeitreihen-Tabelle erstellen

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

#### 2.2 Zeitreihen-Daten schreiben

```csharp
// Einzelne Einfügung
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity)
    VALUES (NOW(), 'sensor-001', 23.5, 65.0)";
cmd.ExecuteNonQuery();

// Batch-Einfügung
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity) VALUES
    ('2025-07-01 10:00:00', 'sensor-001', 22.1, 60.0),
    ('2025-07-01 10:01:00', 'sensor-001', 22.3, 61.0),
    ('2025-07-01 10:02:00', 'sensor-002', 25.0, 55.0)";
cmd.ExecuteNonQuery();
```

#### 2.3 Zeitbereichsabfrage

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

#### 2.4 Aggregationsanalyse

```csharp
// Durchschnittstemperatur pro Gerät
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

#### 2.5 Datenaufbewahrungsrichtlinie

Zeitreihen-Tabellen unterstützen die TTL-basierte automatische Bereinigung abgelaufener Shards, wobei Daten nach Zeit oder Kapazität aufbewahrt werden:

```csharp
// Zeitreihen-Parameter über DbOptions konfigurieren
var options = new DbOptions
{
    FluxPartitionHours = 1,        // Eine Partition pro Stunde
    FluxDefaultTtlSeconds = 86400, // Daten 24 Stunden aufbewahren
};
```

---

### 3. Nachrichtenwarteschlange (NovaClient)

NovaDb implementiert eine Redis Stream-ähnliche Nachrichtenwarteschlange basierend auf der Flux-Zeitreihen-Engine. Der Zugriff auf die Nachrichtenwarteschlange erfolgt über die `NovaClient`-RPC-Schnittstelle.

#### 3.1 Verbindung zum Server herstellen

```csharp
using NewLife.NovaDb.Client;

using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();
```

#### 3.2 Nachrichten veröffentlichen

```csharp
// Per RPC SQL ausführen, um eine Nachricht in die Flux-Tabelle einzufügen
var affected = await client.ExecuteAsync(
    "INSERT INTO order_events (timestamp, orderId, action, amount) " +
    "VALUES (NOW(), 10001, 'created', 299.00)");
Console.WriteLine($"Message published, affected rows: {affected}");
```

#### 3.3 Nachrichten konsumieren

```csharp
// Nachrichten lesen (nach Zeitbereich)
var messages = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT * FROM order_events WHERE timestamp > @since ORDER BY timestamp LIMIT 10",
    new { since = DateTime.Now.AddMinutes(-5) });
```

#### 3.4 Heartbeat

```csharp
var serverTime = await client.PingAsync();
Console.WriteLine($"Server connected: {serverTime}");
Console.WriteLine($"Is connected: {client.IsConnected}");
```

#### 3.5 MQ-Kernfunktionen

- **Nachrichten-ID**: Zeitstempel + Sequenznummer (Auto-Inkrement innerhalb derselben Millisekunde), global geordnet
- **Consumer-Gruppe**: `Topic/Stream` + `ConsumerGroup` + `Consumer` + `Pending`
- **Zuverlässigkeit**: At-Least-Once, geht nach dem Lesen in Pending, Ack nach Geschäftserfolg
- **Datenspeicherung**: Unterstützt TTL (löscht automatisch alte Shards nach Zeit/Dateigröße)
- **Verzögerte Nachrichten**: Verzögerungsdauer oder genauen Lieferzeitpunkt angeben
- **Dead Letter Queue**: Automatischer Eintritt in DLQ nach Überschreitung der maximalen Wiederholungsanzahl

---

### 4. KV-Key-Value-Speicher (NovaClient)

Der KV-Speicher wird über `NovaClient` angesprochen. Geben Sie `ENGINE=KV` beim Erstellen von Tabellen an. KV-Tabellen haben ein festes Schema von `Key + Value + TTL`.

#### 4.1 KV-Tabelle erstellen

```csharp
using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();

// KV-Tabelle erstellen (Standard-TTL 7200 Sekunden = 2 Stunden)
await client.ExecuteAsync(@"CREATE TABLE IF NOT EXISTS session_cache (
    Key STRING(200) PRIMARY KEY, Value BINARY, TTL DATETIME
) ENGINE=KV DEFAULT_TTL=7200");
```

#### 4.2 Daten lesen/schreiben

```csharp
// Schreiben (UPSERT-Semantik)
await client.ExecuteAsync(
    "INSERT INTO session_cache (Key, Value, TTL) VALUES ('session:1001', 'user-data', " +
    "DATEADD(NOW(), 30, 'MINUTE')) ON DUPLICATE KEY UPDATE Value = 'user-data'");

// Lesen
var result = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT Value FROM session_cache WHERE Key = 'session:1001' " +
    "AND (TTL IS NULL OR TTL > NOW())");

// Löschen
await client.ExecuteAsync("DELETE FROM session_cache WHERE Key = 'session:1001'");
```

#### 4.3 Atomarer Inkrement (Zähler)

```csharp
await client.ExecuteAsync(
    "INSERT INTO counters (Key, Value) VALUES ('page:views', 1) " +
    "ON DUPLICATE KEY UPDATE Value = Value + 1");
```

#### 4.4 Verteilte Sperre

```csharp
// Versuch, die Sperre zu erwerben (Einfügen gelingt nur, wenn der Schlüssel nicht existiert)
var locked = await client.ExecuteAsync(
    "INSERT INTO dist_lock (Key, Value, TTL) VALUES ('lock:order:123', 'worker-1', " +
    "DATEADD(NOW(), 30, 'SECOND'))");

if (locked > 0)
{
    try
    {
        // Sperre erworben, Geschäftslogik ausführen
    }
    finally
    {
        await client.ExecuteAsync("DELETE FROM dist_lock WHERE Key = 'lock:order:123'");
    }
}
```

#### 4.5 Übersicht der KV-Fähigkeiten

| Operation | Beschreibung |
|-----------|--------------|
| `Get` | Wert lesen mit Lazy-TTL-Prüfung |
| `Set` | Wert setzen mit optionalem TTL |
| `Add` | Nur hinzufügen, wenn Schlüssel nicht existiert (verteilte Sperre) |
| `Delete` | Schlüssel löschen |
| `Inc` | Atomarer Inkrement/Dekrement (Zähler) |
| `TTL` | Automatisch unsichtbar bei Ablauf, periodische Hintergrundbereinigung |

---

## Datensicherheit und WAL-Modi

NovaDb bietet drei WAL-Persistenzstrategien:

| Modus | Beschreibung | Anwendungsfälle |
|-------|--------------|-----------------|
| `FULL` | Synchrone Festplattenschreibung, sofortiges Flush bei jedem Commit | Finanz-/Handelsszenarien, stärkste Datensicherheit |
| `NORMAL` | Async 1s Flush (Standard) | Die meisten Geschäftsszenarien, balanciert Leistung und Sicherheit |
| `NONE` | Vollständig asynchron, kein proaktives Flush | Temporäre Daten/Cache-Szenarien, höchster Durchsatz |

> Die Wahl eines anderen Modus als synchron (`FULL`) bedeutet, möglichen Datenverlust in Crash-/Stromausfallszenarien zu akzeptieren.

## Cluster-Bereitstellung

NovaDb unterstützt eine **Ein-Master-Mehrere-Slaves**-Architektur mit asynchroner Datenreplikation über Binlog:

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

- Master-Knoten verarbeitet alle Schreiboperationen; Slave-Knoten bieten Nur-Lese-Abfragen
- Asynchrone Replikation über Binlog mit Unterstützung für Wiederaufnahme nach Unterbrechung
- Anwendungsschicht ist verantwortlich für Lese-/Schreibtrennung

## Roadmap

| Version | Geplante Funktionen |
|---------|---------------------|
| **v1.0** (Abgeschlossen) | Dualer eingebetteter+Server-Modus, Nova/Flux/KV-Engines, SQL DDL/DML/SELECT/JOIN, Transaktionen/MVCC, WAL/Wiederherstellung, Hot-Cold-Trennung, Sharding, MQ-Consumer-Gruppen, ADO.NET Provider, Cluster-Master-Slave-Sync |
| **v1.1** (Abgeschlossen) | SQL-Funktionen auf P0-Ebene (String/Numerisch/Datum/Konvertierung/Bedingt ~30 Funktionen) |
| **v1.2** (Abgeschlossen) | Blockierendes Lesen in MQ, KV Add/Inc-Operationen, SQL-Funktionen auf P1-Ebene |
| **v1.3** (Abgeschlossen) | Verzögerte Nachrichten in MQ, Dead Letter Queue |
| **v2.0** (Abgeschlossen) | GeoPoint-Geo-Codierung + Vector-Typ (AI-Vektorsuche), GIS-Erweiterung, Volltextsuche (BM25), NovaVectorStore (IVectorStore, Multi-Collection), inkrementelle materialisierte Sichten, Binlog-Verwaltung, Beobachtbarkeit und Verwaltungstools |
| **v2.1** (Abgeschlossen) | Spaltenweise Versiegelung und Blockkompression für Zeitreihen (numerische Kodierung + LZ4), Rollup-Voraggregation mit Backfill und automatischem Routing von Abfragen, SESSION/STATE_WINDOW-Gruppierung, Bericht der Kompressionsrate, NativeAOT-Unterstützung mit Multi-RID-CI (win-x64/linux-x64/linux-arm64/loongarch64) |

## Positionierung

NovaDb strebt keine vollständige SQL92-Standard-Konformität an, sondern deckt die 80% häufig verwendete Geschäftsteilmenge ab, um die folgenden differenzierten Fähigkeiten zu erhalten:

| Differenzierung | Beschreibung |
|-----------------|--------------|
| **Reines .NET-Managed** | Keine nativen Abhängigkeiten, Bereitstellung über xcopy, keine Serialisierungskosten im selben Prozess mit .NET-Anwendungen |
| **Dualer eingebetteter+Server-Modus** | Eingebettet für Entwicklung/Debugging wie SQLite, eigenständiger Service für Produktion wie MySQL, gleiche API |
| **Ordner als Datenbank** | Ordner kopieren, um Migration/Backup abzuschließen, kein dump/restore erforderlich |
| **Hot-Cold-Index-Trennung** | 10M-Zeilen-Tabelle, die nur Hotspots abfragt, verwendet < 20 MB Speicher, Cold-Daten automatisch in MMF entladen |
| **Vier-Motoren-Integration** | Einzelne Komponente deckt gängige SQLite + TDengine + Redis-Szenarien ab, reduziert die Anzahl der Betriebskomponenten |
| **NewLife Native Integration** | Direkte Anpassung mit XCode ORM + ADO.NET, keine Drittanbieter-Treiber erforderlich |

## Ökosystem-Karte

NewLife ist ein geschichtetes Ökosystem aus Open-Source-Projekten, die jeweils eigene Versionen und Release-Zyklen haben. Die folgende Karte ist in allen NewLife-Repositories wortgleich; jedes Projekt verlinkt auf sein Repository und das zugehörige NuGet-Paket.

| Projekt | Funktion | Downloads |
| --- | --- | --- |
| **Grundlagen** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Die grundlegende Kernbibliothek des NewLife-Ökosystems: einheitlich für Protokollierung, Konfiguration, Caching, Netzwerk, Serialisierung, Zeitplanung und APM-Tracing – auf hohe Leistung und wenige Allokationen ausgelegt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Hochleistungs-Datenmiddleware für .NET: mehrstufiges Caching, automatisches Sharding von Tabellen und Datenbanken sowie stark typisierte Abfragen tragen Einzeltabellen mit Dutzenden Milliarden Zeilen und sind mit Dutzenden Datenbanken kompatibel. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Hochleistungs-Netzwerkbibliothek für .NET mit TCP/UDP und SRMP; auf einer Maschine gemessen 1,77 Mio. pps und 4 Mio. langlebige Verbindungen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Einheitliches .NET-Framework für Fernkommunikation: über SRMP, HTTP und WebSocket für RPC, Streaming-Push, Gerätebefehle und automatische Updates. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Plattformübergreifendes Service-Framework für lang laufende .NET-Anwendungen: installiert Programme als Systemdienst und bietet Start/Stopp, Überwachung, Neustart und Selbstheilung aus einer Hand. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | dotnet-new-Vorlagen für NewLife-Projekte: Verwaltungsbackend, WebApi, Datenschicht, Hintergrundaufgaben, Systemdienste und Netzwerkdienste. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Datenspeicher & Messaging** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Hochleistungs-Redis-Client für .NET: Latenz im Mikrosekundenbereich, integrierter Verbindungspool und Nachrichtenwarteschlangen; angepasst an Redis-Dienste von Alibaba Cloud, Tencent Cloud und Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Vollständig verwalteter RocketMQ-Client für .NET: Anbindung über Remoting und gRPC, ohne Abhängigkeiten von Drittanbietern; geeignet für Apache RocketMQ und Message-Queue-Dienste mehrerer Clouds. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | MQTT-Implementierung ohne Abhängigkeiten von Drittanbietern: Client und Broker in einem Paket, MQTT 3.1 bis 5.0, mit Cluster, Bridging und Regelwerk ab Werk. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Hybride Datenbank in reinem C#: läuft eingebettet oder im Netzwerk; eine Engine vereint relationale, Zeitreihen-, Nachrichtenwarteschlangen- und Schlüssel-Wert-Speicherung. Für Backup und Umzug genügt eine Ordnerkopie. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | MySQL-ADO.NET-Treiber in reinem C#, ohne Abhängigkeiten von Drittanbietern: gepipelte Batch-Schreibvorgänge und durchgängige Asynchronität erhöhen den Durchsatz; Unterstützung für XCode und EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | TDengine-ADO.NET-Treiber in reinem C#: wählt anhand der Adresse automatisch REST, WebSocket oder natives RPC; die beiden erstgenannten Varianten benötigen keine lokalen dynamischen Bibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | ADO.NET-Treiber in reinem C#, ohne Abhängigkeiten von Drittanbietern: ein Paket für PrestoDB und Trino, vorrangig an XCode angepasst, mit Unterstützung für schreibgeschütztes EF Core/EF6. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web & verteilt** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Schnelle Infrastruktur für .NET-Verwaltungsbackends: einmal die Entität definiert, erhält man eine Administrationsoberfläche mit Benutzerrechten und Standard-APIs; SSO, OAuth-Server und Mandantenfähigkeit sind integriert. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Frontend-Theme für Cube auf Vue 3 + Element Plus: Sobald das Backend Controller und Feldmetadaten definiert, stehen nutzbare CRUD-Seiten bereit; partielle Überschreibungen und Micro-Frontend-Montage werden unterstützt. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Frontend-Theme für Cube auf React 19 + Ant Design 6: erzeugt Listen und Formulare aus den Feldmetadaten des Backends; zusammen mit NewLife.Cube genügt das Referenzieren der Pakete für ein vollständiges Verwaltungsbackend. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Bündelt Registrierung/Discovery, Konfiguration, Überwachung, Releases und Gateway einer verteilten Anwendung in einer Plattform: zwei Zeilen Code in der Anwendung und ein Agent pro Knoten genügen zur Anbindung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Reine .NET-Plattform für verteilte Aufgabenplanung und Echtzeit-Datenverarbeitung: teilt große Aufgaben in parallele Shards, wiederholt Fehlschläge automatisch; in der Fachlogik genügt ein Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **KI, Oberfläche & Vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Open-Source-KI-Basisbibliothek für .NET: einheitliches IChatClient-Interface für 47 Modellanbieter, mit Funktionsaufrufen, MCP, Multimodalität und Multi-Agent-Unterstützung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Open-Source-Webchat-System und KI-Gateway auf Basis von NewLife.AI: Unterhaltungen mit mehreren Modellen sowie Skill- und Verbrauchsverwaltung; eigenständig bereitstellbar oder in ASP.NET Core einbettbar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Vollständig verwaltete .NET-Grundbibliothek für Bilder: mehrformatige Kodierung und Dekodierung, Pixelverarbeitung und 2D-Rendering ohne Grafikkomponenten des Systems; NativeAOT-fähig. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Plattformübergreifendes UI-Framework für industrielle HMI, Monitoring-Panels und souveräne Büroanwendungen: Die verwaltete Schicht liefert UI-Baum, Layout, Stile und Eingabe-Routing; native Brücken haben Vorrang, eigenes Zeichnen dient als Rückfallebene. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Bibliothek für visuelles Verstehen in .NET: macht aus Pixeln durchsuchbare und entscheidungsfähige Ergebnisse zu Text, Barcodes, Objekten und Gesichtern; die Erkennungs-Engine ist austauschbar. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Machine-Learning-Bibliothek für tabellarische und streamende Daten in .NET: In vier Schritten – Daten abrufen, trainieren, speichern, vorhersagen – werden Fachtabellen zu einsatzfähigen Modellen; über ONNX lassen sich extern trainierte Ergebnisse wiederverwenden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industrie & IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | IoT-Standardbibliothek: definiert einheitliche Treiberschnittstellen, Gerätemodelle und Transportverträge, entkoppelt IoT-Plattformen von Hardwaretreibern und liefert allgemeine Treiber für serielle Schnittstellen, TCP, HTTP und mehr. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Modbus-Protokollbibliothek für die Industrie: Master und Slave, 19 Funktionscodes und die Übertragungsarten TCP, UDP, RTU und ASCII; aufeinanderfolgende Adressen lassen sich für die Batch-Erfassung zusammenfassen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Siemens-S7-Protokollbibliothek: rein verwalteter Zugriff auf die Reihen S7-200 bis S7-1500, Lesen und Schreiben von DB- sowie Ein- und Ausgangsbereichen, integrierter SPS-Simulator und Einsatz als Standard-IoT-Treiber. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Omron-SPS-Protokollbibliothek: über FINS/TCP, FINS/UDP und HostLink für Geräte mit Netzwerk- oder serieller Schnittstelle; ohne Abhängigkeiten von Drittanbietern werden Speicherbereiche gelesen, geschrieben und Geräte überwacht. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Kommunikationsbibliothek für Mitsubishi-SPS: über serielles FxLinks sowie MC- und SLMP-Ethernet-Frames für die Reihen FX, Q, iQ-R und weitere; rein verwaltet und ohne kommerzielle Lizenzbibliotheken. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Kommunikationstreiber für Schneider-SPS: liest und schreibt native Adressen wie %MW, %M, %I und %QW über Modbus TCP; tagbasiertes Lesen und Schreiben sowie automatische Typumwandlung kapseln die Protokolldetails. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC-UA- und OPC-DA-Treiber: vereinheitlicht beide OPC-Servertypen unter einer Schnittstelle zum Lesen und Schreiben von IoT-Punkten; Ergebnisse enthalten Qualitätskennzeichen und Zeitstempel, gedacht für Prozesssteuerung und Datenerfassung in der Fertigung. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP-Protokollstack für die Gebäudeautomation: rein verwaltete Geräteerkennung, Eigenschafts-Lese- und Schreibzugriffe, COV-Änderungsabonnements und Alarmbehandlung; Client und Server in einem, einsetzbar als IoT-Plattformtreiber. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Kompletter LoRaWAN-Netzwerk- und Anwendungsserver in reinem C#: bindet Semtech-Gateways an und übernimmt OTAA-/ABP-Registrierung, Downlink-Planung für Class A/C sowie Datenpersistenz. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Leichtgewichtige IoT-Plattform und Edge-Gateway: sammelt Gerätedaten über NewLife.IoT-Treiber, meldet per HTTP/MQTT nach oben und sendet Steuerbefehle; dient als Grundgerüst für eigene Plattformen. | — |
| **Fahrzeugtelemetrie** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Kompletter JT/T-808-Pfad für Fahrzeugortung und -überwachung: alle drei Protokollversionen 2011/2013/2019 mit über 70 Nachrichtenkörpern sowie TCP-Gateway, Web-Verwaltung und konsumierende Dienste. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T-809-Protokoll für die Kopplung von Transportaufsichtsplattformen: Client und Server für über- und untergeordnete Plattformen, verschlüsselte Verbindungen und Geschäftsnachrichten der drei Versionen 2011/2013/2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T-1078-Fahrzeugvideoprotokoll: parst RTP und remuxt zu FLV/fMP4; bietet TCP/UDP-Anbindung, Live-Streaming per HTTP/WebSocket sowie Wiedergabe von Aufzeichnungen. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Domänenkomponenten** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Open-Source-Bibliothek für Office-Dokumente in .NET: liest und schreibt Excel, Word, PPT, PDF und weitere Formate ohne externe Abhängigkeiten; für KI-gestützte Bearbeitung mit Struktur-Snapshots und Anker-Patches. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Plattformübergreifende Audiobibliothek für .NET: Codecs, DSP, Sprachvorverarbeitung und Container-Lese-/Schreibzugriffe, vorrangig rein verwaltet; die Signalverarbeitungskette lässt sich frei kombinieren. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | .NET-Videobibliothek für IoT-Überwachung und Echtzeit-Streaming: eine Frame-basierte API bündelt Codecs, Container und Streaming-Einspeisung; deckt Szenarien wie ONVIF und GB/T 28181 ab. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | Ein IMap-Interface vereint geografische Dienste wie Baidu, AMap, Tencent und Tianditu; eingebaut sind Koordinatenumrechnung und ein Circuit-Breaker für mehrere Schlüssel, sodass ein Anbieterwechsel ohne Codeänderung möglich ist. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | IPv4-Zuordnungsdatenbank für den Servereinsatz: offline per speichergemappter binärer Suche ohne Laden der gesamten Tabelle, online optional mit Cache; die Datendatei wird automatisch aktualisiert. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Offline-Bibliothek chinesischer Feiertage für Anwesenheit, Schichtplanung und Abrechnung: enthält Feiertage und Ausgleichstage vergangener Jahre, kann künftige Jahre ableiten und liefert Mondkalender sowie die 24 Solarterme. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Werkzeuge & Produkte** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Plattformübergreifende Offline-Werkzeugkiste für Entwickler und Betrieb: bündelt Codegenerierung, Debuggen von Netzwerk und Industriegeräten, Ver- und Entschlüsselung, reguläre Ausdrücke und Textverarbeitung. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Bibliothek zur Steuerung der Ausführungsreihenfolge von xUnit-Tests: Tests laufen in Quellcode-Reihenfolge oder nach Priorität über das TestOrder-Attribut, sodass voneinander abhängige Fälle wie vorgesehen ausgeführt werden. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Host für Proxyserver: Ein Prozess betreibt gleichzeitig NAT-Portweiterleitung sowie HTTP-Forward- und -Reverse-Proxy; als Systemdienst installierbar, mit Hot Reload der Konfiguration und NativeAOT-Unterstützung. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Sofort einsetzbare selbst gehostete Git-Plattform: unterstützt öffentliche und private Repositorys sowie Rechte auf Team- und Personenebene; Code-Browser, Blame-Überprüfung und Betriebsprotokollierung sind integriert. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | .NET-Laufzeitinstaller, der sich aus älteren Hosts starten lässt: wählt je nach System automatisch eine LTS- oder STS-Version und installiert sie still; deckt auch ältere Windows- und Linux-Systeme ab. | — |

> Die Badges zeigen das Haupt-NuGet-Paket jedes Projekts; bei OPC werden UA und DA nebeneinander aufgeführt. Weitere Theme-, Erweiterungs- und Satellitenpakete stehen auf den jeweiligen NuGet-Seiten. Weitere hier nicht aufgeführte Komponenten (Office-Erweiterungen, Protokolltreiber, Themes und mehr) sind in der [NewLifeX-Organisation](https://github.com/NewLifeX) und auf [newlifex.com](https://newlifex.com) zu finden.

## Team

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

NewLife wurde 2002 gegründet und widmet sich seit mehr als zwei Jahrzehnten dem .NET-, IoT- und KI-Ökosystem. Das Team verantwortet fast 100 Open-Source-Projekte, davon 48 Hauptprojekte in der Ökosystem-Karte. Unser Leitspruch lautet: „Lernen kennt kein Dienstalter – wer es beherrscht, wird zum Lehrmeister“.

Die Open-Source-Projekte decken die Bereiche Energie, Logistik und Paketzustellung, Gesundheitswesen, Automobilelektronik, Industrieautomation, Bildung, grenzüberschreitenden E-Commerce, Unternehmensführung, Internet, Big Data und souveräne IT ab und liefern für diese Branchen integrierte Hard- und Softwarelösungen.

Die Open-Source-Komponenten wurden auf NuGet insgesamt <!--nuget-total:start-->6.97M<!--nuget-total:end--> Mal heruntergeladen (gesamtes Ökosystem, Stand 2026-12).

Website: https://newlifex.com · Open-Source-Organisation: https://github.com/NewLifeX · NuGet: https://www.nuget.org/profiles/newlife

<details>
<summary>WeChat-Offizieller Account: 智能大石头 (zum Folgen scannen)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Lizenz

Dieses Projekt steht unter der [MIT](LICENSE)-Lizenz.

