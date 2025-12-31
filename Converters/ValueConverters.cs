using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ForceScope.Models;

namespace ForceScope.Converters
{
    /// <summary>
    /// 连接状态转颜色转换器
    /// </summary>
    public class ConnectionStatusToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is ConnectionStatus status)
            {
                return status switch
                {
                    ConnectionStatus.Disconnected => new SolidColorBrush(Color.FromRgb(128, 128, 128)),
                    ConnectionStatus.Connecting => new SolidColorBrush(Color.FromRgb(255, 165, 0)),
                    ConnectionStatus.Connected => new SolidColorBrush(Color.FromRgb(0, 255, 127)),
                    ConnectionStatus.Error => new SolidColorBrush(Color.FromRgb(255, 69, 58)),
                    _ => new SolidColorBrush(Colors.Gray)
                };
            }
            return new SolidColorBrush(Colors.Gray);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// 布尔转可见性转换器
    /// </summary>
    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                bool invert = parameter?.ToString() == "Invert";
                return (boolValue ^ invert) ? Visibility.Visible : Visibility.Collapsed;
            }
            // 处理字符串类型，用于判断是否为空
            if (value is string strValue)
            {
                return !string.IsNullOrEmpty(strValue) ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
                    {
                        throw new NotImplementedException();
                    }
            }
        
            /// <summary>
            /// 脏标记状态转换器（有修改时显示橙色）
            /// </summary>
            public class DirtyStatusConverter : IValueConverter
            {
                public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
                {
                    if (value is bool hasChanges && hasChanges)
                    {
                        return new SolidColorBrush(Color.FromRgb(255, 165, 0)); // 橙色
                    }
                    return new SolidColorBrush(Color.FromRgb(128, 128, 128)); // 灰色
                }
        
                public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
                {
                    throw new NotImplementedException();
                }
            }
        
            /// <summary>
            /// 脏标记文本转换器
            /// </summary>
            public class DirtyTextConverter : IValueConverter
            {
                public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
                {
                    if (value is bool hasChanges && hasChanges)
                    {
                        return "有未保存的修改";
                    }
                    return "所有配置已保存";
                }
        
                public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
                {
                    throw new NotImplementedException();
                }
            }
        }
