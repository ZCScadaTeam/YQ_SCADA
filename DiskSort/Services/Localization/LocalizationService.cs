using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using DiskSortMachine.APP.Models.Localization;
using INET.Tools;

namespace DiskSortMachine.APP.Services.Localization;

/// <summary>
/// 多语言服务，负责管理语言切换和文本翻译
/// </summary>
public class LocalizationService : INotifyPropertyChanged
{
    private static LocalizationService? _instance;
    private readonly AppLogger _logger;
    private readonly object _lockObject = new();
    private readonly Dictionary<Language, Dictionary<string, string>> _resourceCache = new();
    
    private Language _currentLanguage = Language.ChineseSimplified;

    /// <summary>
    /// 获取LocalizationService的单例实例
    /// </summary>
    public static LocalizationService Instance
    {
        get
        {
            if (_instance == null)
            {
                throw new InvalidOperationException("LocalizationService has not been initialized. Please ensure it is registered in the IOC container and initialized before use.");
            }
            return _instance;
        }
        internal set => _instance = value;
    }

    /// <summary>
    /// 当前语言
    /// </summary>
    public Language CurrentLanguage
    {
        get => _currentLanguage;
        private set
        {
            if (_currentLanguage != value)
            {
                _currentLanguage = value;
                _logger.Info($"[CurrentLanguage] Language changed to: {value}");
                
                // 通知CurrentLanguage属性变更
                OnPropertyChanged(nameof(CurrentLanguage));
                
                // 通知索引器变更 - 使用多种格式确保兼容性
                OnPropertyChanged("Item[]");
                OnPropertyChanged("Item");
                OnPropertyChanged(string.Empty); // 通知所有属性变更
                
                _logger.Info($"[CurrentLanguage] All property change notifications sent");
            }
        }
    }

    /// <summary>
    /// 属性变更事件
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 语言切换事件
    /// </summary>
    public event EventHandler<LanguageChangedEventArgs>? LanguageChanged;

    /// <summary>
    /// 构造函数
    /// </summary>
    public LocalizationService()
    {
        _logger = (AppLogger)App.Core.GetLogger("LocalizationService");
        Instance = this;
        _logger.Info("LocalizationService initialized");
    }

    /// <summary>
    /// 索引器，用于XAML绑定
    /// </summary>
    /// <param name="key">翻译键</param>
    /// <returns>翻译文本</returns>
    public string this[string key] => GetString(key);

