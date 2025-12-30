using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForceScope.Constants;
using ForceScope.Models;
using ForceScope.Services;

namespace ForceScope.ViewModels
{
    public partial class ConnectionViewModel : ViewModelBase
    {
        private readonly IModbusService _modbusService;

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

            ConnectCommand.NotifyCanExecuteChanged();
            DisconnectCommand.NotifyCanExecuteChanged();

            // 通知状态变更事件
            ConnectionStatusChanged?.Invoke(this, value);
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

        #endregion

        #region Events

        public event EventHandler<ConnectionStatus>? ConnectionStatusChanged;

        #endregion

        public ConnectionViewModel(IModbusService modbusService)
        {
            _modbusService = modbusService;
            _modbusService.ConnectionStatusChanged += OnModbusConnectionStatusChanged;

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

            RefreshPorts();
        }

        #region Command Methods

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
            }
            catch (Exception ex)
            {
                MessageBox.Show($"连接异常: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool CanConnect() => ConnectionStatus == ConnectionStatus.Disconnected;

        [RelayCommand(CanExecute = nameof(CanDisconnect))]
        private async Task DisconnectAsync()
        {
            try
            {
                await _modbusService.DisconnectAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"断开连接异常: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool CanDisconnect() => ConnectionStatus == ConnectionStatus.Connected;

        #endregion

        private void OnModbusConnectionStatusChanged(object? sender, ConnectionStatus status)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ConnectionStatus = status;
            });
        }
    }
}