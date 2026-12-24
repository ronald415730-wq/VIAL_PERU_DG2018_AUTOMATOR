// =====================================================================================
//  Compatibilidad para .NET Framework 4.8 / netstandard2.0 (AutoCAD y Civil 3D 2024).
//  Permite usar la sintaxis moderna de C# (x[^1], x[1..3], init) en todas las versiones.
//  Solo se compila cuando el destino no trae estos tipos.
// =====================================================================================
#if !NETCOREAPP
namespace System
{
    internal readonly struct Index
    {
        private readonly int _v;
        public Index(int value, bool fromEnd = false) { if (value < 0) throw new ArgumentOutOfRangeException(nameof(value)); _v = fromEnd ? ~value : value; }
        private Index(int v) { _v = v; }
        public static Index Start => new Index(0);
        public static Index End => new Index(~0);
        public static Index FromStart(int value) => new Index(value);
        public static Index FromEnd(int value) => new Index(~value);
        public int Value => _v < 0 ? ~_v : _v;
        public bool IsFromEnd => _v < 0;
        public int GetOffset(int length) { int o = _v; if (IsFromEnd) o += length + 1; return o; }
        public static implicit operator Index(int value) => FromStart(value);
    }

    internal readonly struct Range
    {
        public Index Start { get; }
        public Index End { get; }
        public Range(Index start, Index end) { Start = start; End = end; }
        public static Range StartAt(Index start) => new Range(start, Index.End);
        public static Range EndAt(Index end) => new Range(Index.Start, end);
        public static Range All => new Range(Index.Start, Index.End);
        public (int Offset, int Length) GetOffsetAndLength(int length)
        {
            int s = Start.GetOffset(length), e = End.GetOffset(length);
            if ((uint)e > (uint)length || (uint)s > (uint)e) throw new ArgumentOutOfRangeException(nameof(length));
            return (s, e - s);
        }
    }
}

namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }

    internal static class RuntimeHelpers
    {
        public static T[] GetSubArray<T>(T[] array, Range range)
        {
            var (o, l) = range.GetOffsetAndLength(array.Length);
            var r = new T[l];
            Array.Copy(array, o, r, 0, l);
            return r;
        }
    }
}
#endif
