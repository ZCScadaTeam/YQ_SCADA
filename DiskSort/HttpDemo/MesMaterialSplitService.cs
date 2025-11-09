using DiskSortMachine.APP.HttpDemo.request;
using DiskSortMachine.APP.HttpDemo.response;
using INET.Tools;
using Newtonsoft.Json;
using RestSharp;
using ZC;

namespace DiskSortMachine.APP.HttpDemo
{
    /// <summary>
    /// MES物料拆分服务
    /// </summary>
    public class MesMaterialSplitService
    {
        private readonly HttpClientHelper _httpClientHelper;
        private readonly AppLogger _logger;

        /// <summary>
        /// 物料拆分接口URL
        /// </summary>
        public string MaterialSplitUrl => _httpClientHelper.UrlBase + UrlConstants.MaterialSplitAdd;

        /// <summary>
        /// 工号检查接口URL
        /// </summary>
        public string UserCheckUrl => _httpClientHelper.UrlBase + UrlConstants.UserCheckAndRoleCheck;

        public MesMaterialSplitService(
            HttpClientHelper httpClientHelper,
            AppLogger logger)
        {
            _httpClientHelper = httpClientHelper;
            _logger = logger;
        }

        #region 物料拆分接口 - 三种行为

        /// <summary>
        /// 获取子标签
        /// 参数：Code（二维码大码）、UserId（工号）、IsPrinted（1表示已打印）、Data为空数组[]
        /// </summary>
        /// <param name="code">二维码大码</param>
        /// <param name="userId">工号</param>
        /// <returns>返回打印配置信息（子标签列表）</returns>
        public async Task<Result<MaterialSplitResponseDto>> GetSubLabelsAsync(string code, string userId)
        {
            try
            {
                var request = new MaterialSplitRequestDto
                {
                    Code = code,
                    UserId = userId,
                    IsPrinted = 1,
                    Data = new List<string>() // 空数组表示获取子标签
                };

                _logger.Info($"获取子标签 - Code: {code}, UserId: {userId}");

                RestResponse response = await _httpClientHelper.SendPostRequestAsync(MaterialSplitUrl, request);

                if (response == null)
                {
                    _logger.Error("获取子标签失败：响应为空");
                    return Result.Err<MaterialSplitResponseDto>("网络请求失败");
                }

                if (!response.IsSuccessful)
                {
                    _logger.Error($"获取子标签失败：{response.ErrorMessage}");
                    return Result.Err<MaterialSplitResponseDto>($"请求失败：{response.ErrorMessage}");
                }

                var result = JsonConvert.DeserializeObject<MaterialSplitResponseDto>(response.Content);

                if (result == null)
                {
                    _logger.Error("获取子标签失败：响应解析失败");
                    return Result.Err<MaterialSplitResponseDto>("响应解析失败");
                }

                if (result.IsSuccess==false)
                {
                    _logger.Warn($"获取子标签失败 - Message: {result.Message}");
                    return Result.Err<MaterialSplitResponseDto>(result.Message ?? "获取子标签失败");
                   
                }
                if (result.Result==null || result.Result.PrintConfigs==null || result.Result.PrintConfigs.Count == 0)
                {
                    _logger.Warn($"Mes未返回子标签信息 - Message: {result.Message}");
                    return Result.Err<MaterialSplitResponseDto>(result.Message ?? "获取子标签失败");
                   
                }
                _logger.Info($"获取子标签成功 - 返回 {result.Result?.PrintConfigs?.Count ?? 0} 个标签配置");
                return Result.Ok(result);
            }
            catch (Exception ex)
            {
                _logger.Error($"获取子标签异常：{ex.Message}");
                return Result.Err<MaterialSplitResponseDto>($"异常：{ex.Message}");
            }
        }

