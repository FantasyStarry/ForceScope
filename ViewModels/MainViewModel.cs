using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForceScope.Constants;
using ForceScope.Models;
using ForceScope.Services;

namespace ForceScope.ViewModels
{
    /// <summary>
    /// 主窗口ViewModel
    /// 使用 CommunityToolkit.Mvvm 的特性和命令系统
    /// </summary>
    public partial class MainViewModel : ViewModelBase
    {
        private readonly IModbusService _modbusService;
        private CancellationTokenSource? _readingCts;
        private volatile bool _isRefreshing = false;
        
        // 缓存小数点配置，减少重复读取
        private int _cachedForceDecimalPlaces = 2;
        private int _cachedTorqueDecimalPlaces = 3;

        // 图表数据缓存
        private readonly double _timeWindowSeconds = AppConstants.DataAcquisition.DefaultTimeWindowSeconds;
        private readonly List<double> _forceXData = new();
        private readonly List<double> _forceYData = new();
        private readonly List<double> _forceZData = new();
        private readonly List<double> _torqueXData = new();
        private readonly List<double> _torqueYData = new();
        private readonly List<double> _torqueZData = new();
        private readonly List<double> _mvvXData = new();
        private readonly List<double> _mvvYData = new();
        private readonly List<double> _mvvZData = new();
        private readonly List<double> _mvvMxData = new();
        private readonly List<double> _mvvMyData = new();
        private readonly List<double> _mvvMzData = new();
        private readonly List<double> _timeStamps = new();
        private DateTime _startTime = DateTime.Now;

        #region Properties

        [ObservableProperty]
        private string _selectedPort = "COM1";

        [ObservableProperty]
        private int _selectedBaudRate = AppConstants.SerialPortDefaults.DefaultBaudRate;

        [ObservableProperty]
        private int _selectedDataBits = AppConstants.SerialPortDefaults.DefaultDataBits;

        [ObservableProperty]
        private StopBits _selectedStopBits = StopBits.One;

        [ObservableProperty]
        private Parity _selectedParity = Parity.None;

        [ObservableProperty]
        private byte _slaveAddress = AppConstants.Modbus.DefaultSlaveAddress;

        [ObservableProperty]
        private ConnectionStatus _connectionStatus = ConnectionStatus.Disconnected;

        partial void OnConnectionStatusChanged(ConnectionStatus value)
        {
            OnPropertyChanged(nameof(ConnectionStatusText));
            OnPropertyChanged(nameof(IsConnected));
            OnPropertyChanged(nameof(IsDisconnected));
            
            // 通知命令重新评估 CanExecute
            ConnectCommand.NotifyCanExecuteChanged();
            DisconnectCommand.NotifyCanExecuteChanged();
        }

        public string ConnectionStatusText => ConnectionStatus switch
        {
            ConnectionStatus.Disconnected => "未连接",
            ConnectionStatus.Connecting => "连接中...",
            ConnectionStatus.Connected => "已连接",
            ConnectionStatus.Error => "连接错误",
            _ => "未知状态"
        };

        public bool IsConnected => ConnectionStatus == ConnectionStatus.Connected;
        public bool IsDisconnected => ConnectionStatus == ConnectionStatus.Disconnected;

        public ObservableCollection<string> AvailablePorts { get; }
        public ObservableCollection<int> BaudRates { get; }
        public ObservableCollection<int> DataBitsList { get; }
        public ObservableCollection<StopBits> StopBitsList { get; }
        public ObservableCollection<Parity> ParityList { get; }
        
        public ObservableCollection<SensorChannelData> SensorChannels { get; }

        [ObservableProperty]
        private bool _isDataRefreshEnabled = true;

        [ObservableProperty]
        private int _refreshInterval = AppConstants.DataAcquisition.DefaultRefreshIntervalMs;

        partial void OnRefreshIntervalChanged(int value)
        {
            RestartDataRefreshTimer();
        }

        [ObservableProperty]
        private string _lastErrorMessage = string.Empty;

        // 图表刷新事件
        public event EventHandler? ChartsUpdated;

        #endregion

        #region Commands - 使用 MVVM Toolkit 的 RelayCommand

