using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForceScope.Constants;
using ForceScope.Models;
using ForceScope.Services;

namespace ForceScope.ViewModels
{
    public partial class MainViewModel : ViewModelBase
    {
        private readonly IModbusService _modbusService;
        private CancellationTokenSource? _readingCts;
        private volatile bool _isRefreshing = false;
        
        private int _cachedForceDecimalPlaces = 2;
        private int _cachedTorqueDecimalPlaces = 3;

        private readonly double _timeWindowSeconds = AppConstants.DataAcquisition.DefaultTimeWindowSeconds;
        private readonly Queue<double> _forceXData = new();
        private readonly Queue<double> _forceYData = new();
        private readonly Queue<double> _forceZData = new();
        private readonly Queue<double> _torqueXData = new();
        private readonly Queue<double> _torqueYData = new();
        private readonly Queue<double> _torqueZData = new();
        private readonly Queue<double> _mvvXData = new();
        private readonly Queue<double> _mvvYData = new();
        private readonly Queue<double> _mvvZData = new();
        private readonly Queue<double> _mvvMxData = new();
        private readonly Queue<double> _mvvMyData = new();
        private readonly Queue<double> _mvvMzData = new();
        private readonly Queue<double> _timeStamps = new();
        private DateTime _startTime = DateTime.Now;
        
        private double[] _forceXArray = Array.Empty<double>();
        private double[] _forceYArray = Array.Empty<double>();
        private double[] _forceZArray = Array.Empty<double>();
        private double[] _torqueXArray = Array.Empty<double>();
        private double[] _torqueYArray = Array.Empty<double>();
        private double[] _torqueZArray = Array.Empty<double>();
        private double[] _mvvXArray = Array.Empty<double>();
        private double[] _mvvYArray = Array.Empty<double>();
        private double[] _mvvZArray = Array.Empty<double>();
        private double[] _mvvMxArray = Array.Empty<double>();
        private double[] _mvvMyArray = Array.Empty<double>();
        private double[] _mvvMzArray = Array.Empty<double>();
        private double[] _timeArray = Array.Empty<double>();
        
        // 数据缓冲区 - 后台线程写入，UI线程读取
        private volatile bool _hasNewData = false;
        private readonly object _dataBufferLock = new();
        private double[] _bufferedValues = new double[6];
        private double[] _bufferedMvvValues = new double[6];
        private bool _renderingAttached = false;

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
            
            // 分离帧同步
            _ = Application.Current.Dispatcher.BeginInvoke(new Action(DetachRendering));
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

            var forceData = await _modbusService.ReadHoldingRegistersAsync(
                AppConstants.SensorRegisters.ForceDataStartAddress, 
                AppConstants.SensorRegisters.ForceDataRegisterCount);
            
            var mvvData = await _modbusService.ReadHoldingRegistersAsync(
                AppConstants.SensorRegisters.MvVDataStartAddress, 
                AppConstants.SensorRegisters.MvVDataRegisterCount);

            int forceDecimalPlaces = _cachedForceDecimalPlaces;
            int torqueDecimalPlaces = _cachedTorqueDecimalPlaces;
            double forceDivisor = Math.Pow(10, forceDecimalPlaces);
            double torqueDivisor = Math.Pow(10, torqueDecimalPlaces);

            // 写入缓冲区（后台线程）
            lock (_dataBufferLock)
            {
                for (int i = 0; i < 6; i++)
                {
                    int rawValue = (int)((forceData[i * 2] << 16) | forceData[i * 2 + 1]);
                    int rawMvV = (int)((mvvData[i * 2] << 16) | mvvData[i * 2 + 1]);
                    double divisor = i < 3 ? forceDivisor : torqueDivisor;
                    _bufferedValues[i] = rawValue / divisor;
                    _bufferedMvvValues[i] = rawMvV;
                }
                _hasNewData = true;
            }
            
            // 确保帧同步已启动
            if (!_renderingAttached)
            {
                _ = Application.Current.Dispatcher.BeginInvoke(new Action(AttachRendering));
            }
        }
        
        private void AttachRendering()
        {
            if (!_renderingAttached)
            {
                CompositionTarget.Rendering += OnRendering;
                _renderingAttached = true;
            }
        }
        
        private void DetachRendering()
        {
            if (_renderingAttached)
            {
                CompositionTarget.Rendering -= OnRendering;
                _renderingAttached = false;
            }
        }
        
