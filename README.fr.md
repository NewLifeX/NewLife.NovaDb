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
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [한국어](README.ko.md) | [العربية](README.ar.md)
<!-- lang:end -->

> ⚠️ Cette traduction peut être en retard sur la dernière version ; la référence est le [README anglais](README.md).

Une base de données hybride de moyenne à grande taille implémentée en **C#**, fonctionnant sur la **plateforme .NET** (prend en charge .NET Framework 4.5 ~ .NET 10), prenant en charge le mode double embarqué/serveur, intégrant les capacités relationnelles, de séries chronologiques, de file d'attente de messages et NoSQL (KV).

## Présentation du produit

`NewLife.NovaDb` (abrégé `Nova`) est l'infrastructure de base de l'écosystème NewLife, un moteur de données intégré pour les applications .NET. En supprimant de nombreuses fonctionnalités de niche (telles que les procédures stockées/déclencheurs/fonctions de fenêtre), il obtient de meilleures performances de lecture/écriture et des coûts opérationnels plus faibles ; le volume de données est logiquement illimité (contraint par le disque et les stratégies de partitionnement), et peut remplacer SQLite/MySQL/Redis/TDengine dans des scénarios spécifiques.

### Caractéristiques principales

- **Modes de déploiement doubles** :
  - **Mode embarqué** : S'exécute comme une bibliothèque comme SQLite, avec des données stockées dans des dossiers locaux, configuration zéro
  - **Mode serveur** : Processus autonome + protocole TCP, accès réseau comme MySQL ; prend en charge le déploiement en cluster et la réplication maître-esclave (un maître, plusieurs esclaves)
- **Dossier comme base de données** : Copiez le dossier pour terminer la migration/sauvegarde, aucun processus dump/restore nécessaire. Chaque table a des groupes de fichiers indépendants (`.data`/`.idx`/`.wal`).
- **Intégration de quatre moteurs** :
  - **Nova Engine** (relationnel général) : Index SkipList + transactions MVCC (Read Committed), prend en charge CRUD, requêtes SQL, JOIN
  - **Flux Engine** (séries temporelles + MQ) : Partitionnement basé sur le temps Append Only, prend en charge le nettoyage automatique TTL, groupes de consommateurs de style Redis Stream + Pending + Ack ; scellement de blocs en colonnes avec encodage adapté au type (Delta/DeltaDelta/XOR/RLE/dictionnaire) et compression de blocs LZ4, pré-agrégation par rollup avec routage automatique des requêtes d'agrégation, regroupement par fenêtres SESSION/STATE, et rapport du taux de compression via `_sys.flux_compression`
  - **Mode KV** (stockage clé-valeur) : Moteur Bitcask indépendant (index en mémoire + valeurs sur disque), prend en charge TTL, isolation multi-tables
  - **ADO.NET Provider** : Reconnaît automatiquement le mode embarqué/serveur, intégration native avec XCode ORM