        // CommunityToolkit.Mvvm 会自动生成以下命令：
        // [RelayCommand] 特性会生成 ConnectCommand
        // [RelayCommand(CanExecute = nameof(CanConnect))] 特性会生成带 CanExecute 的命令

        #endregion

        public MainViewModel()
        {
            _modbusService = new ModbusService();
            _modbusService.ConnectionStatusChanged += OnConnectionStatusChanged;

            // 初始化可用选项
            AvailablePorts = new ObservableCollection<string>();
            BaudRates = new ObservableCollection<int>(AppConstants.SerialPortDefaults.BaudRates);
            DataBitsList = new ObservableCollection<int>(AppConstants.SerialPortDefaults.DataBits);
            StopBitsList = new ObservableCollection<StopBits> 
            { 
                StopBits.One, 
                StopBits.OnePointFive, 
                StopBits.Two 
            };
            ParityList = new ObservableCollection<Parity> 
            { 
                Parity.None, 
                Parity.Odd, 
                Parity.Even, 
                Parity.Mark, 
                Parity.Space 
            };

            // 初始化传感器通道数据
            SensorChannels = new ObservableCollection<SensorChannelData>
            {
                new SensorChannelData { ChannelName = "Fx", Unit = "N", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress },
                new SensorChannelData { ChannelName = "Fy", Unit = "N", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 2, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 2 },
                new SensorChannelData { ChannelName = "Fz", Unit = "N", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 4, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 4 },
                new SensorChannelData { ChannelName = "Mx", Unit = "N·m", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 6, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 6 },
                new SensorChannelData { ChannelName = "My", Unit = "N·m", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 8, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 8 },
                new SensorChannelData { ChannelName = "Mz", Unit = "N·m", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 10, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 10 }
            };

            // 刷新串口列表
            RefreshPorts();
        }

        #region Command Methods

        /// <summary>
        /// 刷新串口列表
        /// </summary>
        [RelayCommand]
        private void RefreshPorts()
        {
            AvailablePorts.Clear();
            var ports = SerialPort.GetPortNames();
            foreach (var port in ports)
            {
                AvailablePorts.Add(port);
            }

            if (AvailablePorts.Count > 0 && !AvailablePorts.Contains(SelectedPort))
            {
                SelectedPort = AvailablePorts[0];
            }
        }