        private void OnRendering(object? sender, EventArgs e)
        {
            if (!_hasNewData) return;
            
            double[] values;
            double[] mvvValues;
            
            lock (_dataBufferLock)
            {
                if (!_hasNewData) return;
                values = (double[])_bufferedValues.Clone();
                mvvValues = (double[])_bufferedMvvValues.Clone();
                _hasNewData = false;
            }
            
            for (int i = 0; i < 6; i++)
            {
                SensorChannels[i].UpdateValues(values[i], mvvValues[i]);
            }
            LastErrorMessage = string.Empty;
            UpdateChartData();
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
            _timeStamps.Enqueue(elapsedSeconds);

            // 添加力值数据
            _forceXData.Enqueue(SensorChannels[0].Value);
            _forceYData.Enqueue(SensorChannels[1].Value);
            _forceZData.Enqueue(SensorChannels[2].Value);

            // 添加扭矩数据
            _torqueXData.Enqueue(SensorChannels[3].Value);
            _torqueYData.Enqueue(SensorChannels[4].Value);
            _torqueZData.Enqueue(SensorChannels[5].Value);

            // 添加mV/V数据
            _mvvXData.Enqueue(SensorChannels[0].MvPerV);
            _mvvYData.Enqueue(SensorChannels[1].MvPerV);
            _mvvZData.Enqueue(SensorChannels[2].MvPerV);
            _mvvMxData.Enqueue(SensorChannels[3].MvPerV);
            _mvvMyData.Enqueue(SensorChannels[4].MvPerV);
            _mvvMzData.Enqueue(SensorChannels[5].MvPerV);

            // 按时间窗口移除过期数据（Queue.Dequeue是O(1)操作）
            double cutoffTime = elapsedSeconds - _timeWindowSeconds;
            while (_timeStamps.Count > 0 && _timeStamps.Peek() < cutoffTime)
            {
                _timeStamps.Dequeue();
                _forceXData.Dequeue();
                _forceYData.Dequeue();
                _forceZData.Dequeue();
                _torqueXData.Dequeue();
                _torqueYData.Dequeue();
                _torqueZData.Dequeue();
                _mvvXData.Dequeue();
                _mvvYData.Dequeue();
                _mvvZData.Dequeue();
                _mvvMxData.Dequeue();
                _mvvMyData.Dequeue();
                _mvvMzData.Dequeue();
            }

            // 更新预分配数组（避免每次创建新列表）
            UpdateCachedArrays();

            // 触发图表更新事件
            ChartsUpdated?.Invoke(this, EventArgs.Empty);
        }
        
        private void UpdateCachedArrays()
        {
            int count = _timeStamps.Count;
            
            // 仅当大小变化时重新分配数组
            if (_timeArray.Length != count)
            {
                _timeArray = new double[count];
                _forceXArray = new double[count];
                _forceYArray = new double[count];
                _forceZArray = new double[count];
                _torqueXArray = new double[count];
                _torqueYArray = new double[count];
                _torqueZArray = new double[count];
                _mvvXArray = new double[count];
                _mvvYArray = new double[count];
                _mvvZArray = new double[count];
                _mvvMxArray = new double[count];
                _mvvMyArray = new double[count];
                _mvvMzArray = new double[count];
            }
            
            // 复制数据到数组
            _timeStamps.CopyTo(_timeArray, 0);
            _forceXData.CopyTo(_forceXArray, 0);
            _forceYData.CopyTo(_forceYArray, 0);
            _forceZData.CopyTo(_forceZArray, 0);
            _torqueXData.CopyTo(_torqueXArray, 0);
            _torqueYData.CopyTo(_torqueYArray, 0);
            _torqueZData.CopyTo(_torqueZArray, 0);
            _mvvXData.CopyTo(_mvvXArray, 0);
            _mvvYData.CopyTo(_mvvYArray, 0);
            _mvvZData.CopyTo(_mvvZArray, 0);
            _mvvMxData.CopyTo(_mvvMxArray, 0);
            _mvvMyData.CopyTo(_mvvMyArray, 0);
            _mvvMzData.CopyTo(_mvvMzArray, 0);
        }

        /// <summary>
        /// 获取力值图表数据（用于UI绑定）- 返回预缓存的数组引用
        /// </summary>
        public (double[] time, double[] fx, double[] fy, double[] fz) GetForceChartDataArrays()
        {
            return (_timeArray, _forceXArray, _forceYArray, _forceZArray);
        }

        /// <summary>
        /// 获取扭矩图表数据（用于UI绑定）- 返回预缓存的数组引用
        /// </summary>
        public (double[] time, double[] mx, double[] my, double[] mz) GetTorqueChartDataArrays()
        {
            return (_timeArray, _torqueXArray, _torqueYArray, _torqueZArray);
        }

        /// <summary>
        /// 获取mV/V图表数据（用于UI绑定）- 返回预缓存的数组引用
        /// </summary>
        public (double[] time, double[] fx, double[] fy, double[] fz, double[] mx, double[] my, double[] mz) GetMvVChartDataArrays()
        {
            return (_timeArray, _mvvXArray, _mvvYArray, _mvvZArray, _mvvMxArray, _mvvMyArray, _mvvMzArray);
        }

        #endregion
    }
}