    /// <summary>
    /// 切换语言
    /// </summary>
    /// <param name="language">目标语言</param>
    /// <returns>异步任务</returns>
    public async Task SwitchLanguageAsync(Language language)
    {
        _logger.Info($"[SwitchLanguageAsync] Start - Target language: {language}, Current language: {CurrentLanguage}");
        
        if (CurrentLanguage == language)
        {
            _logger.Info($"Language is already set to '{language}'. No switch needed.");
            return;
        }

        var oldLanguage = CurrentLanguage;

        try
        {
            _logger.Info($"Switching language from '{oldLanguage}' to '{language}'");

            // 在后台线程加载新语言资源（使用缓存）
            _logger.Info($"[SwitchLanguageAsync] Loading resource file...");
            await Task.Run(() =>
            {
                lock (_lockObject)
                {
                    LoadResourceFile(language);
                }
            });
            _logger.Info($"[SwitchLanguageAsync] Resource file loaded successfully");

            // 在UI线程上更新当前语言
            if (_isInitialized)
            {
                _logger.Info($"[SwitchLanguageAsync] Updating on UI thread...");
                await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
                {
                    _logger.Info($"[SwitchLanguageAsync] Updating CurrentLanguage property...");
                    CurrentLanguage = language;
                    _logger.Info($"[SwitchLanguageAsync] CurrentLanguage updated to {language}");
                });
            }
            else
            {
                // 启动阶段，直接更新
                _logger.Info($"[SwitchLanguageAsync] Updating CurrentLanguage property (not initialized)...");
                CurrentLanguage = language;
                _logger.Info($"[SwitchLanguageAsync] CurrentLanguage updated to {language}");
            }
            
            _logger.Info($"[SwitchLanguageAsync] Triggering LanguageChanged event...");
            OnLanguageChanged(oldLanguage, language);
            _logger.Info($"[SwitchLanguageAsync] LanguageChanged event triggered");

            _logger.Info($"Successfully switched language from '{oldLanguage}' to '{language}'");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"Failed to switch language from '{oldLanguage}' to '{language}'. Error: {ex.Message}");
            _logger.Error($"Stack trace: {ex.StackTrace}");
         
        }
    }

    /// <summary>
    /// 检查语言是否支持
    /// </summary>
    /// <param name="language">语言</param>
    /// <returns>是否支持</returns>
    public bool IsLanguageSupported(Language language)
    {
        var languageCode = GetLanguageCode(language);
        var resourcePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Localization", $"{languageCode}.json");
        return File.Exists(resourcePath);
    }

    /// <summary>
    /// 触发语言切换事件
    /// </summary>
    /// <param name="oldLanguage">旧语言</param>
    /// <param name="newLanguage">新语言</param>
    private void OnLanguageChanged(Language oldLanguage, Language newLanguage)
    {
        LanguageChanged?.Invoke(this, new LanguageChangedEventArgs(oldLanguage, newLanguage));
    }

    /// <summary>
    /// 获取翻译文本
    /// </summary>
    /// <param name="key">翻译键</param>
    /// <param name="args">格式化参数</param>
    /// <returns>翻译文本</returns>
    public string GetString(string key, params object[] args)
    {
        try
        {
            _logger.Debug($"[GetString] Requested key: '{key}', CurrentLanguage: {CurrentLanguage}");
            
            // 获取当前语言的资源字典
            var resourceDictionary = _resourceCache.TryGetValue(CurrentLanguage, out var dict)
                ? dict
                : LoadResourceFile(CurrentLanguage);

            _logger.Debug($"[GetString] Resource dictionary has {resourceDictionary.Count} entries");

            // 查找翻译键
            if (!resourceDictionary.TryGetValue(key, out var translatedText))
            {
                _logger.Warn($"Translation key '{key}' not found for language '{CurrentLanguage}'. Returning key as fallback.");
                _logger.Debug($"[GetString] Available keys: {string.Join(", ", resourceDictionary.Keys.Take(10))}...");
                return key;
            }

            _logger.Debug($"[GetString] Found translation for '{key}': '{translatedText}'");

            // 如果没有参数，直接返回翻译文本
            if (args == null || args.Length == 0)
            {
                return translatedText;
            }

            // 参数化翻译
            try
            {
                // 验证参数数量与占位符匹配
                var placeholderCount = CountPlaceholders(translatedText);
                if (args.Length != placeholderCount)
                {
                    _logger.Warn($"Parameter count mismatch for key '{key}'. Expected {placeholderCount} but got {args.Length}. Translation: '{translatedText}'");
                }

                return string.Format(translatedText, args);
            }
            catch (FormatException ex)
            {
                _logger.Warn(ex, $"Format error for key '{key}' with translation '{translatedText}'. Returning unformatted text.");
                return translatedText;
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"Error getting translation for key '{key}'. Error: {ex.Message}");
            return key;
        }
    }

    /// <summary>
    /// 计算字符串中的占位符数量
    /// </summary>
    /// <param name="text">文本</param>
    /// <returns>占位符数量</returns>
    private int CountPlaceholders(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        var maxIndex = -1;

        for (var i = 0; i < text.Length - 1; i++)
        {
            if (text[i] == '{' && char.IsDigit(text[i + 1]))
            {
                var j = i + 1;
                while (j < text.Length && char.IsDigit(text[j]))
                {
                    j++;
                }

                if (j < text.Length && text[j] == '}')
                {
                    var indexStr = text.Substring(i + 1, j - i - 1);
                    if (int.TryParse(indexStr, out var index))
                    {
                        maxIndex = Math.Max(maxIndex, index);
                    }
                }
            }
        }

        return maxIndex + 1;
    }

    /// <summary>
    /// 加载资源文件
    /// </summary>
    /// <param name="language">语言</param>
    /// <returns>翻译字典</returns>
    private Dictionary<string, string> LoadResourceFile(Language language)
    {
        // 检查缓存
        if (_resourceCache.TryGetValue(language, out var cachedResource))
        {
            _logger.Debug($"Resource file for language '{language}' loaded from cache");
            return cachedResource;
        }

        var languageCode = GetLanguageCode(language);
        var resourcePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Localization", $"{languageCode}.json");

        _logger.Info($"Loading resource file for language '{language}' from path: {resourcePath}");
        _logger.Info($"File exists: {File.Exists(resourcePath)}");

        try
        {
            if (!File.Exists(resourcePath))
            {
                _logger.Error($"Resource file not found: {resourcePath}");
                throw new FileNotFoundException($"Resource file not found for language '{language}'", resourcePath);
            }

            var jsonContent = File.ReadAllText(resourcePath);
            _logger.Info($"File content length: {jsonContent.Length} characters");
            _logger.Debug($"File content preview (first 500 chars): {jsonContent.Substring(0, Math.Min(500, jsonContent.Length))}");
            
            var jsonDocument = JsonDocument.Parse(jsonContent);

            var flattenedDictionary = new Dictionary<string, string>();
            FlattenJsonElement(jsonDocument.RootElement, string.Empty, flattenedDictionary);

            // 缓存资源
            _resourceCache[language] = flattenedDictionary;

            _logger.Info($"Successfully loaded {flattenedDictionary.Count} translation entries for language '{language}'");
            
            // 记录所有加载的键（用于调试）
            _logger.Debug($"Loaded keys: {string.Join(", ", flattenedDictionary.Keys)}");
            
            // 特别检查 UnifiedMode 键
            var unifiedModeKeys = flattenedDictionary.Keys.Where(k => k.StartsWith("UnifiedMode")).ToList();
            if (unifiedModeKeys.Any())
            {
                _logger.Info($"Found {unifiedModeKeys.Count} UnifiedMode keys: {string.Join(", ", unifiedModeKeys)}");
            }
            else
            {
                _logger.Warn($"No UnifiedMode keys found in resource file!");
            }

            return flattenedDictionary;
        }
        catch (JsonException ex)
        {
            _logger.Error(ex, $"JSON parsing error in resource file: {resourcePath}. Error: {ex.Message}");
            throw new InvalidOperationException($"Failed to parse resource file for language '{language}'", ex);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"Failed to load resource file for language '{language}'. Error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// 递归扁平化JSON结构
    /// </summary>
    /// <param name="element">JSON元素</param>
    /// <param name="prefix">键前缀</param>
    /// <param name="result">结果字典</param>
    private void FlattenJsonElement(JsonElement element, string prefix, Dictionary<string, string> result)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    var key = string.IsNullOrEmpty(prefix) ? property.Name : $"{prefix}.{property.Name}";
                    FlattenJsonElement(property.Value, key, result);
                }
                break;

            case JsonValueKind.String:
                result[prefix] = element.GetString() ?? string.Empty;
                break;

            case JsonValueKind.Number:
            case JsonValueKind.True:
            case JsonValueKind.False:
                result[prefix] = element.ToString();
                break;

            default:
                _logger.Warn($"Unsupported JSON value kind '{element.ValueKind}' for key '{prefix}'");
                break;
        }
    }

    /// <summary>
    /// 获取语言代码
    /// </summary>
    /// <param name="language">语言枚举</param>
    /// <returns>语言代码（如"zh-CN"）</returns>
    private string GetLanguageCode(Language language)
    {
        var field = language.GetType().GetField(language.ToString());
        var attribute = field?.GetCustomAttribute<DescriptionAttribute>();
        return attribute?.Description ?? "zh-CN";
    }

    private bool _isInitialized = false;

    /// <summary>
    /// 标记服务已完全初始化（在UI线程可用后调用）
    /// </summary>
    public void MarkAsInitialized()
    {
        _isInitialized = true;
        _logger.Info("LocalizationService marked as initialized, UI thread is now available");
    }

    /// <summary>
    /// 清除资源缓存（用于调试或强制重新加载）
    /// </summary>
    public void ClearCache()
    {
        lock (_lockObject)
        {
            _resourceCache.Clear();
            _logger.Info("Resource cache cleared");
        }
    }

    /// <summary>
    /// 触发属性变更事件
    /// </summary>
    /// <param name="propertyName">属性名</param>
    protected virtual void OnPropertyChanged(string propertyName)
    {
        _logger.Debug($"[OnPropertyChanged] Property: {propertyName}, IsInitialized: {_isInitialized}");
        
        // 直接触发事件（因为SwitchLanguageAsync已经确保在UI线程上）
        _logger.Debug($"[OnPropertyChanged] Invoking PropertyChanged for: {propertyName}");
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
