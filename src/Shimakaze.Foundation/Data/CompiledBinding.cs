using System;
using System.ComponentModel;

namespace Shimakaze.Foundation.Data;

/// <summary>
/// 表示零反射、强类型的编译期数据绑定，既可用于 C# 手写绑定，也可作为未来 XAML 源生成器的目标输出。
/// </summary>
/// <typeparam name="TSource">数据源对象类型（通常为 ViewModel）。</typeparam>
/// <typeparam name="TSourceValue">数据源属性类型。</typeparam>
/// <typeparam name="TTargetValue">目标 UI 属性类型。</typeparam>
/// <remarks>
/// 初始化 <see cref="CompiledBinding{TSource, TSourceValue, TTargetValue}"/> 实例。
/// </remarks>
public sealed class CompiledBinding<TSource, TSourceValue, TTargetValue>(
    Func<TSource, TSourceValue> getter,
    Func<TSourceValue, TTargetValue> converter,
    string? propertyName = null,
    Action<TSource, TSourceValue>? setter = null,
    Func<TTargetValue, TSourceValue>? convertBack = null,
    BindingMode mode = BindingMode.OneWay,
    TSource? source = null,
    bool hasFallbackValue = false,
    TTargetValue? fallbackValue = default) : IBinding
    where TSource : class
{
    private readonly Func<TSource, TSourceValue> _getter = getter;
    private readonly Action<TSource, TSourceValue>? _setter = setter;
    private readonly Func<TSourceValue, TTargetValue> _converter = converter;
    private readonly Func<TTargetValue, TSourceValue>? _convertBack = convertBack;
    private readonly string? _propertyName = propertyName;
    private readonly TSource? _explicitSource = source;
    private readonly bool _hasFallbackValue = hasFallbackValue;
    private readonly TTargetValue? _fallbackValue = fallbackValue;

    /// <summary>
    /// 获取绑定数据流模式。
    /// </summary>
    public BindingMode Mode { get; } = mode;

    /// <inheritdoc />
    public IDisposable Initiate(
        ShimakazeObject target,
        FoundationProperty targetProperty,
        BindingPriority priority)
        => new Subscription(this, target, targetProperty, priority);

    private sealed class Subscription : IDisposable
    {
        private readonly CompiledBinding<TSource, TSourceValue, TTargetValue> _binding;
        private readonly ShimakazeObject _target;
        private readonly FoundationProperty _targetProperty;
        private readonly BindingPriority _priority;

        private TSource? _currentSource;
        private INotifyPropertyChanged? _subscribedNotifier;
        private bool _isUpdating;
        private bool _disposed;

        public Subscription(
            CompiledBinding<TSource, TSourceValue, TTargetValue> binding,
            ShimakazeObject target,
            FoundationProperty targetProperty,
            BindingPriority priority)
        {
            _binding = binding;
            _target = target;
            _targetProperty = targetProperty;
            _priority = priority;

            if (_binding._explicitSource is null)
                _target.PropertyChanged += OnTargetDataContextChanged;

            if (_binding.Mode is BindingMode.TwoWay or BindingMode.OneWayToSource)
                _target.PropertyChanged += OnTargetPropertyChanged;

            AttachSource(ResolveSource());
        }

        private TSource? ResolveSource()
        {
            if (_binding._explicitSource is not null)
                return _binding._explicitSource;

            return _target.GetValue(Visual.DataContextProperty) as TSource;
        }

        private void AttachSource(TSource? source)
        {
            DetachSource();
            _currentSource = source;

            if (_binding.Mode is BindingMode.OneWay or BindingMode.TwoWay
                && source is INotifyPropertyChanged notifier)
            {
                _subscribedNotifier = notifier;
                _subscribedNotifier.PropertyChanged += OnSourcePropertyChanged;
            }

            if (_binding.Mode is not BindingMode.OneWayToSource)
                PullFromSource();
        }

        private void DetachSource()
        {
            _subscribedNotifier?.PropertyChanged -= OnSourcePropertyChanged;
            _subscribedNotifier = null;

            _currentSource = null;
        }

        private void PullFromSource()
        {
            if (_disposed || _isUpdating)
                return;

            _isUpdating = true;
            try
            {
                if (_currentSource is null)
                {
                    object? fallback = _binding._hasFallbackValue
                        ? _binding._fallbackValue
                        : FoundationPropertyValue.UnsetValue;
                    _target.SetBindingValue(_targetProperty, fallback, _priority);
                    return;
                }

                var sourceValue = _binding._getter(_currentSource);
                var targetValue = _binding._converter(sourceValue);
                _target.SetBindingValue(_targetProperty, targetValue, _priority);
            }
            finally
            {
                _isUpdating = false;
            }
        }

        private void PushToSource(object? targetValueObj)
        {
            if (_disposed
                || _isUpdating
                || _currentSource is null
                || _binding._setter is null
                || _binding._convertBack is null)
            {
                return;
            }

            if (targetValueObj is not TTargetValue targetValue)
            {
                if (targetValueObj is not null || default(TTargetValue) is not null)
                    return;

                targetValue = default!;
            }

            _isUpdating = true;
            try
            {
                var sourceValue = _binding._convertBack(targetValue);
                _binding._setter(_currentSource, sourceValue);
            }
            finally
            {
                _isUpdating = false;
            }
        }

        private void OnTargetDataContextChanged(object? sender, FoundationPropertyChangedEventArgs e)
        {
            if (ReferenceEquals(e.Property, Visual.DataContextProperty))
                AttachSource(ResolveSource());
        }

        private void OnSourcePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_binding._propertyName is null
                || string.IsNullOrEmpty(e.PropertyName)
                || string.Equals(e.PropertyName, _binding._propertyName, StringComparison.Ordinal))
            {
                PullFromSource();
            }
        }

        private void OnTargetPropertyChanged(object? sender, FoundationPropertyChangedEventArgs e)
        {
            if (ReferenceEquals(e.Property, _targetProperty))
                PushToSource(e.NewValue);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            DetachSource();
            _target.PropertyChanged -= OnTargetDataContextChanged;
            _target.PropertyChanged -= OnTargetPropertyChanged;
        }
    }
}

