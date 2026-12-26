using System;
using System.Collections.Generic;

using Shimakaze.Foundation.Controls;
using Shimakaze.Foundation.Data;
using Shimakaze.Foundation.Input;
using Shimakaze.Foundation.Styling;

namespace Shimakaze.Foundation.Markup;

/// <summary>
/// 提供基于 C# 14 扩展块语法的声明式 UI 链式配置扩展，支持在保持 <c>new Control { ... }</c> 与 WPF 数据绑定风格的同时减少临时变量并配合 LINQ 表达树结构。
/// </summary>
public static class MarkupExtensions
{
    extension<T>(T target) where T : ShimakazeObject
    {
        /// <summary>
        /// 在声明式对象树中就地执行自定义配置回调（如事件订阅、复合绑定或附加属性）并返回自身以支持继续链式调用。
        /// </summary>
        public T Apply(Action<T> configure)
        {
            configure(target);
            return target;
        }

        /// <summary>
        /// 将当前元素引用输出到外部变量，便于在树内其他节点访问而不打断声明式嵌套结构。
        /// </summary>
        public T Ref(out T reference)
        {
            reference = target;
            return target;
        }

        /// <summary>
        /// 为当前对象设置样式类名（等价于 <see cref="Style.SetStyleClass"/>）。
        /// </summary>
        public T StyleClass(string? classes)
        {
            Style.SetStyleClass(target, classes);
            return target;
        }

        /// <summary>
        /// 为指定强类型依赖属性建立数据绑定并返回当前对象。
        /// </summary>
        public T BindProperty<TValue>(StyledProperty<TValue> property, IBinding binding)
        {
            target.Bind(property, binding);
            return target;
        }
    }

    extension<T>(T element) where T : UIElement
    {
        /// <summary>
        /// 设置元素在 <see cref="Grid"/> 中的行索引与可选跨行数。
        /// </summary>
        public T Row(int row, int span = 1)
        {
            Grid.SetRow(element, row);
            if (span > 1)
                Grid.SetRowSpan(element, span);

            return element;
        }

        /// <summary>
        /// 设置元素在 <see cref="Grid"/> 中的列索引与可选跨列数。
        /// </summary>
        public T Column(int column, int span = 1)
        {
            Grid.SetColumn(element, column);
            if (span > 1)
                Grid.SetColumnSpan(element, span);

            return element;
        }

        /// <summary>
        /// 同时设置元素在 <see cref="Grid"/> 中的行列索引与跨度。
        /// </summary>
        public T GridCell(int row, int column, int rowSpan = 1, int columnSpan = 1)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, column);
            if (rowSpan > 1)
                Grid.SetRowSpan(element, rowSpan);

            if (columnSpan > 1)
                Grid.SetColumnSpan(element, columnSpan);

