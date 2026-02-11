using DiskSort.DataCollection.Infrastructure;
using INET.Tools;
using ZC.IOC;

namespace Scada.APP.DataCollection.Infrastructure;

/// <summary>
/// 地址解析器工厂
/// 负责创建和管理不同类型的地址解析器
/// </summary>
public class AddressParserFactory
{
    private readonly Dictionary<string, IAddressParser> _parsers;
    private readonly AppLogger _logger;

    public AddressParserFactory([Inject(Name = "AddressParserFactory")] AppLogger logger)
    {
        _logger = logger;
        _parsers = new Dictionary<string, IAddressParser>(StringComparer.OrdinalIgnoreCase);

        // 注册内置解析器
        RegisterParser(new AutoDetectAddressParser());
        RegisterParser(new WarehouseAddressParser());
        RegisterParser(new FlowLineAddressParser());
        RegisterParser(new PackageMachineAddressParser());

        _logger.Info($"地址解析器工厂初始化完成，已注册 {_parsers.Count} 个解析器");
    }

    /// <summary>
    /// 注册地址解析器
    /// </summary>
    public void RegisterParser(IAddressParser parser)
    {
        if (parser == null)
        {
            throw new ArgumentNullException(nameof(parser));
        }

        _parsers[parser.Name] = parser;
        _logger.Info($"注册地址解析器: {parser.Name} - {parser.Description}");
    }

    /// <summary>
    /// 获取地址解析器
    /// </summary>
    /// <param name="parserName">解析器名称，如果为空则返回默认解析器</param>
    /// <param name="dbBlock">结构化解析器的DB块号（可选）</param>
    /// <param name="startOffset">结构化解析器的起始偏移（可选）</param>
    /// <returns>地址解析器实例</returns>
    public IAddressParser GetParser(string? parserName = null, int? dbBlock = null, int? startOffset = null)
    {
        // 如果未指定解析器，使用默认的AutoDetect
        if (string.IsNullOrWhiteSpace(parserName))
        {
            parserName = "AutoDetect";
        }

        // 特殊处理Structured解析器（需要参数）
        if (parserName.Equals("Structured", StringComparison.OrdinalIgnoreCase))
        {
            if (!dbBlock.HasValue || !startOffset.HasValue)
            {
                _logger.Error("Structured解析器需要指定StructuredDbBlock和StructuredStartOffset参数");
                throw new ArgumentException("Structured解析器需要配置StructuredDbBlock和StructuredStartOffset");
            }

            var structuredParser = new StructuredAddressParser(dbBlock.Value, startOffset.Value);
            _logger.Info($"创建Structured解析器: DB{dbBlock.Value}, 起始偏移={startOffset.Value}");
            return structuredParser;
        }

        // 特殊处理Palletizer解析器（需要DB块号参数）
        if (parserName.Equals("Palletizer", StringComparison.OrdinalIgnoreCase))
        {
            if (!dbBlock.HasValue)
            {
                _logger.Error("Palletizer解析器需要指定StructuredDbBlock参数");
                throw new ArgumentException("Palletizer解析器需要配置StructuredDbBlock");
            }

            var palletizerParser = new PalletizerAddressParser(dbBlock.Value);
            _logger.Info($"创建Palletizer解析器: DB{dbBlock.Value}");
            return palletizerParser;
        }

        if (_parsers.TryGetValue(parserName, out var parser))
        {
            return parser;
        }

        _logger.Warn($"未找到地址解析器: {parserName}，使用默认解析器 AutoDetect");
        return _parsers["AutoDetect"];
    }

    /// <summary>
    /// 获取所有已注册的解析器
    /// </summary>
    public IReadOnlyDictionary<string, IAddressParser> GetAllParsers()
    {
        return _parsers;
    }

    /// <summary>
    /// 检查解析器是否已注册
    /// </summary>
    public bool IsParserRegistered(string parserName)
    {
        return _parsers.ContainsKey(parserName);
    }
}
