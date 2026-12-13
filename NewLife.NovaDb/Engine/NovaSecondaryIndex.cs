using System.Globalization;
using NewLife.NovaDb.Core;
using NewLife.NovaDb.Storage;

namespace NewLife.NovaDb.Engine;

/// <summary>二级索引：MMF 哈希字典（等值） + 按需惰性构建的内存跳表（范围/排序）</summary>
/// <remarks>
/// - 等值、唯一性检查、索引计数直接读 `.hidx`，不依赖内存字典；
/// - 范围、前缀、`ORDER BY` 首次使用时才从哈希字典重建跳表，之后随写入增量维护；
/// - 写入立即生效（与旧实现一致：索引条目的可见性最终由主键可见性复核），回滚由调用方执行反向操作。
/// </remarks>
internal sealed class NovaSecondaryIndex : IDisposable
{
    private readonly IDataCodec _codec;
    private readonly IndexKeyCodec _keyCodec;
    private readonly DataType[] _keyTypes;
    private readonly DataType _pkType;
    private readonly Boolean _readOnly;

    private MmfHashIndex _hash;
    private SkipList<ComparableObject, List<ComparableObject>>? _ordered;
    private Boolean _disposed;

    // 大小写不敏感回查缓存：查询键字节 → 命中的存储键字节集合。只在字符串键未命中时建立，键值变动不频繁，按需重建
    private readonly Dictionary<String, List<Byte[]>> _caseInsensitiveKeys = [];

    /// <summary>索引名称</summary>
    public String Name { get; }

    /// <summary>索引定义</summary>
    public IndexDefinition Definition { get; }

    /// <summary>是否为唯一索引</summary>
    public Boolean IsUnique => Definition.IsUnique;

    /// <summary>索引键数量</summary>
    public Int64 KeyCount => _hash.KeyCount;

    /// <summary>索引条目数（存活值数量）</summary>
    public Int64 LiveCount => _hash.LiveCount;

    /// <summary>索引文件已应用偏移</summary>
    public Int64 AppliedOffset => _hash.AppliedOffset;

    /// <summary>判断索引键与主键的声明类型是否与当前一致</summary>
    /// <param name="keyTypes">当前索引列类型</param>
    /// <param name="pkType">当前主键类型</param>
    /// <returns>类型一致返回 true，否则说明旧键编码不再可用，需要重建</returns>
    public Boolean MatchesTypes(DataType[] keyTypes, DataType pkType)
    {
        if (_pkType != pkType || _keyTypes.Length != keyTypes.Length) return false;

        for (var i = 0; i < keyTypes.Length; i++)
        {
            if (_keyTypes[i] != keyTypes[i]) return false;
        }

        return true;
    }

    /// <summary>判断索引定义（键列顺序、是否唯一）与当前是否一致</summary>
    /// <param name="definition">当前索引定义</param>
    /// <returns>列与唯一性完全一致时返回 true；同名但定义已变时说明旧键不可用，需要重建</returns>
    public Boolean MatchesDefinition(IndexDefinition definition)
    {
        if (definition == null) return false;
        if (IsUnique != definition.IsUnique) return false;
        if (Definition.Columns.Count != definition.Columns.Count) return false;

        for (var i = 0; i < definition.Columns.Count; i++)
        {
            if (!String.Equals(Definition.Columns[i], definition.Columns[i], StringComparison.OrdinalIgnoreCase)) return false;
        }

        return true;
    }

    /// <summary>内存有序表是否已经构建</summary>
    public Boolean IsOrderedLoaded => _ordered != null;

    private NovaSecondaryIndex(MmfHashIndex hash, IndexDefinition definition, IDataCodec codec, IndexKeyCodec keyCodec, DataType[] keyTypes, DataType pkType, Boolean readOnly)
    {
        _hash = hash;
        Definition = definition;
        Name = definition.IndexName;
        _codec = codec;
        _keyCodec = keyCodec;
        _keyTypes = [.. keyTypes];
        _pkType = pkType;
        _readOnly = readOnly;
    }

