using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForceScope.Models;
using ForceScope.Services;

namespace ForceScope.ViewModels
{
    /// <summary>
    /// 解耦系数矩阵编辑器ViewModel
    /// </summary>
    public partial class DecouplingMatrixViewModel : ViewModelBase
    {
        private readonly IModbusService? _modbusService;
        private readonly string _desktopPath;
        private readonly string _csvFileName = "解耦系数.csv";

        [ObservableProperty]
        private bool _isBusy = false;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        /// <summary>
        /// 矩阵数据的平铺列表，用于DataGrid绑定
        /// </summary>
        public ObservableCollection<MatrixRowViewModel> MatrixRows { get; } = new();

        public DecouplingMatrixViewModel(IModbusService? modbusService = null)
        {
            _modbusService = modbusService;
            _desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

            // 初始化6行数据
            for (int i = 0; i < 6; i++)
            {
                MatrixRows.Add(new MatrixRowViewModel(i));
            }
        }

        /// <summary>
        /// 创建CSV文件到桌面
        /// </summary>
        [RelayCommand]
        private async Task CreateFileAsync()
        {
            IsBusy = true;
            StatusMessage = "正在创建文件...";

            try
            {
                string filePath = Path.Combine(_desktopPath, _csvFileName);

                // 构建CSV内容（6x6矩阵，默认为单位矩阵）
                var sb = new StringBuilder();
                for (int i = 0; i < 6; i++)
                {
                    for (int j = 0; j < 6; j++)
                    {
                        int value = (i == j) ? 1 : 0; // 单位矩阵
                        sb.Append(value);
                        if (j < 5) sb.Append(",");
                    }
                    sb.AppendLine();
                }

                await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);
                StatusMessage = $"文件创建成功：{filePath}";

                // 将创建的默认值加载到界面
                await LoadFromFileAsync(filePath);
            }
            catch (Exception ex)
            {
                StatusMessage = $"创建文件失败：{ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 从桌面读取CSV文件
        /// </summary>
        [RelayCommand]
        private async Task ReadFileAsync()
        {
            IsBusy = true;
            StatusMessage = "正在读取文件...";

            try
            {
                string filePath = Path.Combine(_desktopPath, _csvFileName);

                if (!File.Exists(filePath))
                {
                    StatusMessage = $"文件不存在：{filePath}";
                    return;
                }

                await LoadFromFileAsync(filePath);
                StatusMessage = $"文件读取成功：{filePath}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"读取文件失败：{ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 将数据写入变送器
        /// </summary>
        [RelayCommand]
        private async Task WriteToDeviceAsync()
        {
            if (_modbusService == null || !_modbusService.IsConnected)
            {
                StatusMessage = "设备未连接，无法写入";
                return;
            }

            IsBusy = true;
            StatusMessage = "正在写入变送器...";

            try
            {
                // 获取当前矩阵数据
                int[,] matrix = new int[6, 6];
                for (int i = 0; i < 6; i++)
                {
                    matrix[i, 0] = MatrixRows[i].Value0;
                    matrix[i, 1] = MatrixRows[i].Value1;
                    matrix[i, 2] = MatrixRows[i].Value2;
                    matrix[i, 3] = MatrixRows[i].Value3;
                    matrix[i, 4] = MatrixRows[i].Value4;
                    matrix[i, 5] = MatrixRows[i].Value5;
                }

                // 调用Modbus服务写入解耦矩阵
                await _modbusService.WriteDecouplingMatrixAsync(matrix);

                StatusMessage = "写入变送器成功";
            }
            catch (Exception ex)
            {
                StatusMessage = $"写入变送器失败：{ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 从变送器读取数据
        /// </summary>
        [RelayCommand]
        private async Task ReadFromDeviceAsync()
        {
            if (_modbusService == null || !_modbusService.IsConnected)
            {
                StatusMessage = "设备未连接，无法读取";
                return;
            }

            IsBusy = true;
            StatusMessage = "正在读取变送器...";

            try
            {
                // 调用Modbus服务读取解耦矩阵
                int[,] matrix = await _modbusService.ReadDecouplingMatrixAsync();

                // 更新界面
                for (int i = 0; i < 6; i++)
                {
                    MatrixRows[i].Value0 = matrix[i, 0];
                    MatrixRows[i].Value1 = matrix[i, 1];
                    MatrixRows[i].Value2 = matrix[i, 2];
                    MatrixRows[i].Value3 = matrix[i, 3];
                    MatrixRows[i].Value4 = matrix[i, 4];
                    MatrixRows[i].Value5 = matrix[i, 5];
                }

                StatusMessage = "读取变送器成功";
            }
            catch (Exception ex)
            {
                StatusMessage = $"读取变送器失败：{ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 恢复出厂设置（恢复为单位矩阵）
        /// </summary>
        [RelayCommand]
        private async Task RestoreFactoryDefaultsAsync()
        {
            var result = MessageBox.Show(
                "确认要恢复出厂设置吗？\n此操作将把解耦系数矩阵恢复为单位矩阵。",
                "确认恢复出厂设置",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            IsBusy = true;
            StatusMessage = "正在恢复出厂设置...";

            try
            {
                // 恢复为单位矩阵
                for (int i = 0; i < 6; i++)
                {
                    for (int j = 0; j < 6; j++)
                    {
                        int value = (i == j) ? 1 : 0;
                        switch (j)
                        {
                            case 0: MatrixRows[i].Value0 = value; break;
                            case 1: MatrixRows[i].Value1 = value; break;
                            case 2: MatrixRows[i].Value2 = value; break;
                            case 3: MatrixRows[i].Value3 = value; break;
                            case 4: MatrixRows[i].Value4 = value; break;
                            case 5: MatrixRows[i].Value5 = value; break;
                        }
                    }
                }

                StatusMessage = "已恢复出厂设置（单位矩阵）";
            }
            catch (Exception ex)
            {
                StatusMessage = $"恢复出厂设置失败：{ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 从文件加载矩阵数据
        /// </summary>
        private async Task LoadFromFileAsync(string filePath)
        {
            string[] lines = await File.ReadAllLinesAsync(filePath, Encoding.UTF8);

            if (lines.Length < 6)
            {
                throw new InvalidDataException("文件格式错误：至少需要6行数据");
            }

            for (int i = 0; i < 6; i++)
            {
                string[] values = lines[i].Split(',');
                if (values.Length < 6)
                {
                    throw new InvalidDataException($"文件格式错误：第{i + 1}行数据不足6列");
                }

                MatrixRows[i].Value0 = int.Parse(values[0].Trim());
                MatrixRows[i].Value1 = int.Parse(values[1].Trim());
                MatrixRows[i].Value2 = int.Parse(values[2].Trim());
                MatrixRows[i].Value3 = int.Parse(values[3].Trim());
                MatrixRows[i].Value4 = int.Parse(values[4].Trim());
                MatrixRows[i].Value5 = int.Parse(values[5].Trim());
            }
        }
    }

    /// <summary>
    /// 矩阵行的ViewModel
    /// </summary>
    public partial class MatrixRowViewModel : ObservableObject
    {
        private readonly int _rowIndex;

        [ObservableProperty]
        private int _value0;

        [ObservableProperty]
        private int _value1;

        [ObservableProperty]
        private int _value2;

        [ObservableProperty]
        private int _value3;

        [ObservableProperty]
        private int _value4;

        [ObservableProperty]
        private int _value5;

        public string RowHeader => $"行 {_rowIndex + 1}";

        public MatrixRowViewModel(int rowIndex)
        {
            _rowIndex = rowIndex;
        }
    }
}
