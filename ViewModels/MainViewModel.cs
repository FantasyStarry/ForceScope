using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using ForceScope.Commands;
using ForceScope.Models;
using ForceScope.Services;
using ScottPlot;

namespace ForceScope.ViewModels
{
    /// <summary>
    /// 主窗口ViewModel
    /// </summary>
    public class MainViewModel : ViewModelBase
    {
        private readonly IModbusService _modbusService;
        private CancellationTokenSource? _readingCts;
        private volatile bool _isRefreshing = false;
        
        // 缓存小数点配置，减少重复读取
        private int _cachedForceDecimalPlaces = 2;
        private int _cachedTorqueDecimalPlaces = 3;

        // 图表数据缓存
        private readonly double _timeWindowSeconds = 5.0; // 显示最近10秒的数据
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

        private string _selectedPort = "COM1";
        public string SelectedPort
        {
            get => _selectedPort;
            set => SetProperty(ref _selectedPort, value);
        }

        private int _selectedBaudRate = 9600;
        public int SelectedBaudRate
        {
            get => _selectedBaudRate;
            set => SetProperty(ref _selectedBaudRate, value);
        }

        private int _selectedDataBits = 8;
        public int SelectedDataBits
        {
            get => _selectedDataBits;
            set => SetProperty(ref _selectedDataBits, value);
        }

        private StopBits _selectedStopBits = StopBits.One;
        public StopBits SelectedStopBits
        {
            get => _selectedStopBits;
            set => SetProperty(ref _selectedStopBits, value);
        }

        private Parity _selectedParity = Parity.None;
        public Parity SelectedParity
        {
            get => _selectedParity;
            set => SetProperty(ref _selectedParity, value);
        }

        private byte _slaveAddress = 1;
        public byte SlaveAddress
        {
            get => _slaveAddress;
            set => SetProperty(ref _slaveAddress, value);
        }

        private ConnectionStatus _connectionStatus = ConnectionStatus.Disconnected;
        public ConnectionStatus ConnectionStatus
        {
            get => _connectionStatus;
            set
            {
                if (SetProperty(ref _connectionStatus, value))
                {
                    OnPropertyChanged(nameof(ConnectionStatusText));
                    OnPropertyChanged(nameof(IsConnected));
                    OnPropertyChanged(nameof(IsDisconnected));
                    
                    // 更新命令状态
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        (ConnectCommand as RelayCommand)?.RaiseCanExecuteChanged();
                        (DisconnectCommand as RelayCommand)?.RaiseCanExecuteChanged();
                    });
                }
            }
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

        private bool _isDataRefreshEnabled = true;
        public bool IsDataRefreshEnabled
        {
            get => _isDataRefreshEnabled;
            set => SetProperty(ref _isDataRefreshEnabled, value);
        }

        private int _refreshInterval = 50;
        public int RefreshInterval
        {
            get => _refreshInterval;
            set
            {
                if (SetProperty(ref _refreshInterval, Math.Max(10, value)))
                {
                    RestartDataRefreshTimer();
                }
            }
        }

        private string _lastErrorMessage = string.Empty;
        public string LastErrorMessage
        {
            get => _lastErrorMessage;
            set => SetProperty(ref _lastErrorMessage, value);
        }

        // 图表相关属性
        public Plot ForcePlot { get; private set; } = null!;
        public Plot TorquePlot { get; private set; } = null!;
        public Plot MvVPlot { get; private set; } = null!;

        // 图表刷新事件
        public event EventHandler? ChartsUpdated;

        #endregion

        #region Commands

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand RefreshPortsCommand { get; }

        #endregion

