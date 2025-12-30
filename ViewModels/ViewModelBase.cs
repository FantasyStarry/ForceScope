using CommunityToolkit.Mvvm.ComponentModel;

namespace ForceScope.ViewModels
{
    /// <summary>
    /// ViewModel基类，使用CommunityToolkit.Mvvm的ObservableObject
    /// 利用源生成器自动实现INotifyPropertyChanged
    /// </summary>
    public abstract partial class ViewModelBase : ObservableObject
    {
        // CommunityToolkit.Mvvm 会自动生成以下功能：
        // - INotifyPropertyChanged 实现
        // - OnPropertyChanged 方法
        // - SetProperty 方法
        // 子类可以使用 [ObservableProperty] 特性自动生成属性
    }
}