        /// <summary>
        /// 获取母标签
        /// 参数：Code（二维码大码）、UserId（工号）、IsPrinted（1）、Data包含["子标签"]
        /// </summary>
        /// <param name="code">二维码大码</param>
        /// <param name="userId">工号</param>
        /// <param name="subLabel">子标签</param>
        /// <returns>返回打印配置信息（母标签）</returns>
        public async Task<Result<MaterialSplitResponseDto>> GetMasterLabelAsync(
            string code, 
            string userId, 
            string subLabel)
        {
            try
            {
                var request = new MaterialSplitRequestDto
                {
                    Code = code,
                    UserId = userId,
                    IsPrinted = 1,
                    Data = new List<string> { subLabel } // 包含子标签表示获取母标签
                };

                _logger.Info($"获取母标签 - Code: {code}, UserId: {userId}, SubLabel: {subLabel}");

                RestResponse response = await _httpClientHelper.SendPostRequestAsync(MaterialSplitUrl, request);

                if (response == null)
                {
                    _logger.Error("获取母标签失败：响应为空");
                    return Result.Err<MaterialSplitResponseDto>("网络请求失败");
                }

                if (!response.IsSuccessful)
                {
                    _logger.Error($"获取母标签失败：{response.ErrorMessage}");
                    return Result.Err<MaterialSplitResponseDto>($"请求失败：{response.ErrorMessage}");
                }

                var result = JsonConvert.DeserializeObject<MaterialSplitResponseDto>(response.Content);

                if (result == null)
                {
                    _logger.Error("获取母标签失败：响应解析失败");
                    return Result.Err<MaterialSplitResponseDto>("响应解析失败");
                }

                if (result.IsSuccess)
                {
                    _logger.Info($"获取母标签成功 - 返回 {result.Result?.PrintConfigs?.Count ?? 0} 个标签配置");
                    return Result.Ok(result);
                }
                else
                {
                    _logger.Warn($"获取母标签失败 - Message: {result.Message}");
                    return Result.Err<MaterialSplitResponseDto>(result.Message ?? "获取母标签失败");
                }
            }
            catch (Exception ex)
            {
                _logger.Error($"获取母标签异常：{ex.Message}");
                return Result.Err<MaterialSplitResponseDto>($"异常：{ex.Message}");
            }
        }

        /// <summary>
        /// 作业完成
        /// 参数：Code（二维码大码）、UserId（工号）、IsPrinted（1）、Data包含["子标签","新母标签"]
        /// </summary>
        /// <param name="code">二维码大码</param>
        /// <param name="userId">工号</param>
        /// <param name="subLabel">子标签</param>
        /// <param name="newMasterLabel">新母标签</param>
        /// <returns>返回操作结果</returns>
        public async Task<Result<MaterialSplitResponseDto>> CompleteJobAsync(
            string code, 
            string userId, 
            string subLabel, 
            string newMasterLabel)
        {
            try
            {
                var request = new MaterialSplitRequestDto
                {
                    Code = code,
                    UserId = userId,
                    IsPrinted = 1,
                    Data = new List<string> { subLabel, newMasterLabel } // 包含子标签和新母标签表示作业完成
                };

                _logger.Info($"作业完成 - Code: {code}, UserId: {userId}, SubLabel: {subLabel}, NewMasterLabel: {newMasterLabel}");

                RestResponse response = await _httpClientHelper.SendPostRequestAsync(MaterialSplitUrl, request);

                if (response == null)
                {
                    _logger.Error("作业完成失败：响应为空");
                    return Result.Err<MaterialSplitResponseDto>("网络请求失败");
                }

                if (!response.IsSuccessful)
                {
                    _logger.Error($"作业完成失败：{response.ErrorMessage}");
                    return Result.Err<MaterialSplitResponseDto>($"请求失败：{response.ErrorMessage}");
                }

                var result = JsonConvert.DeserializeObject<MaterialSplitResponseDto>(response.Content);

                if (result == null)
                {
                    _logger.Error("作业完成失败：响应解析失败");
                    return Result.Err<MaterialSplitResponseDto>("响应解析失败");
                }

                if (result.IsSuccess)
                {
                    _logger.Info("作业完成成功");
                    return Result.Ok(result);
                }
                else
                {
                    _logger.Warn($"作业完成失败 - Message: {result.Message}");
                    return Result.Err<MaterialSplitResponseDto>(result.Message ?? "作业完成失败");
                }
            }
            catch (Exception ex)
            {
                _logger.Error($"作业完成异常：{ex.Message}");
                return Result.Err<MaterialSplitResponseDto>($"异常：{ex.Message}");
            }
        }