- **Séparation d'index chaud-froid dynamique** : Les données chaudes sont entièrement chargées dans la mémoire physique (nœuds SkipList), les données froides sont déchargées vers MMF avec seulement un répertoire clairsemé conservé. Une table de 10 millions de lignes interrogeant uniquement les 10 000 dernières lignes utilise < 20 Mo de mémoire.
- **Code purement géré** : Aucune dépendance de composant natif (pur C#/.NET), facile à déployer sur plusieurs plateformes et dans des environnements restreints.

### Moteurs de stockage

| Moteur | Structure de données | Cas d'utilisation |
|--------|----------------------|-------------------|
| **Nova Engine** | SkipList (Séparation mémoire+MMF chaud-froid) | CRUD général, tables de configuration, commandes commerciales, données utilisateur |
| **Flux Engine** | Partitionnement basé sur le temps (Append Only) | Capteurs IoT, collecte de journaux, files d'attente de messages internes, journaux d'audit |
| **Mode KV** | Bitcask (index en mémoire + valeurs sur disque) | Verrous distribués, mise en cache, stockage de session, compteurs, centre de configuration |

### Types de données

| Catégorie | Type SQL | Mapping C# | Description |
|-----------|----------|------------|-------------|
| Booléen | `BOOL` | `Boolean` | 1 octet |
| Entier | `INT` / `BIGINT` | `Int32` / `Int64` | 4/8 octets |
| Flottant | `DOUBLE` | `Double` | 8 octets |
| Décimal | `DECIMAL` | `Decimal` | 128 bits, précision unifiée |
| Chaîne | `STRING` / `STRING(n)` | `String` | UTF-8 ; `(n)` = nombre max de caractères, vérifié à l'écriture |
| Binaire | `BINARY` / `BINARY(n)` | `Byte[]` | Longueur variable ; `(n)` = octets max, vérifié à l'écriture |
| DateTime | `DATETIME` | `DateTime` | Précision en Ticks (100 nanosecondes) |
| GeoPoint | `GEOPOINT` | Structure personnalisée | Coordonnées latitude/longitude, avec requêtes de distance/polygone |
| Vecteur | `VECTOR(n)` | `Single[]` | Recherche vectorielle IA, avec requêtes de plus proches voisins KNN |

### Capacités SQL

Sous-ensemble SQL standard implémenté, couvrant environ 60% des scénarios commerciaux courants :

| Fonctionnalité | Statut | Description |
|----------------|--------|-------------|
| DDL | ✅ | CREATE/DROP TABLE/INDEX/DATABASE, ALTER TABLE (ADD/MODIFY/DROP COLUMN, COMMENT), avec IF NOT EXISTS, PRIMARY KEY, UNIQUE, ENGINE |
| DML | ✅ | INSERT (plusieurs lignes), UPDATE, DELETE, UPSERT (ON DUPLICATE KEY UPDATE), TRUNCATE TABLE |
| Requête | ✅ | SELECT/WHERE/ORDER BY/GROUP BY/HAVING/LIMIT/OFFSET |
| Agrégation | ✅ | COUNT/SUM/AVG/MIN/MAX |
| JOIN | ✅ | INNER/LEFT/RIGHT JOIN (Nested Loop), prend en charge les alias de table |
| Paramétrage | ✅ | Espaces réservés @param |
| Transaction | ✅ | MVCC, Read Committed, COMMIT/ROLLBACK |
| Fonctions SQL | ✅ | Fonctions de chaîne/numérique/date/conversion/conditionnelle/hachage (80+ fonctions) |
| Sous-requête | ✅ | Sous-requêtes IN/EXISTS |
| Dialecte MySQL | ✅ | Échappements par barre oblique inverse, qualificateurs `bd.table`, type `BIT`, `colonne bool = 0/1`, métadonnées `information_schema`, `FOR UPDATE` (syntaxe acceptée, sans verrou) |
| Recherche plein texte | ✅ | Index de texte intégral avec score BM25, résultats Top-K pour la récupération hybride RAG |
| Avancé | ❌ | Pas de vues/déclencheurs/procédures stockées/fonctions de fenêtre |

---

## Guide d'utilisation

### Installation

Installez le package principal NovaDb via NuGet :

```shell
dotnet add package NewLife.NovaDb
```

### Méthodes d'accès

NovaDb fournit deux méthodes d'accès client pour différents scénarios :

| Méthode d'accès | Moteur cible | Description |
|-----------------|--------------|-------------|
| **ADO.NET + SQL** | Nova (Relationnel), Flux (Séries temporelles) | `DbConnection`/`DbCommand`/`DbDataReader` standard, compatible avec tous les ORM |
| **NovaClient** | MQ (File d'attente de messages), KV (Stockage clé-valeur) | Client RPC fournissant des API de publication/consommation/acquittement de messages et de lecture/écriture KV |

---

### 1. Base de données relationnelle (ADO.NET + SQL)

Le moteur relationnel (Nova Engine) est accessible via l'interface standard ADO.NET. Un `Data Source` dans la chaîne de connexion indique le mode embarqué ; un `Server` indique le mode serveur.

#### 1.1 Mode embarqué (Démarrage rapide en 5 minutes)

Le mode embarqué ne nécessite aucun service autonome, idéal pour les applications de bureau, les appareils IoT et les tests unitaires.

```csharp
using NewLife.NovaDb.Client;

// Créer une connexion (mode embarqué, dossier comme base de données)
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

// Créer une table
using var cmd = conn.CreateCommand();
cmd.CommandText = @"CREATE TABLE IF NOT EXISTS users (
    id   INT PRIMARY KEY AUTO_INCREMENT,
    name STRING(50) NOT NULL,
    age  INT DEFAULT 0,
    created DATETIME
)";
cmd.ExecuteNonQuery();

// Insérer des données
cmd.CommandText = "INSERT INTO users (name, age, created) VALUES ('Alice', 25, NOW())";
cmd.ExecuteNonQuery();

// Insertion par lots
cmd.CommandText = @"INSERT INTO users (name, age) VALUES
    ('Bob', 30),
    ('Charlie', 28)";
cmd.ExecuteNonQuery();

// Requête de données
cmd.CommandText = "SELECT * FROM users WHERE age >= 25 ORDER BY age";
using var reader = cmd.ExecuteReader();
while (reader.Read())
{
    Console.WriteLine($"id={reader["id"]}, name={reader["name"]}, age={reader["age"]}");
}
```

#### 1.2 Mode serveur

Le mode serveur fournit un accès distant via TCP, prenant en charge plusieurs connexions clients simultanées. Chaque base de données de la chaîne de connexion (`Database=mydb`) correspond à un répertoire de moteur indépendant sous le dossier de données du serveur, ce qui permet le routage multi-bases sur un seul serveur.

**Démarrer le serveur :**

```csharp
using NewLife.NovaDb.Server;

var svr = new NovaServer(3306) { DbPath = "./data" };
svr.Start();
Console.ReadLine();
svr.Stop("Manual shutdown");
```

**Connexion client ADO.NET (API identique au mode embarqué) :**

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

#### 1.3 Requêtes paramétrées

Les requêtes paramétrées empêchent l'injection SQL en utilisant des paramètres nommés `@name` :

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

#### 1.4 Agrégation et requêtes scalaires

```csharp
using var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT COUNT(*) FROM users";
var count = Convert.ToInt32(cmd.ExecuteScalar());
Console.WriteLine($"Total users: {count}");

cmd.CommandText = "SELECT AVG(age) FROM users WHERE age > 0";
var avgAge = Convert.ToDouble(cmd.ExecuteScalar());
Console.WriteLine($"Average age: {avgAge:F1}");
```

#### 1.5 Transactions

NovaDb implémente l'isolation des transactions basée sur MVCC avec un niveau d'isolation par défaut de Read Committed :

```csharp
using var conn = new NovaConnection { ConnectionString = "Data Source=./mydb" };
conn.Open();

using var tx = conn.BeginTransaction();
try
{
    using var cmd = conn.CreateCommand();
    cmd.Transaction = tx;

    // Décrémenter le stock
    cmd.CommandText = "UPDATE products SET stock = stock - 1 WHERE id = 1 AND stock > 0";
    var affected = cmd.ExecuteNonQuery();
    if (affected == 0) throw new InvalidOperationException("Insufficient stock");

    // Créer la commande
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

#### 1.6 Requêtes JOIN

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

#### 1.7 Opérations DDL

```sql
-- Créer/supprimer une base de données
CREATE DATABASE shop;
DROP DATABASE shop;

-- Modifier la structure d'une table
ALTER TABLE products ADD COLUMN category STRING;
ALTER TABLE products MODIFY COLUMN name STRING(200);
ALTER TABLE products DROP COLUMN category;

-- Gestion des index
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

#### 1.9 Référence de chaîne de connexion

| Paramètre | Exemple | Description |
|-----------|---------|-------------|
| `Data Source` | `Data Source=./mydb` | Mode embarqué, chemin du dossier de la base de données |
| `Server` | `Server=127.0.0.1` | Mode serveur, adresse du serveur |
| `Port` | `Port=3306` | Port du serveur (par défaut 3306) |
| `Database` | `Database=mydb` | Nom de la base de données |
| `WalMode` | `WalMode=Full` | Mode WAL (Full/Normal/None) |
| `ReadOnly` | `ReadOnly=true` | Mode lecture seule |

> Lorsque la couche de données s'exécute dans le même processus que XCode, XCode abandonne le cache persistant du nombre de lignes (`Data/DataCache.config`) dès que le premier comptage détecte une table absente ou vide. Après avoir vidé ou restauré le dossier de la base, `InitData` ne croit donc plus que la table contient déjà des données.

---

### 2. Base de données de séries temporelles (ADO.NET + SQL)

Le moteur de séries temporelles (Flux Engine) est également accessible via ADO.NET + SQL. Spécifiez `ENGINE=FLUX` lors de la création des tables.

#### 2.1 Créer une table de séries temporelles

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

#### 2.2 Écrire des données de séries temporelles

```csharp
// Insertion unique
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity)
    VALUES (NOW(), 'sensor-001', 23.5, 65.0)";
cmd.ExecuteNonQuery();

// Insertion par lots
cmd.CommandText = @"INSERT INTO metrics (timestamp, device_id, temperature, humidity) VALUES
    ('2025-07-01 10:00:00', 'sensor-001', 22.1, 60.0),
    ('2025-07-01 10:01:00', 'sensor-001', 22.3, 61.0),
    ('2025-07-01 10:02:00', 'sensor-002', 25.0, 55.0)";
cmd.ExecuteNonQuery();
```

#### 2.3 Requête par plage temporelle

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

#### 2.4 Analyse d'agrégation

```csharp
// Température moyenne par appareil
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

#### 2.5 Politique de rétention des données

Les tables de séries temporelles prennent en charge le nettoyage automatique des fragments expirés basé sur le TTL, conservant les données par temps ou par capacité :

```csharp
// Configurer les paramètres de séries temporelles via DbOptions
var options = new DbOptions
{
    FluxPartitionHours = 1,        // Une partition par heure
    FluxDefaultTtlSeconds = 86400, // Conserver les données pendant 24 heures
};
```

---

### 3. File d'attente de messages (NovaClient)

NovaDb implémente une file d'attente de messages de style Redis Stream basée sur le moteur de séries temporelles Flux. La file d'attente de messages est accessible via l'interface RPC `NovaClient`.

#### 3.1 Connexion au serveur

```csharp
using NewLife.NovaDb.Client;

using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();
```

#### 3.2 Publier des messages

```csharp
// Exécuter du SQL via RPC pour insérer un message dans la table Flux
var affected = await client.ExecuteAsync(
    "INSERT INTO order_events (timestamp, orderId, action, amount) " +
    "VALUES (NOW(), 10001, 'created', 299.00)");
Console.WriteLine($"Message published, affected rows: {affected}");
```

#### 3.3 Consommer des messages

```csharp
// Lire les messages (par plage temporelle)
var messages = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT * FROM order_events WHERE timestamp > @since ORDER BY timestamp LIMIT 10",
    new { since = DateTime.Now.AddMinutes(-5) });
```

#### 3.4 Battement de cœur

```csharp
var serverTime = await client.PingAsync();
Console.WriteLine($"Server connected: {serverTime}");
Console.WriteLine($"Is connected: {client.IsConnected}");
```

#### 3.5 Fonctionnalités principales MQ

- **ID de message** : Horodatage + numéro de séquence (auto-incrément dans la même milliseconde), ordonné globalement
- **Groupe de consommateurs** : `Topic/Stream` + `ConsumerGroup` + `Consumer` + `Pending`
- **Fiabilité** : At-Least-Once, entre dans Pending après lecture, Ack après succès métier
- **Rétention des données** : Prend en charge TTL (supprime automatiquement les anciens fragments par temps/taille de fichier)
- **Messages différés** : Spécifier la durée du délai ou l'heure de livraison exacte
- **File d'attente de lettres mortes** : Entre automatiquement dans la DLQ après dépassement du nombre maximal de tentatives

---

### 4. Stockage clé-valeur KV (NovaClient)

Le stockage KV est accessible via `NovaClient`. Spécifiez `ENGINE=KV` lors de la création des tables. Les tables KV ont un schéma fixe de `Key + Value + TTL`.

#### 4.1 Créer une table KV

```csharp
using var client = new NovaClient("tcp://127.0.0.1:3306");
client.Open();

// Créer une table KV (TTL par défaut 7200 secondes = 2 heures)
await client.ExecuteAsync(@"CREATE TABLE IF NOT EXISTS session_cache (
    Key STRING(200) PRIMARY KEY, Value BINARY, TTL DATETIME
) ENGINE=KV DEFAULT_TTL=7200");
```

#### 4.2 Lire/Écrire des données

```csharp
// Écriture (sémantique UPSERT)
await client.ExecuteAsync(
    "INSERT INTO session_cache (Key, Value, TTL) VALUES ('session:1001', 'user-data', " +
    "DATEADD(NOW(), 30, 'MINUTE')) ON DUPLICATE KEY UPDATE Value = 'user-data'");

// Lecture
var result = await client.QueryAsync<IDictionary<String, Object>[]>(
    "SELECT Value FROM session_cache WHERE Key = 'session:1001' " +
    "AND (TTL IS NULL OR TTL > NOW())");

// Suppression
await client.ExecuteAsync("DELETE FROM session_cache WHERE Key = 'session:1001'");
```

#### 4.3 Incrément atomique (Compteur)

```csharp
await client.ExecuteAsync(
    "INSERT INTO counters (Key, Value) VALUES ('page:views', 1) " +
    "ON DUPLICATE KEY UPDATE Value = Value + 1");
```

#### 4.4 Verrou distribué

```csharp
// Tenter d'acquérir le verrou (l'insertion ne réussit que si la clé n'existe pas)
var locked = await client.ExecuteAsync(
    "INSERT INTO dist_lock (Key, Value, TTL) VALUES ('lock:order:123', 'worker-1', " +
    "DATEADD(NOW(), 30, 'SECOND'))");

if (locked > 0)
{
    try
    {
        // Verrou acquis, exécuter la logique métier
    }
    finally
    {
        await client.ExecuteAsync("DELETE FROM dist_lock WHERE Key = 'lock:order:123'");
    }
}
```

#### 4.5 Aperçu des capacités KV

| Opération | Description |
|-----------|-------------|
| `Get` | Lire la valeur avec vérification paresseuse du TTL |
| `Set` | Définir la valeur avec TTL optionnel |
| `Add` | Ajouter uniquement lorsque la clé n'existe pas (verrou distribué) |
| `Delete` | Supprimer la clé |
| `Inc` | Incrément/décrément atomique (compteur) |
| `TTL` | Invisible automatiquement à l'expiration, nettoyage périodique en arrière-plan |

---

## Sécurité des données et modes WAL

NovaDb fournit trois stratégies de persistance WAL :

| Mode | Description | Cas d'utilisation |
|------|-------------|-------------------|
| `FULL` | Écriture disque synchrone, flush immédiatement à chaque commit | Scénarios financiers/de trading, sécurité des données la plus forte |
| `NORMAL` | Flush asynchrone 1s (par défaut) | La plupart des scénarios commerciaux, équilibre performance et sécurité |
| `NONE` | Entièrement asynchrone, pas de flush proactif | Scénarios de données temporaires/cache, débit le plus élevé |

> Choisir un mode autre que synchrone (`FULL`) signifie accepter une perte de données possible dans les scénarios de crash/panne de courant.

## Déploiement en cluster

NovaDb prend en charge une architecture **un maître, plusieurs esclaves** avec réplication asynchrone des données via Binlog :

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

- Le nœud maître gère toutes les opérations d'écriture ; les nœuds esclaves fournissent des requêtes en lecture seule
- Réplication asynchrone via Binlog avec prise en charge de la reprise après interruption
- La couche applicative est responsable de la séparation lecture/écriture

## Feuille de route

| Version | Fonctionnalités prévues |
|---------|-------------------------|
| **v1.0** (Terminé) | Mode double embarqué+serveur, moteurs Nova/Flux/KV, SQL DDL/DML/SELECT/JOIN, transactions/MVCC, WAL/récupération, séparation chaud-froid, partitionnement, groupes de consommateurs MQ, ADO.NET Provider, synchronisation maître-esclave en cluster |
| **v1.1** (Terminé) | Fonctions SQL de niveau P0 (chaîne/numérique/date/conversion/conditionnelle ~30 fonctions) |
| **v1.2** (Terminé) | Lecture bloquante MQ, opérations KV Add/Inc, fonctions SQL de niveau P1 |
| **v1.3** (Terminé) | Messages différés MQ, file d'attente de lettres mortes |
| **v2.0** (Terminé) | Géocodage GeoPoint + type Vector (recherche vectorielle IA), extension GIS, recherche plein texte (BM25), NovaVectorStore (IVectorStore, multi-collection), vues matérialisées incrémentales, gestion Binlog, observabilité et outils de gestion |
| **v2.1** (Terminé) | Scellement en colonnes des séries temporelles + compression de blocs (encodage numérique + LZ4), pré-agrégation par rollup avec backfill et routage automatique des requêtes, regroupement SESSION/STATE_WINDOW, rapport du taux de compression, prise en charge NativeAOT avec CI multi-RID (win-x64/linux-x64/linux-arm64/loongarch64) |

## Positionnement

NovaDb ne poursuit pas la conformité complète à la norme SQL92, mais couvre le sous-ensemble de 80% couramment utilisé en affaires en échange des capacités différenciées suivantes :

| Différenciation | Description |
|-----------------|-------------|
| **Pur .NET géré** | Aucune dépendance native, déploiement via xcopy, surcharge de sérialisation nulle dans le même processus avec les applications .NET |
| **Mode double embarqué+serveur** | Embarqué pour le développement/débogage comme SQLite, service autonome pour la production comme MySQL, même API |
| **Dossier comme base de données** | Copier le dossier pour terminer la migration/sauvegarde, aucun dump/restore nécessaire |
| **Séparation d'index chaud-froid** | Table de 10M lignes interrogeant uniquement les points chauds utilise < 20 Mo de mémoire, données froides déchargées automatiquement vers MMF |
| **Intégration de quatre moteurs** | Un seul composant couvre les scénarios courants SQLite + TDengine + Redis, réduit le nombre de composants opérationnels |
| **Intégration native NewLife** | Adaptation directe avec XCode ORM + ADO.NET, aucun pilote tiers nécessaire |

## Carte de l'écosystème

L'écosystème NewLife est organisé en couches selon les dépendances ; chaque projet est versionné et publié indépendamment. La carte ci-dessous est reprise à l'identique dans tous les dépôts NewLife ; chaque projet renvoie à son dépôt de code et au paquet NuGet correspondant.

| Projet | Rôle | Téléchargements |
| --- | --- | --- |
| **Fondation** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | Bibliothèque centrale de l'écosystème NewLife : fournit de manière unifiée journalisation, configuration, cache, réseau, sérialisation, ordonnancement et traçage APM, avec de hautes performances et des allocations réduites. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | Intergiciel de données .NET hautes performances : compatible avec des dizaines de bases de données, il gère des tables uniques de dizaines de milliards de lignes grâce à ses caches multiniveaux, à son partitionnement automatique des tables et des bases et à ses requêtes fortement typées. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | Bibliothèque de communication réseau .NET hautes performances : prend en charge les protocoles TCP/UDP et SRMP, avec des mesures sur une seule machine de 1,77 million de paquets par seconde (pps) et de 4 millions de connexions persistantes. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | Framework unifié de communication à distance pour .NET : transporte RPC, diffusion en flux continu, transmission de commandes aux appareils et mises à jour automatiques via SRMP, HTTP et WebSocket. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | Framework de services multiplateforme pour applications .NET de longue durée : installe un programme comme service système et gère de manière unifiée son démarrage, son arrêt, sa supervision, son redémarrage et sa récupération automatique. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | Collection de modèles dotnet new pour les projets NewLife : couvre les back-offices d'administration, WebApi, la couche de données, les tâches en arrière-plan, les démons système et les services réseau. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **Stockage de données et messagerie** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | Client Redis .NET hautes performances : latence de l'ordre de la microseconde, pool de connexions et files de messages intégrés ; compatible avec les services Redis d'Alibaba Cloud, de Tencent Cloud et de Huawei Cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | Client RocketMQ .NET entièrement managé : prend en charge les protocoles Remoting et gRPC, sans aucune dépendance tierce, et est compatible avec Apache RocketMQ ainsi qu'avec plusieurs services de messagerie cloud. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | Implémentation du protocole MQTT sans dépendance tierce : le même paquet fournit client et broker, couvre les versions 3.1 à 5.0 et intègre clustering, pontage et moteur de règles. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | Base de données hybride en C# pur : fonctionne en mode embarqué ou en réseau ; un même moteur réunit données relationnelles, séries temporelles, files de messages et stockage clé-valeur, et la copie du dossier suffit pour la sauvegarde et la migration. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | Pilote ADO.NET MySQL en C# pur et sans dépendance tierce : les écritures groupées en pipeline et l'asynchronisme de bout en bout améliorent le débit ; compatible avec XCode et EF. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | Pilote ADO.NET TDengine en C# pur : choisit automatiquement REST, WebSocket ou RPC natif selon l'adresse ; les deux premiers ne nécessitent aucune bibliothèque native locale. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | Pilote ADO.NET en C# pur et sans dépendance tierce : un seul paquet compatible avec PrestoDB et Trino, adapté en priorité à XCode et prenant en charge EF Core/EF6 en lecture seule. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web et systèmes distribués** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | Infrastructure de développement rapide de back-offices pour .NET : il suffit de définir une entité pour obtenir un back-office doté de permissions utilisateurs et d'une API standard, avec SSO, serveur OAuth et gestion multi-locataires intégrés. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | Habillage front-end Vue 3 + Element Plus pour Cube : une fois les contrôleurs et les métadonnées de champs définis côté backend, les pages CRUD sont directement utilisables ; prend en charge les surcharges locales et l'assemblage en micro-frontends. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | Habillage front-end React 19 + Ant Design 6 pour Cube : génère listes et formulaires à partir des métadonnées de champs du backend ; associé à NewLife.Cube, il suffit d'ajouter les paquets pour obtenir un back-office complet. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | Réunit en une seule plateforme l'enregistrement et la découverte de services, la configuration, la supervision, la publication et la passerelle pour applications distribuées ; deux lignes de code dans l'application et un agent installé sur chaque nœud suffisent pour l'intégrer. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | Plateforme de planification de tâches distribuées et de calcul de données en temps réel, 100 % .NET : découpe les tâches volumineuses en partitions parallèles et réessaie automatiquement en cas d'échec ; côté métier, il suffit d'écrire un seul Handler. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **IA, interfaces et vision** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | Bibliothèque de base d'IA open source pour .NET : l'interface unifiée IChatClient connecte 47 fournisseurs de modèles et fournit appels de fonctions, MCP, multimodalité et capacités multi-agents. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | Système de chat Web standard open source et passerelle d'IA basés sur NewLife.AI : ils gèrent les dialogues multi-modèles ainsi que les compétences et la consommation, et peuvent être déployés de façon autonome ou intégrés à ASP.NET Core. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | Bibliothèque fondamentale d'imagerie .NET entièrement managée : encodage et décodage de nombreux formats, traitement des pixels et rendu 2D sans composants graphiques système ; prend en charge NativeAOT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | Framework d'interface multiplateforme pour les HMI industriels, les tableaux de bord de supervision et la bureautique souveraine : entièrement managé, il fournit un arbre d'interface, la disposition, les styles et le routage des entrées, en privilégiant les ponts natifs et en se rabattant sur son propre rendu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | Bibliothèque de compréhension visuelle pour .NET : convertit les pixels en résultats de texte, de codes-barres, d'objets et de visages, consultables et exploitables pour la décision, avec des moteurs de reconnaissance interchangeables. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | Bibliothèque d'apprentissage automatique pour .NET dédiée aux données tabulaires et aux flux : transforme une table métier en modèle déployable en quatre étapes (extraction, entraînement, sauvegarde et prédiction) et réutilise des modèles entraînés ailleurs grâce à ONNX. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **Industrie et IoT** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | Bibliothèque standard pour l'IoT : définit des interfaces de pilotes, un modèle d'appareils et des contrats de transport unifiés, découple les plateformes IoT des pilotes matériels et fournit des pilotes génériques pour le port série, TCP, HTTP, etc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | Bibliothèque du protocole Modbus pour les environnements industriels : rôles maître et esclave, 19 codes de fonction et transports TCP/UDP/RTU/ASCII pris en charge, avec fusion des adresses contiguës pour des acquisitions par lots. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | Bibliothèque du protocole Siemens S7 : accès entièrement managé aux séries S7-200 à S7-1500, lecture et écriture des blocs DB et des zones d'entrées/sorties, simulateur d'automate programmable (PLC) intégré et utilisation possible comme pilote IoT standard. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | Bibliothèque de protocoles pour les automates programmables Omron : FINS/TCP, FINS/UDP et HostLink couvrent les modèles Ethernet et série ; lecture et écriture des zones mémoire et supervision des équipements sans aucune dépendance tierce. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | Bibliothèque de communication pour les automates programmables Mitsubishi : FxLinks en série et trames Ethernet MC et SLMP couvrent les séries FX, Q, iQ-R, etc. ; entièrement managée et sans dépendance à une bibliothèque à licence commerciale. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | Pilote de communication pour automates programmables Schneider : s'appuie sur Modbus TCP pour interpréter les adresses natives %MW, %M, %I, %QW, etc. ; la lecture et l'écriture par tags ainsi que la conversion automatique des types masquent les détails du protocole. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | Pilotes pour les protocoles OPC UA et OPC DA : unifient les deux types de serveurs OPC derrière une interface de lecture et d'écriture de points IoT, avec un code de qualité et un horodatage dans les résultats ; destinés au contrôle des procédés et à la collecte dans l'industrie manufacturière. | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | Pile de protocoles BACnet/IP pour l'automatisation des bâtiments : implémentation entièrement managée de la découverte d'équipements, de la lecture et de l'écriture de propriétés, de l'abonnement aux changements de valeur (COV) et du traitement des alarmes ; rôles client et serveur disponibles, utilisable comme pilote de plateforme IoT. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | Pile LoRaWAN complète, du serveur réseau au serveur applicatif : implémentée en C# pur, elle se connecte aux passerelles Semtech et assure l'activation OTAA/ABP, l'ordonnancement descendant de classe A/C et la persistance des données. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | Plateforme IoT légère et passerelle de périphérie : collecte les données des équipements côté sud via les pilotes NewLife.IoT, les remonte et envoie les commandes côté nord via HTTP/MQTT ; peut servir de base à une plateforme personnalisée. | — |
| **Télématique embarquée** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | Chaîne complète de localisation et de supervision de véhicules JT/T 808 : couvre les trois versions 2011/2013/2019 du protocole et plus de 70 corps de messages, avec passerelle TCP, administration Web et services de consommation des messages. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | Protocole d'interconnexion des plateformes JT/T 809 : fournit les rôles client et serveur pour les plateformes de supervision des transports de niveaux supérieur et inférieur, avec chiffrement des liaisons et prise en charge des messages métier des versions 2011, 2013 et 2019. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | Protocole de vidéo embarquée JT/T 1078 : analyse les flux RTP et les réencapsule en FLV/fMP4 ; fournit l'accès TCP/UDP, la diffusion en direct via HTTP/WebSocket et la lecture des enregistrements vidéo. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **Composants métier** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | Bibliothèque open source de documents bureautiques pour .NET : lit et écrit de manière unifiée les formats Excel, Word, PPT, PDF, etc., sans aucune dépendance externe ; fournit à l'édition assistée par IA des instantanés de structure et des correctifs par points d'ancrage. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | Bibliothèque de traitement audio multiplateforme pour .NET : privilégie une implémentation entièrement managée pour l'encodage et le décodage, le DSP, le prétraitement vocal, ainsi que la lecture et l'écriture de conteneurs ; la chaîne de signal est librement composable. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | Bibliothèque vidéo .NET pour la surveillance IoT et la diffusion multimédia en temps réel : organise l'encodage et le décodage, les conteneurs et la diffusion de flux via une API au niveau des images ; couvre des scénarios vidéo comme ONVIF, GB/T 28181, etc. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | L'interface IMap unifie les services géographiques Baidu, AMap, Tencent, Tianditu, etc., avec conversion des coordonnées et disjoncteur multi-clés intégrés ; changer de fournisseur ne nécessite aucune modification du code métier. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | Base de localisation d'adresses IPv4 côté serveur : la recherche dichotomique hors ligne sur un fichier mappé en mémoire évite de charger toute la table ; recherche en ligne optionnelle avec cache et mise à jour automatique du fichier de données. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | Bibliothèque hors ligne des jours fériés chinois pour le suivi des présences, la planification des équipes et la facturation : intègre les congés et les jours de compensation des années écoulées, peut calculer les années futures et inclut le calendrier lunaire ainsi que les vingt-quatre termes solaires. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **Outils et produits** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | Boîte à outils hors ligne multiplateforme pour les développeurs et les équipes d'exploitation : génération de code, débogage des réseaux et des équipements industriels, chiffrement et déchiffrement, expressions régulières et traitement de texte, entre autres. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | Bibliothèque de contrôle de l'ordre d'exécution des tests xUnit : permet de suivre l'ordre du code source ou de définir une priorité avec l'attribut TestOrder, afin que les tests qui dépendent les uns des autres s'exécutent dans l'ordre prévu. | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | Hôte de serveurs proxy : héberge dans un seul processus la redirection de ports NAT ainsi que les proxies HTTP direct et inverse ; installable comme service système, avec rechargement à chaud de la configuration et prise en charge de NativeAOT. | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | Plateforme Git auto-hébergée prête à l'emploi : dépôts publics et privés, permissions à deux niveaux (équipe et individu), navigation dans le code, revue Blame et audit des opérations intégrés. | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | Programme d'installation du runtime .NET capable de démarrer depuis un hôte plus ancien : choisit automatiquement la version LTS ou STS adaptée au système et l'installe en mode silencieux, y compris sur les anciennes versions de Windows et sous Linux. | — |

> Les badges correspondent au paquet NuGet principal de chaque projet ; pour OPC, les deux paquets UA et DA sont affichés côte à côte. Les autres paquets de thèmes, d'extensions et satellites sont répertoriés sur leurs pages NuGet. Les autres composants absents du tableau (extensions Office, pilotes de protocoles, habillages, etc.) sont disponibles dans l'[organisation NewLifeX](https://github.com/NewLifeX) et sur [newlifex.com](https://newlifex.com).

## Équipe

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

NewLife a été fondée en 2002. Depuis plus de vingt ans, l'équipe se consacre à l'écosystème technologique .NET, à l'IoT et à l'IA, et pilote près d'une centaine de projets open source, dont 48 projets principaux recensés dans la carte de l'écosystème. Sa devise : « l'apprentissage ne connaît pas l'ancienneté ; celui qui maîtrise devient maître ».

Les projets open source couvrent l'énergie, la logistique et la livraison express, la santé, l'électronique automobile, le contrôle industriel, l'éducation, le commerce électronique transfrontalier, la gestion d'entreprise, l'Internet, le big data et l'informatique souveraine, entre autres secteurs. Ils fournissent à ces industries des solutions matérielles et logicielles intégrées.

Les composants open source cumulent <!--nuget-total:start-->6.97M<!--nuget-total:end--> téléchargements sur NuGet (ensemble de l'écosystème, chiffres arrêtés en 2026-12).

Site web : https://newlifex.com · Organisation open source : https://github.com/NewLifeX · NuGet : https://www.nuget.org/profiles/newlife

<details>
<summary>Compte officiel WeChat : 智能大石头 (scannez pour suivre)</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## Licence

Ce projet est distribué sous licence [MIT](LICENSE).

