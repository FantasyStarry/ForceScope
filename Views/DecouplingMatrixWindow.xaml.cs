using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using ForceScope.ViewModels;

namespace ForceScope.Views
{
    /// <summary>
    /// DecouplingMatrixWindow.xaml 的交互逻辑
    /// </summary>
    public partial class DecouplingMatrixWindow : Window
    {
        public DecouplingMatrixWindow(DecouplingMatrixViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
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

        /// <summary>
        /// 标题栏鼠标左键按下 - 实现窗口拖动
        /// </summary>
        private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ClickCount == 1)
            {
                this.DragMove();
            }
        }

        /// <summary>
        /// 最小化按钮点击
        /// </summary>
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        /// <summary>
        /// 关闭按钮点击
        /// </summary>
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}