using System.Windows;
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