    /// <summary>打开二级索引</summary>
    /// <param name="path">哈希索引文件路径</param>
    /// <param name="definition">索引定义</param>
    /// <param name="codec">值编解码器</param>
    /// <param name="keyTypes">索引列类型</param>
    /// <param name="pkType">主键类型</param>
    /// <param name="readOnly">是否只读</param>
    /// <returns>索引实例</returns>
    public static NovaSecondaryIndex Open(String path, IndexDefinition definition, IDataCodec codec, DataType[] keyTypes, DataType pkType, Boolean readOnly = false)
    {
        var keyCodec = new IndexKeyCodec(codec, keyTypes, ComparableObject.CompareValues);
        var hash = MmfHashIndex.Open(path, keyCodec, readOnly);

        return new NovaSecondaryIndex(hash, definition, codec, keyCodec, keyTypes, pkType, readOnly);
    }

    /// <summary>重建索引文件</summary>
    /// <param name="path">哈希索引文件路径</param>
    /// <param name="definition">索引定义</param>
    /// <param name="codec">值编解码器</param>
    /// <param name="keyTypes">索引列类型</param>
    /// <param name="pkType">主键类型</param>
    /// <returns>空索引实例</returns>
    public static NovaSecondaryIndex Recreate(String path, IndexDefinition definition, IDataCodec codec, DataType[] keyTypes, DataType pkType)
    {
        if (File.Exists(path)) File.Delete(path);

        return Open(path, definition, codec, keyTypes, pkType);
    }

