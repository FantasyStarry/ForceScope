using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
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

        [ObservableProperty]
        private int _refreshInterval = 50; // 优化为50ms以提升响应速度

        partial void OnRefreshIntervalChanged(int value)
        {
            RestartDataRefreshTimer();
        }

        #region Sub ViewModels

        public ConnectionViewModel ConnectionViewModel { get; }
        public ChartViewModel ChartViewModel { get; }
        public DataDisplayViewModel DataDisplayViewModel { get; }
        public ConfigViewModel ConfigViewModel { get; }

        #endregion

        public MainViewModel()
        {
            _modbusService = new ModbusService();

            // 创建子 ViewModel
            ConnectionViewModel = new ConnectionViewModel(_modbusService);
            ChartViewModel = new ChartViewModel();
            ConfigViewModel = new ConfigViewModel(_modbusService);
            DataDisplayViewModel = new DataDisplayViewModel(_modbusService, ConfigViewModel);

            // 订阅连接状态变更事件
            ConnectionViewModel.ConnectionStatusChanged += OnConnectionStatusChanged;

            // 订阅图表更新事件
            ChartViewModel.ChartsUpdated += OnChartsUpdated;
        }

        #region Connection Status Handling

        private void OnConnectionStatusChanged(object? sender, ConnectionStatus status)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // 同步连接状态到子 ViewModel
                ChartViewModel.IsConnected = status == ConnectionStatus.Connected;
                DataDisplayViewModel.IsConnected = status == ConnectionStatus.Connected;
                ConfigViewModel.IsConnected = status == ConnectionStatus.Connected;

                if (status == ConnectionStatus.Connected)
                {
                    // 连接成功后读取小数点配置
                    _ = LoadDecimalConfigAsync();
                    // 重置时间戳和数据
                    ChartViewModel.ResetChartData();
                    // 启动数据刷新定时器
                    StartDataRefreshTimer();
                }
                else
                {
                    // 断开连接时停止数据刷新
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
                        break;
                    }
                    catch (Exception ex)
                    {
                        // 如果已断开连接或正在取消，不显示错误消息
                        if (!cts.IsCancellationRequested && _modbusService.IsConnected)
                        {
                            await Application.Current.Dispatcher.InvokeAsync(() =>
                            {
                                DataDisplayViewModel.SetError($"数据读取错误: {ex.Message}");
                            });
                            System.Diagnostics.Debug.WriteLine($"数据读取错误: {ex.Message}");
                            await Task.Delay(AppConstants.DataAcquisition.ErrorRetryWaitTimeMs, cts.Token);
                        }
                    }
                    finally
                    {
                        _isRefreshing = false;
                    }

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

            // 清除错误消息
            DataDisplayViewModel.SetError(string.Empty);

            _ = Application.Current.Dispatcher.BeginInvoke(new Action(DetachRendering));
        }

        private async Task LoadDecimalConfigAsync()
        {
            try
            {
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
                _cachedForceDecimalPlaces = AppConstants.DefaultConfig.ForceDecimalPlaces;
                _cachedTorqueDecimalPlaces = AppConstants.DefaultConfig.TorqueDecimalPlaces;
            }
        }

        private void RestartDataRefreshTimer()
        {
            if (_readingCts != null && ConnectionViewModel.IsConnected)
            {
                StopDataRefreshTimer();
                StartDataRefreshTimer();
            }
        }

        #region Data Buffer

        private readonly object _dataBufferLock = new();
        private double[] _bufferedValues = new double[6];
        private double[] _bufferedMvvValues = new double[6];
        private volatile bool _hasNewData = false;
        private bool _renderingAttached = false;

        private async Task RefreshSensorDataAsync()
        {
            if (!_modbusService.IsConnected)
                return;

            var forceData = await _modbusService.ReadHoldingRegistersAsync(
                AppConstants.SensorRegisters.ForceDataStartAddress,
                AppConstants.SensorRegisters.ForceDataRegisterCount);

            // 在两次Modbus读取之间增加延迟，给设备处理时间
            await Task.Delay(AppConstants.Modbus.DefaultReadDelayMs);

            var mvvData = await _modbusService.ReadHoldingRegistersAsync(
                AppConstants.SensorRegisters.MvVDataStartAddress,
                AppConstants.SensorRegisters.MvVDataRegisterCount);

            int forceDecimalPlaces = _cachedForceDecimalPlaces;
            int torqueDecimalPlaces = _cachedTorqueDecimalPlaces;
            double forceDivisor = Math.Pow(10, forceDecimalPlaces);
            double torqueDivisor = Math.Pow(10, torqueDecimalPlaces);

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

            // 更新数据显示
            DataDisplayViewModel.UpdateSensorChannels(values, mvvValues);

            // 更新图表数据
            ChartViewModel.UpdateChartData(DataDisplayViewModel.SensorChannels);
        }

        private void OnChartsUpdated(object? sender, EventArgs e)
        {
            // 图表更新事件已由 ChartViewModel 触发
            // 此处可用于额外的同步处理
        }

        #endregion

        #endregion
    }
}