            return element;
        }

        /// <summary>
        /// 设置元素在 <see cref="Canvas"/> 中的左上角绝对坐标。
        /// </summary>
        public T CanvasPosition(double left, double top)
        {
            Canvas.SetLeft(element, left);
            Canvas.SetTop(element, top);
            return element;
        }

        /// <summary>
        /// 为元素附加工具提示内容及可选显示延迟（毫秒）。
        /// </summary>
        public T ToolTip(object? tip, int? showDelayMs = null)
        {
            Controls.ToolTip.SetTip(element, tip);
            if (showDelayMs is { } delay)
                Controls.ToolTip.SetShowDelayMs(element, delay);

            return element;
        }

        /// <summary>
        /// 为元素附加上下文右键菜单。
        /// </summary>
        public T WithContextMenu(ContextMenu? menu)
        {
            ContextMenu.SetMenu(element, menu);
            return element;
        }

        /// <summary>
        /// 订阅元素的指针按下事件。
        /// </summary>
        public T OnPointerPressed(EventHandler<PointerButtonEventArgs> handler)
        {
            element.PointerPressed += handler;
            return element;
        }
    }

    extension<T>(T element) where T : ContentElement
    {
        /// <summary>
        /// 设置单内容元素的 <see cref="ContentElement.Content"/> 并返回自身。
        /// </summary>
        public T WithContent(UIElement? content)
        {
            element.Content = content;
            return element;
        }
    }

    extension<T>(T container) where T : ChildrenElement
    {
        /// <summary>
        /// 批量添加子元素（支持 LINQ 查询序列并自动跳过 <see langword="null"/> 项）。
        /// </summary>
        public T AddChildren(IEnumerable<UIElement?> children)
        {
            foreach (var child in children)
            {
                if (child is not null)
                    container.Children.Add(child);
            }

            return container;
        }

        /// <summary>
        /// 批量添加变参子元素（自动跳过 <see langword="null"/> 项，便于行内条件表达式）。
        /// </summary>
        public T AddChildren(params ReadOnlySpan<UIElement?> children)
        {
            foreach (var child in children)
            {
                if (child is not null)
                    container.Children.Add(child);
            }

            return container;
        }
    }

    extension<T>(T button) where T : Button
    {
        /// <summary>
        /// 订阅按钮点击事件（无参快捷回调）。
        /// </summary>
        public T OnClick(Action handler)
        {
            button.Click += (_, _) => handler();
            return button;
        }

        /// <summary>
        /// 订阅按钮点击事件。
        /// </summary>
        public T OnClick(EventHandler handler)
        {
            button.Click += handler;
            return button;
        }
    }

    extension<T>(T repeatButton) where T : RepeatButton
    {
        /// <summary>
        /// 订阅重复按钮的持续点击事件（无参快捷回调）。
        /// </summary>
        public T OnRepeatClick(Action handler)
        {
            repeatButton.Click += (_, _) => handler();
            return repeatButton;
        }
    }

    extension<T>(T checkBox) where T : CheckBox
    {
        /// <summary>
        /// 订阅复选框勾选状态变更事件并直接接收最新布尔值。
        /// </summary>
        public T OnChanged(Action<bool> handler)
        {
            checkBox.Changed += (_, _) => handler(checkBox.IsChecked);
            return checkBox;
        }
    }

    extension<T>(T toggleButton) where T : ToggleButton
    {
        /// <summary>
        /// 订阅切换按钮的选中与取消选中事件并直接接收最新布尔值。
        /// </summary>
        public T OnCheckedChanged(Action<bool> handler)
        {
            toggleButton.Checked += (_, _) => handler(true);
            toggleButton.Unchecked += (_, _) => handler(false);
            return toggleButton;
        }
    }

    extension<T>(T toggleSwitch) where T : ToggleSwitch
    {
        /// <summary>
        /// 订阅开关切换事件并直接接收最新开关状态。
        /// </summary>
        public T OnToggled(Action<bool> handler)
        {
            toggleSwitch.Toggled += (_, _) => handler(toggleSwitch.IsOn);
            return toggleSwitch;
        }
    }

    extension<T>(T radioButton) where T : RadioButton
    {
        /// <summary>
        /// 订阅单选按钮被选中事件。
        /// </summary>
        public T OnChecked(Action handler)
        {
            radioButton.Checked += (_, _) => handler();
            return radioButton;
        }
    }

    extension<T>(T menuItem) where T : MenuItem
    {
        /// <summary>
        /// 订阅菜单项点击事件（无参快捷回调）。
        /// </summary>
        public T OnMenuClick(Action handler)
        {
            menuItem.Click += (_, _) => handler();
            return menuItem;
        }
    }

    extension<T>(T menuBarItem) where T : MenuBarItem
    {
        /// <summary>
        /// 批量向顶级菜单栏项添加下拉子菜单项（支持 LINQ 序列并自动跳过 <see langword="null"/>）。
        /// </summary>
        public T AddItems(IEnumerable<MenuItem?> items)
        {
            foreach (var item in items)
            {
                if (item is not null)
                    menuBarItem.Items.Add(item);
            }

            return menuBarItem;
        }

        /// <summary>
        /// 批量向顶级菜单栏项添加变参下拉子菜单项（自动跳过 <see langword="null"/>）。
        /// </summary>
        public T AddItems(params ReadOnlySpan<MenuItem?> items)
        {
            foreach (var item in items)
            {
                if (item is not null)
                    menuBarItem.Items.Add(item);
            }

            return menuBarItem;
        }
    }
}