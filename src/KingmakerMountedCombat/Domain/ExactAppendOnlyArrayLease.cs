using System;

namespace KingmakerMountedCombat.Domain
{
    public sealed class ExactAppendOnlyArrayLease<T> where T : class
    {
        private readonly T[] original;
        private readonly T[] appended;

        public ExactAppendOnlyArrayLease(T[] source, T item) : this(source, new[] { item }) { }

        public ExactAppendOnlyArrayLease(T[] source, T[] items) : this(source, items, source == null ? 0 : source.Length) { }

        // A list the game shows in its own order takes the items at a given place instead of the end.
        public ExactAppendOnlyArrayLease(T[] source, T[] items, int at)
        {
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (at < 0 || at > source.Length) { throw new ArgumentOutOfRangeException(nameof(at)); }
            if (items == null || items.Length == 0) { throw new ArgumentNullException(nameof(items)); }
            foreach (var item in items)
            {
                if (item == null) { throw new ArgumentNullException(nameof(items)); }
                if (Array.IndexOf(source, item) >= 0)
                {
                    throw new ArgumentException("The appended item is already present by exact reference.", nameof(items));
                }
            }
            for (var index = 0; index < source.Length; index++)
            {
                if (source[index] == null)
                {
                    throw new ArgumentException("The source array contains a null entry.", nameof(source));
                }

            }

            original = (T[])source.Clone();
            appended = new T[source.Length + items.Length];
            Array.Copy(source, appended, at);
            Array.Copy(items, 0, appended, at, items.Length);
            Array.Copy(source, at, appended, at + items.Length, source.Length - at);
        }

        public int OriginalCount => original.Length;

        public int AppendedCount => appended.Length;

        public T[] CreateAppendedValue()
        {
            return (T[])appended.Clone();
        }

        public T[] CreateOriginalValue()
        {
            return (T[])original.Clone();
        }

        public bool MatchesOriginal(T[] value)
        {
            return Matches(value, original);
        }

        public bool MatchesAppended(T[] value)
        {
            return Matches(value, appended);
        }

        public bool TryRestore(T[] current, out T[] restored, out string error)
        {
            restored = null;
            error = null;
            if (MatchesOriginal(current))
            {
                restored = (T[])original.Clone();
                return true;
            }
            if (!MatchesAppended(current))
            {
                error = "The leased array changed after the exact append; compare-before-restore rejected overwrite.";
                return false;
            }

            restored = (T[])original.Clone();
            return true;
        }

        private static bool Matches(T[] left, T[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }
            for (var index = 0; index < left.Length; index++)
            {
                if (!ReferenceEquals(left[index], right[index]))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