        /// <summary>
        /// 通用物料拆分接口（根据Data参数自动判断行为）
        /// </summary>
        /// <param name="request">物料拆分请求DTO</param>
        /// <returns>返回打印配置信息</returns>
        public async Task<Result<MaterialSplitResponseDto>> MaterialSplitAsync(MaterialSplitRequestDto request)
        {
            try
            {
                string action = request.Data.Count switch
                {
                    0 => "获取子标签",
                    1 => "获取母标签",
                    2 => "作业完成",
                    _ => "未知操作"
                };

                _logger.Info($"物料拆分 - {action} - Code: {request.Code}, UserId: {request.UserId}");

                RestResponse response = await _httpClientHelper.SendPostRequestAsync(MaterialSplitUrl, request);

                if (response == null)
                {
                    _logger.Error($"{action}失败：响应为空");
                    return Result.Err<MaterialSplitResponseDto>("网络请求失败");
                }

                if (!response.IsSuccessful)
                {
                    _logger.Error($"{action}失败：{response.ErrorMessage}");
                    return Result.Err<MaterialSplitResponseDto>($"请求失败：{response.ErrorMessage}");
                }

                var result = JsonConvert.DeserializeObject<MaterialSplitResponseDto>(response.Content);

                if (result == null)
                {
                    _logger.Error($"{action}失败：响应解析失败");
                    return Result.Err<MaterialSplitResponseDto>("响应解析失败");
                }

                if (result.IsSuccess)
                {
                    _logger.Info($"{action}成功");
                    return Result.Ok(result);
                }
                else
                {
                    _logger.Warn($"{action}失败 - Message: {result.Message}");
                    return Result.Err<MaterialSplitResponseDto>(result.Message ?? $"{action}失败");
                }
            }
            catch (Exception ex)
            {
                _logger.Error($"物料拆分异常：{ex.Message}");
                return Result.Err<MaterialSplitResponseDto>($"异常：{ex.Message}");
            }
        }

        #endregion

        #region 工号检查接口

        /// <summary>
        /// 检查工号和角色
        /// </summary>
        /// <param name="account">工号</param>
        /// <param name="role">角色名称，默认为"物料拆分"</param>
        /// <returns>返回检查结果</returns>
        public async Task<Result<UserCheckResponseDto>> CheckUserAndRoleAsync(
            string account, 
            string role = "物料拆分")
        {
            try
            {
                var parameters = new Dictionary<string, object>
                {
                    { "account", account },
                    { "role", role }
                };

                _logger.Info($"工号检查 - Account: {account}, Role: {role}");

                RestResponse response = await _httpClientHelper.SendGetRequestAsync(UserCheckUrl, parameters);

                if (response == null)
                {
                    _logger.Error("工号检查失败：响应为空");
                    return Result.Err<UserCheckResponseDto>("网络请求失败");
                }

                if (!response.IsSuccessful)
                {
                    _logger.Error($"工号检查失败：{response.ErrorMessage}");
                    return Result.Err<UserCheckResponseDto>($"请求失败：{response.ErrorMessage}");
                }

                var result = JsonConvert.DeserializeObject<UserCheckResponseDto>(response.Content);

                if (result == null)
                {
                    _logger.Error("工号检查失败：响应解析失败");
                    return Result.Err<UserCheckResponseDto>("响应解析失败");
                }

                if (result.IsSuccess)
                {
                    _logger.Info($"工号检查成功 - Account: {account}");
                    return Result.Ok(result);
                }
                else
                {
                    _logger.Warn($"工号检查失败 - Message: {result.Message}");
                    return Result.Err<UserCheckResponseDto>(result.Message ?? "工号检查失败");
                }
            }
            catch (Exception ex)
            {
                _logger.Error($"工号检查异常：{ex.Message}");
                return Result.Err<UserCheckResponseDto>($"异常：{ex.Message}");
            }
        }

        #endregion
    }
}

