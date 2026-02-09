using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace DiskSortMachine.APP.Config
{
    /// <summary>
    /// MES自动上传配置
    /// </summary>
    public class MesConfig
    {
        /// <summary>
        /// MES服务器基础URL
        /// </summary>
        [Required]
        public string MesBaseUrl { get; set; } = "http://10.187.40.38:8022/maxwell-mes-main";

        /// <summary>
        /// 全局备份根目录
        /// </summary>
        public string GlobalBackupRoot { get; set; } = @"D:\MesBackup";

        /// <summary>
        /// 文件监控间隔（毫秒）
        /// </summary>
        public int MonitorIntervalMs { get; set; } = 1000;

        /// <summary>
        /// 最大重试次数
        /// </summary>
        public int MaxRetryCount { get; set; } = 3;

        /// <summary>
        /// 重试间隔（毫秒）
        /// </summary>
        public int RetryIntervalMs { get; set; } = 5000;

        /// <summary>
        /// 是否启用自动备份
        /// </summary>
        public bool EnableAutoBackup { get; set; } = true;

        /// <summary>
        /// 是否启用详细日志
        /// </summary>
        public bool EnableVerboseLogging { get; set; } = false;

        /// <summary>
        /// 退出程序密码
        /// </summary>
        public string ExitPassword { get; set; } = "admin123";
    }
}