    #region 写入
    /// <summary>加入一条索引条目</summary>
    /// <param name="key">索引键（已规范化，单列为标量、联合索引为 Object[]）</param>
    /// <param name="primaryKey">主键值</param>
    /// <param name="dedupe">同名主键已存在时跳过；仅回放/加载需要，正常写入不必扫描值链</param>
    public void Add(Object key, Object primaryKey, Boolean dedupe = false)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(NovaSecondaryIndex));

        _caseInsensitiveKeys.Clear();
        _hash.Apply([MmfHashChange.Add(EncodeKey(key), EncodePrimaryKey(primaryKey), dedupe)]);

        if (_ordered != null) AddOrdered(key, primaryKey);
    }

    /// <summary>移除一条索引条目</summary>
    /// <param name="key">索引键</param>
    /// <param name="primaryKey">主键值</param>
    public void Remove(Object key, Object primaryKey)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(NovaSecondaryIndex));

        _caseInsensitiveKeys.Clear();
        _hash.Apply([MmfHashChange.RemoveValue(EncodeKey(key), EncodePrimaryKey(primaryKey))]);

        if (_ordered != null) RemoveOrdered(key, primaryKey);
    }

    /// <summary>批量加入（建索引/重建用）</summary>
    /// <param name="entries">条目集合</param>
    /// <param name="appliedOffset">应用后的 rlog 偏移，-1 表示不推进</param>
    /// <param name="dedupe">同名主键已存在时跳过；回放与加载需要，重建时不需要</param>
    public void AddRange(IEnumerable<(Object Key, Object PrimaryKey)> entries, Int64 appliedOffset = -1, Boolean dedupe = false)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(NovaSecondaryIndex));

        _caseInsensitiveKeys.Clear();

        var changes = new List<MmfHashChange>(4096);
        foreach (var (key, pk) in entries)
        {
            changes.Add(MmfHashChange.Add(EncodeKey(key), EncodePrimaryKey(pk), dedupe));

            if (changes.Count >= 4096)
            {
                _hash.Apply(changes);
                changes.Clear();
            }
        }

        _hash.Apply(changes, appliedOffset);
    }

    /// <summary>提交：推进已应用偏移并刷盘</summary>
    /// <param name="appliedOffset">已应用的 rlog 偏移</param>
    public void Commit(Int64 appliedOffset)
    {
        if (_readOnly) return;

        // 只推进内存偏移：增量 .idxl 已落盘，崩溃后按增量回放或全表重建
        _hash.MarkApplied(appliedOffset);
    }

    /// <summary>把哈希索引刷到磁盘（关闭、压缩或按间隔刷盘时调用）</summary>
    public void FlushMeta() => _hash.Flush();

    /// <summary>清空索引</summary>
    public void Clear()
    {
        if (_readOnly) return;

        _caseInsensitiveKeys.Clear();
        _hash.Truncate();
        _ordered?.Clear();
    }

    /// <summary>死条目占比过半时重写索引文件，回收追加区空间</summary>
    /// <param name="appliedOffset">压缩后的 rlog 偏移</param>
    /// <param name="minDeadBytes">触发压缩的最小死字节数</param>
    /// <returns>是否执行了压缩</returns>
    /// <remarks>只能在全量基线刚写完时调用：压缩期间崩溃可由基线 + 空增量重新构建</remarks>
    public Boolean CompactIfNeeded(Int64 appliedOffset, Int64 minDeadBytes = 1 << 20)
    {
        if (_readOnly || _disposed) return false;

        var dead = _hash.DeadBytes;
        if (dead < minDeadBytes || dead * 2 < _hash.ArenaBytes) return false;

        _hash.Compact(null, appliedOffset);
        _caseInsensitiveKeys.Clear();

        return true;
    }

    #endregion

    #region 读取
    /// <summary>按索引键取主键列表</summary>
    /// <param name="key">索引键值</param>
    /// <returns>主键列表，未命中返回 null</returns>
    /// <remarks>
    /// 哈希键按字节精确匹配。归一规则与写入侧一致时一次即命中；
    /// 旧版本或旧基线写入的未大写字符串键会落空，此时再按键值大小写不敏感比较回查一次，保证结果与全表扫描一致。
    /// </remarks>
    public List<Object>? TryGet(Object key)
    {
        var forward = EncodeKey(key);
        var value = _hash.GetFirstValue(forward);
        if (value == 0) value = FindCaseInsensitiveValue(key);
        if (value == 0) return null;

        var result = new List<Object>();

        // 字符串键可能有大小写不同的多个存储键（未归一的旧条目），必须合并后按主键去重，才与全表扫描的集合语义一致
        if (ContainsString(key))
        {
            var seen = new HashSet<Object>();
            ReadValueChain(value, seen, result);

            foreach (var storedKey in GetCaseInsensitiveKeys(key))
            {
                if (BytesEqual(storedKey, forward)) continue;

                var other = _hash.GetFirstValue(storedKey);
                if (other == 0) continue;

                ReadValueChain(other, seen, result);
            }
        }
        else
        {
            ReadValueChain(value, null, result);
        }

        return result;
    }

    /// <summary>统计索引键下的条目数</summary>
    /// <param name="key">索引键值</param>
    /// <returns>条目数</returns>
    public Int32 CountKey(Object key) => (Int32)_hash.GetValueCount(EncodeKey(key));

    /// <summary>按键值大小写不敏感统计条目数，逐分量比较存储键，包含未归一的旧条目</summary>
    /// <param name="key">索引键值</param>
    /// <returns>条目数</returns>
    /// <remarks>COUNT 快路径直接读哈希值链，不走回查，需单独提供大小写不敏感的计数以兼容旧条目</remarks>
    public Int32 CountKeyIgnoreCase(Object key)
    {
        var count = CountKey(key);
        if (!ContainsString(key)) return count;

        var forward = EncodeKey(key);
        foreach (var storedKey in GetCaseInsensitiveKeys(key))
        {
            if (BytesEqual(storedKey, forward)) continue;

            count += _hash.GetValueCount(storedKey);
        }

        return count;
    }

    /// <summary>按键值大小写不敏感比较回查字符串键，弥补哈希字节精确匹配的缺口</summary>
    /// <param name="key">查询键值</param>
    /// <returns>命中的值链头偏移，未命中返回 0</returns>
    private Int64 FindCaseInsensitiveValue(Object key)
    {
        // 只有字符串键需要回查
        if (!ContainsString(key)) return 0;

        foreach (var storedKey in GetCaseInsensitiveKeys(key))
        {
            var value = _hash.GetFirstValue(storedKey);
            if (value != 0) return value;
        }
        return 0;
    }

    /// <summary>按键值（大小写不敏感）找出与之相等的全部存储键字节，带缓存</summary>
    /// <param name="key">查询键值</param>
    /// <returns>存储键字节列表</returns>
    /// <remarks>
    /// 冷路径：首次未命中时全量扫描哈希字典；命中后按查询键缓存，后续相同查询不再扫描。
    /// 写入新增/删除键时清空缓存，保证不会命中已删除的存储键。
    /// </remarks>
    private List<Byte[]> GetCaseInsensitiveKeys(Object key)
    {
        var cacheKey = ToCacheKey(key);
        if (_caseInsensitiveKeys.TryGetValue(cacheKey, out var cached)) return cached;

        var matches = new List<Byte[]>();
        foreach (var (storedKey, _) in _hash.Enumerate())
        {
            var decoded = _keyCodec.Decode(storedKey, 0, storedKey.Length);
            if (decoded == null) continue;
            if (KeyEqualsIgnoreCase(decoded, key)) matches.Add(storedKey);
        }

        _caseInsensitiveKeys[cacheKey] = matches;

        return matches;
    }

    /// <summary>比较两个索引键是否逐分量大小写不敏感相等</summary>
    /// <param name="storedKey">存储键（单列为标量，联合索引为数组）</param>
    /// <param name="queryKey">查询键</param>
    /// <returns>相等返回 true</returns>
    private static Boolean KeyEqualsIgnoreCase(Object? storedKey, Object? queryKey)
    {
        if (storedKey is Object?[] storedParts || queryKey is Object?[] queryParts)
        {
            if (storedKey is not Object?[] left || queryKey is not Object?[] right) return false;
            if (left.Length != right.Length) return false;

            for (var i = 0; i < left.Length; i++)
            {
                if (!PartEqualsIgnoreCase(left[i], right[i])) return false;
            }

            return true;
        }

        return PartEqualsIgnoreCase(storedKey, queryKey);
    }

    /// <summary>比较两个键分量是否大小写不敏感相等</summary>
    private static Boolean PartEqualsIgnoreCase(Object? left, Object? right)
    {
        if (left is String leftText && right is String rightText)
            return String.Equals(leftText, rightText, StringComparison.OrdinalIgnoreCase);

        return ComparableObject.CompareValues(left, right) == 0;
    }

    /// <summary>把索引键转成缓存用的字符串标识</summary>
    private static String ToCacheKey(Object key)
    {
        if (key is Object?[] parts)
            return String.Join("\u0001", parts.Select(e => Convert.ToString(e, CultureInfo.InvariantCulture) ?? String.Empty));

        return Convert.ToString(key, CultureInfo.InvariantCulture) ?? String.Empty;
    }

    /// <summary>读取值链中的主键，按去重集合过滤后追加到结果</summary>
    /// <param name="valueOffset">值链头偏移</param>
    /// <param name="seen">去重集合，null 表示不去重</param>
    /// <param name="result">结果列表</param>
    private void ReadValueChain(Int64 valueOffset, HashSet<Object>? seen, List<Object> result)
    {
        while (valueOffset != 0)
        {
            var pk = DecodePrimaryKey(_hash.ReadValue(valueOffset));
            if (seen == null || seen.Add(pk)) result.Add(pk);
            valueOffset = _hash.GetNextValue(valueOffset);
        }
    }

    /// <summary>判断索引键是否包含字符串分量（联合索引为数组，需逐元素检查）</summary>
    /// <param name="key">索引键</param>
    /// <returns>包含字符串时返回 true</returns>
    private static Boolean ContainsString(Object key)
    {
        if (key is String) return true;
        if (key is not Object?[] parts) return false;

        foreach (var part in parts)
        {
            if (part is String) return true;
        }

        return false;
    }

    /// <summary>确保内存有序表已构建（首次范围/排序查询时从哈希字典重建）</summary>
    /// <returns>有序表</returns>
    public SkipList<ComparableObject, List<ComparableObject>> EnsureOrdered()
    {
        if (_ordered != null) return _ordered;

        var ordered = new SkipList<ComparableObject, List<ComparableObject>>();
        foreach (var (key, pk) in EnumerateAll())
        {
            var indexKey = new ComparableObject(key);
            var primaryKey = new ComparableObject(pk);

            if (!ordered.TryGetValue(indexKey, out var pkList))
            {
                pkList = [];
                ordered.Insert(indexKey, pkList);
            }

            pkList!.Add(primaryKey);
        }

        _ordered = ordered;

        return ordered;
    }

    /// <summary>枚举全部索引条目</summary>
    /// <returns>索引键与主键</returns>
    public IEnumerable<(Object Key, Object PrimaryKey)> EnumerateAll()
    {
        foreach (var (key, value) in _hash.Enumerate())
        {
            var indexKey = _keyCodec.Decode(key, 0, key.Length);
            if (indexKey == null) continue;

            yield return (indexKey, DecodePrimaryKey(value));
        }
    }

    /// <summary>按索引键分组枚举原始字节（持久化基线用）</summary>
    /// <returns>索引键字节与主键字节列表</returns>
    /// <remarks>哈希表同一键的值链连续，顺序扫描即可成组</remarks>
    public IEnumerable<(Byte[] Key, List<Byte[]> Values)> EnumerateGroups()
    {
        Byte[]? current = null;
        var values = new List<Byte[]>();

        foreach (var (key, value) in _hash.Enumerate())
        {
            if (current != null && !BytesEqual(current, key))
            {
                yield return (current, values);
                values = [];
            }

            current = key;
            values.Add(value);
        }

        if (current != null) yield return (current, values);
    }

    #endregion

    #region 有序表维护
    /// <summary>向内存有序表插入条目</summary>
    private void AddOrdered(Object key, Object primaryKey)
    {
        var ordered = _ordered!;
        var indexKey = new ComparableObject(key);
        var pk = new ComparableObject(primaryKey);

        if (!ordered.TryGetValue(indexKey, out var pkList))
        {
            pkList = [];
            ordered.Insert(indexKey, pkList);
        }

        pkList!.Add(pk);
    }

    /// <summary>从内存有序表移除条目</summary>
    private void RemoveOrdered(Object key, Object primaryKey)
    {
        var ordered = _ordered!;
        var indexKey = new ComparableObject(key);
        var pk = new ComparableObject(primaryKey);

        if (!ordered.TryGetValue(indexKey, out var pkList)) return;

        for (var i = pkList!.Count - 1; i >= 0; i--)
        {
            if (CompareKeys(pkList[i], pk) == 0)
            {
                pkList.RemoveAt(i);
                break;
            }
        }

        if (pkList.Count == 0) ordered.Remove(indexKey);
    }

    /// <summary>比较两个索引键</summary>
    private static Int32 CompareKeys(ComparableObject a, ComparableObject b) => a.CompareTo(b);

    #endregion

    #region 辅助
    /// <summary>编码索引键</summary>
    private Byte[] EncodeKey(Object key)
    {
        if (key == null) throw new ArgumentNullException(nameof(key));

        // 查询键按列声明类型归一（字符串统一大写），与写入侧 BuildIndexKey 保持一致；
        // 否则小写参数编码出的键字节与大写落盘的键不同，哈希命中直接落空
        var partCount = _keyTypes.Length;
        Object normalized;
        if (partCount == 1)
        {
            normalized = NormalizePart(key, 0);
        }
        else
        {
            var parts = new Object?[partCount];
            for (var i = 0; i < partCount; i++)
                parts[i] = NormalizePart(key is Object?[] values ? values[i] : key, i);

            normalized = parts;
        }

        var buffer = new Byte[_keyCodec.GetEncodedLength(normalized)];
        _keyCodec.Encode(normalized, buffer, 0);

        return buffer;
    }

    /// <summary>按键列类型归一单个键分量</summary>
    /// <param name="value">原始值</param>
    /// <param name="index">列序号</param>
    /// <returns>归一后的值</returns>
    private Object NormalizePart(Object? value, Int32 index)
    {
        if (value == null) return null!;

        return _keyTypes[index] switch
        {
            DataType.Boolean => Convert.ToBoolean(value, CultureInfo.InvariantCulture),
            DataType.Int32 => Convert.ToInt32(value, CultureInfo.InvariantCulture),
            DataType.Int64 => Convert.ToInt64(value, CultureInfo.InvariantCulture),
            DataType.Double => Convert.ToDouble(value, CultureInfo.InvariantCulture),
            DataType.Decimal => Convert.ToDecimal(value, CultureInfo.InvariantCulture),
            DataType.String => (Convert.ToString(value, CultureInfo.InvariantCulture) ?? String.Empty).ToUpperInvariant(),
            DataType.DateTime => Convert.ToDateTime(value, CultureInfo.InvariantCulture),
            _ => value
        };
    }

    /// <summary>编码主键</summary>
    private Byte[] EncodePrimaryKey(Object primaryKey) => _codec.Encode(primaryKey, _pkType);

    /// <summary>解码主键</summary>
    private Object DecodePrimaryKey(Byte[] value)
    {
        var pk = _codec.Decode(value, 0, _pkType);
        if (pk == null) throw new NovaException(ErrorCode.FileCorrupted, "Secondary index '{0}' contains a NULL primary key", Name);

        return pk;
    }

    /// <summary>比较两个字节数组</summary>
    private static Boolean BytesEqual(Byte[] a, Byte[] b)
    {
        if (a.Length != b.Length) return false;

        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i]) return false;
        }

        return true;
    }

    /// <summary>释放资源</summary>
    public void Dispose()
    {
        if (_disposed) return;

        try { _hash.Flush(); } catch { }
        _hash.Dispose();
        _disposed = true;
    }

    #endregion
}