        /// <summary>
        /// 连接设备
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanConnect))]
        private async Task ConnectAsync()
        {
            try
            {
                var config = new SerialPortConfig
                {
                    PortName = SelectedPort,
                    BaudRate = SelectedBaudRate,
                    DataBits = SelectedDataBits,
                    StopBits = SelectedStopBits,
                    Parity = SelectedParity,
                    SlaveAddress = SlaveAddress
                };

                var result = await _modbusService.ConnectAsync(config);
                if (!result)
                {
                    MessageBox.Show("连接失败，请检查串口参数和设备连接状态。", "连接错误", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else
                {
                    // 连接成功后读取小数点配置（只读一次）
                    await LoadDecimalConfigAsync();
                    // 重置时间戳和数据
                    ResetChartData();
                    // 启动数据刷新定时器
                    StartDataRefreshTimer();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"连接异常: {ex.Message}", "错误", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 是否可以连接
        /// </summary>
        private bool CanConnect() => ConnectionStatus == ConnectionStatus.Disconnected;

        /// <summary>
        /// 断开连接
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanDisconnect))]
        private async Task DisconnectAsync()
        {
            try
            {
                // 先停止数据刷新定时器
                StopDataRefreshTimer();
                
                // 断开连接
                await _modbusService.DisconnectAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"断开连接异常: {ex.Message}", "错误", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 是否可以断开连接
        /// </summary>
        private bool CanDisconnect() => ConnectionStatus == ConnectionStatus.Connected;

        #endregion

        #region Connection Status Handling

        private void OnConnectionStatusChanged(object? sender, ConnectionStatus status)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ConnectionStatus = status;
                
                // 如果连接断开，停止数据刷新
                if (status != ConnectionStatus.Connected)
                {
                    StopDataRefreshTimer();
                }
            });
        }

        #endregion

        #region Data Refresh

        private void StartDataRefreshTimer()
        {
            StopDataRefreshTimer();
            _isRefreshing = false;

            _readingCts = new CancellationTokenSource();
            var cts = _readingCts;

            Task.Run(async () =>
            {
                while (!cts.IsCancellationRequested)
                {
                    // 防止重入
                    if (_isRefreshing)
                    {
                        await Task.Delay(AppConstants.DataAcquisition.ReentrancePreventionDelayMs, cts.Token);
                        continue;
                    }

                    _isRefreshing = true;
                    try
                    {
                        await RefreshSensorDataAsync();
                    }
                    catch (OperationCanceledException)
                    {
                        // 取消操作，正常退出
                        break;
                    }
                    catch (Exception ex)
                    {
                        if (!cts.IsCancellationRequested)
                        {
                            await Application.Current.Dispatcher.InvokeAsync(() =>
                            {
                                LastErrorMessage = $"数据读取错误: {ex.Message}";
                            });
                            System.Diagnostics.Debug.WriteLine($"数据读取错误: {ex.Message}");
                            // 错误后等待再重试
                            await Task.Delay(AppConstants.DataAcquisition.ErrorRetryWaitTimeMs, cts.Token);
                        }
                    }
                    finally
                    {
                        _isRefreshing = false;
                    }

                    // 刷新间隔
                    await Task.Delay(RefreshInterval, cts.Token);
                }
            }, cts.Token);
        }

        private void StopDataRefreshTimer()
        {
            _readingCts?.Cancel();
            _readingCts?.Dispose();
            _readingCts = null;
            _isRefreshing = false;
        }

        private async Task LoadDecimalConfigAsync()
        {
            try
            {
                // 读取小数点配置
                var decimalData = await _modbusService.ReadHoldingRegistersAsync(
                    AppConstants.SensorRegisters.ForceDecimalAddress, 
                    AppConstants.SensorRegisters.DecimalConfigRegisterCount);
                _cachedForceDecimalPlaces = (int)decimalData[0];
                _cachedTorqueDecimalPlaces = (int)decimalData[2];
                System.Diagnostics.Debug.WriteLine($"小数点配置: 力值={_cachedForceDecimalPlaces}, 扭矩={_cachedTorqueDecimalPlaces}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取小数点配置失败: {ex.Message}");
                // 使用默认值
                _cachedForceDecimalPlaces = AppConstants.DefaultConfig.ForceDecimalPlaces;
                _cachedTorqueDecimalPlaces = AppConstants.DefaultConfig.TorqueDecimalPlaces;
            }
        }

        private void RestartDataRefreshTimer()
        {
            if (_readingCts != null && ConnectionStatus == ConnectionStatus.Connected)
            {
                StopDataRefreshTimer();
                StartDataRefreshTimer();
            }
        }

        private async Task RefreshSensorDataAsync()
        {
            if (!IsDataRefreshEnabled || !_modbusService.IsConnected)
                return;

            // 读取力值数据
            var forceData = await _modbusService.ReadHoldingRegistersAsync(
                AppConstants.SensorRegisters.ForceDataStartAddress, 
                AppConstants.SensorRegisters.ForceDataRegisterCount);
            
            // 两次读取之间短暂延迟，给设备处理时间
            await Task.Delay(AppConstants.Modbus.DefaultReadDelayMs);
            
            // 读取mV/V数据
            var mvvData = await _modbusService.ReadHoldingRegistersAsync(
                AppConstants.SensorRegisters.MvVDataStartAddress, 
                AppConstants.SensorRegisters.MvVDataRegisterCount);

            int forceDecimalPlaces = _cachedForceDecimalPlaces;
            int torqueDecimalPlaces = _cachedTorqueDecimalPlaces;

            // 批量更新UI，使用Normal优先级提高响应
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                for (int i = 0; i < 6; i++)
                {
                    int rawValue = (int)((forceData[i * 2] << 16) | forceData[i * 2 + 1]);
                    int rawMvV = (int)((mvvData[i * 2] << 16) | mvvData[i * 2 + 1]);

                    int decimalPlaces = i < 3 ? forceDecimalPlaces : torqueDecimalPlaces;
                    double divisor = Math.Pow(10, decimalPlaces);

                    SensorChannels[i].Value = rawValue / divisor;
                    SensorChannels[i].MvPerV = rawMvV;
                }
                LastErrorMessage = string.Empty;

                // 更新图表数据
                UpdateChartData();
            }, System.Windows.Threading.DispatcherPriority.Normal);
        }

        #endregion

        #region Chart Data Management



        private void ResetChartData()
        {
            _forceXData.Clear();
            _forceYData.Clear();
            _forceZData.Clear();
            _torqueXData.Clear();
            _torqueYData.Clear();
            _torqueZData.Clear();
            _mvvXData.Clear();
            _mvvYData.Clear();
            _mvvZData.Clear();
            _mvvMxData.Clear();
            _mvvMyData.Clear();
            _mvvMzData.Clear();
            _timeStamps.Clear();
            _startTime = DateTime.Now;
        }

        private void UpdateChartData()
        {
            // 添加时间戳
            double elapsedSeconds = (DateTime.Now - _startTime).TotalSeconds;
            _timeStamps.Add(elapsedSeconds);

            // 添加力值数据
            _forceXData.Add(SensorChannels[0].Value);
            _forceYData.Add(SensorChannels[1].Value);
            _forceZData.Add(SensorChannels[2].Value);

            // 添加扭矩数据
            _torqueXData.Add(SensorChannels[3].Value);
            _torqueYData.Add(SensorChannels[4].Value);
            _torqueZData.Add(SensorChannels[5].Value);

            // 添加mV/V数据
            _mvvXData.Add(SensorChannels[0].MvPerV);
            _mvvYData.Add(SensorChannels[1].MvPerV);
            _mvvZData.Add(SensorChannels[2].MvPerV);
            _mvvMxData.Add(SensorChannels[3].MvPerV);
            _mvvMyData.Add(SensorChannels[4].MvPerV);
            _mvvMzData.Add(SensorChannels[5].MvPerV);

            // 按时间窗口移除过期数据（只保留最近N秒的数据）
            double cutoffTime = elapsedSeconds - _timeWindowSeconds;
            while (_timeStamps.Count > 0 && _timeStamps[0] < cutoffTime)
            {
                _timeStamps.RemoveAt(0);
                _forceXData.RemoveAt(0);
                _forceYData.RemoveAt(0);
                _forceZData.RemoveAt(0);
                _torqueXData.RemoveAt(0);
                _torqueYData.RemoveAt(0);
                _torqueZData.RemoveAt(0);
                _mvvXData.RemoveAt(0);
                _mvvYData.RemoveAt(0);
                _mvvZData.RemoveAt(0);
                _mvvMxData.RemoveAt(0);
                _mvvMyData.RemoveAt(0);
                _mvvMzData.RemoveAt(0);
            }

            // 触发图表更新事件
            ChartsUpdated?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// 获取力值图表数据（用于UI绑定）
        /// </summary>
        public List<(double x, double y)>[] GetForceChartData()
        {
            return new[]
            {
                _timeStamps.Zip(_forceXData, (x, y) => (x, y)).ToList(),
                _timeStamps.Zip(_forceYData, (x, y) => (x, y)).ToList(),
                _timeStamps.Zip(_forceZData, (x, y) => (x, y)).ToList()
            };
        }

        /// <summary>
        /// 获取扭矩图表数据（用于UI绑定）
        /// </summary>
        public List<(double x, double y)>[] GetTorqueChartData()
        {
            return new[]
            {
                _timeStamps.Zip(_torqueXData, (x, y) => (x, y)).ToList(),
                _timeStamps.Zip(_torqueYData, (x, y) => (x, y)).ToList(),
                _timeStamps.Zip(_torqueZData, (x, y) => (x, y)).ToList()
            };
        }

        /// <summary>
        /// 获取mV/V图表数据（用于UI绑定）
        /// </summary>
        public List<(double x, double y)>[] GetMvVChartData()
        {
            return new[]
            {
                _timeStamps.Zip(_mvvXData, (x, y) => (x, y)).ToList(),
                _timeStamps.Zip(_mvvYData, (x, y) => (x, y)).ToList(),
                _timeStamps.Zip(_mvvZData, (x, y) => (x, y)).ToList(),
                _timeStamps.Zip(_mvvMxData, (x, y) => (x, y)).ToList(),
                _timeStamps.Zip(_mvvMyData, (x, y) => (x, y)).ToList(),
                _timeStamps.Zip(_mvvMzData, (x, y) => (x, y)).ToList()
            };
        }

        #endregion
    }
}