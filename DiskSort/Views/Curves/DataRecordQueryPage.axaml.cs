using Avalonia.Controls;
using Avalonia.Data;
using ClosedXML.Excel;
using DiskSortMachine.APP.Views.SystemConfig;
using Ursa.Controls;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.Curves;

public partial class DataRecordQueryPage : UserControl
{
    public DataRecordQueryPage()
    {
        InitializeComponent();
        MyDataGrid.FrozenColumnCount = 1;
        MyDataGrid.CanUserResizeColumns = true;
        this.AttachedToVisualTree += (_, e) =>
        {
           // _hostWindow = App.Core.IOC.Get<MainWindow>();
            //_hostWindow = e.Root as Window;
            if (DataContext is DataRecordViewModel vm)
            {
                vm.AttachView(this);
            }
        };

        this.Unloaded += (_, e) =>
        {
            int a = 1;
        };
    }

    private Window? _hostWindow;

    public async Task ExportToExcelAsync()
    {
        try
        {
            _hostWindow = App.Core.IOC.Get<MainWindow>();
            if (_hostWindow is null)
            {
                return;
            }
            var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string dateStr = DateTime.Now.ToString("yyyy_MMdd_HHmmss");
            var dialog = new SaveFileDialog
            {
                Directory = desktopPath,
                Title = "历史数据csv保存",
                Filters = new List<FileDialogFilter>
                {
                    new FileDialogFilter { Name = "csv 保存", Extensions = { "xlsx" } }
                },
                InitialFileName = $"历史数据_{dateStr}.xlsx",
            };

            var file = await dialog.ShowAsync(_hostWindow);
            if (file is null)
                return;

            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("表格1");
            
            if (MyDataGrid.Columns is not { Count: > 0 })
                return;
            
            for (int col = 0; col < MyDataGrid.Columns.Count; col++)
            {
                var header = MyDataGrid.Columns[col].Header?.ToString() ?? $"{col + 1}";
                sheet.Cell(1, col + 1).Value = header;
            }

   
            if (DataContext is DataRecordViewModel vm && vm.AllRecords is { } items)
            {
                int row = 2;
                foreach (var item in items)
                {
                    for (int col = 0; col < MyDataGrid.Columns.Count; col++)
                    {
                        if (MyDataGrid.Columns[col] is DataGridBoundColumn boundColumn &&
                            boundColumn.Binding is Binding binding &&
                            binding.Path is { } path)
                        {
                            var prop = item.GetType().GetProperty(path);
                            if (prop != null)
                            {
                                var value = prop.GetValue(item);
                                sheet.Cell(row, col + 1).Value = value?.ToString() ?? "";
                            }
                        }
                    }
                    row++;
                }
                workbook.SaveAs(file);
                MainWindow.ShowNotification("数据导出成功!!!");
            }
            else
            {
                await MessageBox.ShowAsync("数据为空!");
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            await MessageBox.ShowAsync($"导出错误!{e.Message}");
        }
    }
    
    public void ConfigureColumns6头(DataGrid grid)
    {
        grid.Columns.Clear();
        grid.Columns.Add(CreateTextColumnDefaultWidth("序号", "ID",80));
        grid.Columns.Add(CreateTextColumnDefaultWidth("时间", "Time",160));
        grid.Columns.Add(CreateTextColumnDefaultWidth("产品名称", "ProductName",100));
        grid.Columns.Add(CreateTextColumnDefaultWidth("SN", "Barcode", 120));
        
        grid.Columns.Add(CreateTextColumnDefaultWidth("最终结果", "Result",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H1最大位移", "MaxDis_P1",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H1最大压力", "MaxPress_P1",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H1判定结果", "Result_P1",110));

        grid.Columns.Add(CreateTextColumnDefaultWidth("H2最大位移", "MaxDis_P2",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H2最大压力", "MaxPress_P2",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H2判定结果", "Result_P2",110));

        grid.Columns.Add(CreateTextColumnDefaultWidth("H3最大位移", "MaxDis_P3",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H3最大压力", "MaxPress_P3",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H3判定结果", "Result_P3",110));

        grid.Columns.Add(CreateTextColumnDefaultWidth("H4最大位移", "MaxDis_P4",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H4最大压力", "MaxPress_P4",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H4判定结果", "Result_P4",110));
        
        grid.Columns.Add(CreateTextColumnDefaultWidth("H5最大位移", "MaxDis_P5",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H5最大压力", "MaxPress_P5",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H5判定结果", "Result_P5",110));
        
        
        grid.Columns.Add(CreateTextColumnDefaultWidth("H6最大位移", "MaxDis_P6",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H6最大压力", "MaxPress_P6",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("H6判定结果", "Result_P6",110));
    }
    
    public void ConfigureColumns4头(DataGrid grid)
    {
        grid.Columns.Clear();
        grid.Columns.Add(CreateTextColumnDefaultWidth("序号", "ID",80));
        grid.Columns.Add(CreateTextColumnDefaultWidth("时间", "Time",160));
        grid.Columns.Add(CreateTextColumnDefaultWidth("产品名称", "ProductName",100));
        grid.Columns.Add(CreateTextColumnDefaultWidth("SN", "Barcode", 120));
        
        grid.Columns.Add(CreateTextColumnDefaultWidth("最终结果", "Result",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("L1最大位移", "MaxDis_P1",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("L1最大压力", "MaxPress_P1",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("L1判定结果", "Result_P1",110));

        grid.Columns.Add(CreateTextColumnDefaultWidth("L2最大位移", "MaxDis_P2",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("L2最大压力", "MaxPress_P2",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("L2判定结果", "Result_P2",110));

        grid.Columns.Add(CreateTextColumnDefaultWidth("R1最大位移", "MaxDis_P3",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("R1最大压力", "MaxPress_P3",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("R1判定结果", "Result_P3",110));

        grid.Columns.Add(CreateTextColumnDefaultWidth("R2最大位移", "MaxDis_P4",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("R2最大压力", "MaxPress_P4",110));
        grid.Columns.Add(CreateTextColumnDefaultWidth("R2判定结果", "Result_P4",110));
    }
    
    public void ConfigureColumns3头(DataGrid grid)
    {
        grid.Columns.Clear();
        grid.Columns.Add(CreateTextColumnDefaultWidth("序号", "ID",80));
        grid.Columns.Add(CreateTextColumnDefaultWidth("时间", "Time",120));
        grid.Columns.Add(CreateTextColumnDefaultWidth("产品名称", "ProductName",100));
        grid.Columns.Add(CreateTextColumnDefaultWidth("SN", "Barcode", 120));
        
        grid.Columns.Add(CreateTextColumnAutoWidth("最终结果", "Result"));
        grid.Columns.Add(CreateTextColumnAutoWidth("L最大位移", "MaxDis_P1"));
        grid.Columns.Add(CreateTextColumnAutoWidth("L最大压力", "MaxPress_P1"));
        grid.Columns.Add(CreateTextColumnAutoWidth("L判定结果", "Result_P1"));

        grid.Columns.Add(CreateTextColumnAutoWidth("M最大位移", "MaxDis_P2"));
        grid.Columns.Add(CreateTextColumnAutoWidth("M最大压力", "MaxPress_P2"));
        grid.Columns.Add(CreateTextColumnAutoWidth("M判定结果", "Result_P2"));

        grid.Columns.Add(CreateTextColumnAutoWidth("R最大位移", "MaxDis_P3"));
        grid.Columns.Add(CreateTextColumnAutoWidth("R最大压力", "MaxPress_P3"));
        grid.Columns.Add(CreateTextColumnAutoWidth("R判定结果", "Result_P3"));
    }
    
    public void ConfigureColumns2头(DataGrid grid)
    {
        grid.Columns.Clear();
        grid.Columns.Add(CreateTextColumnDefaultWidth("序号", "ID",80));
        grid.Columns.Add(CreateTextColumnDefaultWidth("时间", "Time",150));
        grid.Columns.Add(CreateTextColumnDefaultWidth("产品名称", "ProductName",100));
        grid.Columns.Add(CreateTextColumnDefaultWidth("SN", "Barcode", 120));
        
        
        grid.Columns.Add(CreateTextColumnAutoWidth("最终结果", "Result"));
        grid.Columns.Add(CreateTextColumnAutoWidth("P1最大位移", "MaxDis_P1"));
        grid.Columns.Add(CreateTextColumnAutoWidth("P1最大压力", "MaxPress_P1"));
        grid.Columns.Add(CreateTextColumnAutoWidth("P1判定结果", "Result_P1"));

        grid.Columns.Add(CreateTextColumnAutoWidth("P2最大位移", "MaxDis_P2"));
        grid.Columns.Add(CreateTextColumnAutoWidth("P2最大压力", "MaxPress_P2"));
        grid.Columns.Add(CreateTextColumnAutoWidth("P2判定结果", "Result_P2"));
    }
    
    public void ConfigureColumns1头(DataGrid grid)
    {
        grid.Columns.Clear();
        grid.Columns.Add(CreateTextColumnDefaultWidth("序号", "ID",80));
        grid.Columns.Add(CreateTextColumnDefaultWidth("时间", "Time",120));
        grid.Columns.Add(CreateTextColumnDefaultWidth("产品名称", "ProductName",100));
        grid.Columns.Add(CreateTextColumnDefaultWidth("SN", "Barcode", 120));
        grid.Columns.Add(CreateTextColumnAutoWidth("最终结果", "Result"));
        grid.Columns.Add(CreateTextColumnAutoWidth("P1最大位移", "MaxDis_P1"));
        grid.Columns.Add(CreateTextColumnAutoWidth("P1最大压力", "MaxPress_P1"));
        grid.Columns.Add(CreateTextColumnAutoWidth("P1判定结果", "Result_P1"));
    }

    private DataGridTextColumn CreateTextColumnAutoWidth(string header, string bindingPath, int widthWeight = 1)
    {
        return new DataGridTextColumn
        {
            Header = header,
            Binding = new Binding(bindingPath),
            Width = new DataGridLength(widthWeight, DataGridLengthUnitType.Star),
        };
    }
    
    private DataGridTextColumn CreateTextColumnDefaultWidth(string header, string bindingPath, int widthWeight)
    {
        return new DataGridTextColumn
        {
            Header = header,
            Binding = new Binding(bindingPath),
            Width = new DataGridLength(widthWeight),
        };
    }
}