/// <summary>
/// 提供创建零反射强类型数据绑定的便捷工厂方法。
/// </summary>
public static class Binding
{
    /// <summary>
    /// 创建同类型属性的强类型绑定（默认从目标元素的 <c>DataContext</c> 读取并自动追踪继承变更）。
    /// </summary>
    public static CompiledBinding<TSource, TValue, TValue> From<TSource, TValue>(
        Func<TSource, TValue> getter,
        string? propertyName = null,
        Action<TSource, TValue>? setter = null,
        BindingMode mode = BindingMode.OneWay,
        TSource? source = null,
        bool hasFallbackValue = false,
        TValue? fallbackValue = default)
        where TSource : class
        => new(
            getter,
            static value => value,
            propertyName,
            setter,
            setter is not null ? static value => value : null,
            mode,
            source,
            hasFallbackValue,
            fallbackValue);

    /// <summary>
    /// 创建带自定义值转换函数的强类型绑定。
    /// </summary>
    public static CompiledBinding<TSource, TSourceValue, TTargetValue> From<TSource, TSourceValue, TTargetValue>(
        Func<TSource, TSourceValue> getter,
        Func<TSourceValue, TTargetValue> converter,
        string? propertyName = null,
        Action<TSource, TSourceValue>? setter = null,
        Func<TTargetValue, TSourceValue>? convertBack = null,
        BindingMode mode = BindingMode.OneWay,
        TSource? source = null,
        bool hasFallbackValue = false,
        TTargetValue? fallbackValue = default)
        where TSource : class
        => new(
            getter,
            converter,
            propertyName,
            setter,
            convertBack,
            mode,
            source,
            hasFallbackValue,
            fallbackValue);

    /// <summary>
    /// 创建使用 <see cref="IValueConverter{TSource, TTarget}"/> 的强类型绑定。
    /// </summary>
    public static CompiledBinding<TSource, TSourceValue, TTargetValue> From<TSource, TSourceValue, TTargetValue>(
        Func<TSource, TSourceValue> getter,
        IValueConverter<TSourceValue, TTargetValue> converter,
        string? propertyName = null,
        Action<TSource, TSourceValue>? setter = null,
        BindingMode mode = BindingMode.OneWay,
        TSource? source = null,
        bool hasFallbackValue = false,
        TTargetValue? fallbackValue = default)
        where TSource : class
        => new(
            getter,
            converter.Convert,
            propertyName,
            setter,
            setter is not null ? converter.ConvertBack : null,
            mode,
            source,
            hasFallbackValue,
            fallbackValue);
}