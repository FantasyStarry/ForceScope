using System.Windows;
using System.Windows.Input;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;
using ForceScope.ViewModels;
using ForceScope.Controls;

namespace ForceScope
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // 绑定图表控件到ViewModel
            if (DataContext is MainViewModel viewModel)
            {
                // 初始化力值图表
                ForcePlotControl.Title = "实时力值曲线";
                ForcePlotControl.XLabel = "时间 (s)";
                ForcePlotControl.YLabel = "力值 (N)";
                ForcePlotControl.AddSeries("Fx", Color.FromRgb(0xFF, 0x6B, 0x6B), 2);
                ForcePlotControl.AddSeries("Fy", Color.FromRgb(0x4E, 0xCD, 0xC4), 2);
                ForcePlotControl.AddSeries("Fz", Color.FromRgb(0x95, 0xE1, 0xD3), 2);

                // 初始化扭矩图表
                TorquePlotControl.Title = "实时扭矩曲线";
                TorquePlotControl.XLabel = "时间 (s)";
                TorquePlotControl.YLabel = "扭矩 (N·m)";
                TorquePlotControl.AddSeries("Mx", Color.FromRgb(0xFF, 0xD9, 0x3D), 2);
                TorquePlotControl.AddSeries("My", Color.FromRgb(0x6B, 0xCB, 0x77), 2);
                TorquePlotControl.AddSeries("Mz", Color.FromRgb(0x4D, 0x96, 0xFF), 2);

                // 初始化mV/V图表
                MvVPlotControl.Title = "实时mV/V曲线";
                MvVPlotControl.XLabel = "时间 (s)";
                MvVPlotControl.YLabel = "原始值 (mV/V)";
                MvVPlotControl.AddSeries("Fx", Color.FromRgb(0xFF, 0x6B, 0x6B), 2);
                MvVPlotControl.AddSeries("Fy", Color.FromRgb(0x4E, 0xCD, 0xC4), 2);
                MvVPlotControl.AddSeries("Fz", Color.FromRgb(0x95, 0xE1, 0xD3), 2);
                MvVPlotControl.AddSeries("Mx", Color.FromRgb(0xFF, 0xD9, 0x3D), 2);
                MvVPlotControl.AddSeries("My", Color.FromRgb(0x6B, 0xCB, 0x77), 2);
                MvVPlotControl.AddSeries("Mz", Color.FromRgb(0x4D, 0x96, 0xFF), 2);

                // 订阅图表更新事件 - 使用InvokeAsync避免阻塞
                viewModel.ChartsUpdated += (s, args) =>
                {
                    Dispatcher.InvokeAsync(() =>
                    {
                        var forceData = viewModel.GetForceChartDataArrays();
                        ForcePlotControl.UpdateDataArrays(forceData.time, new[] { forceData.fx, forceData.fy, forceData.fz });
                        
                        var torqueData = viewModel.GetTorqueChartDataArrays();
                        TorquePlotControl.UpdateDataArrays(torqueData.time, new[] { torqueData.mx, torqueData.my, torqueData.mz });
                        
                        var mvvData = viewModel.GetMvVChartDataArrays();
                        MvVPlotControl.UpdateDataArrays(mvvData.time, new[] { mvvData.fx, mvvData.fy, mvvData.fz, mvvData.mx, mvvData.my, mvvData.mz });
                    }, System.Windows.Threading.DispatcherPriority.Render);
                };
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            var handle = new WindowInteropHelper(this).Handle;
            if (handle != IntPtr.Zero)
            {
                var preference = (int)DwmApi.DWM_WINDOW_CORNER_PREFERENCE.DWMWCP_ROUND;
                DwmApi.DwmSetWindowAttribute(
                    handle, 
                    DwmApi.DWMWINDOWATTRIBUTE.DWMWA_WINDOW_CORNER_PREFERENCE, 
                    ref preference, 
                    sizeof(int)
                );

                var captionColor = 0x0017110D;
                DwmApi.DwmSetWindowAttribute(
                    handle,
                    DwmApi.DWMWINDOWATTRIBUTE.DWMWA_CAPTION_COLOR,
                    ref captionColor,
                    sizeof(int)
                );
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            }
            else
            {
                DragMove();
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    internal static class DwmApi
    {
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, DWMWINDOWATTRIBUTE dwAttribute, ref int pvAttribute, int cbAttribute);

        public enum DWMWINDOWATTRIBUTE
        {
            DWMWA_WINDOW_CORNER_PREFERENCE = 33,
            DWMWA_CAPTION_COLOR = 35,
            DWMWA_SYSTEMBACKDROP_TYPE = 38
        }

        public enum DWM_WINDOW_CORNER_PREFERENCE
        {
            DWMWCP_DEFAULT = 0,
            DWMWCP_DONOTROUND = 1,
            DWMWCP_ROUND = 2,
            DWMWCP_ROUNDSMALL = 3
        }

        public enum DWM_SYSTEMBACKDROP_TYPE
        {
            DWMSBT_DISABLE = 1,
            DWMSBT_MAINWINDOW = 2,
            DWMSBT_TRANSIENTWINDOW = 3,
            DWMSBT_TABBEDWINDOW = 4
        }
    }
}