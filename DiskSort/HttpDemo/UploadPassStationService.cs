using HttpLib.demo;
using INET.Tools;

namespace DiskSortMachine.APP.HttpDemo
{
    public class UploadPassStationService
    {
        private readonly HttpClientHelper _httpClientHelper;
        private readonly AppLogger _logger;
        public string Url => _httpClientHelper.UrlBase + UrlConstants.PassStationUpload;
        public UploadPassStationService(HttpClientHelper httpClientHelper,
            AppLogger logger)
        {
            _logger = logger;
            _httpClientHelper = httpClientHelper;
        }

        /*/// <summary>
        /// 上传Mes过站数据
        /// </summary>
        public   async Task<ResultDto> SendPassStationDataAsync(PassStationDto dto)
        {
            RestResponse response = await _httpClientHelper.SendPostRequestAsync(Url, dto);
          
            return _httpClientHelper.AnalyzeResponse(response);
        }*/
    }
}
