using System;
using System.Runtime.InteropServices;
using System.Text;

namespace DuiNative.Native;

public sealed class DuiUtf8InputBuffer : IDisposable
{
    private IntPtr _pointer;

    public DuiUtf8InputBuffer(int capacity = 4096)
    {
        if (capacity < 2) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
        _pointer = Marshal.AllocHGlobal(capacity);
        Marshal.WriteByte(_pointer, 0);
        Text = string.Empty;
    }

    public int Capacity { get; }
    public string Text { get; private set; }
    internal IntPtr Pointer =>
        _pointer != IntPtr.Zero ? _pointer : throw new ObjectDisposedException(nameof(DuiUtf8InputBuffer));

    public void Set(string? value)
    {
        value ??= string.Empty;
        if (string.Equals(Text, value, StringComparison.Ordinal)) return;
        var bytes = Encoding.UTF8.GetBytes(value);
        if (bytes.Length >= Capacity)
        {
            throw new ArgumentException("UTF-8 text exceeds the configured input capacity.", nameof(value));
        }

        Marshal.Copy(bytes, 0, Pointer, bytes.Length);
        Marshal.WriteByte(Pointer, bytes.Length, 0);
        Text = value;
    }

    public string ReadChanged()
    {
        var length = 0;
        while (length < Capacity && Marshal.ReadByte(Pointer, length) != 0) length++;
        var bytes = new byte[length];
        if (length != 0) Marshal.Copy(Pointer, bytes, 0, length);
        Text = Encoding.UTF8.GetString(bytes);
        return Text;
    }

    public void Dispose()
    {
        if (_pointer != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_pointer);
            _pointer = IntPtr.Zero;
        }

        GC.SuppressFinalize(this);
    }
}
