using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Media;
using ClosedXML.Excel;
using DiskSortMachine.APP.Views.SystemConfig;
using Ursa.Controls;
using System.Globalization;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.Curves;

/// <summary>
/// 报警记录查询页面
/// </summary>
public partial class AlarmRecordQueryPage : UserControl
{
    // 静态转换器：将bool转换为文本
    public static readonly IValueConverter IsHandledToTextConverter = 
        new FuncValueConverter<bool, string>(isHandled => isHandled ? "已处理" : "未处理");

    // 静态转换器：将bool转换为颜色
    public static readonly IValueConverter IsHandledToBrushConverter = 
        new FuncValueConverter<bool, IBrush>(isHandled => 
            isHandled ? new SolidColorBrush(Color.Parse("#28a745")) : new SolidColorBrush(Color.Parse("#dc3545")));
    public AlarmRecordQueryPage()
    {
        InitializeComponent();
        
        // 配置DataGrid
        MyDataGrid.FrozenColumnCount = 1;
        MyDataGrid.CanUserResizeColumns = true;
        
        this.AttachedToVisualTree += (_, e) =>
        {
            if (DataContext is AlarmRecordViewModel vm)
            {
                vm.AttachView(this);
            }
        };

        this.Unloaded += (_, e) =>
        {
            // 清理资源
        };
    }

    private Window? _hostWindow;

    /// <summary>
    /// 导出到Excel
    /// </summary>
    public async Task ExportToExcelAsync()
    {
        try
        {
            _hostWindow = App.Core.IOC.Get<MainWindow>();
            if (_hostWindow is null)
            {
                await MessageBox.ShowAsync("无法获取主窗口!");
                return;
            }

            var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string dateStr = DateTime.Now.ToString("yyyy_MMdd_HHmmss");
            
            var dialog = new SaveFileDialog
            {
                Directory = desktopPath,
                Title = "报警记录导出",
                Filters = new List<FileDialogFilter>
                {
                    new FileDialogFilter { Name = "Excel 文件", Extensions = { "xlsx" } }
                },
                InitialFileName = $"报警记录_{dateStr}.xlsx",
            };

            var file = await dialog.ShowAsync(_hostWindow);
            if (file is null)
                return;

            if (DataContext is not AlarmRecordViewModel vm || vm.AllRecords is not { } items || items.Count == 0)
            {
                await MessageBox.ShowAsync("没有可导出的数据!");
                return;
            }

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("报警记录");

            // 设置表头样式
            var headerRow = 1;
            var headers = new[]
            {
                "序号", "报警日期", "报警时间", "报警类型", "报警级别",
                "报警信息", "处理状态", "处理时间", "处理人", "处理备注"
            };

            for (int col = 0; col < headers.Length; col++)
            {
                var cell = sheet.Cell(headerRow, col + 1);
                cell.Value = headers[col];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }

            // 填充数据
            int row = 2;
            foreach (var item in items)
            {
                sheet.Cell(row, 1).Value = item.ID;
                sheet.Cell(row, 2).Value = item.AlarmDateStr;
                sheet.Cell(row, 3).Value = item.AlarmTime.ToString("yyyy-MM-dd HH:mm:ss");
                sheet.Cell(row, 4).Value = item.AlarmTypeDisplay;
                sheet.Cell(row, 5).Value = item.AlarmLevel;
                sheet.Cell(row, 6).Value = item.AlarmMessage;
                sheet.Cell(row, 7).Value = item.IsHandled ? "已处理" : "未处理";
                sheet.Cell(row, 8).Value = item.HandleTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? "";
                sheet.Cell(row, 9).Value = item.HandlePerson ?? "";
                sheet.Cell(row, 10).Value = item.HandleRemark ?? "";

                // 根据报警级别设置行颜色
                var rowColor = item.AlarmLevel switch
                {
                    4 => XLColor.LightPink,      // 严重 - 浅粉色
                    3 => XLColor.LightYellow,    // 高 - 浅黄色
                    _ => XLColor.White           // 其他 - 白色
                };

                for (int col = 1; col <= headers.Length; col++)
                {
                    var cell = sheet.Cell(row, col);
                    cell.Style.Fill.BackgroundColor = rowColor;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }

                row++;
            }

            // 自动调整列宽
            sheet.Columns().AdjustToContents();

            workbook.SaveAs(file);
            MainWindow.ShowNotification($"✅ 报警记录导出成功！共 {items.Count} 条记录");
        }
        catch (Exception e)
        {
            Console.WriteLine($"导出Excel失败: {e.Message}");
            await MessageBox.ShowAsync($"导出错误!\n{e.Message}");
        }
    }
}

