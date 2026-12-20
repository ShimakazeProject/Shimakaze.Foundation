using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Shimakaze.Foundation.Windowing.Cocoa.Native;

[CustomMarshaller(typeof(string), MarshalMode.Default, typeof(NSStringMarshaller))]
internal static unsafe class NSStringMarshaller
{
    public static nint ConvertToUnmanaged(string? managed)
    {
        if (managed is null)
            return 0;

        nint nsStringClass = ObjC.GetClass("NSString");
        byte* utf8Ptr = Utf8StringMarshaller.ConvertToUnmanaged(managed);
        try
        {
            return ObjC.Call(nsStringClass, "stringWithUTF8String:", (nint)utf8Ptr);
        }
        finally
        {
            Utf8StringMarshaller.Free(utf8Ptr);
        }
    }

    public static string? ConvertToManaged(nint unmanaged)
    {
        if (unmanaged is 0)
            return null;

        nint utf8Ptr = ObjC.Call(unmanaged, "UTF8String");
        return utf8Ptr is 0 ? string.Empty : Marshal.PtrToStringUTF8(utf8Ptr) ?? string.Empty;
    }

    public static void Free(nint _)
    {
        // stringWithUTF8String: 返回自动释放的 NSString*，无需手动释放。
    }
}