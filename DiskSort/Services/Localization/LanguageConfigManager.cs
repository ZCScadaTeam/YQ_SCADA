using System;
using System.ComponentModel;
using System.Text.Json;
using DiskSortMachine.APP.Models.Localization;
using DiskSortMachine.APP.Views.SystemConfig;
using NLog;

namespace DiskSortMachine.APP.Services.Localization;

/// <summary>
/// 语言配置管理器，负责持久化和读取用户的语言偏好
/// </summary>
public class LanguageConfigManager
{
    private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
    private readonly string _configPath;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="configPath">配置文件路径，默认为 "SystemConfig.json"</param>
    public LanguageConfigManager(string configPath = "SystemConfig.json")
    {
        _configPath = configPath;
    }

    /// <summary>
    /// 从配置文件加载用户的语言偏好
    /// </summary>
    /// <returns>用户偏好的语言，如果配置不存在或无效则返回默认语言（中文简体）</returns>
    public Language LoadLanguagePreference()
    {
        try
        {
            // 检查配置文件是否存在
            if (!File.Exists(_configPath))
            {
                Logger.Warn($"配置文件不存在: {_configPath}，使用默认语言（中文简体）");
                return Language.ChineseSimplified;
            }

            // 读取配置文件
            var json = File.ReadAllText(_configPath);
            var config = JsonSerializer.Deserialize<SystemConfigModel>(json);

            if (config == null)
            {
                Logger.Warn($"配置文件解析失败: {_configPath}，使用默认语言（中文简体）");
                return Language.ChineseSimplified;
            }

            // 获取语言代码
            var languageCode = config.Language;
            if (string.IsNullOrWhiteSpace(languageCode))
            {
                Logger.Warn("配置文件中Language字段为空，使用默认语言（中文简体）");
                return Language.ChineseSimplified;
            }

            // 将语言代码转换为Language枚举
            var language = ParseLanguageCode(languageCode);
            Logger.Info($"从配置文件加载语言偏好: {language} ({languageCode})");
            return language;
        }
        catch (JsonException ex)
        {
            Logger.Error(ex, $"配置文件JSON格式错误: {_configPath}，使用默认语言（中文简体）");
            return Language.ChineseSimplified;
        }
        catch (Exception ex)
        {
            Logger.Error(ex, $"加载语言偏好失败: {_configPath}，使用默认语言（中文简体）");
            return Language.ChineseSimplified;
        }
    }

    /// <summary>
    /// 保存用户的语言偏好到配置文件
    /// </summary>
    /// <param name="language">要保存的语言</param>
    public async Task SaveLanguagePreferenceAsync(Language language)
    {
        try
        {
            SystemConfigModel config;

            // 读取现有配置文件
            if (File.Exists(_configPath))
            {
                var json = await File.ReadAllTextAsync(_configPath);
                config = JsonSerializer.Deserialize<SystemConfigModel>(json) ?? new SystemConfigModel();
            }
            else
            {
                // 如果配置文件不存在，创建新的配置对象
                Logger.Info($"配置文件不存在，将创建新文件: {_configPath}");
                config = new SystemConfigModel();
            }

            // 更新Language字段
            var languageCode = GetLanguageCode(language);
            config.Language = languageCode;

            // 写回配置文件（使用异步IO）
            var options = new JsonSerializerOptions { WriteIndented = true };
            var updatedJson = JsonSerializer.Serialize(config, options);
            await File.WriteAllTextAsync(_configPath, updatedJson);

            Logger.Info($"语言偏好已保存: {language} ({languageCode})");
        }
        catch (JsonException ex)
        {
            Logger.Error(ex, $"保存语言偏好失败: JSON序列化错误");
            throw new InvalidOperationException("保存语言配置失败：JSON格式错误", ex);
        }
        catch (IOException ex)
        {
            Logger.Error(ex, $"保存语言偏好失败: 文件IO错误 - {_configPath}");
            throw new InvalidOperationException($"保存语言配置失败：无法写入文件 {_configPath}", ex);
        }
        catch (Exception ex)
        {
            Logger.Error(ex, $"保存语言偏好失败: 未知错误");
            throw;
        }
    }

    /// <summary>
    /// 将语言代码字符串解析为Language枚举
    /// </summary>
    /// <param name="languageCode">语言代码（如 "zh-CN", "en-US"）</param>
    /// <returns>对应的Language枚举值，如果无效则返回默认语言（中文简体）</returns>
    private Language ParseLanguageCode(string languageCode)
    {
        // 遍历所有Language枚举值，查找匹配的Description特性
        foreach (Language lang in Enum.GetValues(typeof(Language)))
        {
            var fieldInfo = typeof(Language).GetField(lang.ToString());
            if (fieldInfo != null)
            {
                var descriptionAttr = (DescriptionAttribute?)System.Attribute.GetCustomAttribute(
                    fieldInfo, typeof(DescriptionAttribute));
                
                if (descriptionAttr != null && descriptionAttr.Description == languageCode)
                {
                    return lang;
                }
            }
        }

        // 如果没有找到匹配的语言代码，记录警告并返回默认语言
        Logger.Warn($"无效的语言代码: {languageCode}，使用默认语言（中文简体）");
        return Language.ChineseSimplified;
    }

    /// <summary>
    /// 获取Language枚举对应的语言代码
    /// </summary>
    /// <param name="language">Language枚举值</param>
    /// <returns>语言代码字符串（如 "zh-CN", "en-US"）</returns>
    private string GetLanguageCode(Language language)
    {
        var fieldInfo = typeof(Language).GetField(language.ToString());
        if (fieldInfo != null)
        {
            var descriptionAttr = (DescriptionAttribute?)System.Attribute.GetCustomAttribute(
                fieldInfo, typeof(DescriptionAttribute));
            
            if (descriptionAttr != null)
            {
                return descriptionAttr.Description;
            }
        }

        // 如果没有找到Description特性，返回默认值
        Logger.Warn($"无法获取语言代码: {language}，使用默认值 zh-CN");
        return "zh-CN";
    }
}
