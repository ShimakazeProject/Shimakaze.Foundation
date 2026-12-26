using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Shimakaze.Foundation.Data;

/// <summary>
/// 提供实现 <see cref="INotifyPropertyChanged"/> 的轻量化 ViewModel 基类。
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 当字段值发生变化时更新字段并引发 <see cref="PropertyChanged"/> 事件。
    /// </summary>
    /// <returns>若值确实发生变化返回 <see langword="true"/>，否则返回 <see langword="false"/>。</returns>
    protected bool SetProperty<T>(
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    /// <summary>
    /// 引发指定属性名的 <see cref="PropertyChanged"/> 事件。
    /// </summary>
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new(propertyName));
}