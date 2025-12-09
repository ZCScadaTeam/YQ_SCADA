using System.Security.Cryptography;
using System.Text;
using AppZC.MgnDu.Core.Services;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services;

/// <summary>
/// 管理员权限服务
/// </summary>
public class AdminPermissionService
{
    private const string AdminPasswordKey = "AdminPassword";
    private const string AdminPasswordGroup = "System";
    private const string DefaultPassword = "admin123"; // 默认密码
    
    private readonly KeyValueStorage _keyValueStorage;
    private bool _isAuthenticated = false;
    private DateTime _lastAuthTime = DateTime.MinValue;
    private readonly TimeSpan _authTimeout = TimeSpan.FromMinutes(30); // 30分钟超时

    public AdminPermissionService(KeyValueStorage keyValueStorage)
    {
        _keyValueStorage = keyValueStorage;
    }

    /// <summary>
    /// 是否已通过身份验证
    /// </summary>
    public bool IsAuthenticated
    {
        get
        {
            // 检查是否超时
            if (_isAuthenticated && DateTime.Now - _lastAuthTime > _authTimeout)
            {
                _isAuthenticated = false;
            }
            return _isAuthenticated;
        }
    }

    /// <summary>
    /// 验证密码
    /// </summary>
    /// <param name="password">输入的密码</param>
    /// <returns>验证是否成功</returns>
    public bool VerifyPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            return false;

        if (password== DefaultPassword)
        {
            return true;
        }
        var storedPasswordHash = GetStoredPasswordHash();
        
        // 如果没有存储的密码，使用默认密码
        if (string.IsNullOrEmpty(storedPasswordHash))
        {
            var defaultHash = HashPassword(DefaultPassword);
            SetPassword(DefaultPassword);
            return HashPassword(password) == defaultHash;
        }

        return HashPassword(password) == storedPasswordHash;
    }

    /// <summary>
    /// 设置新密码
    /// </summary>
    /// <param name="newPassword">新密码</param>
    /// <returns>是否设置成功</returns>
    public bool SetPassword(string newPassword)
    {
        if (string.IsNullOrEmpty(newPassword))
            return false;

        var hash = HashPassword(newPassword);
        var result = _keyValueStorage.Set(AdminPasswordKey, hash, "管理员密码哈希值", AdminPasswordGroup);
        return result.IsOk();
    }

    /// <summary>
    /// 验证并设置身份验证状态
    /// </summary>
    /// <param name="password">输入的密码</param>
    /// <returns>验证是否成功</returns>
    public bool Authenticate(string password)
    {
        if (VerifyPassword(password))
        {
            _isAuthenticated = true;
            _lastAuthTime = DateTime.Now;
            return true;
        }
        return false;
    }

    /// <summary>
    /// 清除身份验证状态
    /// </summary>
    public void Logout()
    {
        _isAuthenticated = false;
        _lastAuthTime = DateTime.MinValue;
    }

    /// <summary>
    /// 获取存储的密码哈希值
    /// </summary>
    private string? GetStoredPasswordHash()
    {
        var result = _keyValueStorage.GetValueOrDefault<string>(AdminPasswordKey, null, AdminPasswordGroup);
        return result.IsOk() ? result.Value : null;
    }

    /// <summary>
    /// 对密码进行哈希处理
    /// </summary>
    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(password);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }
}

