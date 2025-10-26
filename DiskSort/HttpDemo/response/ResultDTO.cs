namespace DiskSortMachine.APP.HttpDemo.response
{
    /// <summary>
    /// 进站请求结果
    /// </summary>
    public class ResultDto
    {
        public string message { get; set; }

        public string msg { get; set; }

        public string success { get; set; }

        /// <summary>
        /// 状态码200 标识成功
        /// </summary>
        public int code { get; set; }

        public object data { get; set; }
        
      

        public string  nextProcessCode { get; set; }

    }
}
