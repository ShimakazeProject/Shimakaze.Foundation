namespace Shimakaze.Foundation.Graphics;

/// <summary>
/// 表示图形渲染后端的类型。
/// </summary>
public enum GraphicsBackendKind : byte
{
    /// <summary>
    /// 未知或未指定的后端。
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// CPU 软件光栅渲染后端。
    /// </summary>
    Cpu = 1,

    /// <summary>
    /// Google Dawn（WebGPU 原生实现）后端。
    /// </summary>
    Dawn = 2,
}