        public MainViewModel()
        {
            _modbusService = new ModbusService();
            _modbusService.ConnectionStatusChanged += OnConnectionStatusChanged;

            // 初始化可用选项
            AvailablePorts = new ObservableCollection<string>();
            BaudRates = new ObservableCollection<int> { 2400, 4800, 9600, 19200, 38400, 57600, 115200 };
            DataBitsList = new ObservableCollection<int> { 5, 6, 7, 8 };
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

            // 初始化命令
            ConnectCommand = new RelayCommand(
                async _ => await ConnectAsync(),
                _ => ConnectionStatus == ConnectionStatus.Disconnected);

            DisconnectCommand = new RelayCommand(
                async _ => await DisconnectAsync(),
                _ => ConnectionStatus == ConnectionStatus.Connected);

            RefreshPortsCommand = new RelayCommand(_ => RefreshPorts());

            // 初始化传感器通道数据
            SensorChannels = new ObservableCollection<SensorChannelData>
            {
                new SensorChannelData { ChannelName = "Fx", Unit = "N", LAddress = 2560, MvVLAddress = 2760 },
                new SensorChannelData { ChannelName = "Fy", Unit = "N", LAddress = 2562, MvVLAddress = 2762 },
                new SensorChannelData { ChannelName = "Fz", Unit = "N", LAddress = 2564, MvVLAddress = 2764 },
                new SensorChannelData { ChannelName = "Mx", Unit = "N·m", LAddress = 2566, MvVLAddress = 2766 },
                new SensorChannelData { ChannelName = "My", Unit = "N·m", LAddress = 2568, MvVLAddress = 2768 },
                new SensorChannelData { ChannelName = "Mz", Unit = "N·m", LAddress = 2570, MvVLAddress = 2770 }
            };

            // 刷新串口列表
            RefreshPorts();

            // 初始化图表
            InitializeCharts();
        }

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
                        await Task.Delay(10, cts.Token);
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
                            await Task.Delay(100, cts.Token);
                        }
                    }
                    finally
                    {
                        _isRefreshing = false;
                    }

                    // 刷新间隔
                    await Task.Delay(_refreshInterval, cts.Token);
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
                // 读取小数点配置 (力值小数点地址1568, 扭矩小数点地址1570)
                var decimalData = await _modbusService.ReadHoldingRegistersAsync(1568, 4);
                _cachedForceDecimalPlaces = (int)decimalData[0];
                _cachedTorqueDecimalPlaces = (int)decimalData[2];
                System.Diagnostics.Debug.WriteLine($"小数点配置: 力值={_cachedForceDecimalPlaces}, 扭矩={_cachedTorqueDecimalPlaces}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"读取小数点配置失败: {ex.Message}");
                // 使用默认值
                _cachedForceDecimalPlaces = 2;
                _cachedTorqueDecimalPlaces = 3;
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
            var forceData = await _modbusService.ReadHoldingRegistersAsync(2560, 12);
            
            // 两次读取之间短暂延迟，给设备处理时间
            await Task.Delay(5);
            
            // 读取mV/V数据
            var mvvData = await _modbusService.ReadHoldingRegistersAsync(2760, 12);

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

        private void InitializeCharts()
        {
            // 初始化力值曲线图
            ForcePlot = new Plot();
            ForcePlot.Title("实时力值曲线 (N)");
            ForcePlot.XLabel("时间 (s)");
            ForcePlot.YLabel("力值 (N)");
            ForcePlot.Legend.IsVisible = true;
            ForcePlot.Legend.Alignment = Alignment.UpperRight;

            // 初始化扭矩曲线图
            TorquePlot = new Plot();
            TorquePlot.Title("实时扭矩曲线 (N·m)");
            TorquePlot.XLabel("时间 (s)");
            TorquePlot.YLabel("扭矩 (N·m)");
            TorquePlot.Legend.IsVisible = true;
            TorquePlot.Legend.Alignment = Alignment.UpperRight;

            // 初始化mV/V曲线图
            MvVPlot = new Plot();
            MvVPlot.Title("实时mV/V曲线");
            MvVPlot.XLabel("时间 (s)");
            MvVPlot.YLabel("原始值 (mV/V)");
            MvVPlot.Legend.IsVisible = true;
            MvVPlot.Legend.Alignment = Alignment.UpperRight;
        }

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

        public void UpdatePlotControls(ScottPlot.WPF.WpfPlot forceControl, ScottPlot.WPF.WpfPlot torqueControl, ScottPlot.WPF.WpfPlot mvvControl)
        {
            // 更新力值图表控件
            forceControl.Plot.Clear();
            forceControl.Plot.Title("实时力值曲线 (N)");
            forceControl.Plot.XLabel("时间 (s)");
            forceControl.Plot.YLabel("力值 (N)");

            if (_timeStamps.Count > 0)
            {
                var fxScatter = forceControl.Plot.Add.Scatter(_timeStamps.ToArray(), _forceXData.ToArray());
                fxScatter.LegendText = "Fx";
                fxScatter.Color = ScottPlot.Color.FromHex("#FF6B6B");
                fxScatter.LineWidth = 2;

                var fyScatter = forceControl.Plot.Add.Scatter(_timeStamps.ToArray(), _forceYData.ToArray());
                fyScatter.LegendText = "Fy";
                fyScatter.Color = ScottPlot.Color.FromHex("#4ECDC4");
                fyScatter.LineWidth = 2;

                var fzScatter = forceControl.Plot.Add.Scatter(_timeStamps.ToArray(), _forceZData.ToArray());
                fzScatter.LegendText = "Fz";
                fzScatter.Color = ScottPlot.Color.FromHex("#95E1D3");
                fzScatter.LineWidth = 2;

                forceControl.Plot.ShowLegend(Alignment.UpperRight);
            }

            forceControl.Plot.Axes.AutoScale();
            forceControl.Refresh();

            // 更新扭矩图表控件
            torqueControl.Plot.Clear();
            torqueControl.Plot.Title("实时扭矩曲线 (N·m)");
            torqueControl.Plot.XLabel("时间 (s)");
            torqueControl.Plot.YLabel("扭矩 (N·m)");

            if (_timeStamps.Count > 0)
            {
                var mxScatter = torqueControl.Plot.Add.Scatter(_timeStamps.ToArray(), _torqueXData.ToArray());
                mxScatter.LegendText = "Mx";
                mxScatter.Color = ScottPlot.Color.FromHex("#FFD93D");
                mxScatter.LineWidth = 2;

                var myScatter = torqueControl.Plot.Add.Scatter(_timeStamps.ToArray(), _torqueYData.ToArray());
                myScatter.LegendText = "My";
                myScatter.Color = ScottPlot.Color.FromHex("#6BCB77");
                myScatter.LineWidth = 2;

                var mzScatter = torqueControl.Plot.Add.Scatter(_timeStamps.ToArray(), _torqueZData.ToArray());
                mzScatter.LegendText = "Mz";
                mzScatter.Color = ScottPlot.Color.FromHex("#4D96FF");
                mzScatter.LineWidth = 2;

                torqueControl.Plot.ShowLegend(Alignment.UpperRight);
            }

            torqueControl.Plot.Axes.AutoScale();
            torqueControl.Refresh();

            // 更新mV/V图表控件
            mvvControl.Plot.Clear();
            mvvControl.Plot.Title("实时mV/V曲线");
            mvvControl.Plot.XLabel("时间 (s)");
            mvvControl.Plot.YLabel("原始值 (mV/V)");

            if (_timeStamps.Count > 0)
            {
                var mvvXScatter = mvvControl.Plot.Add.Scatter(_timeStamps.ToArray(), _mvvXData.ToArray());
                mvvXScatter.LegendText = "Fx mV/V";
                mvvXScatter.Color = ScottPlot.Color.FromHex("#FF6B6B");
                mvvXScatter.LineWidth = 2;

                var mvvYScatter = mvvControl.Plot.Add.Scatter(_timeStamps.ToArray(), _mvvYData.ToArray());
                mvvYScatter.LegendText = "Fy mV/V";
                mvvYScatter.Color = ScottPlot.Color.FromHex("#4ECDC4");
                mvvYScatter.LineWidth = 2;

                var mvvZScatter = mvvControl.Plot.Add.Scatter(_timeStamps.ToArray(), _mvvZData.ToArray());
                mvvZScatter.LegendText = "Fz mV/V";
                mvvZScatter.Color = ScottPlot.Color.FromHex("#95E1D3");
                mvvZScatter.LineWidth = 2;

                var mvvMxScatter = mvvControl.Plot.Add.Scatter(_timeStamps.ToArray(), _mvvMxData.ToArray());
                mvvMxScatter.LegendText = "Mx mV/V";
                mvvMxScatter.Color = ScottPlot.Color.FromHex("#FFD93D");
                mvvMxScatter.LineWidth = 2;

                var mvvMyScatter = mvvControl.Plot.Add.Scatter(_timeStamps.ToArray(), _mvvMyData.ToArray());
                mvvMyScatter.LegendText = "My mV/V";
                mvvMyScatter.Color = ScottPlot.Color.FromHex("#6BCB77");
                mvvMyScatter.LineWidth = 2;

                var mvvMzScatter = mvvControl.Plot.Add.Scatter(_timeStamps.ToArray(), _mvvMzData.ToArray());
                mvvMzScatter.LegendText = "Mz mV/V";
                mvvMzScatter.Color = ScottPlot.Color.FromHex("#4D96FF");
                mvvMzScatter.LineWidth = 2;

                mvvControl.Plot.ShowLegend(Alignment.UpperRight);
            }

            mvvControl.Plot.Axes.AutoScale();
            mvvControl.Refresh();
        }
    }
}