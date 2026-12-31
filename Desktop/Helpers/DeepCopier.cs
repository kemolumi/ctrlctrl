using System.Collections;
using System.Reflection;

namespace Desktop.Helpers
{
    public static class DeepCopier
    {
        public static void CopyInto<T>(T source, T target) where T : class
        {
            foreach (var p in source.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;

                var oldValue = p.GetValue(target);
                var newValue = Merge(p.GetValue(source), oldValue);

                if (!Same(newValue, oldValue) && p.SetMethod?.IsPublic == true)
                    p.SetValue(target, newValue);
            }
        }

        private static object? Merge(object? source, object? target)
        {
            if (source is null) return null;

            var type = source.GetType();
            if (type.IsValueType || source is string || source is Uri) return source;

            if (target?.GetType() != type) target = null;

            if (source is Array sa)
            {
                var old = target as Array;
                var result = old?.Length == sa.Length
                    ? old
                    : Array.CreateInstance(type.GetElementType()!, sa.Length);

                for (int i = 0; i < sa.Length; i++)
                    result.SetValue(Merge(sa.GetValue(i), i < old?.Length ? old.GetValue(i) : null), i);

                return result;
            }

            if (source is IList sl)
            {
                var tl = (IList)(target ?? Activator.CreateInstance(type)!);

                for (int i = 0; i < sl.Count; i++)
                {
                    if (i >= tl.Count) tl.Add(Merge(sl[i], null));
                    else
                    {
                        var item = Merge(sl[i], tl[i]);
                        if (!Same(item, tl[i])) tl[i] = item;
                    }
                }

                while (tl.Count > sl.Count) tl.RemoveAt(tl.Count - 1);
                return tl;
            }

            if (source is IEnumerable)
                throw new NotSupportedException($"Add handling for {type.Name}");

            target ??= Activator.CreateInstance(type)!;
            CopyInto(source, target);
            return target;
        }

        private static bool Same(object? a, object? b) =>
            a is ValueType || a is string ? a.Equals(b) : ReferenceEquals(a, b);
    }
}
